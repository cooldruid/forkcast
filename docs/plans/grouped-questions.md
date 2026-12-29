# Plan: grouped questions

- **Status:** approved (2026-12-28)
- **Branch:** `dev/grouped-questions`, off `main`
- **Mock-up:** [Forkcast designs](https://claude.ai/artifact/JwNevZz9zwiSEKJK4QCzPj), page "Grouped questions" (private to the user)

## Summary

The quiz asks about a group first ("Legumes?"). After a yes, one screen shows everything in that group and you tap what sounds good. A no skips the whole group. Mains and cuisines get groups; formats, time and mood questions stay as they are.

This makes room for hundreds of options. **Out of scope:** adding those options (next plan), groups inside groups, links between options, the first setup screen.

## How it plays

1. "Legumes?" → **Yes**
2. "Which ones sound good?" → tiles: Chickpeas, Lentils, Beans → tap Lentils and Beans → **Done**
3. "Seafood?" → **No**, so fish and shrimp are never asked about
4. "Tofu?" (soy has one entry, so it is asked directly) → and so on

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | Group yes/no first, then a multi-choice screen | The user's choice |
| 2 | One file in a dimension's folder is one group. The file holds the group's name and its options | The files are already split this way |
| 3 | A group with one option left (because of its size, the diet or avoided ingredients) is asked as that option. With none left it isn't asked | "Soy?" and then a screen with only Tofu is a wasted step; a vegan never sees "Meat?" |
| 4 | What you tap counts as a yes (×3), what you leave untapped as a no (0) | Same rules as today, only faster |
| 5 | The tile screen looks like a yes/no question, with the tiles under the question. **None** (all count as a no) is where No is, **Done** where Yes is, and **Any of these** (all count as a yes) where "I don't know" is. Changed on 2026-12-28 after the user tried it | The first version had its own layout, which made the flow feel weird |
| 5a | The options are rounded cards of equal width, in about 3 columns on a computer and 2 on a phone, green with a check mark and a dark outline when tapped. On a wide screen the question is smaller and higher up. From the user's own edit of the mock-up, 2026-12-28 | Easier to tap, more room for the options, and pictures can be added later |
| 6 | A no to a group, or leaving a tile untapped, means it isn't searched. Recipes that mention it are **not** thrown out. A no to a single option still does that, as today | Tapping lentils but not chickpeas shouldn't remove a lentil and chickpea soup |
| 7 | A group question counts as one question in the existing rules (5 more after the first yes, 40 at most). The tile screen counts towards the 40 but not the 5 | No new settings to tune |
| 8 | The tile screen shows the whole group and scrolls if needed: the whole page on a phone, only the tiles on a wide screen. The buttons and the ingredients tab stay in place. The README advises about 10 to 25 options per group | No paging to build |

## Does it save questions?

A rough simulation of the ingredient part only, with made-up options and a person who answers consistently, so the best case:

| Mains | Way of asking | Screens | Liked things found | Found nothing |
|---|---|---|---|---|
| 18 in 6 groups | one by one, as now | 8.7 | 2.1 of 4 | 0% |
| | groups and tiles | 8.6 | 4.0 of 4 | 0% |
| 300 in 12 groups | one by one, as now | 19.2 | 1.0 of 15 | 20% |
| | groups and tiles | 10.2 | 10.0 of 15 | 0% |

So with today's options the quiz isn't shorter, but it finds more. It stays about that long when the list grows. If the person says no to 3 in 10 groups they would like something in, 300 mains gives 10.5 screens, 7.8 found and 1% nothing.

## Steps

Backend tests: `dotnet test` in `src/backend`. Frontend: `npm run lint`, `npm test` and `npm run build` in `src/frontend`. Tests use their own catalogs. Keep validation and tests proportionate. No new packages.

### Phase 1: groups in the catalog ✓

**Files:** new `Questions/OptionGroup.cs`, `Questions/Question.cs`, `Questions/QuestionCatalog.cs` (Domain); new `Questions/CatalogGroup.cs`, `Questions/QuestionCatalogLoader.cs` (Api); `catalog/main/*.json`; `catalog/cuisine.json` becomes `catalog/cuisine/`; `catalog/README.md`; tests next to the existing ones.

`catalog/main/legumes.json`:

```json
{
  "label": "Legumes",
  "text": "Legumes?",
  "options": [
    { "id": "chickpeas", "label": "Chickpeas", "terms": ["chickpeas"] }
  ]
}
```

(The snippet shortens the option; the existing options keep all their fields, one per line as the README asks.)

```csharp
public sealed record OptionGroup
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public string? Text { get; init; }
    public required IReadOnlyList<AnswerOption> Options { get; init; }
}
```

- The group's id is its file name. `text` is optional and defaults to the label plus `?`, like an option's.
- `Question.Options` stays one flat list, so searching, ranking and beliefs don't notice groups. `Question.Groups` is new.
- A dimension with a single file (`format.json`, `time.json`) keeps its plain list and has no groups.
- Cuisine groups: `asian` (Indian, Thai, Japanese, Chinese), `european` (Italian, Mediterranean), `middle-eastern` and `latin-american` (one option each for now, so asked directly).

**Migration:** none, nothing is stored.
**Tests:** a folder gives groups named after its files; a single file gives none; a group without a label stops the app.
**Done when:** all tests pass and the quiz behaves as before. Cuisines now load in file order, so ties and random picks between them can turn out differently, with the same odds.

### Phase 2: asking and answering (Domain) ✓

**Files:** new `Quiz/AnswerExpander.cs`; `QuizAnswer`, `AskedQuestion`, `TasteCalculator`, `QuizStatusCalculator`, `DimensionStatus`, `QuestionPicker`, `Queries/QueryPlanner`; tests in `Forkcast.Domain.Tests`.

The two steps are two ordinary answers, so Back undoes one at a time and the server still stores nothing:

| Question id | Value | Means |
|---|---|---|
| `main/legumes` | `yes` / `no` / `dontKnow` | The group question |
| `main/legumes/options` | `yes` with `picks: ["lentils", "beans"]` | These, not the others |
| `main/legumes/options` | `yes` without picks | Any of these |
| `main/legumes/options` | `no` | None |

`AnswerExpander` turns them into the yes and no answers per option that the app already understands:

```csharp
var isYes = tiles is null
    ? group.Value == AnswerValues.Yes
    : tiles.Value == AnswerValues.Yes && (tiles.Picks.Count == 0 || tiles.Picks.Contains(option.Id));
```

`TasteCalculator` and `QueryPlanner` read the expanded answers and otherwise keep their logic. "I don't know" to a group changes nothing. The rule for throwing out recipes keeps reading the original answers, which gives decision 6.

- **Order:** a group with a yes and no tile answer yet gets its tile screen next, before any other rule.
- **Which group:** the average probability of its askable options, so a big group doesn't win by size.
- **Progress:** before the first yes, `0.5 × asked / (asked + still askable)`, counted in questions instead of options.
- A group waiting for its tile screen counts as asked but not yet as a yes, so the fork never moves back after **None**. The 40 limit doesn't cut off that tile screen.
- Picks that are all unknown or no longer askable count as nothing tapped from the group (no yes), not as "any of these".

**Tests:** a no leaves the whole group unasked and unsearched; picks count as yes and the rest as no; any and none; one option left is asked directly; a vegan isn't asked about a group with nothing for them; the tile screen comes right after the yes; recipes naming an untapped option stay; dimensions without groups behave as before.
**Done when:** all tests pass.

### Phase 3: API, screen, docs and rebuild · checkpoint ✓

**Files:** `Api/Quiz/*` (requests and responses); `api/*.ts`, new `components/OptionTiles.tsx`, `QuizScreen.tsx`, the session's answer action, `index.css`, the debug panel's labels; `docs/DESIGN.md` §4.3, §4.4 and §9; tests next to the existing ones.

A question gains `options` only when it is a tile screen, and an answer may carry `picks`:

```json
{ "id": "main/legumes/options", "text": "Which ones sound good?",
  "options": [{ "id": "lentils", "label": "Lentils" }] }
```

- **Skip to results** on a tile screen counts what is tapped. With nothing tapped, the group's yes counts for everything in it.
- Tiles are toggle buttons shown as cards (decision 5a), usable by keyboard and screen reader. The left and right arrow keys are None and Done.
- The buttons don't change or move. Done is off until something is tapped; None and Any of these are off once something is.
- The API limits the number and length of picks, like its other lists. Unknown ids are ignored.
- Rebuild with `docker compose up -d --build`, check `/api/health`, and play whole quizzes through the API with and without a diet.

**Done when:** all checks pass and those quizzes end normally.

## Manual testing

- [ ] Yes to a group shows its tiles; Done moves on.
- [ ] Back from the next question returns to the tiles, and Back again to the group question.
- [ ] No to a group: nothing from it is asked or searched (debug panel).
- [ ] Any of these and None both move on.
- [ ] Going from a yes/no question to its tiles, the fork and the buttons stay in place, and on a phone the question too.
- [ ] Vegan: no "Meat?" and no "Seafood?"; eggs and cheese don't appear.
- [ ] The tiles look right on a phone.

## Concerns

- A no to a broad group also hides the one thing in it you like. In the simulation this cost some finds but few empty quizzes.
- With small groups, such as today's, the tile screens look sparse. That improves with the big list.
- Only the first 6 or fewer liked things per part of a meal are used in one round of searches, as today, so tapping 10 tiles doesn't search all 10.
- The simulation is a simplified copy of the rules, not the app.

## Nearby improvements

None.
