# Plan: adaptive quiz (v1)

Replace the v0 fixed questions form with an adaptive quiz: one question at a time, chosen by expected information gain
over a set of hypotheses (option combinations), ending in several sampled search queries. Swipes feed back into
"More like this".

**Read first:** [DESIGN.md](../DESIGN.md) §3–§6 is the spec this plan implements; follow it where this plan is silent.
[CLAUDE.md](../../CLAUDE.md) has the code rules: one type per file, no comments except the test `// Arrange` / `// Act` /
`// Assert` markers, test names `<Method>_<Input>_<Expected>`, errors as ProblemDetails + snackbar, never swallowed.

Work through the phases in order. Each phase ends with green tests (`dotnet test` in `src/backend`,
`npm test` and `npm run build` in `src/frontend`) and is a sensible commit. After phase 6, rebuild the stack and
smoke-test it as CLAUDE.md describes.

## Current state (v0)

- `questions.json` holds four questions (format, cuisine, main, time) with options → search `terms`;
  `QuestionCatalog` / `Question` / `AnswerOption` in `Forkcast.Domain/Questions` load and validate it.
- `QueryBuilder` turns `Answers` (question id → option id, plus wanted/avoided ingredients) into query variants plus a
  fallback ladder. `CandidateValidator`, `CandidateRanker`, `CandidateDeduplicator`, `CandidateSelector` filter results.
- `BatchService` runs `AnswerResolver` (random picks for "surprise me") → `QueryBuilder` → `IRecipeSource` → selector.
- API: `GET /api/questions`, `POST /api/batch`. Frontend: `QuestionsScreen` form → swipe → results; state in
  `session/sessionReducer.ts`.

Keep `QueryBuilder`, the validator rules, ranking, dedupe, `WebRecipeSource` and the frontend swipe/results UI. They are
reused as they are or with small changes.

## Target API

All JSON is camelCase. Unknown question or option ids are ignored, as in v0, so a stale client keeps working.

`POST /api/quiz/next`

```json
{
  "answers": [{ "questionId": "warm", "value": "yes" }, { "questionId": "cuisine", "value": "indian" }],
  "positiveIngredients": ["spinach"],
  "negativeIngredients": ["celery"]
}
```

→ `200`

```json
{
  "question": { "id": "main:lentils", "text": "Lentils?" },
  "progress": 0.55
}
```

`question` is `null` when the quiz is done. Every question is yes/no: answer values are `yes` / `no` / `dontKnow`.
Question ids are trait question ids (`warm`) or option question ids (`<dimension>:<option>`, e.g. `cuisine:indian`).

> **Revised during implementation:** the first draft had direct multiple-choice questions. They always out-scored
> trait questions (≈3 bits vs ≤0.2), so the quiz degraded to the v0 form. Now every question is Yes / No / I don't know,
> each dimension option is its own question, dimension `text` is gone (options have an optional `text`),
> `MaxDirectOptions` / `MinOptionProbability` are gone, defaults are `MaxQuestions 5` / `MinGain 0.05`, and traits are
> defined mainly on the dimension they belong to (averaging over all three diluted them).

`POST /api/batch`

```json
{
  "answers": [...], "positiveIngredients": [...], "negativeIngredients": [...],
  "feedback": [{ "selections": { "cuisine": "indian", "main": "lentils" }, "liked": true }],
  "seenUrls": ["https://..."],
  "seed": 123456,
  "round": 0
}
```

→ `200 { "cards": [{ "title", "url", "imageUrl", "totalMinutes", "source", "selections": { "cuisine": "indian" } }] }`

Errors: `400` validation problem for over-limit or malformed input (limits: answers ≤ 50, feedback ≤ 500, the existing
ingredient and seen-URL limits, `round` 0–10000); `422` with
`detail: "Those answers rule out every option. Try going back and changing one."` for contradictory evidence;
`503` for failed search as today.

`GET /api/questions` is removed.

## Phase 1: config model

**`questions.json`** keeps `baseTerms` and `questions` (the dimensions) and adds `traitQuestions`:

