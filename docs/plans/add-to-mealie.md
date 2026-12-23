# Plan: add to Mealie

- **Status:** approved (2026-12-23)
- **Branch:** `dev/add-to-mealie`, off `main`

## Summary

Every recipe under "Your picks" gets an **Add to Mealie** button. Forkcast sends the recipe's address to the Mealie
instance from the settings, and Mealie imports the recipe from the source site. Forkcast then tags it "forkcast", so
people can find these recipes in Mealie and see where they came from. The button then says **Added to Mealie**,
or **Already in Mealie** if that address was imported before.

**Out of scope:** a link that opens the recipe in Mealie (decision 4), a button on the swipe cards, adding all picks at
once, removing or editing recipes in Mealie, Mealie as a recipe source.

**Read first:** [DESIGN.md](../DESIGN.md) §3, §6 and §7, [app-settings.md](app-settings.md) and [CLAUDE.md](../../CLAUDE.md).

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | Mealie imports the recipe from its address (`POST api/recipes/create/url`) | One call gives ingredients, steps, times and image. Forkcast keeps none of that (DESIGN.md §2) and would have to fetch the page again to send it. Mealie's importer is also the more robust one |
| 2 | Look the address up in Mealie before importing | Mealie doesn't reject duplicates: a second import is saved as "Name (1)" |
| 3 | Without a saved Mealie connection, the button is hidden | People who don't use Mealie never see it. The alternative is a button that leads to the settings |
| 4 | No link to the added recipe | The saved address can be one only the server can open, such as `http://mealie:9000` on a Docker network. A working link needs an extra setting with Mealie's public address |
| 5 | The site's own tags and categories are not imported | Sites tag loosely, so they would clutter Mealie. This is also Mealie's default |
| 6 | The import waits up to 60 seconds; other Mealie calls keep 10 | Mealie itself may spend 45 seconds fetching a page, plus the image |
| 7 | The browser sends only the recipe's address. URL and token of Mealie always come from the saved settings | The token never reaches the browser, and nobody can redirect it with this endpoint |
| 8 | "Look up, import, then tag" lives in `Forkcast.Application`; the HTTP calls in `Forkcast.Infrastructure.Mealie` | Same split as the connection test |
| 9 | Every recipe Forkcast adds gets the tag "forkcast", in a separate call after the import | Asked for on 2026-12-23. The import call can't set a tag of ours. A recipe that was already in Mealie is not tagged, because it didn't come from Forkcast |
| 10 | A success answer from Mealie is trusted; Forkcast doesn't read the recipe back to check it | Agreed on 2026-12-23 |
| 11 | If only the tagging fails, the user gets an error that says the recipe was added | The recipe is in Mealie, but errors are never swallowed (CLAUDE.md) |

### API

`POST /api/mealie/recipes` with `{ "url": "https://example.com/lentil-stew" }` returns `{ "alreadyInMealie": false }`.

The address must be an absolute http(s) URL without user info, of at most 2,000 characters.

| Case | Status | Message |
|---|---|---|
| Invalid address | 400 | This recipe's address isn't valid. |
| No saved connection | 409 | Connect Mealie in the settings first. |
| Mealie answers the import with 400, 408, 422 or 5xx | 422 | Mealie couldn't import this recipe from its site. |
| No answer to the import within 60 seconds | 504 | Mealie is taking too long. It may still add the recipe, so check there before trying again. |
| Imported, but tagging fails for any reason | 502 | The recipe was added to Mealie, but the "forkcast" tag couldn't be. |
| Unreachable, TLS, token, redirect, not Mealie | as today | as the connection test (DESIGN.md §6.2) |

## Steps

The implementer and reviewer take one phase at a time. Each ends with green tests and one commit.

### Phase 1: look up, import and tag in the Mealie client ✓

The port and its only implementation change together, or the solution doesn't build.

- **Files:** `Forkcast.Application/Mealie/`: `IMealieClient`, `MealieFailure` (`ImportFailed`, `ImportTimedOut`, `TaggingFailed`),
  `MealieRecipeService` (new), `MealieNotConfiguredException` (new). `Forkcast.Infrastructure.Mealie/`: `MealieClient`,
  `MealieRecipePage` (new, the part of the recipe list that is read). `StubMealieClient` in the API tests.

```csharp
public interface IMealieClient
{
    Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken);
    Task<bool> HasRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken);
    Task<string> ImportRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken);
    Task TagRecipeAsync(MealieConnection connection, string slug, string tag, CancellationToken cancellationToken);
}
```

```csharp
public async Task<bool> AddAsync(Uri recipeUrl, CancellationToken cancellationToken)
{
    var settings = await store.LoadAsync(cancellationToken);
    var connection = settings.Mealie ?? throw new MealieNotConfiguredException();

    if (await client.HasRecipeAsync(connection, recipeUrl, cancellationToken))
    {
        return false;
    }

    var slug = await client.ImportRecipeAsync(connection, recipeUrl, cancellationToken);
    await client.TagRecipeAsync(connection, slug, Tag, cancellationToken);
    return true;
}
```

