# Plan: varied searches

- **Status:** approved (2026-12-25)
- **Branch:** `dev/varied-searches`, off `main`

## Summary

This iteration puts variety and accuracy ahead of a short quiz. The aim is to help someone find what to eat without knowing
it beforehand. It can be walked back later; most of it is settings.

A yes should mean "I like this too", not "this is the one". The quiz asks about formats, cuisines and ingredients until each
has a yes, then asks some more. The searches and the cards always cover several of each, so one run can hold a Mexican bean
soup and a Mexican bean wrap. Something you said yes to may show up more often than the rest, but never in more than half.

**Out of scope:** adding options, and group questions ("Beans or lentils?" before "Chickpeas?"). The stopping rule here works
with 300 ingredients, but asking about them one by one doesn't (see Concerns). Group questions are the next plan. "No" and
trait answers keep their meaning.

**Read first:** [DESIGN.md](../DESIGN.md) §4, §5.1 and §5.4, and [CLAUDE.md](../../CLAUDE.md).

## Why

The quiz treats each dimension as "exactly one of these is right". So a yes to chickpeas is also counted as evidence
*against* tofu. This happens in three places:

1. **Odds.** Yes multiplies chickpeas by 0.9 and everything else by 0.1. Chickpeas end up 9 times likelier than tofu.

   | Main ingredient | Start | Chickpeas yes, today | Chickpeas yes, new |
   |---|---|---|---|
   | Chickpeas | 11% | 53% | 27% |
   | Each of the other 7, and "any" | 11% | 6% | 9% |

2. **Questions.** A dimension is done when its top 3 values hold 70%. One yes jumps from 33% to 65%, so one or two
   more answers end it.
3. **Cards.** The ranking divides a recipe's odds by the best odds. After one yes each to stew, Mexican and chickpeas, a
   Mexican tofu stew scores about 0.70 and a Mexican chickpea stew 1.00. Only a gap of up to 0.15 gives way to variety, so
   tofu recipes come last even when a search found them.

## Evidence

A simulation of 1,000 sessions with today's options, where each made-up user likes 2 or 3 options in each dimension:

| | Today | This plan |
|---|---|---|
| Questions per quiz, on average | 10.8 | 25.5 |
| Questions per quiz, middle 80% | 8 to 14 | 23 to 28 |
| Quizzes that end without a single ingredient yes | 10% | 0% |
| Quizzes whose searches name fewer than 2 ingredients | 9% | 0% |
| Of quizzes with an ingredient yes: 4 or more of 6 searches name that ingredient | 67% | 0% |
| Liked options that reach a search | 52% | 93% |

It runs a JavaScript copy of the quiz, not the app, and doesn't cover the cards. Trust the direction, not the exact numbers.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | A yes multiplies only the chosen option, by `OptionYesBoost` (3). The others keep their weight | A yes to chickpeas says nothing about tofu. 3 matches `IngredientBoost`, the existing "I want this" factor |
| 2 | Before its first yes, a dimension is asked about until it gets one or runs out of options | Asked for on 2026-12-25. Replaces `MaxQuestionsPerDimension` |
| 3 | After its first yes, a dimension gets `QuestionsAfterYes` (5) more questions, whatever the answers | There is no target number of yes answers: a yes doesn't say how many other things you like. 6 finds slightly more (97% instead of 93%) for 2 more questions |
| 4 | Format, cuisine and main follow the same rules | A soup and a wrap with the same filling are different answers to "what do I eat" |
| 5 | `MaxQuestions` goes from 16 to 40, as a safety net | Today's 25 options, 3 trait questions and "In a hurry?" make 29 at most, so it is never reached now. **Skip to results** stays available throughout |
| 6 | `SettledMass` goes away | It measures "how sure am I of one answer", which is no longer the goal |
| 7 | Everything you said yes to gets a place in the searches | A shortlist of 3 would drop the fourth ingredient you like |
| 8 | The first 3 searches combine only things you said yes to, where possible; the other 3 explore | With yes to soup, wrap, Mexican and beans, both dishes were searched in every simulated run, against 53% without this rule |
| 9 | One option is in at most `MaxQueriesPerOption` (3) of the 6 searches, and "any" in one fewer | With chickpeas in 3 and "any" in 2, the sixth search must name another ingredient |
| 10 | One option is on at most `MaxCardsPerOption` (5) of the 10 cards | Without this the ranking undoes the varied searches |
| 11 | Both limits give way when nothing else is left | If everything but chickpeas got a no, chickpea recipes beat an empty screen |
| 12 | An ingredient typed under "Ingredients in mind?" is exempt from the card limit | Typing it is an explicit request for exactly that |
| 13 | "Always more than one general query" is read as: the searches never all share one ingredient or one cuisine | Say so if you meant something else, such as searches with fewer words |

