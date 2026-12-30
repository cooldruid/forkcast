# What To Cook — Design Doc

> Status: adaptive quiz with per-dimension beliefs · Built for personal use

## 1. Problem

Recipe apps are repositories: they help you *store* or *search* recipes, but not *decide* what to cook. This app answers "what do I feel like eating right now?" in the style of a guessing game: it asks quick yes/no questions, works out what you probably want, turns that into several web searches (cuisines may be mixed), and lets you swipe through the results. The user then follows a link to the source site to cook.

Unlike a guessing game, the end result is **search queries, not a single dish**. The aim is to help someone who doesn't know what to eat yet, so a yes means "I like this too", not "this is the one". The quiz puts variety and accuracy ahead of being short, can be skipped at any point, and keeps learning from swipes.

## 2. Goals / Non-goals

**Goals**
- Simple decision flow: short answers, mostly one tap (about 32 to 36 on average, at most 41) → several queries → a short deck of real recipes.
- Adaptive questions: the quiz asks about each part of a meal until something there gets a yes, then asks a few more.
- "Skip to results" at any point, including before the first question.
- Swipes teach the app within the session: "More like this" follows what was liked.
- No LLM anywhere in the pipeline.
- No hand-curated dish catalog and no list of whole meals: the quiz keeps one probability list per dimension and combines only the likeliest options into searches.
- Relevance over perfect queries: an odd query is acceptable, an irrelevant card near the top is not.
- Link out to source sites; don't store or re-render full recipes.
- One account, shared by the household, and a login for everything the app does.
- A few settings the user can change in the app: a diet, words added to every search, and the connection to a Mealie instance.
- Add a picked recipe to the user's Mealie with one tap, tagged "forkcast" so it can be found and its origin is clear.

**Non-goals**
- Using Mealie as a recipe source (planned for later, §10).
- Editing or removing recipes in Mealie.
- Pantry / inventory tracking.
- Checking recipes against a diet or allergies.
- Ingredient normalization beyond simple substring matching.
- Persisted history, learning across sessions, several accounts, roles, settings per user.
- Changing the password in the app, email, two-factor login.
- Being safe to put on the internet.
- Performance work (caching, prefetching): revisit when it actually hurts.

## 3. User flow

```
[Quiz] ──► [Fetch] ──► [Swipe] ──► [Picks]
  │ ▲         ▲                       │
  │ └─ next   ├──── "More like this" ─┘  (answers + swipe feedback, exclude seen)
  │  question │
  └─ "Skip to results" / quiz decides it's done
[Quiz] ◄──────────── "Start over"
```

Every screen has the same header: **Back** (hidden on the first question), the logo and name, and the menu button (hidden in
the settings). The setup and login screens come before the quiz and have no menu button.

**Setup** opens while no account exists. It looks like the quiz: a big question on the same background, with the step
number ("Step 1 of 3") and the fork showing how far it is.
1. **Create your account:** username and password, typed once, with a **Show** button. It logs you in. If someone else
   created the account meanwhile, the login screen opens instead.
2. **Do you follow a diet?** The diets as tiles, with the diet notice (below), then **Next**.
3. **Do you use Mealie?** The Mealie fields and **Test connection** of the settings. **Skip** saves nothing; **Connect**
   saves. Both start the quiz.

A saved diet and Mealie address are filled in, so an installation from before the login enters nothing again. Setup
doesn't come back once the account exists, also if it was left half way; the rest is in the settings. If the settings
can't be loaded, it offers **Try again** and **Skip**.

**Login** ("Welcome back": username, password, **Log in**) opens when there is an account and you aren't logged in. If the
login runs out while the app is in use, the form covers it, and after logging in you carry on with your answers and
likes. **Log out**, in the menu, drops them.

1. **Quiz.** One question at a time. A question about a trait ("Something warm?"), a group ("Legumes?") or a single
   option ("Indian?", "Tofu?") is answered **Yes / No / I don't know**. A meter shaped like a fork fills up as the quiz
   gets further. **No** is on the left, **Yes** on the right, and the left and right arrow keys answer them.
   - A yes to a group is followed by its **tile screen**, "Which ones sound good?": the group's options as rounded
     cards under the question, in equal columns (about 3 on a computer, 2 on a phone); a tapped card turns green with a check mark and a dark outline. On a
     wide screen the question is smaller and higher up, to leave room for them. The rest is laid out as on a yes/no
     question: **None** is where No is, **Done**
     (once something is tapped) where Yes is, with the same arrow keys, and **Any of these** where "I don't know" is.
     None and Any of these are off while something is tapped. The buttons and the ingredients tab stay in place
     however long the group is: on a phone the page scrolls behind them, on a wide screen only the tiles scroll. Going
     back to an answered tile screen shows it with nothing tapped; Back pressed before the next question has loaded keeps
     the taps.
   - **Skip to results** sits above the fork from the first question on and ends the quiz (with no answers it acts as
     "surprise me"). If even the first question can't be loaded, the button is called **Just show me**. On a tile screen
     with something tapped it answers the screen as **Done** would, unless the screen is loading or failed to load.
   - **Ingredients in mind?** is a tab at the bottom edge. It opens a panel with the optional free-text **wanted** and
     **avoided** ingredient fields, which apply when the panel closes, however it is closed. Not a question; doesn't
     count. The tab then says how many ingredients are set.
   - The quiz ends on its own when format, cuisine and main are each settled or the question budget is spent (§4.4).
     Coming back to a finished quiz shows "That's enough to go on" and **Show me recipes** instead of searching again.
