# What To Cook — Design Doc

> Status: draft v0 · Scope: first working version, built for personal use

## 1. Problem

Recipe apps are repositories: they help you *store* or *search* recipes, but not *decide* what to cook. This app answers "what do I feel like eating right now?" by asking a few quick questions, fetching matching recipes from the web, and letting the user swipe through a short list. The user then follows a link to the source site to cook.

## 2. Goals / Non-goals

**Goals (v0)**
- Fast decision flow: a handful of taps → a short list of real recipes.
- No LLM anywhere in the pipeline.
- No hand-curated dish catalog; questions map directly to search terms.
- Link out to source sites; don't store or re-render full recipes.

**Non-goals (v0)**
- Mealie integration (planned for later, §10).
- Pantry / inventory tracking.
- Ingredient normalization beyond simple substring matching.
- Persisted history, learning from swipes, accounts, multi-user.
- Performance work (caching, prefetching) — revisit when it actually hurts.

## 3. User flow

```
[Questions] → [Fetch] → [Swipe] → [Results]
                 ↑                    │
                 ├── "More like this" ┘  (same answers, exclude seen)
[Questions] ←────── "Start over"
```

1. **Questions** — fixed set of quick, tappable questions. Every question has an "I'm not sure" option. Optional free-text **positive** and **negative** ingredient lists at the end (both skippable).
2. **Fetch** — build queries from answers, query sources, validate, produce cards. Shows a loading state.
3. **Swipe** — batch of ~8–10 cards. Card = image, title, total time, source. Right = like, left = skip.
4. **Results** — liked cards as a list; each opens the source URL.
   - **More like this**: rerun fetch with the same answers, excluding already-seen URLs.
   - **Start over**: return to Questions.
   - **Edge case**: a batch with zero likes skips the empty Results screen and offers *More* / *Start over* directly.

## 4. Questions

Core principle: **every answer must be a usable search word.** Mood-style questions ("comforting?") are avoided because they search poorly. Mood enters indirectly through concrete dimensions.

Draft set (expected to change after real use):

| Question | Example answers → search terms |
|---|---|
| Format | soup, pasta, rice dish, salad, stew, bake, sandwich/wrap |
| Cuisine | italian, mexican, indian, asian, … |
| Main | tofu, chickpeas, lentils, beans, mushrooms, potatoes, cauliflower, eggplant |
| Time | quick (→ "quick" / "30 minute") |

Every question also has "I'm not sure". Mains are limited to vegan ingredients for now: the initial audience is vegan, but that is a config choice, not a hard design constraint.

Optional: a "light vs heavy" question backed by a tiny static mapping to formats (e.g. light → salad, soup; heavy → stew, bake). Kept as config, not a catalog.

Answer → term mapping lives in a single config file so questions can be iterated without code changes.

- File order = display order. `queryPosition` sets word order in the query; `dropOrder` sets the fallback ladder (lowest dropped first).
- An option's first term is used by default; further terms are alternatives for variety.
- "I'm not sure" is implicit: the question is missing or null in the answers. The label is fixed in the frontend, not configured.
  Unknown question or option ids also count as "I'm not sure", so a stale client keeps working.
- `baseTerms` (currently `vegan`) start every query and are never dropped by variants or fallbacks. Empty list = no focus.
  They bias the search but don't guarantee vegan results, and must not count as a relevance match in the Validator.
- `maxMinutes` on an option makes it a time limit; its terms then don't count for relevance.
- **Surprise me:** with no answers and no positive ingredients, `AnswerResolver` picks random options for the two questions with
  the highest `dropOrder` (currently main + format), skipping options that match a negative ingredient. The UI must tell
  the user which choices were random. "More like this" resends the picks, so they stay the same within a session.

## 5. Fetch pipeline

```
answers ──► QueryBuilder ──► [query, query, ...]
                                   │
                               WebSource
                                   │
                              candidates
                                   │
                               Validator
                                   │
                          rank + dedupe + take N
                                   │
                                 cards
```

### 5.1 QueryBuilder
- Combines the answers other than "I'm not sure" + optional positive ingredient(s) into a short query, e.g. `vegan quick lentils indian stew recipe`.
- Keep queries short: answers + at most 1–2 positive ingredients. Negative ingredients are **never** put in the query; they're filtered in validation.
- **Variety:** generate several queries per round by varying one dimension at a time (e.g. drop a term, or swap in a different positive ingredient).
- **Fallback ladder:** if the variants together yield fewer than `Selection:MinResults` valid results, drop the least important term and retry. Proposed order: time → cuisine → format → main. (Order is an open question.)

