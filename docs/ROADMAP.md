# Roadmap — v0 feature breakdown

Each feature is self-contained and verifiable on its own, building only on earlier ones.
Section numbers (§) refer to [DESIGN.md](DESIGN.md).

## 0. Scaffolding & pipelines — done
Backend + frontend projects, Dockerfile, `docker-compose.yml` (app only, http://localhost:8090), CI / CD / Release workflows.

## Backend core (pure logic, no network — verified by unit tests)

### 1. Recipe JSON-LD extractor (§5.2 WebSource) — done
HTML string → `Candidate?`. AngleSharp for `<script type="application/ld+json">`, System.Text.Json for parsing.
- Adds `Forkcast.Domain` (`Candidate`, `IRecipeSource`), `Forkcast.Infrastructure.Search` (`Web/JsonLdRecipeExtractor`),
  and `tests/Forkcast.Infrastructure.Search.Tests` (xUnit), plus a `dotnet test` step in CI. Layout: DESIGN §7.
- **Verify:** unit tests against saved HTML fixtures covering: single object, top-level array, `@graph`,
  `@type` as string vs array, `image` as string / array / `ImageObject`, ISO 8601 durations,
  `totalTime` missing → `prepTime + cookTime`, page without Recipe → null.

### 2. Question config + QueryBuilder (§4, §5.1) — done
Question definitions and answer → term mapping in one config file; `GET /api/questions` exposes them.
QueryBuilder turns answers into several short query variants, plus the fallback ladder.
- Config: `Forkcast.Api/questions.json` (path overridable with `QuestionsFile`), validated at startup.
  Adds `tests/Forkcast.Domain.Tests` and `tests/Forkcast.Api.Tests`.
- **Verify:** unit tests ("I'm not sure" answers dropped, negatives never in queries, ≤2 positive ingredients,
  variety, ladder order); `curl /api/questions`.

### 3. Validator + ranking (§5.3, §5.4) — done
Candidates + answers + seen URLs → filtered, deduped, ranked, top N.
- **Verify:** unit tests for each rule (relevance, quick-time threshold, negative ingredients,
  missing-data-allows, dedupe by URL and normalized title, positive-match-first).

## Backend integration

### 4. SearXNG provider + WebSource (§5.2, §7) — done
`ISearchProvider` (internal to Infrastructure.Search) with a SearXNG implementation; `WebRecipeSource : IRecipeSource` fetches the top K pages and runs the extractor (1).
Adds SearXNG to `docker-compose.yml` (JSON format enabled in `searxng/settings.yml`, UI on http://localhost:8091).
`GET /api/debug/search?q=` runs one query; only mapped when `DebugEndpoints=true` (set in compose).
- **Verify:** `docker compose up`, then a debug endpoint or integration test returns real Candidates
  for a query; a dead SearXNG returns 503 with a message; a search without matches returns an empty list.

### 5. Batch endpoint — the full fetch pipeline (§5) — done
`POST /api/batch` with answers + seen URLs → cards. Wires 2 → 4 → 3, including fallback retries.
Runs `AnswerResolver` first and returns the random picks with the cards (surprise me, §4).
- **Decided:** the server is stateless; the client holds the session (answers, seen URLs, likes). A database may come later.
- **Verify:** curl against the compose stack returns ~8–10 sensible cards; resending with those URLs
  as seen returns different ones. **Good point to start validating the question list (§9).**

## Frontend

### 6. Questions screen (§3.1) — done
Renders from `/api/questions`, every question has "I'm not sure", optional positive / negative ingredient lists.
Adds the Vite dev proxy for `/api`. Replaces the Vite demo page.
- **Verify:** in the browser — all questions tappable, the collected answers have the shape `/api/batch` expects.

### 7. Fetch + Swipe (§3.2, §3.3) — done
Loading state, call `/api/batch`, swipe deck built on `motion` drag gestures (the React swipe-card libraries don't support React 19).
Card = image, title, total time, source.
If the batch has random picks, show them (e.g. "We picked for you: Lentils, Stew") and keep them as the session's answers.
- **Verify:** end to end in the browser on desktop and phone width; swipe left/right with touch and mouse.

### 8. Results + loop (§3.4) — done
Liked list linking out to the source, "More like this" (excludes seen), "Start over", zero-likes edge case.
- **Verify:** play through a full session: several "More" rounds with no repeats, then start over.

## Wrap-up

### 9. Self-hosting docs
README with `docker compose` instructions, the full config reference (§8), and SearXNG notes
(JSON format, upstream rate limits).
- **Verify:** a fresh clone → running app by following only the README.

## After v0

### Mealie source (§10)
Config-enabled; maps Mealie recipes onto `Candidate`, ranked first (needs a source marker on `Candidate`).
- **Verify:** against a real Mealie instance; with Mealie disabled or unreachable, web results still work.

## Order & parallelism
1, 2, 3 are independent of each other. 6 can start any time after 2 (it only needs `/api/questions`).
7 needs 5. Mealie slots in any time after 5.