2. **Fetch.** Plan several queries from the answers, query sources, validate, produce cards. Shows a loading state.
3. **Swipe.** Batch of ~8–10 cards. Card = the photo on a round plate, with title, total time and source below it. A
   recipe without a photo, or whose photo doesn't load, gets an empty plate. Drag the plate, press **Skip** (left) or
   **Like** (right), or use the arrow keys.
   - A recipe counts as **seen** once it is swiped, not once it is loaded.
   - Every swipe is recorded as feedback for the options the recipe names (§4.5).
   - **See my picks** shows in the top right once something is liked (in this batch or an earlier one) and opens the
     picks before the last card.
4. **Picks.** Liked recipes, as a list on narrow screens and three columns on wide ones; **Open** or the photo opens
   the source URL.
   - **More like this**: plan new queries from the same answers plus all swipe feedback so far, excluding seen URLs.
     Cards that weren't swiped can come again.
   - **Start over**: back to the quiz with everything reset. Only the picks and the screens shown instead of them offer
     it.
   - **Add to Mealie**: a button on each pick, next to **Open**, shown only when a Mealie connection is saved (§6.2).
     It reads "Mealie", then "Adding…", then "In Mealie", also when the recipe was there already; only the first can be
     pressed. A failure shows a snackbar and brings the first label back. Several recipes can be added at once, and
     their states survive "More like this" and opening the settings. "Start over" forgets the finished ones, and saving
     another Mealie address or removing the connection forgets all of them. There is no link to the recipe in Mealie,
     since the saved address may be one only the server can open (§7).
   - **Edge cases:** a batch swiped with nothing liked so far skips the empty list and offers *More like this* /
     *Start over* directly. A search that finds nothing new says so and offers *Try again* / *Start over*, under the
     picks if there are any.

There's no "here are your queries" screen: the cards already show what was found, and swipes are the cheaper way to correct course.

**Back** goes one step back:

| On | Back goes to |
|---|---|
| Quiz | the previous question, its answer removed |
| Finding recipes | cancels the search and returns to the quiz or the picks, wherever it started |
| Recipe 2 and later | the previous recipe, its swipe undone |
| First recipe of a batch | the quiz, answers kept; the same answers find the same recipes again |
| Picks, opened early | the recipe you were at |
| Picks, after the last recipe | the last recipe, its swipe undone |
| Picks, when a search found nothing new | the quiz, answers and picks kept |
| Settings | closes them without saving, like Cancel |
| Setup, Mealie step | the diet step (the earlier steps have no Back) |

An undone swipe takes its feedback, its like and its "seen" mark with it.

**Settings** are a separate screen, opened from the menu: a side bar with **Settings** and **Log out** that the menu button
opens on any screen with that button. Closing them returns to the same question, card or picks; a search that was running goes on.
- **Diet:** No diet (default), Pescatarian, Vegetarian or Vegan, with the **diet notice** under it: "Recipes come from
  the web and aren't checked against your diet. Always look at the ingredients." Saving another diet during the quiz
  loads the question again and keeps the answers.
- **Base search terms:** one comma-separated field. New terms apply from the next search; cards already shown stay.
- **Mealie:** URL, **Allow untrusted certificates** (off by default), API token and **Test connection**, which tries the
  typed values without saving them. An empty URL removes the connection.
- **Cancel** or **Save**. Back still works while a save is running. Settings opened again before it finishes wait for
  it, successful or not, before loading, so they never show the old values.

**Errors** show as a snackbar just below the header, for 10 seconds or until dismissed. While the menu or the
ingredients panel is open, they wait until it closes.

The arrow keys do nothing with a key held down or with a modifier, in a text field, while the menu, the ingredients
panel or the settings are open, or while a question is loading.

## 4. Questions and the belief model

Core principle: **everything that reaches a query is a real search word.** Mood-style questions are allowed, but **only as
evidence**: they shift probabilities toward concrete options and never put their own words in a query.

### 4.1 Dimensions and beliefs

- **Dimensions** are format, cuisine, main and time. Each option has search `terms`, a `prior` weight (default 1) and
  `traits` (§4.2). Format, cuisine and main are the **relevance dimensions**; time is only a filter (its options have `maxMinutes`).
- A dimension may allow **"any"** (`anyPrior` set): a value that leaves the dimension out of the query.
  E.g. time has one option, "quick", plus "any" with a high prior, so queries are not "quick" unless the user says so.
- The **belief** is one probability list per dimension: its options plus "any". Each list adds up to 1 and starts at the
  priors. There is no list of whole meals, so the numbers grow with the options, not with their combinations.
- Evidence multiplies the weights of one list, then the list is normalized. A dimension whose weights are all 0 means the
  answers contradict each other (§4.5).

### 4.2 Traits and trait questions

- Options carry trait scores in [0, 1], e.g. `soup: { warm: 0.95, light: 0.7 }`, `indian: { spicy: 0.8 }`.
  Options only list the traits they have an opinion on; the others, and "any", count as 0.5 (no opinion).
- A **trait question** asks about one trait: "Something warm?", "In the mood for spicy?", "Eat it with your hands?".
- Trait answers are soft, so one careless tap doesn't rule anything out. With noise ε (`Quiz:AnswerNoise`, 0.1) every value
  in every list is multiplied by `P(yes | v) = ε + (1 − 2ε) · trait(v)` for yes, or `1 − P(yes | v)` for no.
  **I don't know** changes nothing.

### 4.3 Option and group questions

- An option can be asked on its own as a yes/no question ("Indian?", "Tofu?", "In a hurry?"), with the option's `text`
  (default: its label plus "?"). The question id is `<dimension>:<option>`.
