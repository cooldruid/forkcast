# What To Cook — Design Doc

> Status: v0 prototype done; this revision designs the adaptive quiz (v1) · Built for personal use

## 1. Problem

Recipe apps are repositories: they help you *store* or *search* recipes, but not *decide* what to cook. This app answers "what do I feel like eating right now?" in the style of a guessing game: it asks a few quick yes/no questions, works out what you probably want, turns that into several web searches (cuisines may be mixed), and lets you swipe through the results. The user then follows a link to the source site to cook.

Unlike a guessing game, the end result is **search queries, not a single dish**. And people give a cooking app less attention than a game, so it asks **few** questions, stops as soon as it is reasonably sure, and keeps learning from swipes instead of asking more.

## 2. Goals / Non-goals

**Goals**
- Fast decision flow: about 2–4 one-tap answers → several queries → a short deck of real recipes.
- Adaptive questions: each next question is the one that narrows things down the most.
- "Just show me" at any point, including before the first question.
- Swipes teach the app within the session: "More like this" follows what was liked.
- No LLM anywhere in the pipeline.
- No hand-curated dish catalog; the search space is the combinations of configured options.
- Link out to source sites; don't store or re-render full recipes.

**Non-goals**
- Mealie integration (planned for later, §10).
- Pantry / inventory tracking.
- Ingredient normalization beyond simple substring matching.
- Persisted history, learning across sessions, accounts, multi-user.
- Performance work (caching, prefetching): revisit when it actually hurts.

## 3. User flow

```
[Quiz] ──► [Fetch] ──► [Swipe] ──► [Results]
  │ ▲         ▲                       │
  │ └─ next   ├──── "More like this" ─┘  (answers + swipe feedback, exclude seen)
  │  question │
  └─ "Just show me" / quiz decides it's sure
[Quiz] ◄──────────── "Start over"
```

1. **Quiz.** One question at a time. Every question is answered **Yes / No / I don't know**, whether it's about a trait
   ("Something warm?") or a single option ("Indian?", "Lentils?"). A "getting warmer" meter shows how sure the app is.
   - **Just show me** is always visible and ends the quiz (with no answers it acts as "surprise me").
   - **Back** undoes the last answer.
   - "Ingredients in mind?" expands the optional free-text **wanted** and **avoided** ingredient fields. Not a question; doesn't count.
   - The quiz ends on its own when it's sure enough or the question budget is spent (§4.4).
2. **Fetch.** Plan several queries from the answers, query sources, validate, produce cards. Shows a loading state.
3. **Swipe.** Batch of ~8–10 cards. Card = image, title, total time, source. Right = like, left = skip.
   Every swipe is recorded as feedback for the options behind the card (§4.5).
4. **Results.** Liked cards as a list; each opens the source URL.
   - **More like this**: plan new queries from the same answers plus all swipe feedback so far, excluding seen URLs.
   - **Start over**: back to the quiz with everything reset.
   - **Edge case**: a batch with zero likes skips the empty results list and offers *More* / *Start over* directly.

There's no "here are your queries" screen: the cards already show what was found, and swipes are the cheaper way to correct course.

## 4. Questions and the belief model

Core principle, kept from v0: **everything that reaches a query is a real search word.** Mood-style questions are allowed
now, but **only as evidence**: they shift probabilities toward concrete options and never put their own words in a query.

### 4.1 Dimensions and hypotheses

- **Dimensions** are the v0 questions: format, cuisine, main, time. Each option has search `terms` (as in v0), a `prior`
  weight (default 1) and `traits` (§4.2).
- A dimension may allow **"any"** (`anyPrior` set): the hypothesis leaves that dimension out of the query.
  E.g. time has one option, "quick", plus "any" with a high prior, so queries are not "quick" unless the user says so.
- A **hypothesis** is one value per dimension (an option or "any"). The hypothesis space is every combination,
  minus those with fewer than `Quiz:MinTerms` non-"any" values among the dimensions that make relevance terms (not time).
  With ~8 options per dimension that is a few thousand hypotheses: small enough to score all of them on every request.
- **Prior** of a hypothesis = product of its values' priors.
- Mixed cuisines fall out naturally: different likely hypotheses differ in cuisine, and each becomes its own query.

