# Plan: login and first setup

- **Status:** approved (2026-12-30)
- **Branch:** `claude/project-thread-8usovo`, off `main`

## Summary

The app asks for a username and password. When no account exists yet, it opens a setup instead: create the account, choose
your diet, connect Mealie. The last two steps can be skipped and changed later in the settings.

**Out of scope:** several accounts, settings per person, changing the password in the app, roles, email, two-factor login, making
the app safe to put on the internet.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | One account, shared by the household. Settings stay as they are, one set for the whole app | The user's choice (2026-12-30): the app is for a single household |
| 2 | Accounts are kept in `accounts.json` next to `settings.json`, as a list | Same pattern as the settings. A list lets more accounts be added later without converting the file. One account doesn't justify a database |
| 3 | A login form and a cookie, not HTTP Basic auth | Basic auth sends the password with every request and has no log out |
| 4 | Everything under `/api` needs a login, except health, reading the session, logging in and creating the first account | New endpoints are protected unless they opt out |
| 5 | Creating the account logs you in. The diet and Mealie steps then use the existing settings endpoints | Only the first step is open to anyone, and it closes for good once an account exists |
| 6 | An accounts file that can't be read is an error, never "no accounts" | Otherwise a damaged file would let anyone claim the app |
| 7 | Passwords are hashed with ASP.NET Core's `PasswordHasher`. No new package | It is part of the framework |
| 8 | You stay logged in for 30 days after your last visit, also when the container is recreated | The keys that protect the cookie are kept in `/data/keys` |
| 9 | Forgotten password: delete `accounts.json` and open the app again. Settings are kept, old logins stop working | No email to send a reset link to. Whoever can do this already controls the server |
| 10 | The password needs at least 8 characters, no other rules. At most 10 login or setup attempts a minute, for the whole app | Keeps guessing slow. Behind Docker all visitors can look like one address, so the limit isn't per visitor |
| 11 | If the login runs out during a quiz, the login form appears and the quiz continues afterwards | Nothing is lost |
| 12 | Leaving setup after the first step doesn't bring it back. The rest is in the settings | No extra "setup finished" state to keep |
| 13 | An existing installation also starts with setup. Its saved diet and Mealie address are filled in | Nothing has to be entered again |
| 14 | The password is typed once, with a **Show** button, instead of twice | Less typing on a phone, and it catches typos too |

### API

| Request | Body | Response |
|---|---|---|
| `GET /api/session` | none | `{ setupRequired, userName }`; `userName` is null when not logged in |
| `POST /api/setup` | `{ userName, password }` | as above, and logs in. 409 once an account exists |
| `POST /api/session` | `{ userName, password }` | as above. 401 "That username or password isn't right." |
| `DELETE /api/session` | none | 204, logs out |

Any other call without a login gets a 401, too many attempts a 429, both with a `detail` for the snackbar.

## Screens