- The options of a dimension can be split into **groups** (Legumes, Fish, East Asian). A group is asked first
  (`<dimension>/<group>`, "Legumes?"), and after a yes its **tile screen** (`<dimension>/<group>/options`) offers all
  its options at once. A group with only one option left to ask, because of the diet or avoided ingredients or because
  it only has one, is asked as that option; with none left it isn't asked.
- The two steps are two ordinary answers, so Back undoes one at a time. The answers about a group count as one yes or no
  per option:

  | Answers | Means |
  |---|---|
  | group **yes**, tiles `yes` with `picks` | a yes to each picked option, a no to the others |
  | group **yes**, tiles `yes` without `picks` (**Any of these**) | a yes to every option |
  | group **yes**, no tile answer yet (**Skip to results** with nothing tapped) | a yes to every option |
  | group **yes**, tiles `no` (**None**) | a no to every option |
  | group **no** | a no to every option |
  | group **I don't know** | nothing |

  Picked ids the group doesn't have are ignored; if none of the picks is left, nothing in the group gets a yes.
- A no to a group, or an option left untapped, drops it to 0 like any no, so it isn't searched, but recipes that mention
  it are **not** rejected (§5.3): picking lentils but not chickpeas shouldn't remove a lentil and chickpea soup.
- In `/api/quiz/next`, a question has `options` (`{ id, label }` each) only if it is a tile screen. An answer is
  `{ questionId, value }`, where a tile screen's may also carry `picks`, a list of option ids (at most 200 of 100
  characters). `/api/batch` takes the same answers.
- A **yes** raises only the chosen option: it is multiplied by `Quiz:OptionYesBoost` (3) and the other values of its
  dimension keep their weight, because liking chickpeas says nothing about tofu. With 102 ingredients and "any", one yes moves
  that ingredient from 1/103 to 3/105 and each other value to 1/105. A **no** is hard (`Quiz:OptionNoNoise`, 0): the option
  drops to 0, and recipes whose title or metadata match its terms are rejected (§5.3).
- Time options are filters: yes and no are both strict, and no does not reject recipes.
- A dimension marked `alwaysAsk` (time) is asked once before the quiz ends, even if it would otherwise stop.

### 4.4 Picking the next question and stopping

- A relevance dimension is **settled** when it has had a yes and then `Quiz:QuestionsAfterYes` (5) more option or group
  questions, whatever their answers, or it has nothing left to ask (asked already, or at 0). Before its first yes it is
  asked about until it gets one or runs out. "I don't know" counts as a question.
- A group question counts as one question. Its yes is the dimension's yes only once something on the tile screen gets
  one, so **None** doesn't. The tile screen counts towards `MaxQuestions` but not towards the 5.
- A group answered yes gets its tile screen next, before any other rule, the question limit included.
- While a dimension is unsettled and fewer than `Quiz:MaxTraitQuestions` (3) trait questions were asked, ask a **trait
  question**. Its score is the expected entropy drop summed over the unsettled dimensions; traits scoring below `Quiz:MinGain`
  (0.05) are skipped. If none is left, ask an option question instead.
- Otherwise ask an **option or group question** for the unsettled dimension whose `Quiz:ShortlistSize` (3) likeliest values hold the
  least probability (its shortlist mass), avoiding the dimension asked last if another is unsettled. Ties go to the dimension
  asked about least, then to config order. An option's score is its probability, and a group's the average probability of
  the options it would offer, so a big group doesn't win by its size. Nothing is asked twice.
- The question is drawn at random, weighted by score, from those scoring at least `1 − Quiz:QuestionSpread` (0.7) of the
  best, using the client's session `seed` and the answer count. The same seed and answers give the same question, so Back
  is stable. Without a seed the best question is always picked.
- Order of checks before each question:
  1. An unasked `alwaysAsk` dimension is asked now if only enough room is left for it within `Quiz:MaxQuestions`.
  2. `MaxQuestions` (40) answers given → stop (`maxQuestions`). It is a safety net that some quizzes reach, see below. If the
     40th answer is a tile screen, an unasked `alwaysAsk` dimension is still asked, as the 41st.
  3. A dimension is unsettled → trait, group or option question as above.
  4. Otherwise ask an unasked `alwaysAsk` dimension, else stop (`settled`).
- Simulated quizzes average about 32 to 36 answers, tile screens included, with and without a diet. Up to about 1 in 7
  stops at `MaxQuestions`; the time question is still asked.
- The meter shows how far the quiz has got: `progress` is the average over relevance dimensions of
  `0.5 × asked / (asked + still askable)`, counted in option and group questions, before the first yes, `0.5 + 0.5 × asked after it / QuestionsAfterYes` after it, and 1 once settled. It only moves forward,
  stays at 0.95 or less until the quiz ends, then shows 1. It has no text next to it.

### 4.5 Other evidence

- **Diet:** options that list the saved diet in `notFor` get weight 0, so they are never asked about or searched.
  Recipes themselves are **not** checked against the diet (§5.3).
- **Avoided ingredients:** options whose term matches an avoided ingredient get weight 0. An avoided kind, such as
  "fish" or "nuts", also covers the words listed for it in `catalog/avoid.json`, except those in a wanted ingredient;
  this is no guarantee and not meant for allergies.
- **Wanted ingredients:** options whose term matches a wanted ingredient are multiplied by `Quiz:IngredientBoost`.
  Wanted ingredients are also added to queries (≤2 per query).
- **Swipe feedback:** a card carries the options its recipe names (§5.4). For each, its weight in its own list is
  multiplied by `Quiz:LikeFactor` (like) or `Quiz:SkipFactor` (skip; milder, because a skip is often about that one recipe).
- If any dimension is left with zero probability (contradictory answers), the API returns 422 with a user-facing message.

### 4.6 Statelessness