## Steps

Run backend tests with `dotnet test` in `src/backend`. No stored data changes, so there are no migrations.

### Phase 1: what a yes means (Domain) ✓

**Files:** `Quiz/TasteCalculator.cs`, `Quiz/QuizOptions.cs`, `Forkcast.Api/appsettings.json`.

`OptionYesNoise` is replaced by `OptionYesBoost`. Time stays strict both ways.

```csharp
weights[i] *= (isFilter, isYes) switch
{
    (false, true) => isAnswered ? options.OptionYesBoost : 1,
    (false, false) => isAnswered ? options.OptionNoNoise : 1 - options.OptionNoNoise,
    _ => isAnswered == isYes ? 1 : 0,
};
```

**Tests:** `TasteCalculatorTests`: yes raises only that option relative to the rest, two yeses end equal, no and time
behave as before. `QuizOptionsTests`: the boost must be positive.
**Spillover:** tests that rely on one yes settling a dimension; they are reworked in phase 2 if they are about settling.
**Done when:** from a flat start with 8 options and "any", one yes gives 3/11 and 1/11.

### Phase 2: keep asking (Domain, debug panel) ✓

**Files:** `Quiz/QuizStatusCalculator.cs`, `Quiz/DimensionStatus.cs`, `Quiz/QuestionPicker.cs`, `Quiz/QuizOptions.cs`,
`Diagnostics/QuizTrace.cs`, `Forkcast.Api/appsettings.json`, `src/frontend/src/api/diagnostics/QuizTrace.ts`,
`src/frontend/src/components/diagnostics/QuizTraceView.tsx`.

```csharp
var isSettled = !question.IsRelevance
    || askable.Count == 0
    || (hasYes && askedAfterFirstYes >= options.QuestionsAfterYes);
```

The next dimension is still the one with the least shortlist mass, avoiding the one asked last. "I don't know" counts as a
question. The fork meter averages each dimension's progress, so it only moves forward: before a yes,
`0.5 × asked / options`; after it, `0.5 + 0.5 × askedAfterFirstYes / QuestionsAfterYes`; 1 when settled.

**Tests:** `QuizStatusCalculatorTests`: a dimension stays open without a yes until its options run out, stays open for 5
questions after a yes, then settles whether those were yes or no. `QuestionPickerTests`: progress never goes down, and the
tests built on `SettledMass` and `MaxQuestionsPerDimension`. `LargeCatalogTests`: 300 options, none liked, stops at
`MaxQuestions`. In `src/frontend`: `npm test`, `npm run build`.
**Done when:** a quiz of only "no" answers asks about every option, and a yes to chickpeas is followed by up to 5 more
ingredient questions.

### Phase 3: spread the searches (Domain) · checkpoint ✓

**Files:** `Queries/QueryPlanner.cs`, `Quiz/DimensionBelief.cs`, `Quiz/QuizOptions.cs`, `appsettings.json`.

Each dimension's shortlist holds `max(ShortlistSize, yeses + 1)` values, at most `MaxShortlistSize` (6). That is at most
6 × 6 × 6 = 216 combinations, however large the catalog is. Options with a yes that aren't ruled out go on it first, by
weight if there are more than fit, and the rest fill it up by weight. So a trait answer such as "no" to handheld makes a
wrap less likely in a combination, but can't push out a wrap you said yes to. The best combination still comes first. The others are taken in
today's weighted random order, with these preferences:

