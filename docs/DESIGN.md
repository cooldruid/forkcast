# What To Cook — Design Doc

> Status: draft v0 · Scope: first working version, built for personal use

## 1. Problem

Recipe apps are repositories: they help you *store* or *search* recipes, but not *decide* what to cook. This app answers "what do I feel like eating right now?" by asking a few quick questions, fetching matching recipes from the web (and optionally Mealie), and letting the user swipe through a short list. The user then follows a link to the source site to cook.

## 2. Goals / Non-goals

**Goals (v0)**
- Fast decision flow: a handful of taps → a short list of real recipes.
- No LLM anywhere in the pipeline.
- No hand-curated dish catalog; questions map directly to search terms.
- Link out to source sites; don't store or re-render full recipes.
- Optional Mealie integration as an additional source.

**Non-goals (v0)**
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

1. **Questions** — fixed set of quick, tappable questions. Every question has a "don't care" option. Optional free-text **positive** and **negative** ingredient lists at the end (both skippable).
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
| Format | soup, pasta, rice dish, salad, stew, bake, sandwich/wrap, don't care |
| Cuisine | italian, mexican, indian, asian, … , don't care |
| Main | chicken, beef, fish, vegetarian, eggs, … , don't care |
| Time | quick (→ "quick" / "30 minute"), no limit |

Optional: a "light vs heavy" question backed by a tiny static mapping to formats (e.g. light → salad, soup; heavy → stew, bake). Kept as config, not a catalog.

Answer → term mapping lives in a single config file so questions can be iterated without code changes.

## 5. Fetch pipeline

```
answers ──► QueryBuilder ──► [query, query, ...]
                                   │
                    ┌──────────────┴──────────────┐
                    ▼                             ▼
             MealieSource                    WebSource
                    │                             │
                    └──────────► candidates ◄─────┘
                                   │
                               Validator
                                   │
                          dedupe + rank + take N
                                   │
                                 cards
```

### 5.1 QueryBuilder
- Combines the non-"don't care" answers + optional positive ingredient(s) into a short query, e.g. `quick vegetarian indian stew recipe`.
- Keep queries short: answers + at most 1–2 positive ingredients. Negative ingredients are **never** put in the query; they're filtered in validation.
- **Variety:** generate several queries per round by varying one dimension at a time (e.g. drop a term, or swap in a different positive ingredient).
- **Fallback ladder:** if a query yields too few valid results, drop the least important term and retry. Proposed order: time → cuisine → format → main. (Order is an open question.)

### 5.2 Source interface
All sources implement the same contract:

```
search(query, constraints) -> list[Candidate]

Candidate:
  title: str
  url: str
  image_url: str | None
  total_time: duration | None
  ingredients: list[str] | None
  cuisine: list[str] | None      # schema.org recipeCuisine
  category: list[str] | None     # schema.org recipeCategory
  keywords: list[str] | None
  source: "mealie" | "web"
```

**WebSource**
- Search via `ISearchProvider` (v0 implementation: SearXNG JSON API) → top K URLs per query.
- Fetch each page, extract schema.org `Recipe` JSON-LD in .NET — no Python module:
  - Collect `<script type="application/ld+json">` blocks (AngleSharp or similar).
  - Parse with System.Text.Json. Handle all common shapes: single object, top-level array, and `@graph`; `@type` may be a string or an array (`["Recipe"]`).
  - Durations (`totalTime`, `cookTime`, `prepTime`) are ISO 8601 → `XmlConvert.ToTimeSpan`. If `totalTime` is missing, fall back to `prepTime + cookTime`.
  - `image` may be a string, an array, or an `ImageObject`; take the first usable URL.
- Pages without JSON-LD are rejected (see Validator), so site-specific scrapers are unnecessary.

**MealieSource** (optional, config-enabled)
- Query the user's Mealie instance via its API (search by name/tags; check Mealie API docs for exact parameters).
- Map Mealie recipe fields onto `Candidate`. URL points to the recipe in Mealie.

### 5.3 Validator
Cheap checks that make results make sense. A candidate must pass all applicable checks:

1. **Has schema.org `Recipe` data** (web only). No markup → reject. Filters out listicles, forums, SEO pages.
2. **Relevance:** title fuzzy-matches at least one key query term, or `recipeCuisine` / `recipeCategory` / `keywords` contain it.
3. **Time:** if `total_time` is present and the user asked for quick, it must be under the threshold. Missing time → allow.
4. **Negative ingredients:** reject if any negative term substring-matches `ingredients`. Missing ingredients → allow (and accept the risk). This is a *preference* filter, not an allergy-safety guarantee — the UI should not imply otherwise.
5. **Dedupe** by URL and normalized title; exclude URLs already seen this session.

### 5.4 Ranking
- v0: Mealie results first, then web results; within each, positive-ingredient matches first.
- Take first N (~8–10) for the swipe batch.

## 6. State

v0 is session-only (in memory):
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
| `Forkcast.Infrastructure.Search` | Adapters that produce `Candidate`s: `Web/` (JSON-LD extractor, `ISearchProvider` + SearXNG, `WebRecipeSource`) and `Mealie/` | Domain |
| `Forkcast.Api` | Composition root, endpoints, static frontend | Domain, Infrastructure.Search |
| `tests/*.Tests` | One test project per project under test | that project |

The domain only ever sees clean `Candidate`s: HTML, JSON-LD and search engines stay inside Infrastructure.Search.
`ISearchProvider` is an implementation detail of `WebRecipeSource` there, not a domain port.
Infrastructure is split by concern, one `Forkcast.Infrastructure.<Concern>` project each; a database would get its own.
No separate Application project yet; the only use case (get a batch) lives in Domain until there are more.

**Frontend:** Vite + React + TypeScript SPA, built as static files.
- Chosen over Next.js (static export would strip its server features anyway) and Angular (more structure than a four-screen app needs).
- Use an existing React swipe-card library rather than hand-building gestures.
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
          │ HTTP (optional)
          ▼
      Mealie (external, user's existing instance)
```

- **app**: single container, single process. Multi-stage Dockerfile:
  1. `node` stage — install deps, build static frontend.
  2. `dotnet/sdk` stage — `dotnet publish`.
  3. `dotnet/aspnet` runtime stage — copy published backend + frontend build output into `wwwroot`.
- **searxng**: separate, unmanaged container, reached only via `ISearchProvider` and a configurable base URL, so it can be replaced by another search backend without touching the app.
  - JSON output must be enabled in SearXNG `settings.yml` (`search.formats` includes `json`); it's off by default.
  - Upstream engines may rate-limit or CAPTCHA the instance — expect occasional empty/failed searches and handle them gracefully.

## 8. Configuration

- Question definitions and answer → term mappings
- Search provider type + base URL (SearXNG in v0)
- Mealie URL + API token (optional)
- Batch size, top-K per query, quick-time threshold

## 9. Open questions

- Final question list — validate by tagging a dozen dishes you actually cook and seeing which questions matter.
- Fallback ladder order.
- PWA / mobile-friendliness level.
- How Mealie and web results are mixed beyond "Mealie first".
- Persist likes/history across sessions?

## 10. Future ideas (explicitly out of v0)

- Swipe-based reweighting for "More like this" (rejected formats/cuisines pushed down).
- Personal catalog grown from liked recipes.
- Using Mealie tags as a taxonomy source.
- Structured recipe APIs (e.g. TheMealDB) as additional sources.
- Prefetching next batch while swiping; caching scraped cards.
- Pantry integration (Grocy/Mealie).
- Optional LLM layer for free-text "I feel like…" input.