The server keeps no quiz session. Every request carries the full evidence (answers, ingredients, feedback) and the server
recomputes the beliefs from scratch. That is cheap at this size. The only things the server stores are the settings (§6.2),
the account and the keys that protect the login cookie (§6.3).

## 5. Fetch pipeline

```
evidence ──► Belief ──► QueryPlanner ──► [planned query, ...]
                                              │
                                          WebSource
                                              │
                                  candidates (each tagged with its query)
                                              │
                                Validator (against that query's answers)
                                              │
                         score by relevance + rank + dedupe + take N
                                              │
                                            cards (tagged with options)
```

### 5.1 Query planning
- Take a **shortlist** of format, cuisine and main ("any" can be on one). It holds `Quiz:ShortlistSize` (3) values, or one
  more than the number of options you said yes to there if that is larger, at most `Quiz:MaxShortlistSize` (6). Options
  with a yes that aren't ruled out go on it first (by weight if they don't all fit), and the rest fill it by weight. Values
  with zero probability are left out and ties are broken with the seed, never config order.
- Combine them: at most 6 × 6 × 6 = **216** combinations, however large the catalog is. Drop combinations naming fewer than
  `Quiz:MinTerms` (2) options, unless that leaves none.
- An option may name the groups it goes with (`goesWith`, see [catalog/README.md](../catalog/README.md)), so a format
  isn't paired with a cuisine it doesn't belong to. Only combinations that go together are kept, unless none does.
- A liked option on the shortlist that is in none of the kept combinations is also searched without the options it
  clashes with. These shorter searches are picked right after the best one.
- Time is not combined: the likeliest time value joins every query; if it is "any", none does.
- Score each combination as the product of its values' probabilities before trait answers, times each trait answer applied
  to the *mean* of the trait values its options define (0.5 if none defines the trait). A handheld Mexican sandwich then beats a handheld soup.
- The best combination is always searched (ties go to the seed). The other `Quiz:QueriesPerBatch - 1` (6 queries in total)
  are picked one at a time from an order drawn at random, weighted by score raised to `Quiz:PlanSharpness` (1). Each pick
  takes the first combination in that order after applying these preferences:
  1. It puts the fewest options over their limit. An option is in at most `Quiz:MaxQueriesPerOption` (3) of the searches,
     and "any" in one fewer per dimension. The limit gives way when nothing else is left.
  2. While fewer than `Quiz:LikedQueries` (3) searches are picked, the best included and the shorter ones not counted,
     it combines only options you said yes to, in every dimension that has a yes.
  3. It names the most options with a yes that no search has yet.
- The RNG is seeded from the client's `seed` and `round`, so a request is reproducible while each "More like this" round
  explores new combinations. With no answers this is "surprise me": varied random combinations.
- The best combination comes first even if it includes something without a yes, for example when trait answers favour it.
- Each combination becomes a **planned query**: its selections plus the user's ingredients, turned into text by the
  QueryBuilder (first variant only). Identical query texts are merged.
- The **diet** and the **base terms** come from the settings (§6.2) and start empty. All of them lead every query,
  fallbacks included, the diet first and a word in both only once, e.g. `vegan quick lentils indian stew recipe` with
  the diet "vegan". They only steer the search: the validator and the ranking ignore them, so a recipe is never
  rejected for not matching one.
- Negative ingredients are **never** put in the query; they're filtered in validation.
- **Fallback ladder:** if all planned queries together yield fewer than `Selection:MinResults` valid results, run broader
  queries for the best combination, dropping one value at a time in `dropOrder`.

### 5.2 Source interface
All sources implement the same contract:

```
search(queries, excluded_urls) -> list[Candidate]

Candidate:
  title: str
  url: str
  query: str | None             # the query that found it (first one, if several did)
  image_url: str | None
  total_time: duration | None
  ingredients: list[str] | None
  cuisine: list[str] | None      # schema.org recipeCuisine
  category: list[str] | None     # schema.org recipeCategory
  keywords: list[str] | None
```

**WebSource**
- Search via `ISearchProvider` (SearXNG JSON API) → URLs not seen yet. Results of all queries are interleaved, deduplicated and capped at `Search:MaxPages`.
- Fetch each page, extract schema.org `Recipe` JSON-LD in .NET — no Python module:
  - Collect `<script type="application/ld+json">` blocks (AngleSharp or similar).
  - Parse with System.Text.Json. Handle all common shapes: single object, top-level array, and `@graph`; `@type` may be a string or an array (`["Recipe"]`).
  - Durations (`totalTime`, `cookTime`, `prepTime`) are ISO 8601 → `XmlConvert.ToTimeSpan`. If `totalTime` is missing, fall back to `prepTime + cookTime`.
  - `image` may be a string, an array, or an `ImageObject`; take the first usable URL.
- Fetching is limited by timeout, page size and concurrency, and refuses private network addresses, since URLs come from search results.
- Pages with no total time and fewer than two ingredients are skipped: usually collections marked up as a recipe.
- A failed search (backend unreachable, or no results because engines failed) is an error: `POST /api/batch` returns 503 with a user-facing message and the UI shows it in a snackbar, keeping answers and likes. No fallbacks run after a failure.
- A single page that can't be fetched or has no recipe is logged and skipped; that is expected for some sites.
- Pages without JSON-LD are rejected (see Validator), so site-specific scrapers are unnecessary.