```jsonc
{
  "baseTerms": ["vegan"],
  "questions": [
    {
      "id": "format", "text": "What kind of dish?", "queryPosition": 4, "dropOrder": 3,
      "anyPrior": 1, "effort": 2,
      "options": [
        { "id": "soup", "label": "Soup", "terms": ["soup"], "traits": { "warm": 0.95, "light": 0.7, "handheld": 0, "fresh": 0.1, "creamy": 0.5 } },
        { "id": "salad", "label": "Salad", "terms": ["salad"], "traits": { "warm": 0.1, "light": 0.9, "fresh": 1 } }
      ]
    },
    {
      "id": "time", "text": "In a hurry?", "queryPosition": 1, "dropOrder": 1, "anyPrior": 4, "effort": 1,
      "options": [{ "id": "quick", "label": "Quick", "terms": ["quick", "30 minute"], "maxMinutes": 30 }]
    }
  ],
  "traitQuestions": [
    { "id": "warm", "text": "Something warm?", "trait": "warm" },
    { "id": "light", "text": "Something light?", "trait": "light" },
    { "id": "spicy", "text": "In the mood for spicy?", "trait": "spicy" },
    { "id": "handheld", "text": "Something you can eat with your hands?", "trait": "handheld" },
    { "id": "fresh", "text": "Fresh and crunchy?", "trait": "fresh" },
    { "id": "creamy", "text": "Creamy?", "trait": "creamy" },
    { "id": "comfort", "text": "Comfort food?", "trait": "comfort" }
  ]
}
```

- Draft trait values for **every** option on those seven traits where the option has a real opinion. Aim for each
  trait to split the options roughly in half. Extend cuisines to about 8 (e.g. italian, mexican, indian, thai, japanese,
  chinese, middle eastern, mediterranean; drop the vague "asian"). Give format, cuisine and main `anyPrior` values so
  "any" is about as likely as one average option; time `anyPrior: 4` so quick stays rare unless asked.
- Domain changes, one type per file:
  - `AnswerOption`: add `double Prior` (default 1) and `IReadOnlyDictionary<string, double> Traits` (default empty).
  - `Question`: add `double? AnyPrior` (null = "any" not allowed) and `double Effort` (default 1).
  - New `TraitQuestion` record: `Id`, `Text`, `Trait`, `double Effort` (default 1).
  - `QuestionCatalog`: add `TraitQuestions` (default empty) and extend `GetErrors()`: trait values within [0, 1];
    `Prior`, `AnyPrior`, `Effort` > 0; trait question ids unique and not equal to a dimension id; each trait question's
    trait is defined by at least one option; option ids are not `yes`, `no` or `dontCare`.
- New `QuizOptions` record in `Forkcast.Domain/Quiz`, bound from the `Quiz` section in `appsettings.json`, with
  these defaults: `MaxQuestions 4`, `MinGain 0.1` (bits), `StopMass 0.5`, `AnswerNoise 0.1`, `MaxDirectOptions 4`,
  `MinOptionProbability 0.05`, `MinTerms 2`, `QueriesPerBatch 6`, `IngredientBoost 3`, `LikeFactor 1.5`,
  `SkipFactor 0.85`. Validate at startup like `SelectionOptions` (counts positive, factors > 0, noise in [0, 0.5)).
- **Tests** (`QuestionCatalogTests`, `QuestionCatalogLoaderTests`): each new validation error; the shipped
  `questions.json` loads without errors.

## Phase 2: belief model

New types in `Forkcast.Domain/Quiz`:

- `AnswerValues`: static class with the `Yes`, `No`, `DontCare` constants (`"yes"`, `"no"`, `"dontCare"`).
- `QuizAnswer(string QuestionId, string Value)`, `SwipeFeedback(IReadOnlyDictionary<string, string> Selections, bool Liked)`.
- `Evidence` record: `Answers` (list of `QuizAnswer`), `PositiveIngredients`, `NegativeIngredients`, `Feedback`.
  Give it a method that returns the v0 `Answers` for a set of selections, so planned queries can reuse `QueryBuilder`
  and `CandidateValidator` unchanged.