```csharp
while (picked.Count < options.QueriesPerBatch && remaining.Count > 0)
{
    var next = remaining
        .OrderBy(c => CountOverLimit(c, picked))
        .ThenByDescending(c => picked.Count < options.LikedQueries && IsAllLiked(c))
        .ThenByDescending(c => CountLikedNotYetSearched(c, picked))
        .First();
    picked.Add(next);
    remaining.Remove(next);
}
```

`IsAllLiked` skips dimensions without a yes, and a yes that is ruled out doesn't count as one. `OrderBy` is stable and `remaining` is sorted by sampling key, so the weights
decide between equals. `LikedQueries` is 3.

**Tests:** `QueryPlannerTests`: yes to soup, wrap, Mexican and beans always plans both dishes, also with the real catalog
and a no to handheld, spicy and warm; an option with a yes that a typed "no" ingredient rules out is not searched, and if it was the only yes in its dimension both dishes are still planned; no named option is in more
than 3 of 6; at least two formats, cuisines and ingredients are named; four liked ingredients are all searched; all but one
ruled out still plans searches; same seed and round give the same plan.
**Done when:** those hold for 200 seeds.

### Phase 4: spread the cards (Domain) ✓

**Files:** `Selection/CandidateSelector.cs`, `Selection/SelectionOptions.cs`, `appsettings.json`.

`CandidateSelector` gets the `RecipeMatcher`, which already says which options a recipe names. A recipe whose option has
reached the limit waits until no other valid recipe is left. Unlike the limit per search, this ignores
`VarietyTolerance`, because a hard limit is the point. It applies to
formats, cuisines and ingredients. A recipe never gives way to one that names fewer of the ingredients typed under
"Ingredients in mind?", so typed ingredients still fill the cards as before.

**Tests:** `CandidateSelectorTests`: 10 chickpea and 5 tofu recipes give 5 and 5, chickpeas only still fill the batch, a
typed ingredient is exempt and never gives way to recipes without it, recipes naming no option are never limited.
**Done when:** those pass, and `BatchServiceTests` are green.

### Phase 5: docs and rebuild · checkpoint ✓

Update `docs/DESIGN.md` §4.3, §4.4, §5.1, §5.4, §8 and §9, and the numbers in `docs/quiz-algorithm.html`. Then
`docker compose up -d --build` and the health check.

## Manual testing

- [ ] Say yes to chickpeas. The quiz asks about up to 5 more ingredients.
- [ ] Say no to every format until few are left. The quiz keeps asking about formats.
- [ ] Say yes to soup, sandwich / wrap, Mexican and beans. The debug panel shows a search for both dishes.
- [ ] Say yes to chickpeas only. No more than 3 of the 6 searches name them, and tofu, lentils or others appear.
- [ ] Swipe the cards. No more than 5 of 10 are chickpea recipes, unless too few others were found.
- [ ] Say no to every ingredient offered but chickpeas. You still get recipes, and none that you said no to.
- [ ] Type chickpeas under "Ingredients in mind?". Chickpea recipes fill the cards as before.

## Concerns

- **A much longer quiz:** about 25 questions instead of 11. With 8 or 9 options per dimension, that is nearly all of them.
- **300 ingredients need group questions.** Simulated with 300 ingredients of which someone likes 15, it takes 17 ingredient
  questions on average to reach the first yes, the 5 after it rarely find a second, and 27% of quizzes hit the limit of 40
  without any. Asking about a group first ("Beans or lentils?") fixes the order of asking; the rules in this plan can stay.
- **Ingredients nobody asked about:** with a yes to chickpeas only, the other ingredients in the searches are drawn from
  those you didn't rule out. That is the variety asked for, but some will miss.
- **Lower-scoring cards:** the card limit can put a weaker tofu match above a stronger chickpea one.

## Nearby improvements

Only done if approved.

- The [diagram page](https://claude.ai/artifact/DsgBveAhc8w1crnXwsnN11) shows today's rules. Update it to the new ones after
  phase 5, so it stays usable for learning.