### 5.3 Validator
Cheap checks that make results make sense. Each candidate is checked against the **answers of the planned query that
found it** (its selections plus the user's ingredients), so a card from the "mexican beans" query must be relevant to
mexican or beans, not to every query of the batch. A candidate must pass all applicable checks:

1. **Has schema.org `Recipe` data** (web only). No markup → reject. Filters out listicles, forums, SEO pages.
2. **Mentions a key term:** title fuzzy-matches at least one key query term, or `recipeCuisine` / `recipeCategory` / `keywords` contain it. Key terms are all terms of the query's selected options plus the wanted ingredients, without the base terms (§5.1) and time terms; a wanted ingredient may also match `ingredients`. Matching ignores case, accents and plurals and allows word prefixes ("stew" matches "stewed"). No key terms → allow.
3. **Time:** if `total_time` is present and the query includes a time option, it must not exceed the option's `maxMinutes`. Missing time → allow.
4. **Rejected options:** reject if the title, `recipeCuisine`, `recipeCategory` or `keywords` match any term of an option answered no on its own (time options excluded; a no to a group or an untapped tile doesn't count, §4.3), so an option lists its synonyms ("chowder", "ramen" for soup).
5. **Negative ingredients:** reject if any negative term substring-matches the title or `ingredients`. Missing ingredients → check the title only (and accept the risk). The words `catalog/avoid.json` lists for an avoided kind (§4.5) are rejected too, matched as whole words, singular or plural; the list is incomplete by nature, so it is no guarantee. This is a *preference* filter, not an allergy-safety guarantee — the UI should not imply otherwise.
6. **Dedupe** (after ranking, so the best-ranked copy wins) by URL (ignoring scheme, `www.`, fragment, trailing slash, `utm_*`) and normalized title; exclude URLs already seen this session.

A candidate without a `query` (a future non-web source) is checked against the answers of the best planned query.

Nothing checks a recipe against the diet: the search word is trusted, and a recipe that doesn't fit costs a swipe.

The validator only removes what the user ruled out. How well a recipe fits is judged by the ranking (§5.4).

### 5.4 Ranking

Each valid candidate gets a **relevance score** from 0 to 1, computed from its own text and the current belief:

- For each relevance dimension, find the options the recipe names (word match over the option's `terms`) and **stop at
  the first place that names any**: the title; then cuisine, category and keywords; then, for dimensions marked
  `matchIngredients` (main), the ingredients, worth half. Options with zero probability are ignored; within one place the
  likeliest option wins. The title comes first because sites often tag loosely.
- Dimension match = probability of the option found (halved for an ingredient match) ÷ probability of the dimension's
  likeliest value ("any" included). If none is found, the match is the probability of "any" (0 if the dimension has no
  "any"): a recipe that doesn't say is better than one that says something unlikely. An ingredient-only match never scores
  below that.
- Dimension importance = `(1 − entropy / maximum entropy) × (1 − P(any))`, so a dimension the user has no opinion on barely
  counts.
- Score = `Σ importance × match ÷ Σ importance`. With no importance at all, every score is 0.

Candidates are sorted by the number of wanted ingredients they mention, then by score, then by turn. Candidates tied on both take turns in query order: each query's best, then each query's second best, and so on. Fallback queries come after every planned query.

Up to `Selection:BatchSize` (~10) cards are taken in that order, with two limits for variety:

- **Per option:** one format, cuisine or ingredient is on at most `Selection:MaxCardsPerOption` (5) cards. A recipe naming
  an option at the limit waits until no other valid recipe that mentions as many wanted ingredients is left, however much
  higher it scores. An option matching a wanted ingredient is exempt, and recipes naming no option are never limited.
- **Per query:** once a query has `Selection:MaxCardsPerQuery` (4) cards, its next card gives way only to a card from a
  query below the cap that is within the option limit, mentions as many wanted ingredients and scores at most
  `Selection:VarietyTolerance` (0.15) less.

Each card carries the options its recipe names, falling back to the selections of its query if it names none. A card also keeps its query's time option, if it has one. The client
sends them back as swipe feedback (§4.5), so liking a tofu dish found by a beans query boosts tofu, not beans.

## 6. State

### 6.1 Session

Only in the browser's memory (the server keeps none of it; the login is separate, §6.3):
- Quiz answers (in order, so Back can undo; a tile screen's with its picks), wanted / avoided ingredients
- Session `seed` (random per session) and `round` (batches fetched so far; going back from a batch to the quiz
  lowers it again)
- Swipe feedback (the options on the card + liked)
- Seen URLs, liked cards
- Which recipes are being added or were added to Mealie

A session is not persisted. (Whether to persist history/likes is an open question; it would enable learning across
sessions.)

### 6.2 Settings

Saved on the server in one JSON file (`Settings:Path`, §8) and shared by everyone who logs in: the server is what
calls Mealie, and a few settings don't justify a database.

| Request | Body | Response |
|---|---|---|
| `GET /api/settings` | none | `{ baseTerms, diet, mealie: { url, hasToken, allowUntrustedCertificates } }`; `mealie` is null if not set up |
| `PUT /api/settings` | `{ baseTerms, diet, mealie: { url, token, allowUntrustedCertificates } }` | as `GET`. Without a `token` the saved one is kept (see below); `mealie: null` removes the connection; leaving out `baseTerms`, `diet` or `mealie` is a 400 |
| `POST /api/settings/mealie/test` | `{ url, token, allowUntrustedCertificates }` | `{ userName }`; saves nothing. Without a `token` the saved one is used (see below) |
| `POST /api/mealie/recipes` | `{ url }` (the recipe's address) | `{ alreadyInMealie }`; see **Adding a recipe** |

- `diet` is `pescatarian`, `vegetarian`, `vegan` or null (no diet); any other value is a 400.
- At most 10 base terms of 50 characters, none blank; they are trimmed and duplicates (ignoring case) are dropped.
- The Mealie URL is an absolute http(s) URL without user info, query or fragment. It is saved ending in `/`, so Mealie
  under a sub-path works. The token is at most 2,000 printable ASCII characters without spaces.
- `allowUntrustedCertificates` is optional in requests; missing means false.
- A missing file means default settings. A file that can't be read, saved or parsed (unknown fields included) is an
  error (500), never a silent fall back to the defaults. `POST /api/batch` reads the settings, so it fails too.
- A save writes a temporary file and moves it over the old one, so a crash can't leave half a file.

**Connection test.** One call to Mealie's `GET /api/users/self`, which needs a valid token, so it checks URL and token
together. The timeout is 10 seconds and redirects are not followed. Unlike page fetching (§5.2), private network
addresses are allowed: Mealie usually runs on the home network, and the URL comes from the user, not from search results.
Plain http is supported, for example between containers on a shared Docker network (§7).

With `allowUntrustedCertificates`, the Mealie client accepts any certificate, such as a self-signed one. It uses its own
connection pool, so a connection opened without the check is never reused for a checked call.

| Case | Status | Message |
|---|---|---|
| Unreachable or timeout | 502 | Can't reach Mealie at that address. |
| TLS error, such as a self-signed certificate | 502 | Couldn't make a secure connection to that address. Check that it uses https, or allow untrusted certificates if its certificate is self-signed. |
| 401 or 403 | 422 | Mealie didn't accept the API token. |
| Redirect | 422 | That address redirects somewhere else. Use the final address. |
| Anything else, or not a Mealie answer | 502 | That address didn't answer like Mealie. |

**Adding a recipe.** The browser sends only the recipe's address: an absolute http(s) URL without user info, of at
most 2,000 characters. Mealie's URL and token always come from the saved settings. Mealie fetches and reads the page
itself, so Forkcast sends it no recipe data.

1. **Look up** the address among Mealie's recipes (`GET api/recipes`, filtered on `orgURL`). If it's there, nothing is
   changed and the answer is `alreadyInMealie: true`. Mealie doesn't reject duplicates: it would save a second copy as
   "Name (1)". Only the exact address is matched.
2. **Import** it (`POST api/recipes/create/url`) without the site's tags and categories, which would clutter Mealie.
   A success answer is trusted; the recipe isn't read back.
3. **Tag** it "forkcast": find the tag (`GET api/organizers/tags`), create it if missing (`POST api/organizers/tags`;
   if Mealie refuses, look once more, as another import may just have created it), then attach it
   (`POST api/recipes/bulk-actions/tag`). The saved tag is sent with its `id`, `groupId`, `name` and `slug`, not only
   its name, so that older Mealie versions accept it too. `groupId` is required: Mealie 3.10.0 copies every field it
   gets onto the saved tag, and without it the save fails while Mealie still answers with success.

The import has a timeout of 60 seconds, because Mealie may itself spend most of a minute fetching a page and its image;
every other call keeps the 10 seconds.

| Case | Status | Message |
|---|---|---|
| Invalid address | 400 | This recipe's address isn't valid. |
| No saved connection | 409 | Connect Mealie in the settings first. |
| Mealie answers the import with 400, 408, 422 or 5xx | 422 | Mealie couldn't import this recipe from its site. |
| No answer to the import within 60 seconds | 504 | Mealie is taking too long. It may still add the recipe, so check there before trying again. |
| Imported, but tagging fails for any reason | 502 | The recipe was added to Mealie, but the "forkcast" tag couldn't be. |
| Any other failure of the look up or import | as in the connection test | as in the connection test |

A recipe whose tagging failed, or whose import finished only after the timeout, stays untagged: trying again finds it
and says it is already there. Forkcast never tags a recipe it finds there, since it can't tell where it came from. A
success doesn't guarantee a complete
recipe either: if Mealie can't read a page, it may still save one without ingredients, or fail to save the tag and only
log that.

**Security**
- The token is never returned to the browser; the API only says whether one is saved.
- The saved token is only reused with the saved URL. A new URL needs the token typed again, so nobody can point the app
  at their own server and receive it.
- Turning on `allowUntrustedCertificates` needs the token typed again too, so nobody can turn the check off and have the
  saved token sent to a fake Mealie. Turning it off keeps the token.
- Allowing untrusted certificates applies to Mealie only. It lets someone on the network path pose as Mealie and receive
  the token, so it is off by default. Nothing else in the app skips certificate checks.
- The token is stored in plain text in a file only the app's user can read. An encryption key would sit next to the file
  and add little.
- Anyone who is logged in can change the settings, and can use the connection test to see which addresses on the network
  answer. They can also add recipes to your Mealie with the saved token, and make Mealie fetch any http(s) address they
  choose, not only ones Forkcast found; what Mealie may reach is then up to Mealie. Other websites can't add recipes
  through your browser: the endpoint only takes JSON and the API allows no other origins. The login is described in §6.3.

### 6.3 Account and login

There is one account, shared by the household. It is stored as a list in `accounts.json` (`Accounts:Path`, §8), so more
accounts can be added later without converting the file. The password is stored only as a hash (ASP.NET Core's
`PasswordHasher`).

| Request | Body | Response |
|---|---|---|
| `GET /api/session` | none | `{ setupRequired, userName }`; `userName` is null when not logged in |
| `POST /api/setup` | `{ userName, password }` | as above; creates the account and logs in. 409 once an account exists |
| `POST /api/session` | `{ userName, password }` | as above; logs in |
| `DELETE /api/session` | none | 204; logs out |

Everything under `/api` needs a login, except `GET /api/health`, `GET /api/session`, `POST /api/setup` and
`POST /api/session`; a new endpoint is protected unless it opts out. The page and its files are open, since they show the
login form.

- A username is 1 to 50 characters after trimming, and ignores case. A new password is 8 to 128 characters, with no other
  rules.
- Setup and login together allow 10 attempts a minute, for the whole app: behind Docker all visitors can look like one
  address.

| Case | Status | Message |
|---|---|---|
| Missing, too long or (setup) too short username or password | 400 | Says which field, and the limit if there is one |
| Wrong username or password | 401 | That username or password isn't right. |
| No login, or one that no longer counts | 401 | Please log in to continue. |
| An account already exists (setup) | 409 | An account already exists. Log in instead. |
| More than 10 attempts in a minute | 429 | Too many attempts. Wait a minute and try again. |
| The accounts file can't be read or saved | 500 | Your account couldn't be read or saved. Check the server log for details. |

**Storage.** A missing `accounts.json` means setup is needed. A file that can't be read or parsed is an error, never "no
account", or a damaged file would let anyone claim the app. It is saved like the settings (§6.2), readable only by the
app's user.

**Login lifetime.** The login is a cookie (`forkcast.session`: HttpOnly, SameSite Strict) that lasts 30 days after the
last visit; it is renewed at most once a day. The keys that protect it are kept in a `keys` folder next to the accounts
file, so a recreated container keeps you logged in. A cookie whose account no longer exists is refused.

**Forgotten password.** Delete `accounts.json` and open or reload the app: setup starts again, the settings are kept and
old logins stop working. It needs access to the server, which already gives control of the app. The commands are in the
[README](../README.md#forgot-your-password).

**Security.** The login is for a home network. **Don't expose the app to the internet.**
- Until the account exists, anyone who can open the app can create it, and can use the saved Mealie connection. Do the
  setup right after installing or updating.
- Plain http hides neither the password nor the cookie from someone listening on the network. Use a VPN or https from
  outside, and a password used nowhere else.
- Browsers send the cookie to every port of the same address, so other services on that server can see it.
- Anyone can use up the 10 attempts and block logging in for a minute. Existing logins keep working.
- Logging out removes the cookie from that browser only; a copy of it keeps working while it is used at least every
  30 days, until the account is deleted.
- The keys are not encrypted; only the app's user can open their folder.

## 7. Tech stack & deployment

**Backend:** ASP.NET Core (.NET). Hosts the API and serves the frontend's static files.
Clean-architecture layout under `src/backend/`, dependencies pointing inward:

| Project | Contains | Depends on |
|---|---|---|
| `Forkcast.Domain` | `Candidate`, the `IRecipeSource` port, and the pure logic: belief model, question picker, query planning, QueryBuilder, Validator, relevance scoring, ranking | nothing |
| `Forkcast.Application` | `Accounts/` (`Account`, `IAccountStore`, `IPasswordHasher`, `AccountService`), `Settings/` (settings types, `ISettingsStore`, `SettingsService` with the token rule) and `Mealie/` (`IMealieClient` and its failures, `MealieRecipeService`: look up, import, tag) | nothing |
| `Forkcast.Infrastructure.Search` | Adapters that produce `Candidate`s: `Web/` (JSON-LD extractor, `ISearchProvider` + SearXNG, `WebRecipeSource`) | Domain |
| `Forkcast.Infrastructure.Settings` | `JsonSettingsStore` | Application, Infrastructure.Files |
| `Forkcast.Infrastructure.Accounts` | `JsonAccountStore`, `AspNetPasswordHasher` | Application, Infrastructure.Files |
| `Forkcast.Infrastructure.Files` | `OwnerOnlyFile`: safe saving of files only the app's user can read | nothing |
| `Forkcast.Infrastructure.Mealie` | `MealieClient` | Application |
| `Forkcast.Api` | Composition root, endpoints, static frontend | all of the above |
| `tests/*.Tests` | One test project per project under test | that project |

The domain only ever sees clean `Candidate`s: HTML, JSON-LD and search engines stay inside Infrastructure.Search.
`ISearchProvider` is an implementation detail of `WebRecipeSource` there, not a domain port.
Infrastructure is split by concern, one `Forkcast.Infrastructure.<Concern>` project each; a database would get its own.
The domain is about recipes and the quiz and knows nothing of accounts, settings or Mealie; those live in Application. The recipe
use cases (next question, get a batch) and the `IRecipeSource` port are still in Domain.

**Frontend:** Vite + React + TypeScript SPA, built as static files.
- Chosen over Next.js (static export would strip its server features anyway) and Angular (more structure than an app this small needs).
- Swipe gestures come from `motion` (maintained, React 19); the card-specific swipe libraries are not.
- No server rendering — the app is a client-side UI calling the .NET API.
- Served from ASP.NET Core `wwwroot` with SPA fallback to `index.html`.
- Same origin as the API → no CORS configuration.
- Look: big type, round plates and the tomato logo on one yellow background from the first question to the picks; the
  settings are blue. **Light only:** there is no dark theme yet. With reduced motion, animations and transitions are
  off.
- The layout follows the width of the app, not of the window (container query, wide from 50rem), since the debug panel
  can take part of the window. The ingredients panel, which covers the page, follows the window.
- The font is Gabarito, two `woff2` files in the repo, so no request goes to a font host. It is under the SIL Open Font
  License, whose text is served with the app (`/fonts/OFL.txt`). Characters it lacks use a system font.
- The menu and the ingredients panel are native `<dialog>` elements, so focus, Escape and blocking the page behind come
  from the browser. They, `:has()` and container queries need a browser from 2023 or newer.

**Containers (docker compose):**

```
┌─────────────────────────────┐      ┌──────────────────┐
│ app (managed)               │ HTTP │ searxng          │
│  ASP.NET Core               │─────►│ (non-managed,    │
│   ├─ /api/*                 │      │  swappable)      │
│   └─ static frontend        │      └──────────────────┘
│                             │ HTTP ┌──────────────────┐
│  /data (settings, account)  │─────►│ Mealie (user's   │
└─────────────────────────────┘      │ own, optional)   │
                                     └──────────────────┘
```

- **app**: single container, single process. Multi-stage Dockerfile:
  1. `node` stage — install deps, build static frontend.
  2. `dotnet/sdk` stage — `dotnet publish`.
  3. `dotnet/aspnet` runtime stage — copy published backend + frontend build output into `wwwroot`.
- The app runs as a non-root user. The settings, the account and the cookie keys are in `/data`, a named volume that user
  owns, so settings and logins survive a recreated container.
- Mealie imports recipes from their source sites itself (§6.2), so it needs internet access of its own.
- A Mealie running in Docker on the same host can be reached over a shared network, with plain http and its service name
  as the URL (`http://mealie:9000`). Join Forkcast to Mealie's network in a `docker-compose.override.yml`, keeping
  `default` so it still reaches searxng. `mealie_default` stands for the network's real name (`docker network ls`):

  ```yaml
  services:
    forkcast:
      networks:
        - default
        - mealie

  networks:
    mealie:
      external: true
      name: mealie_default
  ```
- **searxng**: separate, unmanaged container, reached only via `ISearchProvider` and a configurable base URL, so it can be replaced by another search backend without touching the app.
  - JSON output must be enabled in SearXNG `settings.yml` (`search.formats` includes `json`); it's off by default.
  - Upstream engines may rate-limit or CAPTCHA the instance — expect occasional failed searches and report them to the user (§5.2).

## 8. Configuration

- `CatalogPath`: the catalog directory, relative to the built app's directory. Default `catalog`, where the build copies the
  repo's `catalog/` to. It holds the dimensions (`anyPrior`, `alwaysAsk`, `matchIngredients`, `queryPosition`, `dropOrder`),
  their options (terms, priors, traits, `notFor`) and option groups, and the trait questions; see [catalog/README.md](../catalog/README.md)
- User settings (diet, base search terms, Mealie connection) are not configuration: they are changed in the app (§6.2)
- `Settings:Path`: the settings file. Default `data/settings.json` under the content root; `/data/settings.json` in the
  Docker image
- `Accounts:Path`: the accounts file. Default `data/accounts.json` under the content root; `/data/accounts.json` in the
  Docker image. The cookie keys go in a `keys` folder next to it (§6.3)
- Quiz tuning (`Quiz:*`): `MaxQuestions`, `MaxTraitQuestions`, `QuestionsAfterYes`, `ShortlistSize`, `MaxShortlistSize`, `MaxQueriesPerOption`, `LikedQueries`, `MinGain`, `AnswerNoise`, `OptionYesBoost`, `OptionNoNoise`, `QuestionSpread`,
  `MinTerms`, `QueriesPerBatch`, `PlanSharpness`, `IngredientBoost`, `LikeFactor`, `SkipFactor`
- SearXNG base URL, page budget, concurrency, timeouts and page size limit (`Search:*`)
- `DebugMode`: adds a `debug` trace (per-dimension beliefs and shortlist mass, question scores, planned queries, every recipe
  found with its relevance score, matched options and why it was kept or dropped) to `/api/quiz/next` and `/api/batch`,
  shown in a side panel. Off by default, on in Development; `docker-compose.yml` sets it from `FORKCAST_DEBUG`.
- Selection (`Selection:*`): `BatchSize`, `MinResults` (minimum before fallbacks), `MaxCardsPerQuery`, `MaxCardsPerOption`, `VarietyTolerance`; the quick-time threshold is `maxMinutes` in the catalog

## 9. Open questions

- Trait list and trait values: draft them once (an LLM may help offline), then tune by playing.
  Check that every trait question splits the options roughly in half; a trait almost everything has is a wasted question.
- Default `Quiz:*` values, especially `QuestionsAfterYes` (higher finds more of what you like but asks more).
- Is a no to a broad group too strong, since it also hides the one thing in it you like?
- The best-scoring combination is always searched first, even when it includes something without a yes. Is that wanted?
- `goesWith` only keeps odd format and cuisine pairs apart. Odd pairs with a main ("mussels jamaican slaw") are still
  possible: extend it to mains if they lead to bad cards.
- Words with two meanings ("rice" in "rice noodles") can match the wrong option in the relevance score; fix the option's `terms` if it shows up.
- PWA / mobile-friendliness level.
- Persist likes/history across sessions?

## 10. Future ideas (not planned yet)

- Self-hosting README: `docker compose` instructions, the config reference (§8), SearXNG notes (JSON format, upstream rate limits).
- Mealie as a second `IRecipeSource`, using the same connection: search the user's instance via its API, map recipes
  onto `Candidate` with URLs pointing into Mealie, and mark their source so they can rank ahead of web results.
- Using Mealie tags as a taxonomy source.
- Structured recipe APIs (e.g. TheMealDB) as additional sources.
- Context priors: time of day, season, weekday shift option priors before any question (soup on winter evenings).
- "This or that" picture questions: two photos, tap one; each photo stands for a set of trait values.
- Swipe-only mode: no questions, a deliberately varied first deck, learn only from swipes.
- Light memory in `localStorage`: liked options across sessions shift future priors; avoid repeats.
- Pinned answers ("always quick on weekdays") that the quiz never asks again.
- Prefetching next batch while swiping; caching scraped cards.
- Pantry integration (Grocy/Mealie).
- Optional LLM layer for free-text "I feel like…" input, producing trait answers only.