### 5.2 Source interface
All sources implement the same contract:

```
search(queries, excluded_urls) -> list[Candidate]

Candidate:
  title: str
  url: str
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
Cheap checks that make results make sense. A candidate must pass all applicable checks:

1. **Has schema.org `Recipe` data** (web only). No markup → reject. Filters out listicles, forums, SEO pages.
2. **Relevance:** title fuzzy-matches at least one key query term, or `recipeCuisine` / `recipeCategory` / `keywords` contain it. Key terms are all terms of the selected options plus the wanted ingredients, without `baseTerms` and time terms; a wanted ingredient may also match `ingredients`. Matching ignores case, accents and plurals and allows word prefixes ("stew" matches "stewed"). No key terms → allow.
3. **Time:** if `total_time` is present and the user asked for quick, it must not exceed the option's `maxMinutes`. Missing time → allow.
4. **Negative ingredients:** reject if any negative term substring-matches the title or `ingredients`. Missing ingredients → check the title only (and accept the risk). This is a *preference* filter, not an allergy-safety guarantee — the UI should not imply otherwise.
5. **Dedupe** (after ranking, so the best-ranked copy wins) by URL (ignoring scheme, `www.`, fragment, trailing slash, `utm_*`) and normalized title; exclude URLs already seen this session.

### 5.4 Ranking
- v0: candidates matching more positive ingredients first, then search order.
- Take first N (~8–10) for the swipe batch.

## 6. State

v0 is session-only, in the browser's memory (the server is stateless):
- Current answers
- Seen URLs
- Liked cards

No persistence. (Whether to persist history/likes is an open question; it would enable "learning" later.)

## 7. Tech stack & deployment

**Backend:** ASP.NET Core (.NET). Hosts the API and serves the frontend's static files.
Clean-architecture layout under `src/backend/`, dependencies pointing inward:

| Project | Contains | Depends on |
|---|---|---|
| `Forkcast.Domain` | `Candidate`, the `IRecipeSource` port, and the pure logic: QueryBuilder, Validator, ranking | nothing |
| `Forkcast.Infrastructure.Search` | Adapters that produce `Candidate`s: `Web/` (JSON-LD extractor, `ISearchProvider` + SearXNG, `WebRecipeSource`) | Domain |
| `Forkcast.Api` | Composition root, endpoints, static frontend | Domain, Infrastructure.Search |
| `tests/*.Tests` | One test project per project under test | that project |

The domain only ever sees clean `Candidate`s: HTML, JSON-LD and search engines stay inside Infrastructure.Search.
`ISearchProvider` is an implementation detail of `WebRecipeSource` there, not a domain port.
Infrastructure is split by concern, one `Forkcast.Infrastructure.<Concern>` project each; a database would get its own.
No separate Application project yet; the only use case (get a batch) lives in Domain until there are more.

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

- Question definitions and answer → term mappings
- SearXNG base URL, page budget, concurrency, timeouts and page size limit (`Search:*`); `DebugEndpoints`
- Batch size (`Selection:BatchSize`), minimum before fallbacks (`Selection:MinResults`); the quick-time threshold is `maxMinutes` in `questions.json`

## 9. Open questions

- Final question list — validate by tagging a dozen dishes you actually cook and seeing which questions matter.
- Fallback ladder order.
- PWA / mobile-friendliness level.
- Persist likes/history across sessions?

## 10. Future ideas (explicitly out of v0)

- Swipe-based reweighting for "More like this" (rejected formats/cuisines pushed down).
- Personal catalog grown from liked recipes.
- Mealie as a second `IRecipeSource` (config-enabled: URL + API token): search the user's instance via its API, map recipes
  onto `Candidate` with URLs pointing into Mealie, and mark their source so they can rank ahead of web results.
- Using Mealie tags as a taxonomy source.
- Structured recipe APIs (e.g. TheMealDB) as additional sources.
- Prefetching next batch while swiping; caching scraped cards.
- Pantry integration (Grocy/Mealie).
- Smarter quiz, probably with questions stored in a database instead of `questions.json`.
- Optional LLM layer for free-text "I feel like…" input.
