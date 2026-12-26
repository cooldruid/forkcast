# Plan: diet preference

- **Status:** approved (2026-12-26)
- **Branch:** `dev/diet-preference`, off `main`

## Summary

You pick a diet in the settings. The quiz doesn't ask about options that don't fit it, and the diet's name leads every search.
Recipes are **not** checked against the diet, and the app says so openly: a wrong one costs a swipe.

**Out of scope:** checking results, changing how avoided ingredients are matched, a diet per person, allergies, gluten free,
option groups, the big option list.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | No diet check on the results | The user's choice: trust the search word and accept when it isn't enough |
| 2 | An option lists the diets it doesn't fit: `"notFor": ["vegan", "vegetarian"]` | A short list, and most options need none |
| 3 | The diet's id is also its search word. It comes before your own base terms, which stay. A word in both appears once | No extra setting or mapping |
| 4 | One diet in the shared settings: pescatarian, vegetarian or vegan, none by default | Simplest |
| 5 | The notice is on the first question when a diet is set, and always in the settings | Open about the limits, without getting in the way |
| 6 | The three diet ids are one fixed list in the Domain. The settings request refuses any other value, like its other fields | They rarely change |
| 7 | Avoided ingredients keep working as they do now | The user's choice |

## Steps

Backend tests: `dotnet test` in `src/backend`. Frontend: `npm run lint`, `npm test` and `npm run build` in `src/frontend`.
Tests use their own catalogs. Keep validation and tests proportionate. No new packages.

### Phase 1: quiz and searches (Domain) ✓

**Files:** new `Diets` (the list of ids), `Questions/AnswerOption.cs` (`NotFor`), `Quiz/Evidence.cs` (`Diet`),
`Quiz/TasteCalculator.cs`, `Queries/QueryPlanner.cs`; tests in `Forkcast.Domain.Tests`.

```csharp
if (option.MatchesAny(unwanted) || (evidence.Diet is { } diet && option.NotFor.Contains(diet)))
{
    weights[i] = 0;
}
```

Weight 0 already means never asked, searched or matched. `QueryPlanner` puts the diet before the base terms, in fallbacks too.

**Tests:** a vegan is never asked about, and never gets a search for, an option marked `notFor` vegan; no diet changes nothing;
the diet leads every search, fallbacks included, and appears once when it is also a base term.
**Done when:** all tests pass.

### Phase 2: settings and API · checkpoint ✓

**Files:** `AppSettings`, `SettingsUpdate`, `SettingsService`, the settings requests and responses, `QuizEndpoints` (now loads the
settings to know the diet), `BatchEndpoints`; tests next to the existing ones.

```csharp
var settings = await settingsStore.LoadAsync(cancellationToken);
var evidence = request.ToEvidence() with { Diet = settings.Diet };
```

**Migration:** none. A settings file without a diet means no diet.
**Tests:** the diet survives a save; an old file loads; a vegan setting reaches the quiz and the search.
**Done when:** all tests pass.

### Phase 3: screens, catalog, docs and rebuild · checkpoint ✓

- **Settings:** a Diet choice above the base search terms ("No diet" first), in the existing form styling, with the notice.
- **Quiz:** the notice on the first question when a diet is set. Saving a new diet during a quiz loads the question again.
- **Notice:** "Recipes come from the web and aren't checked against your diet. Always look at the ingredients."
- **Catalog:** new mains in `catalog/main/`, one file per group, with synonyms and traits:

| Main | `notFor` |
|---|---|
| chicken, beef, pork, lamb | pescatarian, vegetarian, vegan |
| fish, shrimp | vegetarian, vegan |
| eggs, cheese | vegan |

- **Docs:** `catalog/README.md` (`notFor`) and `docs/DESIGN.md`. Then `docker compose up -d --build` and a smoke test that leaves
  the saved settings as they were.

**Done when:** all checks pass, and the rebuilt app keeps to the diet in the quiz and the searches.

## Manual testing

- [ ] Vegan, with "no" to everything: the quiz never names meat, fish, eggs or cheese.
- [ ] The debug panel shows "vegan" first in every search.
- [ ] Without a diet, beef and chicken are asked about.
- [ ] The notice shows on the first question when a diet is set, and in the settings.

## Concerns

- If "vegan" is only one of your base terms, the quiz can now ask about chicken. Pick the Vegan diet too.
- With 16 mains instead of 8, a quiz without a diet can take more questions.
- An older version of the app can't read settings saved by this one, because it refuses unknown fields.
- If you say yes to chicken and then switch to vegan mid-quiz, chicken is gone, but that yes still counts, so the quiz may end a
  little sooner. Avoided ingredients already work this way.
- An ingredient you type as wanted, such as "chicken", is still searched, whatever the diet.

## Nearby improvements

None.
