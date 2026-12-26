# Forkcast

- Spec: [docs/DESIGN.md](docs/DESIGN.md) (§ references). Implementation plans: [docs/plans/](docs/plans/), phases in order.

## After finishing a plan
When a plan is done (tests pass), rebuild and restart the stack so the user can check it:

    docker compose up -d --build

Then smoke-test it (`curl -s localhost:8090/api/health`, plus whatever the plan's verify steps need)
and tell the user the URL: http://localhost:8090 (the host port can be changed with `FORKCAST_PORT`).
Don't do this for questions, doc-only edits or work that's still in progress.
When a feature adds a service (as SearXNG did), add it to `docker-compose.yml`.

## Comments

Do not write comments in code unless explicitly requested or to provide shortcuts (e.g. clickable links in docker-compose.yml to directly navigate to services).

## Code structure

- Every class, interface, enum, record and struct gets its own file named after it; no nested types.
- Infrastructure projects are named `Forkcast.Infrastructure.<Concern>`, one per concern
  (e.g. `Forkcast.Infrastructure.Search`; a database would get its own project).

## Errors

- Don't swallow errors. A failure must reach the API as a failure status code (ProblemDetails with a user-facing
  `detail`, no internals) and the user as a snackbar message. Catch only to add context or clean up, then rethrow.
- Expected outcomes for one item among many (e.g. one recipe page returning 403) may be logged and skipped.

## Tests

- Every test has `// Arrange`, `// Act` and `// Assert` blocks, each marked with that comment
  (an explicit exception to the comment rule above). Keep a block even when it's one line.
- Test names follow `<MethodName>_<ShortInputDescription>_<ExpectedBehavior>`, PascalCase within each part,
  e.g. `Extract_RecipeWithoutName_ReturnsNull`.
- Test projects live in `src/backend/tests/`.
- Tests don't depend on the contents of `catalog/`: they build their own catalog.