- `Hypothesis` record: `IReadOnlyDictionary<string, AnswerOption> Selections` (dimensions set to "any" are absent),
  `double Prior`.
- `HypothesisSpace`: built once from the catalog and `QuizOptions` (register as a singleton). Enumerates the cartesian
  product over dimensions (options plus "any" where `AnyPrior` is set) and keeps hypotheses with at least `MinTerms`
  selections among **relevance dimensions** (dimensions without `maxMinutes` options). Prior = product of the priors.
  Throw at startup if the space is empty or larger than 50,000 hypotheses.
  Also exposes each hypothesis's trait value: mean of the trait values its options define, 0.5 if none does.
- `Belief`: the hypotheses with normalized weights. Methods: `Entropy()` (bits, ignoring zero weights),
  `TopMass(int count)`, `Marginal(string questionId, string optionId)`, `MostLikely()`.
- `BeliefCalculator(QuestionCatalog, HypothesisSpace, QuizOptions)`: `Belief Calculate(Evidence)`. Start from the
  priors, then apply, in this order:
  1. **Avoided ingredients:** weight 0 for hypotheses with an option whose term matches one (same both-ways
     `Contains` check as `AnswerResolver.MatchesAny` today; move it somewhere shared).
  2. **Wanted ingredients:** × `IngredientBoost` for hypotheses with an option whose term matches one.
  3. **Trait answers:** `yes` → × `ε + (1 − 2ε)·t`; `no` → × `1 − (ε + (1 − 2ε)·t)`; `dontCare` → nothing.
  4. **Direct answers (hard):** option id → keep only hypotheses with that option. For a single-option dimension,
     `yes` → keep hypotheses with the option, `no` → keep those without it. `dontCare` → nothing.
  5. **Feedback:** for each feedback item and each of its known selections, hypotheses containing that option
     × `LikeFactor` or × `SkipFactor`.

  Unknown question ids, unknown option ids and values that don't fit the question are ignored. If the total weight is 0,
  throw `ContradictoryAnswersException` (new, in Domain), which `ApiExceptionHandler` maps to 422 with the message from
  "Target API".
- **Tests** (`BeliefCalculatorTests`, `HypothesisSpaceTests`) with a small hand-built catalog (2–3 dimensions, 2–3
  options each), not the shipped config:
  - no evidence → weights equal normalized priors; `MinTerms` excludes too-empty combinations
  - trait yes raises high-trait hypotheses, no lowers them, dontCare changes nothing
  - a trait no option defines → 0.5 → the answer doesn't move the weights
  - direct choice keeps only that option; single-option yes / no
  - avoided ingredient removes matching hypotheses; wanted ingredient boosts them
  - like / skip feedback scales hypotheses containing the card's options
  - unknown ids are ignored; contradictory evidence throws

## Phase 3: question picker and `/api/quiz/next`

- `OptionQuestion` record (`Dimension`, `Option`, `Id`, `Text`) from `QuestionCatalog.GetOptionQuestions()`,
  `AskedQuestion` record (`Id`, `Text`),
  `QuizStep` record (`AskedQuestion? Question`, `double Progress`).
- `QuestionPicker(QuestionCatalog, BeliefCalculator, QuizOptions)`: `QuizStep Next(Evidence)`.
  - Candidates: option questions and trait questions not yet answered (any value, including `dontKnow`, counts as asked).
  - Trait question outcomes: yes / no, each with its predictive probability under the current belief.
  - Option question outcomes: yes (hypotheses with the option) / no (without), with the option's marginal; effort is
    the dimension's.
  - `gain = H(now) − Σ P(outcome) · H(after outcome)`; score = `gain / effort`; ties go to config order (dimensions,
    then trait questions).
  - Done (`Question` null) when answers ≥ `MaxQuestions`, best gain < `MinGain`, or `TopMass(QueriesPerBatch) ≥ StopMass`.
  - `Progress = min(1, max(answers / MaxQuestions, TopMass(QueriesPerBatch) / StopMass))`.
