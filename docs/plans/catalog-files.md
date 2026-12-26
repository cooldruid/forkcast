# Plan: split the catalog into files

- **Status:** approved (2026-12-26)
- **Branch:** `dev/catalog-files`, off `main`

## Summary

`questions.json` becomes a `catalog/` directory at the top of the repo, with small files that are easy to read and change on
GitHub. The app still loads everything into memory at startup. The options and the quiz rules stay the same.

**Out of scope:** new options, diets, group questions, a database.

## Layout

```
catalog/
  README.md          how to add an option, and what each field means
  dimensions.json    format, cuisine, main, time: how each is asked and searched
  traits.json        "Something warm?", "Creamy?" and the other mood questions
  format.json
  cuisine.json
  time.json
  main/
    legumes.json     chickpeas, lentils, beans
    soy.json         tofu
    vegetables.json  mushrooms, potatoes, cauliflower, eggplant
```

An options file is a plain list:

```json
[
  {
    "id": "lentils",
    "label": "Lentils",
    "text": "Lentils?",
    "terms": ["lentils"],
    "traits": { "creamy": 0.5, "comfort": 0.8 }
  }
]
```

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | `catalog/` sits at the repo root | It is content, not code, and the first place a visitor looks |
| 2 | A dimension's options come from `<id>.json`, or from every file in `<id>/` | One rule. A dimension that grows too big moves into a directory |
| 3 | The file names in `main/` are the future groups, but nothing uses them yet | Group questions are their own plan |
| 4 | Files load in name order | The same seed must give the same quiz on every computer |
| 5 | One field per line; short lists stay on one line | A changed option is a small, readable diff |
| 6 | Any mistake stops the app at startup and names the file | As today, but "which file" now matters |
| 7 | A file that belongs to no dimension is a mistake too | Otherwise a typo such as `mian/` or `grains.jsn` would silently drop its options. Only `catalog/README.md` is allowed, so the build copies every other file for the app to check. Hidden files, whose names start with a dot such as `.DS_Store`, are skipped |
| 8 | No new packages | |

## Steps

Backend tests: `dotnet test` in `src/backend`.

### Phase 1: load from a directory (Api) ✓

**Files:** new `catalog/`; `Forkcast.Api/questions.json` (deleted), `Questions/QuestionCatalogLoader.cs`, `Program.cs`,
`Forkcast.Api.csproj`; `Dockerfile`; tests in `Forkcast.Api.Tests` and `Forkcast.Domain.Tests`.

```csharp
private static IEnumerable<string> GetOptionFiles(string directory, string dimensionId)
{
    var file = Path.Combine(directory, $"{dimensionId}.json");
    var folder = Path.Combine(directory, dimensionId);

    return Directory.Exists(folder)
        ? Directory.EnumerateFiles(folder, "*.json").Order(StringComparer.Ordinal)
        : [file];
}
```

A dimension with both a file and a folder is an error. The project copies the files next to the built app:

```xml
<Content Include="..\..\..\catalog\**\*" Exclude="..\..\..\catalog\README.md;..\..\..\catalog\**\.*"
         LinkBase="catalog" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
```

So the app reads them from its own directory (`AppContext.BaseDirectory`), and the `QuestionsFile` setting becomes
`CatalogPath`. The Docker build mirrors the repo layout, so that the relative path also works there.

**Tests:** `QuestionCatalogLoaderTests`, on temporary directories: one file, a folder, both, neither, an unknown file, a
typo in a field, a duplicate id across two files, a wrong file ending, a hidden file, an option with a blank id or label. Each error names the file or the id. The shipped catalog has the same 26
options as `questions.json` had, with the same values. Phase 3 removes that last test.
**Spillover:** the `QueryPlannerTests` that use the real catalog read `questions.json` directly. They move to
`Forkcast.Api.Tests`, which can use the loader.
**Done when:** all tests pass, and the Docker image starts and asks a question.

### Phase 2: docs and rebuild · checkpoint ✓

Write `catalog/README.md`, and update DESIGN.md §8 and its other mentions of `questions.json`. Then
`docker compose up -d --build` and the health check. Older plans keep the old name, as a record.

### Phase 3: tests with their own catalogs · checkpoint

The user's rule: tests don't care about the actual file contents, they use their own mocks. So the catalog can change
without a test changing.

**Files:** `Forkcast.Api.Tests` (`ApiFactory.cs`, `Questions/ShippedCatalogTests.cs` deleted, `Queries/QueryPlannerTests.cs`),
`Forkcast.Domain.Tests/Queries/QueryPlannerTests.cs`, `Questions/QuestionCatalogLoader.cs`, `catalog/README.md`,
`docs/quiz-algorithm.html`, `CLAUDE.md`.

- No test reads `catalog/`. The planner test moves back to `Forkcast.Domain.Tests` with a catalog built in code.
  `ApiFactory` writes a small catalog to its temporary directory and points `CatalogPath` at it:

```csharp
protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
    .UseSetting("Settings:Path", SettingsPath)
    .UseSetting("CatalogPath", CatalogPath);
```

- An option trait that no trait question asks about, such as `craemy`, stops the app. The error names the file, the option
  and the trait. Every trait in `catalog/` has a question today, so its content doesn't change.
- `catalog/README.md`: adding an option needs no test change, and unknown traits are refused.
- `docs/quiz-algorithm.html`, step 1: the caption says `questions.json`, and the text says "one config file" and "not in this
  file". They describe `catalog/` instead (the snippet quotes several of its files).
- `CLAUDE.md`: the test rule, as one line under Tests.

**Tests:** an unknown trait, in `QuestionCatalogLoaderTests`. Each changed test still checks the same behaviour.
**Done when:** all tests pass, and still pass in a scratch copy where the contents of `catalog/` are changed. Then the
rebuild and the health check.

## Manual testing

- [ ] Browse `catalog/` on GitHub. You can find an ingredient without searching.
- [ ] Play a quiz on http://localhost:8090. It asks the same kind of questions as before.
- [ ] Break a file on purpose, such as a missing comma. The app doesn't start and names the file.

## Concerns

- The mains load in a different order (legumes, soy, vegetables), so one particular seed gives a different quiz than before.
  The odds are the same.
- A change to the catalog needs a rebuild, as it does now.

## Nearby improvements

None.
