# Plan: app settings

- **Status:** approved (2026-12-23)
- **Branch:** `dev/app-settings`, off `origin/main`

## Summary

A settings screen, opened from the header, with two settings:

1. **Base search terms**: words added to every recipe search. They replace the hardcoded `"baseTerms": ["vegan"]` in
   `questions.json`.
2. **Mealie connection**: a URL and an API token, with a "Test connection" button.

The first phase adds a skill that runs the plan, implement and review workflow, so later features start the same way.

**Out of scope:** the "Add to Mealie" button, Mealie as a recipe source, logins, settings per user.

**Read first:** [DESIGN.md](../DESIGN.md) §4.6, §5.1, §6 to §8 and [CLAUDE.md](../../CLAUDE.md).

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | Settings are saved on the server, in one JSON file on a Docker volume, and shared by everyone who opens the app | The server calls Mealie, so it needs the token. Browser storage would need setting up on every device. Two settings don't justify a database |
| 2 | Base terms are a list of words that are *all* added to *every* search | This is what "vegan" does today |
| 3 | Base terms start empty | The project is open source, so "vegan" shouldn't be everyone's default |
| 4 | The skill lives in this repo, `.claude/skills/feature/SKILL.md` | It uses the `implementer` and `reviewer` agents that are already in `.claude/agents/` |
| 5 | The token is never sent to the browser; the API only says whether one is saved | The app has no login and port 8090 is open to the local network |
| 6 | The saved token is only reused with the saved URL. A new URL needs the token typed again | Otherwise anyone on the network could point the app at their own server and receive the token |
| 7 | The token is stored as plain text in a file only the app's user can read | An encryption key would sit next to the file and add little |
| 8 | The Mealie client may call private addresses, unlike `PageFetcher`, and does not follow redirects | Mealie usually runs on the home network. The URL comes from the user, not from search results |
| 9 | Base terms steer the search but don't reject recipes | Same as today. A strict "vegan only" filter would be a separate feature |
| 10 | An "Allow untrusted certificates" checkbox, off by default, skips the certificate check for Mealie only | Asked for on 2026-12-23: Mealie must be reachable whatever its certificate. Opt-in, because skipping the check lets someone on the network path pose as Mealie and receive the token |
| 11 | Turning that checkbox on needs the token typed again, like a new URL (decision 6) | Without a login, anyone on the network could otherwise turn the check off and have the saved token sent to a fake Mealie |

### Project layout

A new `Forkcast.Application` project holds the settings and Mealie types, their interfaces and the rules around them.
The domain stays about recipes and the quiz, and knows nothing of settings or Mealie.

| Project | Contains | Depends on |
|---|---|---|
| `Forkcast.Application` (new) | `Settings/`: settings types, `ISettingsStore`, `SettingsService`. `Mealie/`: `IMealieClient` and its failures | nothing yet |
| `Forkcast.Infrastructure.Settings` (new) | `JsonSettingsStore` | Application |
| `Forkcast.Infrastructure.Mealie` (new) | `MealieClient` | Application |
| `Forkcast.Api` | Endpoints, wiring | all of them |

Existing use cases such as `BatchService` and the `IRecipeSource` port stay in Domain; moving them is not part of this plan.

### API

| Request | Body | Response |
|---|---|---|
| `GET /api/settings` | none | `{ "baseTerms": ["vegan"], "mealie": { "url": "http://mealie.lan:9000/", "hasToken": true } }`; `mealie` is null if not set up |
| `PUT /api/settings` | `{ "baseTerms": [...], "mealie": { "url": "...", "token": "..." } }` | Same as GET. A missing `token` keeps the saved one (decision 6). `mealie: null` removes URL and token; leaving `mealie` or `baseTerms` out is a 400, so nothing is deleted by accident |
| `POST /api/settings/mealie/test` | `{ "url": "...", "token": "..." }` | `{ "userName": "..." }`, or a problem with a user-facing `detail`. Tests the typed values without saving; a missing `token` uses the saved one (decision 6) |