- API: `Forkcast.Api/Quiz/` with `QuizEndpoints` (`POST /api/quiz/next`), `QuizRequest` (with `GetErrors()` like
  `BatchRequest`; share the answer/ingredient limit checks between the two requests rather than copying them),
  `QuizAnswerRequest`, `QuizStepResponse`, `AskedQuestionResponse`. Remove `GET /api/questions`, `QuestionResponse`,
  `OptionResponse` if nothing else uses them, and `QuestionsEndpointTests`.
- **Tests:**
  - `QuestionPickerTests` (hand-built catalog): picks the question that splits the belief best; a trait every option
    shares is never picked; higher effort loses against equal gain; stops at `MaxQuestions`; stops when `StopMass` is
    reached; the most evenly split option is asked; after a yes another dimension is asked; answered questions aren't asked again.
  - `QuizEndpointsTests`: first call returns a question; done returns `question: null`; over-limit input → 400;
    contradictory → 422 ProblemDetails with the user-facing detail.

## Phase 4: query planning and the new batch

- `Candidate`: add `string? Query`. In `WebRecipeSource`, set it to the first query (in interleave order) whose results
  contained the URL. Add a test in `Forkcast.Infrastructure.Search.Tests` for it.
- `PlannedQuery` record (`Text`, `Answers` (v0 type), `Selections`, `double Weight`) and `BatchPlan` record
  (`Queries`, `Fallbacks`, both lists of `PlannedQuery`) in `Forkcast.Domain/Queries`.
