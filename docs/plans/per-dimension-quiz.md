# Plan: per-dimension quiz (v2)

Score each dimension (format, cuisine, main, time) on its own instead of enumerating every meal combination. Ask until
each dimension has a clear top few options, combine only those into searches, and rank the recipes found by how well
they match what the user seems to want.

**Goal: relevant recipes.** Perfect queries are not the goal. An odd query ("handheld soup") is acceptable; an
irrelevant card near the top is not. When a choice in this plan is unclear, pick the one that gives better cards.

**Read first:** [DESIGN.md](../DESIGN.md) §4–§5 describes the current behaviour, which this plan changes; phase 5 updates
it. [CLAUDE.md](../../CLAUDE.md) has the code rules.

Work through the phases in order. Each ends with green tests (`dotnet test` in `src/backend`, `npm test` and
`npm run build` in `src/frontend`) and is a sensible commit.

## Why

- **Growth.** `HypothesisSpace` holds 1,568 combinations today. Two more dimensions of 8 options make 131,136, past the
  50,000 limit at which the app refuses to start. Per dimension, today's catalog needs 30 numbers, and those two
  dimensions add 18.
- **Neglected main ingredient.** In three simulated sessions against the running app the quiz used all 20 questions but
  asked only one or two about the main ingredient. It stayed almost tied, so config order decided it (tofu, chickpeas).
- **Loose results.** `CandidateValidator` accepts a recipe that matches *any one* term of its query, and
  `CandidateRanker` keeps search order. "Vegan Tofu Schnitzel" was the first card for `vegan tofu thai sandwich recipe`.

## Evidence for the approach

A throwaway simulation compared both quizzes on random users who want a specific meal and answer the way the model
expects. "Match" is the share of the wanted format, cuisine and main found in a query.

| Quiz | "I don't know" | Questions | First query match | Average query match | Best query match |
|---|---|---|---|---|---|
| Current | never | 20.0 | 0.64 | 0.36 | 0.77 |
| Per dimension | never | 12.4 | 0.63 | 0.49 | 0.78 |
| Per dimension, `SettledMass` 0.8, 6 per dimension, 20 max | never | 15.0 | 0.75 | 0.57 | 0.88 |
| Current | 20% | 20.0 | 0.55 | 0.30 | 0.69 |
| Per dimension | 20% | 13.8 | 0.56 | 0.45 | 0.72 |

60 users per row for the current quiz, 1,000 for the new one. Real people are less consistent, so use this to compare
the two, not to predict quality. It measures queries only; the ranking change (phase 3) is not simulated.

## Target behaviour

### Belief

- One probability list per dimension: its options plus "any" where `anyPrior` is set. Each list adds up to 1.
- Evidence multiplies weights within a dimension:

| Evidence | Effect on an option's weight |
|---|---|
| Trait answer | Same formula as today with the option's own trait value, or 0.5 if undefined. "Any" uses 0.5 |
| Option yes | × `1 − OptionYesNoise` for that option, × `OptionYesNoise` for the rest of its dimension |
| Option no | × 0 for that option |
| Yes / no for a time option | Strict both ways, as today |
| Avoided / wanted ingredient | × 0 / × `IngredientBoost` for options whose terms match |
| Swipe | × `LikeFactor` / × `SkipFactor` for the card's options |

- If a dimension's weights are all 0, throw `ContradictoryAnswersException` (422, as today).

### Asking questions

1. A relevance dimension (format, cuisine, main) is **settled** when its `ShortlistSize` best values hold at least
   `SettledMass`, or it has had `MaxQuestionsPerDimension` questions. "I don't know" counts, so a dimension the user has
   no opinion on is not asked about forever.
2. While a dimension is unsettled and fewer than `MaxTraitQuestions` traits were asked, ask a **trait question**. Its
   gain is the expected entropy drop summed over the unsettled dimensions. Draw with the seed, weighted by gain, from
   those with at least `1 − QuestionSpread` of the best gain. Traits below `MinGain` are skipped.
3. Otherwise ask an **option question** for the unsettled dimension whose shortlist holds the least mass, avoiding the
   dimension asked last if another is unsettled. Ties go to the dimension asked about least, then to config order. Draw
   it the same way, weighted by probability, from the options with at least `1 − QuestionSpread` of the best
   probability.
4. When all three are settled, ask any `alwaysAsk` question that is left ("In a hurry?"), then stop. Always keep room
   for it within `MaxQuestions`.

