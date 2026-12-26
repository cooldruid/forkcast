# Catalog

What the quiz can ask about: the options, how each part of a meal is asked and searched, and the mood questions.
The app reads these files at startup.

## Add an option

Add an entry to the list in the file it belongs to, with a comma between entries. For example, in
[main/vegetables.json](main/vegetables.json):

```json
{
  "id": "spinach",
  "label": "Spinach",
  "text": "Spinach?",
  "terms": ["spinach"],
  "traits": { "creamy": 0.5, "comfort": 0.4 }
}
```

Write one field per line, and keep short lists (and `traits`) on one line.

Then:

1. Add the same option, at the same place in its list, to the expected values in
   [ShippedCatalogTests](../src/backend/tests/Forkcast.Api.Tests/Questions/ShippedCatalogTests.cs).
   For `main`, that is one list with the files in name order: legumes, soy, vegetables.
2. Run `dotnet test` in `src/backend`.
3. Rebuild the app: `docker compose up -d --build`.

## Option fields

| Field | Required | Meaning |
|---|---|---|
| `id` | yes | A name for the option, unique within its dimension |
| `label` | yes | Its readable name |
| `text` | no | The question to ask. Default: the label followed by `?` |
| `terms` | yes, at least one | Search words. The first one goes into the search; all of them are used to match ingredients the user wants or avoids, and to recognise recipes (except for an option with `maxMinutes`) |
| `traits` | no | What the option is like, see below |
| `prior` | no | How likely the option is before any answer, compared with the others. A positive number, default 1 |
| `maxMinutes` | no | Only for `time`: the longest a recipe may take. A positive whole number |

### Traits

A trait is a value from 0 to 1: how well "warm", "creamy" and so on fit the option. 1 means very much, 0 means not at
all and 0.5 means either way. They decide how much a "yes" or "no" to a mood question favours the option.

Leave a trait out if the option has no opinion on it; it then counts as 0.5. Use the names from
[traits.json](traits.json): a misspelled name is not reported, it just has no effect.

## dimensions.json

The dimensions are the parts of a meal: `format`, `cuisine`, `main` and `time`.

| Field | Required | Meaning |
|---|---|---|
| `id` | yes | The dimension's name, which is also the name of its options file or folder |
| `queryPosition` | yes | Where its word goes in the search text, lowest first. No two dimensions share one |
| `dropOrder` | yes | When a search finds too little, words are dropped, lowest first. No two dimensions share one |
| `anyPrior` | no | If set, the answer may also be "any", which adds no word to the search. A positive number: the weight of "any", compared with the options' `prior`. Default: no "any" |
| `alwaysAsk` | no | Ask about it at least once before the quiz ends. Default `false` |
| `matchIngredients` | no | Also look for its terms in a recipe's ingredients when ranking. Default `false` |

## traits.json

The mood questions.

| Field | Required | Meaning |
|---|---|---|
| `id` | yes | A name for the question, unique in this file |
| `text` | yes | The question to ask |
| `trait` | yes | The trait it asks about. At least one option must have it |

## Which files are read

- A dimension's options come from `<id>.json`, or from every `.json` file directly in the folder `<id>/`. Never both.
- The file names in `main/` are only for readers for now.
- Any other file stops the app at startup, and the error names it. That includes a wrong ending, such as `grains.jsn`.
  Only this `README.md` and hidden files (names starting with a dot) are allowed besides.
- A mistake inside a file, such as a misspelled field name, stops the app too.
- If you turn a folder back into a single file, a local build may keep the empty folder in `bin/`, and the app then
  refuses to start. Delete `bin/` to fix it.