- `QueryPlanner(QueryBuilder, QuizOptions)`: `BatchPlan Plan(Belief, Evidence, int seed, int round)`.
  - RNG: `new Random(unchecked(seed * 1_000_003 + round))`. Don't use `HashCode.Combine`: it's randomized per process.
  - Weighted sampling without replacement of `QueriesPerBatch` hypotheses with non-zero weight (e.g. Efraimidis–Spirakis:
    key = `u^(1/w)`, take the largest keys).
  - Each hypothesis → `Answers` (its selections + the evidence's ingredients) → `QueryBuilder.Build(...).Variants[0]`.
    Merge identical texts (keep the first).
  - Fallbacks: `QueryBuilder.Build(...).Fallbacks` for `Belief.MostLikely()`, each as a `PlannedQuery` whose
    selections are only the options still in that query (rebuild them by removing the dropped dimensions in `dropOrder`).
- `CandidateSelector.Select`: validate each candidate against the `Answers` of the planned query matching its `Query`;
  if it has none or no planned query matches, use the most likely hypothesis's answers. Ranking and dedupe as today.
  Simplest shape: pass a `Func<Candidate, Answers>` or a dictionary plus default; pick whichever reads cleaner.
- `Batch`: replace `Candidates` + `RandomPicks` with `Cards`, a list of `BatchCard(Candidate, IReadOnlyDictionary<string, string> Selections)`.
- `BatchService(BeliefCalculator, QueryPlanner, IRecipeSource, CandidateSelector, SelectionOptions)`:
  `FindAsync(Evidence, seenUrls, seed, round, ct)`: plan → search all planned queries in one `SearchAsync` call → select →
  if fewer than `MinResults`, run fallbacks one at a time as today.
- Delete `AnswerResolver`, `RandomPick`, `ResolvedAnswers` and their tests and DI registrations; `Random.Shared` is no
  longer needed in DI.
- API: `BatchRequest` takes the new body (answers, ingredients, feedback, seenUrls, seed, round); `CardResponse` adds
  `selections`; `BatchResponse` drops `randomPicks`.
- **Tests:**
  - `QueryPlannerTests`: same seed + round → same queries; a different round → different hypotheses can be picked;
    a peaked belief → its top hypothesis is always planned; identical texts merged; "any" dimensions are left out of the
    text; ingredients are added; fallbacks follow `dropOrder` for the most likely hypothesis.
  - `CandidateSelectorTests` / `CandidateValidatorTests`: a candidate is checked against its own query (relevant to
    query A but not B → kept when found by A, dropped when found by B); missing `Query` → most likely hypothesis.
  - `BatchServiceTests` (with the existing `StubRecipeSource`): all planned queries are sent in one call; fallbacks
    run only below `MinResults`; cards carry their query's selections.
  - `BatchEndpointsTests`: new request/response shape; feedback limits; 503 path unchanged.

## Phase 5: frontend

- **API layer** (`src/api`): `Evidence`, `QuizAnswer`, `SwipeFeedback`, `AskedQuestion`, `QuizStep` types (one per
  file like today); `Card` gets `selections: Record<string, string>`. `client.ts`: `fetchNextQuestion(evidence, signal)`
  and `fetchBatch(evidence, feedback, seenUrls, seed, round, signal)`; remove `fetchQuestions`. Cap `feedback` at the
  last 500, as `seenUrls` is capped.
- **Session:** phase `'quiz'` replaces `'questions'`. `Session` holds `answers: QuizAnswer[]`, the two ingredient lists,
  `feedback`, `seed` (random 31-bit int, new on start over), `round`, plus the existing seen/cards/position/liked/error.
  Drop `randomPicks`. Actions: `answer`, `back` (pop the last answer), `ingredientsChanged`, `showMe` (go to fetching),
  `batchLoaded` (round + 1), `swipe` (also appends `{ selections: card.selections, liked }` to feedback), `fetchMore`,
  `startOver`, the error actions.
- **`QuizScreen`** (replaces `QuestionsScreen` / `QuestionField`; delete those and `RandomPicksNote`, `RandomPick`,
  `Question`, `QuestionOption`):
  - Calls `fetchNextQuestion` on mount and after every answer, Back, or ingredient change (debounced on blur, not per keystroke).
    When it returns `question: null`, start the fetch automatically.
  - One question, large text, with Yes / No / I don't know buttons.
    Buttons are disabled while the next question loads; keep the previous question on screen meanwhile (no flashing loader).
  - Warmer meter from `progress` (a simple bar is fine), a **Just show me** button, a **Back** button when there are answers.
  - "Ingredients in mind?" toggle revealing the two v0 text fields (keep the allergy note on the avoided field).
  - Errors: snackbar via the existing `raiseError`, answers kept; a failed first load shows a retry like today.
- `SwipeScreen` / `ResultsScreen`: remove `randomPicks` usage; "More like this" sends feedback, seed and round.
  A failed first batch returns to the quiz with the answers kept (as v0 returns to questions).
- **Tests** (`sessionReducer.test.ts`, follow the existing style): answer appends; back pops; swipe records feedback with
  the card's selections; `batchLoaded` increments round; start over gets a new seed and clears everything; failed first
  batch → quiz with answers kept. Add a `client.test.ts` case for the new batch body shape.

## Phase 6: docs and stack

- Update `appsettings.json` with the `Quiz` section and make sure `docker-compose.yml` needs nothing new.
- Rebuild and smoke-test:
  ```
  docker compose up -d --build
  curl -s localhost:8090/api/health
  curl -s -X POST localhost:8090/api/quiz/next -H 'Content-Type: application/json' -d '{"answers":[]}'
  curl -s -X POST localhost:8090/api/batch -H 'Content-Type: application/json' -d '{"answers":[],"seed":1,"round":0}'
  ```
  Expect a question with `progress` < 1, then ~8–10 cards with `selections`.
- Play it at http://localhost:8090 on desktop and phone width:
  - "Just show me" before any question gives a varied deck.
  - Answering yes to "warm" moves the deck toward soups and stews.
  - The quiz stops by itself within `MaxQuestions`.
  - Back works.
  - Liking cards of one cuisine and pressing "More like this" moves the next deck toward it.
  - Avoided ingredients never appear in titles.
- Note in the final report which `questions.json` traits felt wasted or wrong while playing; that's DESIGN §9 input.

## Out of scope

Everything in DESIGN §10 (context priors, picture questions, swipe-only mode, `localStorage` memory, pinned answers,
Mealie, README). Don't add persistence or server-side sessions.