On the "Login and setup" page of the [design canvas](https://claude.ai/artifact/JwNevZz9zwiSEKJK4QCzPj#page-l), for the user
to edit. The canvas is read again before phase 4.

- **A (chosen):** looks like the quiz, with big questions on yellow, the fork showing the steps and the diet as tiles. The
  background stays the same when the quiz starts. Phone and computer.
- **B (not chosen):** looks like the settings, blue with the diet as a dropdown.
- The menu gets **Log out** under Settings.

The diet step shows the existing notice that recipes aren't checked against the diet. The Mealie step has the fields and the
connection test from the settings. **Skip** saves nothing; **Connect** saves and starts the quiz.

## Steps

Backend tests: `dotnet test` in `src/backend`. Frontend: `npm run lint`, `npm test` and `npm run build` in `src/frontend`.

### Phase 1: account rules (Application) ✓

**Files:** new `Accounts/`: `Account`, `IAccountStore`, `IPasswordHasher`, `AccountService`, `AccountExistsException`,
`AccountStorageException`; tests in `Forkcast.Application.Tests/Accounts/`.

```csharp
await _createLock.WaitAsync(cancellationToken);
try
{
    if ((await store.LoadAsync(cancellationToken)).Count > 0)
    {
        throw new AccountExistsException();
    }

    var account = new Account(Guid.NewGuid(), userName.Trim(), hasher.Hash(password));
    await store.SaveAsync([account], cancellationToken);
    return account;
}
finally
{
    _createLock.Release();
}
```

The lock stops two simultaneous setups from both succeeding. Usernames ignore case.
**Tests:** the first account is created; a second is refused; right, wrong and unknown logins; the password isn't stored.
**Spillover:** none.
**Done when:** all tests pass.

### Phase 2: storage · checkpoint ✓

**Files:**

- New project `Forkcast.Infrastructure.Files` with `OwnerOnlyFile`, the safe saving moved out of `JsonSettingsStore`: write a
  temporary file only the owner can read, flush it, move it over the old one, delete it on failure. `JsonSettingsStore` uses it
  and behaves as before, so its existing tests must pass unchanged.
- New project `Forkcast.Infrastructure.Accounts` with `JsonAccountStore`, `AspNetPasswordHasher` (it needs the
  `Microsoft.AspNetCore.App` framework reference, not a package), its options and registration, plus its test project.
- `Forkcast.slnx`, `Dockerfile` (copy both new project files, set `Accounts__Path=/data/accounts.json`).

`AddAccountStorage` mirrors `AddSettingsStorage`: section `Accounts`, default path `data/accounts.json`. The cookie keys are set
up in phase 3.

**Migration:** additive. A missing `accounts.json` means setup is needed. `settings.json` isn't touched, and an older version
of the app ignores the new files.
**Tests:** save and load; a missing file is empty; a damaged file is an error; only the owner can read the file.
**Spillover:** `JsonSettingsStore` and its project file, for the shared saving.
**Done when:** all tests pass and the image builds.

### Phase 3: API · checkpoint

**Files:** new `Accounts/` in `Forkcast.Api` (endpoints, requests, response), `Program.cs`, `ApiExceptionHandler`; tests.
`AccountService` is registered as a singleton, since its lock is per instance. `Program.cs` keeps the cookie keys in a `keys` folder next to the accounts file, and `Forkcast.Api.csproj` references the accounts
project. Usernames are 1 to 50 characters after trimming, passwords 8 to 128.

```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "forkcast.session";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = RejectDeletedAccountAsync;
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

`OnRedirectToLogin` is needed: a small trial showed that .NET 10 still redirects `GET` endpoints like ours to a login page.
The page itself (`index.html`, scripts) stays open, because it has to show the login form.

**Tests:** settings, quiz, batch and Mealie calls without a login are 401; setup works once, then 409; log in and out; a
cookie of a deleted account is refused; the 11th attempt is a 429; health and the page stay open.
**Spillover:** existing API tests need a logged-in client, which `ApiFactory` will provide.
**Done when:** all tests pass, and a login survives `docker compose up -d --build --force-recreate`.

### Phase 4: frontend

**Files:** `api/client.ts` and new API types; new `account/useAccount.ts`, `LoginScreen`, `SetupScreen`; the diet
list taken out of `SettingsForm`, shared with setup; `App.tsx`, `SideMenu` (**Log out**), `index.css`.

```tsx
if (account.setupRequired) return <SetupScreen onDone={account.reload} onError={raiseError} />
```

A 401 from any other call shows the login form on top of the running session (decision 11).
**Tests:** which screen shows for each session state; a 401 keeps the session's answers.
**Spillover:** the quiz and `useMealie` load only after logging in.
**Done when:** tests, lint and build pass, and the screens match the mock-ups.

### Phase 5: docs

**Files:** `README.md` (replace "There is no login", add the forgotten password steps), `docs/DESIGN.md` §6.2, §7, §8, §10.
**Tests:** none.
**Done when:** neither file says the app has no login.

## Manual testing

- [ ] After the update, setup opens with your saved diet and Mealie address filled in.
- [ ] Create the account, skip or finish the other steps, and the quiz starts.
- [ ] A private window asks for the login. A wrong password shows a message.
- [ ] Log out from the menu, then log in again.
- [ ] Rebuild the stack: you are still logged in.
- [ ] Adding a recipe to Mealie over plain http still works.
- [ ] Delete `accounts.json`: setup opens again, the settings are kept.

## Concerns

The user knows the first two and accepts them for a small self-hosted app.

- **The first visitor owns the app.** Until the account exists, anyone who can open the app can create it and gets the saved
  Mealie connection. That is no worse than today, when everyone has that access. Do the setup right after updating.
- **Plain http doesn't hide the password** or the cookie from someone listening on your network. Use a password you don't use
  elsewhere. For access from outside, use a VPN, or at least https in front.
- Browsers send cookies to every port of the same address, so other services on that server can see Forkcast's cookie.
- Anyone can use up the 10 attempts and block logging in for a minute. Existing logins keep working.

## Nearby improvements

- Approved, part of phase 2: `src/backend/Forkcast.Infrastructure.Settings/JsonSettingsStore.cs`: move the safe file saving into a
  shared project used by both stores, instead of copying about 40 lines.