### 4.2 Traits and trait questions

- Options carry trait scores in [0, 1], e.g. `soup: { warm: 0.95, light: 0.7 }`, `indian: { spicy: 0.8 }`.
  Options only list the traits they have an opinion on.
- A hypothesis's trait value is the **mean of the values defined by its options**; 0.5 (no opinion) if none defines it.
- A **trait question** asks about one trait: "Something warm?", "In the mood for spicy?", "Eat it with your hands?".
- Trait answers are soft, so one careless tap doesn't rule anything out. With noise ε (`Quiz:AnswerNoise`, 0.1):
  `P(yes | h) = ε + (1 − 2ε) · trait(h)`, `P(no | h) = 1 − P(yes | h)`. **I don't know** changes nothing.

### 4.3 Option questions

- Every option of every dimension can be asked on its own as a yes/no question ("Indian?", "Lentils?", "In a hurry?"),
  with the option's `text` (default: its label plus "?"). This is how ingredients (the `main` options) get asked,
  one at a time, when they score best. The question id is `<dimension>:<option>`.
- A **yes** is soft: hypotheses without the option keep `Quiz:OptionYesNoise` (0.35) of their weight, so other options
  can still show up in queries. A **no** is hard (`Quiz:OptionNoNoise`, 0): it removes every hypothesis with that option,
  and recipes whose title or metadata match the option's terms are rejected (§5.3).
- At most `Quiz:MaxQuestionsPerTopic` (6) questions are asked per dimension, with all trait questions counting as one topic.
- A dimension marked `alwaysAsk` (time) is asked before the quiz ends, even if it would otherwise stop.
- Every question has an `effort` (default 1) for its attention cost; an option question uses its dimension's `effort`.
  Option questions gain more per answer than noisy trait questions, so dimensions are set higher to keep a mix.

### 4.4 Picking the next question and stopping

- Each question is asked at most once.
- For every unasked question, compute the **expected confidence gain**: the expected covered mass (see the stop rule
  below) after the answer, weighted by how likely each answer is, minus the covered mass now. Pick the highest
  `confidence gain / effort`. Ties go to the higher **expected information gain** per effort (the entropy of the
  current distribution minus the expected entropy after the answer), then to config order. Questions whose information
  gain is below `Quiz:MinGain` are not candidates. A question from the same group as the previous answer (the same
  option dimension, or any trait question after a trait question) costs `Quiz:RepeatEffort` (default 2) times its effort,
  so the quiz moves between topics instead of running down one list.
- For variety between sessions, the client sends its session `seed` and the question is drawn at random, weighted by
  score, from the candidates scoring within `Quiz:QuestionSpread` (0.7) of the best. The same seed and answers give the
  same question, so Back is stable. Without a seed the best question is always picked.