- **Look up:** `GET api/recipes?perPage=1&queryFilter=orgURL = "<address>"` (query value escaped); found if `total` is above 0. Use
  `Uri.AbsoluteUri` in both calls: it encodes quotes, so an address can't change the filter, and Mealie stores the address
  exactly as it was sent.
- **Import:** `POST api/recipes/create/url` with `{ "url": "...", "includeTags": false, "includeCategories": false }`. Success is a 201
  with a JSON string (the recipe's slug), which `ImportRecipeAsync` returns; anything else unusable is `NotMealie`.
- **Tag:** `POST api/recipes/bulk-actions/tag` with `{ "recipes": ["<slug>"], "tags": [{ "name": "forkcast" }] }`. Mealie reuses
  the tag or creates it. Success is any 2xx. Every other answer, connection failure or timeout becomes `TaggingFailed` with
  the original exception as its cause, except when the caller cancelled.
- All calls share the sending code, the two named HTTP clients and the failure mapping of `TestAsync`. The 60 seconds are
  set on the `HttpClient` of that one call, not on the named client.
- Only the import maps 400, 408, 422 and 5xx to `ImportFailed`, and its timeout to `ImportTimedOut`. A failed look up is an
  error and nothing is imported.
- Exception messages contain neither the token nor Mealie's response body.
- **Tests:** `dotnet test` in `src/backend`.
  - `Forkcast.Application.Tests`: `AddAsync_NewRecipe_ImportsAndTagsItAndReturnsTrue`,
    `AddAsync_RecipeAlreadyInMealie_ChangesNothingAndReturnsFalse`, `AddAsync_NoConnection_ThrowsMealieNotConfigured`,
    `AddAsync_LookupFails_ImportsNothing`, `AddAsync_ImportFails_TagsNothing`.
  - `Forkcast.Infrastructure.Mealie.Tests`: request method, path (also with a sub-path), body and token of all three calls;
    an address with `"`, `&` and non-ASCII characters; found and not found; every status in the table; timeout; an answer
    that isn't Mealie's; the certificate setting picks the matching HTTP client.
- **Spillover:** `StubMealieClient`. **Migration:** none, no stored data changes.
- **Done when:** tests pass and the tests of `TestAsync` are unchanged.

### Phase 2: API endpoint (checkpoint) ✓

- **Files:** `Forkcast.Api/Mealie/` (new): `MealieEndpoints`, `AddRecipeRequest`, `AddRecipeResponse`;
  `ApiExceptionHandler`; `Program.cs`.

```csharp
endpoints.MapPost("/api/mealie/recipes", AddRecipeAsync);
```

- **Tests:** `dotnet test` in `src/backend`, in `Forkcast.Api.Tests/Mealie/`:
  `PostMealieRecipe_NewRecipe_ReturnsNotAlreadyInMealie`, `PostMealieRecipe_KnownRecipe_ReturnsAlreadyInMealie`,
  `PostMealieRecipe_NoConnection_ReturnsConflictWithDetail`, `PostMealieRecipe_InvalidUrl_ReturnsBadRequestAndCallsNothing`,
  each new failure with its status and message, and that no response contains the token.
- **Migration:** none.
- **Done when:** every row of the table returns its status and message.

### Phase 3: tags on older Mealie versions ✓

Phase 1 sends the tag by name, which only Mealie 3.29.0 and newer accept. This phase sends the saved tag instead, which
older versions accept too. Added on 2026-12-23, because the user runs 3.10.0.

- **Files:** `Forkcast.Infrastructure.Mealie/`: `MealieClient`, `MealieTag` (new), `MealieTagPage` (new).

```csharp
internal sealed record MealieTag(Guid? Id, Guid? GroupId, string? Name, string? Slug);
```

- `IMealieClient.TagRecipeAsync` keeps its signature and does these calls:
  1. **Find:** `GET api/organizers/tags?perPage=1&queryFilter=slug = "<tag>"` (query value escaped), answer
     `{ "items": [ { "id", "groupId", "name", "slug" } ] }`. "forkcast" is its own slug.
  2. **Create, only if none was found:** `POST api/organizers/tags` with `{ "name": "<tag>" }`. Success is a 201 with the same fields.
     If Mealie answers with any other status, find once more and use that tag if it's there now: two recipes added at the
     same time would otherwise both create the first tag, and Mealie refuses the second. If it still isn't there, the
     create's failure counts.
  3. **Attach:** `POST api/recipes/bulk-actions/tag` as in phase 1, with all four fields of the tag as Mealie returned them.
- `groupId` must be sent: 3.10.0 copies every field it gets onto the saved tag. Without it, saving fails, yet Mealie still
  answers 200. A tag answer that lacks any of the four fields is therefore a failure and nothing is attached.
- Apart from that second look, any failure in any call becomes `TaggingFailed`, as in phase 1. Each call keeps the 10 second timeout.
- **Tests:** `dotnet test` in `src/backend`, in `Forkcast.Infrastructure.Mealie.Tests`: an existing tag is attached with all four
  fields and not created again; a missing tag is created and then attached; a refused create followed by a find
  that succeeds attaches the found tag, and one followed by an empty find gives `TaggingFailed`; method, path (also with a sub-path), body and
  token of each call; a failure in each of the three calls, an unusable answer and a tag without `groupId` give
  `TaggingFailed` and stop there. Phase 1's tagging tests change where the calls differ.
- **Spillover:** test stubs that answer several requests in a row. **Migration:** none.
- **Done when:** tests pass, and no request sends a tag without its id and group.

### Phase 4: button on the results ✓

- **Files:** `src/frontend/src/`: `api/AddRecipeResult.ts` (new), `api/client.ts`, `mealie/` (new: `MealieStatus.ts`,
  `useMealie.ts` and the pure status logic it uses), `components/AddToMealieButton.tsx` (new), `ResultsScreen.tsx`,
  `App.tsx`, `index.css`.

```tsx
<li key={card.url}>
  <a href={card.url} target="_blank" rel="noopener noreferrer">…</a>
  {mealie.connected && (
    <AddToMealieButton status={mealie.statuses[card.url]} onAdd={() => mealie.add(card.url)} />
  )}
</li>
```

- The button sits next to the link in the card, not inside it, so tapping it doesn't open the recipe.
- Labels: "Add to Mealie", "Adding…", "Added to Mealie", "Already in Mealie". Only the first can be pressed. A failure
  shows the snackbar and brings the first back. Changes are announced to screen readers.
- `useMealie` lives in `App`, because `ResultsScreen` is unmounted during "More like this": statuses and running imports
  must survive that. Several recipes can be added at the same time.
- "Start over" forgets finished statuses, so a recipe found again can be pressed again and then says "Already in Mealie".
  Running imports keep theirs.
- Whether Mealie is connected comes from `GET /api/settings`, read when the app opens and again when the settings close.
  If that fails, the snackbar shows it and the button stays hidden. Another Mealie address clears the statuses.
- **Tests:** `npm run lint`, `npm test`, `npm run build` in `src/frontend`: the client call, including a failure showing the
  server's message, and the status logic (adding, added, already there, failed, another Mealie address).
- **Migration:** none.
- **Done when:** a recipe can be added, and its status is still there after "More like this" and after opening the settings.

### Phase 5: docs and rebuild ✓

- **Files:** `docs/DESIGN.md` (§2, §3, §6.2, §7, §10).
- **Tests:** full backend and frontend suites. Then `docker compose up -d --build` and a smoke test (main session).
- **Migration:** none.
- **Done when:** the docs match the app, and the endpoint answers 409 without a connection in the running container.

## Manual testing

- [ ] With Mealie connected, add a recipe from the results; it shows up in Mealie with image, ingredients, steps and
      the "forkcast" tag.
- [ ] Start over, find the same recipe and add it again; the button says "Already in Mealie" and Mealie has one copy.
- [ ] Add two recipes quickly after each other; both arrive.
- [ ] Press "More like this" while a recipe is being added; its status is right when the results come back.
- [ ] Stop Mealie and add a recipe; the snackbar explains it and the button can be pressed again.
- [ ] Remove the connection in the settings; the buttons disappear.

## Concerns

- **No login** (accepted for now). Anyone who can open the app can add recipes to your Mealie, and can make Mealie fetch an
  address of their choice. Mealie has its own protection for private addresses. Other websites can't use the endpoint
  through your browser: it only takes JSON and the API allows no other origins.
- **Incomplete imports.** If a site blocks Mealie, or Mealie can't read the page, it may still save a recipe that says
  "Could not detect ingredients". Mealie reports that as a success, so Forkcast can't tell.
- **Duplicates** are found by exact address. A recipe imported from another address for the same page is added again.
- **Mealie versions.** The calls were checked against the source of v3.33.0 (2026-12-12), not a running instance. The import
  address also exists in v2.8.0 and v3.0.0, but not in v1.12.0.
- **Creating the tag** needs a token whose user may organize tags, on newer Mealie versions. Without that permission recipes are
  still added, and the user sees that the tag is missing until someone creates "forkcast" in Mealie.
- **Silent tagging failures.** If Mealie can't save the tag it logs that, but still answers with success (decision 10).

## Nearby improvements

- Not approved: `components/Snackbar.tsx` and `session/sessionReducer.ts` hold one error at a time. If two imports fail shortly after
  each other, the second message replaces the first, or closes early if the text is the same. Queueing errors would fix both.
