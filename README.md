# forkcast

Don't know what to cook? Answer a few quick questions, swipe through real recipes from the web and keep the ones you like.

## Run it with Docker

You need [Docker](https://docs.docker.com/get-docker/) with Compose 2.23.1 or newer, on a 64-bit Intel or AMD machine. You
don't need this repository.

1. Create an empty folder with a file called `docker-compose.yml`:

   ```yaml
   services:
     forkcast:
       image: cooldruid12/forkcast:edge
       environment:
         Search__BaseUrl: http://searxng:8080/
       volumes:
         - forkcast-data:/data
       ports:
         - "8090:8080"
       depends_on:
         - searxng
       restart: unless-stopped

     searxng:
       image: searxng/searxng:2026.12.1-21ec6283b
       environment:
         SEARXNG_SECRET: change-me
       configs:
         - source: searxng
           target: /etc/searxng/settings.yml
       restart: unless-stopped

   volumes:
     forkcast-data:

   configs:
     searxng:
       content: |
         use_default_settings: true
         server:
           limiter: false
         search:
           formats: [html, json]
         engines:
           - name: yahoo
             disabled: false
           - name: mwmbl
             disabled: false
   ```

2. Replace `change-me` with a random text of your own, for example from `openssl rand -hex 32`.
3. Run `docker compose up -d` in that folder, open <http://localhost:8090> and create your account right away. The first
   person to open the app creates the one account the household shares.

This starts two containers: Forkcast itself, and [SearXNG](https://docs.searxng.org/), the search engine it uses to find
recipes.

| Task | Command |
|---|---|
| Update | `docker compose pull && docker compose up -d` |
| See the logs | `docker compose logs -f forkcast` |
| Stop | `docker compose down` |

The `edge` image is the latest version of the `main` branch. To stay on one version, use a `sha-…` tag from
[Docker Hub](https://hub.docker.com/r/cooldruid12/forkcast/tags).

Your settings and account are kept in a Docker volume. `docker compose down -v` deletes them.

## Settings

Your diet, words to add to every search and the connection to [Mealie](https://mealie.io/) are set in the app itself. If
Mealie runs in Docker on the same machine, see
[how to connect the two](docs/DESIGN.md#7-tech-stack--deployment).

To use another port, change `8090` in `docker-compose.yml`. To see how the app picks its questions and searches, add
`DebugMode: "true"` under `environment` of `forkcast`.

## Build it from the source

Clone this repository and run `docker compose up -d --build` in it. For debug mode, run it with `FORKCAST_DEBUG=true` in
front, or put that line in a `.env` file next to `docker-compose.yml`.

## Good to know

- **Keep it private.** Plain http doesn't hide your password from others on the network, so use one you don't use
  elsewhere. Don't put Forkcast on the internet; to reach it from outside your home, use a VPN.
- Recipes come from the web and aren't checked against your diet, and avoided ingredients are only matched by word. Always
  look at the ingredients, and don't rely on Forkcast for allergies.

## Forgot your password?

Run this in the folder with your `docker-compose.yml`, then open or reload the app and create the account again:

```sh
docker compose exec forkcast rm /data/accounts.json
```

Your settings are kept, and old logins stop working. Do it right away, since until then anyone who can open the app can
create the account.

## Change the questions

The options and questions are plain JSON files, explained in [catalog/README.md](catalog/README.md). How the app works is
in [docs/DESIGN.md](docs/DESIGN.md).
