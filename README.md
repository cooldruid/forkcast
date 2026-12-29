# forkcast

Don't know what to cook? Answer a few quick questions, swipe through real recipes from the web and keep the ones you like.

## Run it with Docker

You need [Docker](https://docs.docker.com/get-docker/) with Compose.

```sh
git clone https://github.com/cooldruid/forkcast.git
cd forkcast
docker compose up -d --build
```

Then open <http://localhost:8090>. The first build takes a few minutes.

This starts two containers: Forkcast itself, and [SearXNG](https://docs.searxng.org/), the search engine it uses to find
recipes.

| Task | Command |
|---|---|
| Update | `git pull && docker compose up -d --build` |
| See the logs | `docker compose logs -f forkcast` |
| Stop | `docker compose down` |

Your settings are kept in a Docker volume. `docker compose down -v` deletes them.

## Configuration

Optional. Put these in a `.env` file next to `docker-compose.yml`:

| Variable | Default | What it does |
|---|---|---|
| `FORKCAST_PORT` | `8090` | The port of the app |
| `SEARXNG_PORT` | `8091` | The port of SearXNG, only reachable from the same computer |
| `SEARXNG_SECRET` | a fixed value | SearXNG's secret key. Set your own, for example with `openssl rand -hex 32` |

To hide the debug panel, set `DebugMode` to `"false"` in `docker-compose.yml`.

Your diet, words to add to every search and the connection to [Mealie](https://mealie.io/) are set in the app's own
settings. If Mealie runs in Docker on the same machine, see
[how to connect the two](docs/DESIGN.md#7-tech-stack--deployment).

## Good to know

- **There is no login.** Anyone who can open the app can use it and change its settings, so keep it on your home network.
- Recipes come from the web and aren't checked against your diet, and avoided ingredients are only matched by word. Always
  look at the ingredients, and don't rely on Forkcast for allergies.

## Change the questions

The options and questions are plain JSON files, explained in [catalog/README.md](catalog/README.md). How the app works is
in [docs/DESIGN.md](docs/DESIGN.md).