Progress shows only certainty: the average over relevance dimensions of
`(shortlist mass − start mass) / (SettledMass − start mass)`, kept between 0 and 1, where the start mass is the shortlist
mass without any evidence. It stays at 0.95 or less until the quiz ends, then it is 1.

### Building the searches

1. Take the `ShortlistSize` best values of format, cuisine and main. Leave out values with zero
   probability. **Break ties with the seed**, never config order.
2. Combine them: at most 3 × 3 × 3 = **27**, however large the catalog is. Drop combinations with fewer than `MinTerms`
   terms, unless that leaves none.
3. Time is not combined. "Quick" is added to every query only if it is the likeliest time value.
4. **Repair lost links here.** Score each combination as today's quiz does: the product of its options' non-trait
   weights, times each trait answer applied to the *mean* trait value of the combination. A handheld Mexican sandwich
   then beats a handheld soup, without enumerating the catalog.
5. The best combination is always searched. Draw the other `QueriesPerBatch − 1` with the existing weighted sampling.
   `PlanSharpness` goes from 0.5 to 1, because the shortlist already removed the unlikely options.

### Ranking the recipes

This is the main relevance change. Each valid recipe gets a score from its own text:

- For each relevance dimension, find the options the recipe mentions (`TextMatcher.ContainsWords` over the option's
  `terms`), and stop at the first place that names any: the title, then the cuisine, category and keywords, then, for
  dimensions marked `matchIngredients` (main), the ingredients. The title wins because sites often tag loosely: a
  "Japanese pasta salad" was also tagged Italian. Ingredients count half, because many recipes contain some beans.
- Dimension match = probability of the best option found ÷ probability of the dimension's likeliest value ("any"
  included). If none is found, use the probability of "any" instead, or 0 if the dimension has no "any": a recipe that
  doesn't say is better than one that says something unlikely. An ingredient-only match never scores below that.
- Dimension importance = `(1 − entropy / maximum entropy) × (1 − P(any))`. A dimension the user has no opinion on
  barely affects the ranking.
- Recipe score = `Σ importance × match ÷ Σ importance`, from 0 to 1. If total importance is 0 (within a small
  tolerance), every score is 0.

Sort by wanted ingredients mentioned, then score, then today's turn-taking order. Variety comes second to relevance: once
a query has `MaxCardsPerQuery` cards, its next card gives way only to a card from a query below the cap that mentions as
many wanted ingredients and scores at most `VarietyTolerance` less. Validation rules don't change, so "no"
answers and avoided ingredients are still filtered out.

**Swipe feedback uses what the recipe is, not what was searched.** A card's `selections` become the options found in the
recipe, falling back to its query's selections if there are none. Liking the tofu schnitzel then no longer boosts Thai.

## Settings

| Setting | Now | New | Note |
|---|---|---|---|
| `MaxQuestions` | 20 | 16 | |
| `MaxTraitQuestions` | – | 3 | New |
| `MaxQuestionsPerDimension` | – | 5 | Replaces `MaxQuestionsPerTopic` |
| `ShortlistSize` | – | 3 | New |
| `SettledMass` | – | 0.7 | Replaces `StopMass` and `ConfidentQueries` |
| `OptionYesNoise` | 0.35 | 0.1 | A yes should nearly settle its dimension; the other options stay possible |
| `PlanSharpness` | 0.5 | 1 | |
| `Selection:MaxCardsPerQuery` | – | 4 | New |
| `Selection:VarietyTolerance` | – | 0.15 | New. Largest score drop accepted for variety |
| `RepeatEffort`, `effort` in `questions.json` | in use | removed | The question order replaces them |

`MinGain`, `AnswerNoise`, `OptionNoNoise`, `QuestionSpread`, `MinTerms`, `QueriesPerBatch`, `IngredientBoost`, `LikeFactor`
and `SkipFactor` stay. In `questions.json`, the only other change is `"matchIngredients": true` on `main`.

`SettledMass` is the main dial. Raising it to 0.8, with 6 questions per dimension and 20 in total, matched better in the
simulation for about 3 more questions.

## Phase 1: baseline and belief

- **Baseline first.** Turn on `DebugMode`, pick five fixed evidence sets (nothing answered; handheld + spicy; Italian
  pasta; warm + lentils + quick; no to three cuisines), and save the `/api/batch` responses for seed 1, outside the repo.
  Phase 5 compares against them.