Limits: at most 10 base terms of 50 characters, no blank ones; an absolute http(s) URL without user info, query or fragment;
a token of at most 2,000 printable ASCII characters without spaces (it is sent in a header).

## Steps

The implementer and reviewer take one phase at a time. Each ends with green tests and one commit.

### Phase 1: workflow skill ✓

- **Files:** `.claude/skills/feature/SKILL.md` (new).
- **Does:** describes the workflow (plan with short code snippets, approval, implementer, reviewer, commit per phase,
  checkpoints) and points to the existing agents instead of repeating their rules. Questions, including ones a subagent
  raises as `blocked`, always leave room for a free-text answer.

```markdown
---
name: feature
description: Plan, implement and review a feature. Use for any code change beyond a trivial fix.
---
```

- **Tests:** none. **Migration:** none.
- **Done when:** `/feature` is listed as a skill, and nothing in it contradicts the agent files or CLAUDE.md.

### Phase 2: settings model and file store ✓

- **Files:** new project `Forkcast.Application` with `Settings/` (`AppSettings`, `MealieConnection`, `ISettingsStore`,
  `SettingsStorageException`) and test project `Forkcast.Application.Tests`; new project `Forkcast.Infrastructure.Settings` (`JsonSettingsStore`, options, `AddSettingsStorage`); new test project
  `Forkcast.Infrastructure.Settings.Tests`; `Forkcast.slnx`; `Program.cs`; `ApiExceptionHandler`; `Dockerfile` (csproj
  `COPY` lines, `USER $APP_UID`, a `/data` directory owned by that user, `ENV Settings__Path`); `docker-compose.yml` (volume); `.gitignore` if the
  local default path needs it.

```csharp
public sealed record AppSettings
{
    public IReadOnlyList<string> BaseTerms { get; init; } = [];
    public MealieConnection? Mealie { get; init; }
}

public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}
```

```yaml
    volumes:
      - forkcast-data:/data
```

- `MealieConnection` overrides `ToString` so the token can't end up in a log.
- Saving writes a temporary file (mode 600) next to the target and moves it over the old one, so a crash can't leave half a file.
- A missing file means default settings. An unreadable or invalid file throws `SettingsStorageException`, which the API
  returns as a 500 with a user-facing `detail`; it never falls back to defaults silently.
- **Tests:** `dotnet test` in `src/backend`: `LoadAsync_MissingFile_ReturnsDefaults`,
  `LoadAsync_InvalidJson_ThrowsSettingsStorageException`, `SaveAsync_ThenLoad_ReturnsSameSettings`,
  `SaveAsync_ExistingFile_ReplacesIt`, `SaveAsync_NewFile_IsReadableByOwnerOnly`, `ToString_WithToken_LeavesItOut`.
- **Migration:** none, there is no earlier file. New fields must stay optional so old files keep loading.
  Unknown fields are an error, so an older version refuses a file saved by a newer one that added a field. That is loud on
  purpose: ignoring the field would delete it on the next save.
- Without `Settings:Path`, the file is `data/settings.json` under the content root, for running outside Docker.
- **Done when:** tests pass, `docker compose config -q` succeeds, and (main session) the rebuilt container runs as a
  non-root user that can write to `/data`.

### Phase 3: settings API and base terms (checkpoint) ✓

- **Files:** `Forkcast.Application/Settings/SettingsService` and the types it needs; `Forkcast.Api/Settings/` (endpoints,
  request, response); `QueryBuilder`, `QueryPlanner`, `BatchService`,
  `BatchEndpoints`; `QuestionCatalog` and `questions.json` (remove `baseTerms`); the tests that use them.

```csharp
var settings = await settingsStore.LoadAsync(cancellationToken);
var batch = await service.FindAsync(
    request.ToEvidence(), settings.BaseTerms, request.ToSeenUrls(), request.Seed ?? 0, request.Round, cancellationToken);
```

- `SettingsService` holds the token rule (decision 6), so saving here and testing in phase 4 share it. Loading
  and saving in one update happen under a lock, so two simultaneous saves can't bring back a token or URL just changed.