- Stop (the quiz is done) when any of these is true:
  - `Quiz:MaxQuestions` answers given (I don't know counts: attention was spent),
  - no question's information gain reaches `Quiz:MinGain`,
  - the algorithm is confident about `Quiz:ConfidentQueries` (default 4) queries: a query is any partial combination
    with at least `Quiz:MinTerms` relevance options (e.g. "indian chickpeas"), its mass is the probability of every
    hypothesis it covers, and the best `ConfidentQueries` of them (picked greedily, so overlap counts once) together
    cover at least `Quiz:StopMass`. Whole hypotheses split their mass over every format and time, so they never
    concentrate enough to stop on.
- The warmer meter shows `progress = min(1, max(answers / MaxQuestions, coveredMass / StopMass))`.

### 4.5 Other evidence

- **Avoided ingredients:** hypotheses with an option whose term matches an avoided ingredient are removed (as v0's random picks did).
- **Wanted ingredients:** hypotheses with an option whose term matches a wanted ingredient are multiplied by
  `Quiz:IngredientBoost`. Wanted ingredients are also added to queries as in v0 (≤2 per query).
- **Swipe feedback:** each card carries the options of the query that found it. For each of those options,
  hypotheses that contain it are multiplied by `Quiz:LikeFactor` (like) or `Quiz:SkipFactor` (skip; milder, because a skip is often about that one recipe).
- If the evidence leaves zero probability (contradictory answers), the API returns 422 with a user-facing message.

### 4.6 Statelessness

The server keeps no session. Every request carries the full evidence (answers, ingredients, feedback) and the server
recomputes the distribution from scratch. That is cheap at this size and keeps the server stateless as in v0.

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
                                    rank + dedupe + take N
                                              │
                                            cards (tagged with options)
```

### 5.1 Query planning
- The **most likely hypothesis** is always the first query, so the batch reflects what was answered yes.
- **Sample** the other `Quiz:QueriesPerBatch - 1` distinct hypotheses (default 6 queries in total) from the distribution,
  weighted, without replacement. The weights are raised to `Quiz:PlanSharpness` (default 0.5) first, so a batch mixes in
  less likely cuisines and mains. Queries are ordered by weight.
  Searches are cheap, so several queries per batch is fine. The RNG is seeded from a client-sent `seed` and `round`, so a
  request is reproducible while each "More like this" round explores new hypotheses.
  With no answers this is v0's "surprise me": varied random combinations.
- Each sampled hypothesis becomes a **planned query**: its selections (non-"any" options) plus the user's ingredients,
  turned into text by the v0 QueryBuilder (first variant only), e.g. `vegan quick lentils indian stew recipe`.
  Identical query texts are merged.
- Negative ingredients are **never** put in the query; they're filtered in validation.
- **Fallback ladder:** if all planned queries together yield fewer than `Selection:MinResults` valid results, run the v0
  fallbacks (drop the least important term, in `dropOrder`) for the **most likely** hypothesis.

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
- Search via `ISearchProvider` (v0 implementation: SearXNG JSON API) → URLs not seen yet. Results of all queries are interleaved, deduplicated and capped at `Search:MaxPages`.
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
2. **Relevance:** title fuzzy-matches at least one key query term, or `recipeCuisine` / `recipeCategory` / `keywords` contain it. Key terms are all terms of the query's selected options plus the wanted ingredients, without `baseTerms` and time terms; a wanted ingredient may also match `ingredients`. Matching ignores case, accents and plurals and allows word prefixes ("stew" matches "stewed"). No key terms → allow.
3. **Time:** if `total_time` is present and the query's hypothesis is quick, it must not exceed the option's `maxMinutes`. Missing time → allow.
4. **Rejected options:** reject if the title, `recipeCuisine`, `recipeCategory` or `keywords` match any term of an option answered no (time options excluded), so an option lists its synonyms ("chowder", "ramen" for soup).
5. **Negative ingredients:** reject if any negative term substring-matches the title or `ingredients`. Missing ingredients → check the title only (and accept the risk). This is a *preference* filter, not an allergy-safety guarantee — the UI should not imply otherwise.
6. **Dedupe** (after ranking, so the best-ranked copy wins) by URL (ignoring scheme, `www.`, fragment, trailing slash, `utm_*`) and normalized title; exclude URLs already seen this session.

A candidate without a `query` (a future non-web source) is checked against the most likely hypothesis's answers.

### 5.4 Ranking
- Queries take turns by weight: the best candidate of the heaviest query, then the best of the next query, and so on,
  then every query's second candidate. Fallback queries come after every sampled query. Within a query, candidates matching more wanted ingredients come first, then search order.
- Take first N (~8–10) for the swipe batch.
- Each card carries the selections of its query, which the client sends back as swipe feedback (§4.5).

## 6. State

Session-only, in the browser's memory (the server is stateless):
- Quiz answers (in order, so Back can undo), wanted / avoided ingredients
- Session `seed` (random per session) and `round` (batches fetched so far)
- Swipe feedback (card selections + liked)
- Seen URLs, liked cards

No persistence. (Whether to persist history/likes is an open question; it would enable learning across sessions.)

## 7. Tech stack & deployment

**Backend:** ASP.NET Core (.NET). Hosts the API and serves the frontend's static files.
Clean-architecture layout under `src/backend/`, dependencies pointing inward:

| Project | Contains | Depends on |
|---|---|---|
| `Forkcast.Domain` | `Candidate`, the `IRecipeSource` port, and the pure logic: belief model, question picker, query planning, QueryBuilder, Validator, ranking | nothing |
| `Forkcast.Infrastructure.Search` | Adapters that produce `Candidate`s: `Web/` (JSON-LD extractor, `ISearchProvider` + SearXNG, `WebRecipeSource`) | Domain |
| `Forkcast.Api` | Composition root, endpoints, static frontend | Domain, Infrastructure.Search |
| `tests/*.Tests` | One test project per project under test | that project |

The domain only ever sees clean `Candidate`s: HTML, JSON-LD and search engines stay inside Infrastructure.Search.
`ISearchProvider` is an implementation detail of `WebRecipeSource` there, not a domain port.
Infrastructure is split by concern, one `Forkcast.Infrastructure.<Concern>` project each; a database would get its own.
No separate Application project yet; the use cases (next question, get a batch) live in Domain until there are more.

**Frontend:** Vite + React + TypeScript SPA, built as static files.
- Chosen over Next.js (static export would strip its server features anyway) and Angular (more structure than a four-screen app needs).
- Swipe gestures come from `motion` (maintained, React 19); the card-specific swipe libraries are not.
- No server rendering — the app is a client-side UI calling the .NET API.
- Served from ASP.NET Core `wwwroot` with SPA fallback to `index.html`.
- Same origin as the API → no CORS configuration.

**Containers (docker compose):**

```
┌─────────────────────────────┐      ┌──────────────────┐
│ app (managed)               │ HTTP │ searxng          │
│  ASP.NET Core               │─────►│ (non-managed,    │
│   ├─ /api/*                 │      │  swappable)      │
│   └─ static frontend        │      └──────────────────┘
└─────────────────────────────┘
```

- **app**: single container, single process. Multi-stage Dockerfile:
  1. `node` stage — install deps, build static frontend.
  2. `dotnet/sdk` stage — `dotnet publish`.
  3. `dotnet/aspnet` runtime stage — copy published backend + frontend build output into `wwwroot`.
- **searxng**: separate, unmanaged container, reached only via `ISearchProvider` and a configurable base URL, so it can be replaced by another search backend without touching the app.
  - JSON output must be enabled in SearXNG `settings.yml` (`search.formats` includes `json`); it's off by default.
  - Upstream engines may rate-limit or CAPTCHA the instance — expect occasional failed searches and report them to the user (§5.2).

## 8. Configuration

- `questions.json`: dimensions (options, terms, priors, traits, `anyPrior`, `effort`), trait questions, `baseTerms`
- Quiz tuning (`Quiz:*`): `MaxQuestions`, `MinGain`, `StopMass`, `ConfidentQueries`, `AnswerNoise`, `OptionYesNoise`, `OptionNoNoise`, `MaxQuestionsPerTopic`, `RepeatEffort`, `PlanSharpness`,
  `MinTerms`, `QueriesPerBatch`, `IngredientBoost`, `LikeFactor`, `SkipFactor`
- SearXNG base URL, page budget, concurrency, timeouts and page size limit (`Search:*`)
- `DebugMode`: adds a `debug` trace (belief, question scores, planned queries, every recipe found and why it was kept
  or dropped) to `/api/quiz/next` and `/api/batch`, shown in a side panel. On in `docker-compose.yml` and Development.
- Batch size (`Selection:BatchSize`), minimum before fallbacks (`Selection:MinResults`); the quick-time threshold is `maxMinutes` in `questions.json`

## 9. Open questions

- Trait list and trait values: draft them once (an LLM may help offline), then tune by playing.
  Check that every trait question splits the options roughly in half; a trait almost everything has is a wasted question.
- Default `Quiz:*` values, especially `MaxQuestions` (3 or 4?) and `StopMass`.
- Odd combinations ("italian cauliflower sandwich") may search badly: add a small incompatible-pairs list or prior penalty if they show up often.
- PWA / mobile-friendliness level.
- Persist likes/history across sessions?

## 10. Future ideas (not planned yet)

- Self-hosting README: `docker compose` instructions, the config reference (§8), SearXNG notes (JSON format, upstream rate limits).
- Mealie as a second `IRecipeSource` (config-enabled: URL + API token): search the user's instance via its API, map recipes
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