- New in `Forkcast.Domain/Quiz`, one type per file:
  - `DimensionBelief`: the `Question`, its values (`AnswerOption?`, null = "any"), normalized weights and non-trait
    weights. Methods: `Entropy()`, `Certainty()` (`1 − entropy / max`), `Probability(optionId)`, `ShortlistMass(count)`,
    `Shortlist(count, Random)`.
  - `TasteBelief`: the dimension beliefs, by question id.
  - `TasteCalculator(QuestionCatalog, QuizOptions)`: `TasteBelief Calculate(Evidence)`.
- Add the new settings with validation in `GetErrors()`. Keep the old types and settings working until phase 4.
- **Tests:** one per row of the evidence table; undefined trait and "any" use 0.5; unknown ids are ignored; an answer in
  one dimension leaves the others unchanged; a dimension with no weight throws; ties in `Shortlist` depend on the seed.

## Phase 2: question picker

- Rewrite `QuestionPicker` on `TasteCalculator` following "Asking questions". `POST /api/quiz/next` keeps its request
  and response shape, apart from the debug trace.
- Replace `QuizTrace` / `BeliefTrace` fields that no longer exist: drop hypothesis count, covered mass and top queries;
  add shortlist mass, settled and questions asked per dimension. Stop reasons become `settled` and `maxQuestions`.
  Update the matching frontend types, `BeliefTraceView` and `QuizTraceView` in the same phase.
- **Tests:** traits come before options; at most `MaxTraitQuestions` traits; the least settled dimension is asked next; the
  same dimension is not asked twice in a row while another is unsettled; a settled dimension is not asked; "I don't know"
  counts towards the limit; `alwaysAsk` is asked once, even at the limit; the same seed and answers give the same
  question; different seeds can differ; **every relevance dimension is settled or at its limit when the quiz stops before
  `MaxQuestions`**.

## Phase 3: planning and ranking

- Rewrite `QueryPlanner` to combine shortlists. Keep `QueryBuilder`, `PlannedQuery`, `BatchPlan` and the fallback ladder.
- New in `Forkcast.Domain/Selection`: `RecipeMatcher` (candidate → matched options per dimension) and `RelevanceScorer`
  (candidate + `TasteBelief` → score). `CandidateRanker` sorts by the score, and `CandidateSelector` applies the cap.
- `BatchService` builds each card's `selections` from the matched options.
- Add the score and matched options to `CandidateTrace`, and show them in the debug panel. Without them the ranking can't
  be tuned.
- **Tests:**
  - Planner: never more than `ShortlistSize³` combinations; "quick" is on every query or none; flat belief → the seed
    decides, not config order; a trait answer ranks a coherent combination above an incoherent one; same seed and round →
    same queries.
  - Scorer: a match in a certain dimension beats one in an uncertain dimension; ingredients count half, and only with
    `matchIngredients`; a dimension leaning to "any" barely counts; no opinions → today's order.
  - Selector: the per-query cap applies between similar scores, and never puts a clearly worse card first.
  - Batch: a card's `selections` come from the recipe, with the query as fallback.

## Phase 4: remove the old model

- Delete `HypothesisSpace`, `Hypothesis`, `Belief`, `BeliefCalculator`, `Outlook`, `ScoredQuestion`, `QueryMass`,
  `WeightedHypothesis`, their frontend types, tests, DI registrations and replaced settings.
- Remove `effort` from `Question`, `TraitQuestion`, their validation and `questions.json`.
- **Test:** a catalog of six dimensions with 30 options each builds and picks a question. The old model could not start
  with it.

## Phase 5: docs, stack and comparison

- Update DESIGN.md §2 and §4–§5, [quiz-algorithm.html](../quiz-algorithm.html), and `appsettings.json`.
- Rebuild and smoke-test as CLAUDE.md describes, then replay the five baseline evidence sets. For the first five cards of
  each, count how many of the asked-for dimensions the recipe mentions. Web results vary, so look at the total over all
  sets. If it isn't clearly better than the baseline, tune before calling this done.
- Play it: the quiz touches format, cuisine and main, stops before 16 questions for consistent answers, Back shows the
  same question, and the first cards fit the answers.

## Risks

- **Traits count twice.** "Handheld" raises both sandwich and Mexican, where the old model shared the effect. Step 4 of
  "Building the searches" corrects the final choice, but a wrong option can still take a shortlist place.
- **Recipes with poor metadata** score low even when they fit. They are ranked lower, not removed.
- **Words with two meanings** ("rice" in "rice noodles") can match the wrong option. Fix the `terms` if it shows up.

## Out of scope

- A list of incompatible pairs ("Japanese lasagna"). Add it only if odd queries lead to bad cards.
- New dimensions or options, learning across sessions, and any use of an LLM.