- Requests the framework rejects before the endpoint runs (malformed JSON, wrong type or content type) also return a
  problem with a `detail`, in Production too, on every endpoint.
- `FindAsync`, `Plan` and `Build` take the base terms as an argument, so the domain logic stays pure and never reads settings.
- **Tests:** `dotnet test` in `src/backend`.
  - Move the three base-term tests in `QueryBuilderTests` to the new argument; drop the catalog's base-term tests.
  - `Forkcast.Application.Tests`: the token rule (same URL, new URL, no saved token, cleared connection).
  - API: `PutSettings_ValidSettings_ReturnsThemOnNextGet`, `GetSettings_SavedToken_NeverReturnsIt`,
    `PutSettings_NewUrlWithoutToken_ReturnsBadRequest`, `PutSettings_SameUrlWithoutToken_KeepsSavedToken`,
    `PutSettings_BlankBaseTerm_ReturnsBadRequest`, `PostBatch_SavedBaseTerms_StartsEveryQueryWithThem`.
  - API: `GetSettings_InvalidSettingsFile_ReturnsServerErrorWithDetail` and the same for `POST /api/batch`.
  - API tests use a temporary settings path so they never touch real settings.
- **Spillover:** many `Plan` and `FindAsync` calls in existing tests get the extra argument.
- **Migration:** a custom `questions.json` that still has `baseTerms` stops the app at startup, because the loader rejects
  unknown fields. That is loud on purpose.
- **Done when:** no `baseTerms` is left in `questions.json` or `QuestionCatalog`, and saved terms show up in the queries of the debug trace.

### Phase 4: Mealie connection test (checkpoint) ✓

- **Files:** `Forkcast.Application/Mealie/` (`IMealieClient`, `MealieConnectionException`, `MealieFailure`); new project
  `Forkcast.Infrastructure.Mealie` and its test project; the test endpoint; `ApiExceptionHandler`; `Forkcast.slnx`; `Dockerfile`.

```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(connection.Url, "api/users/self"));
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);
```

- `GET /api/users/self` needs a valid token, so one call checks both URL and token. (`/api/app/about` works without a token.)
- The saved URL always ends in `/`, so Mealie under a sub-path works too. Timeout: 10 seconds.
- Failures and messages:

| Case | Status | Message |
|---|---|---|
| Unreachable or timeout | 502 | Can't reach Mealie at that address. |
| TLS error, such as a self-signed certificate | 502 | Couldn't make a secure connection to that address. Check that it uses https and that its certificate is trusted. |
| 401 or 403 | 422 | Mealie didn't accept the API token. |
| Redirect | 422 | That address redirects somewhere else. Use the final address. |
| Anything else, or not a Mealie answer | 502 | That address didn't answer like Mealie. |

- **Tests:** `dotnet test` in `src/backend`: one per row above, plus `TestAsync_ValidToken_ReturnsUserName`,
  `TestAsync_UrlWithSubPath_KeepsIt`, and API tests that the saved token is used only with the saved URL.
- **Migration:** none.
- **Done when:** every row returns its status and message, and no log line or response contains the token.

### Phase 5: settings screen ✓

- **Files:** `src/frontend/src/components/SettingsScreen.tsx`, `src/settings/parseBaseTerms.ts`, `src/api/` (types,
  `client.ts`), `App.tsx`, `index.css`.
- A "Settings" button in the header opens the screen. It is `App` state, not a session phase, so closing it returns to the
  same question or card.
- **Base search terms:** one comma-separated field, like the ingredient fields.
- **Mealie:** URL field, password field for the token (placeholder "Saved" if there is one), "Test connection" with the
  result next to it, and a hint that tokens are created in Mealie under `/user/profile/api-tokens`.
- "Save" and "Cancel" at the bottom. Errors use the existing snackbar.
- New base terms apply from the next search; cards already shown stay.

```tsx
{settingsOpen ? (
  <SettingsScreen onClose={() => setSettingsOpen(false)} onError={raiseError} />
) : (
  <main>…</main>
)}
```

