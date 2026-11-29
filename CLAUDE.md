# Forkcast

- Plan: [docs/ROADMAP.md](docs/ROADMAP.md) (feature order), [docs/DESIGN.md](docs/DESIGN.md) (§ references).

## After finishing a roadmap feature
When a feature is done (tests pass), rebuild and restart the stack so the user can check it:

    docker compose up -d --build

Then smoke-test it (`curl -s localhost:8090/api/health`, plus whatever the feature's **Verify** line needs)
and tell the user the URL: http://localhost:8090 (the host port can be changed with `FORKCAST_PORT`).
Don't do this for questions, doc-only edits or work that's still in progress.
When a feature adds a service (e.g. SearXNG in step 4), add it to `docker-compose.yml`.