- **Tests:** `npm run lint`, `npm test`, `npm run build` in `src/frontend`: `parseBaseTerms` (trim, blanks, duplicates) and
  the three new client calls, including a failed connection test showing the server's message.
- **Migration:** none.
- **Done when:** both settings can be changed, tested, saved and seen again after a reload.

### Phase 6: docs and rebuild ✓

- **Files:** `docs/DESIGN.md` (§2, §4.6, §5.1, §6 to §8 with the new projects, §10), `docs/quiz-algorithm.html` (where base terms come from).
- **Tests:** full backend and frontend suites. Then `docker compose up -d --build` and a smoke test (main session).
- **Migration:** none.
- **Done when:** the docs match the app, and settings survive `docker compose up -d --force-recreate`.

### Phase 7: untrusted certificates and Docker networks ✓

- **Files:** `MealieConnection`, `MealieUpdate`, `SettingsService`; the settings requests and responses; `MealieClient` and
  `AddMealieClient`; `ApiExceptionHandler` (message); `MealieFields.tsx`, `src/api/` types, `buildMealieUpdate.ts`;
  `docs/DESIGN.md`.

```csharp
public bool AllowUntrustedCertificates { get; init; }
```

```json
{ "url": "https://mealie.lan/", "token": "...", "allowUntrustedCertificates": true }
```

- `allowUntrustedCertificates` is optional in requests (missing means false) and always present in the GET response.
- The client uses two separate handlers, one strict and one that accepts any certificate. One shared handler could reuse a
  connection that was opened without the check. Nothing else in the app skips certificate checks.
- The token rule: the saved token is reused only if the URL is the same and the checkbox isn't being turned on. Turning it
  off keeps the token.
- The TLS failure message points to the checkbox (replaces the one in phase 4): "Couldn't make a secure connection to that address. Check that it uses
  https, or allow untrusted certificates if its certificate is self-signed."
- Settings screen: the checkbox under the URL with a one-line warning. The token placeholder follows the token rule, and
  changing the checkbox clears the test result. The address hint covers Docker: with Mealie on the same Docker network, use
  its service name, such as `http://mealie:9000`.
- Docs: plain http over a shared Docker network is a supported setup; a short compose example joins Forkcast to the
  network Mealie is on.
- **Tests:** `dotnet test` in `src/backend`: a loopback https server with a self-signed certificate is refused by default and
  accepted with the checkbox, also when both are tried in turn; the token rule for turning the checkbox on, off and leaving
  it; an old settings file without the field loads as false. `npm run lint`, `npm test`, `npm run build` in `src/frontend`.
- **Migration:** additive optional field, default false. As in phase 2, an older version refuses a file that has it.
- **Done when:** tests pass, and plain http by service name works from the running container (main session).

## Manual testing

- [ ] With no settings, searches in the debug panel don't start with "vegan".
- [ ] Save "vegan"; the next search starts with it, also after recreating the container.
- [ ] Open and close settings halfway through the quiz and while swiping; nothing is lost.
- [ ] Test connection with a correct token, a wrong token and a wrong address.
- [ ] Reload; the token field says one is saved, and the token isn't in the network responses.
- [ ] Change the Mealie URL without typing the token; saving and testing both ask for it.
- [ ] Test connection against an https Mealie with a self-signed certificate, with the checkbox off and on.

## Concerns

- **No login** (accepted for now, to be handled later). Anyone who can open the app can change its settings, and can use the connection test to see which
  addresses on the network answer. Fine at home; don't expose the app to the internet.
- **"vegan" disappears on upgrade** until it is entered in settings (decision 3).
- **`localhost` in the Mealie URL** means the Forkcast container, not the host. The settings screen should say so.
- The Mealie endpoints were checked against its current source code, not against a running instance.

## Nearby improvements

- Approved, in phase 2: `Dockerfile` says the image runs as the non-root `app` user, but there is no `USER` line and the
  container runs as root. `/data` has to belong to the new user.
