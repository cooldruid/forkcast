# Catalog

What the quiz can ask about: the options, how each part of a meal is asked and searched, and the mood questions.
The app reads these files at startup.

## Add an option

Add an entry to the list of options in the file it belongs to, with a comma between entries. For example, in the
`options` of [main/grains.json](main/grains.json):

```json
{
  "id": "millet",
  "label": "Millet",
  "terms": ["millet"],
  "traits": { "creamy": 0.3, "comfort": 0.5 }
}
```

Write one field per line, and keep short lists (and `traits`) on one line.

Then rebuild the app: `docker compose up -d --build`. No test needs to change.

The app checks the files when it starts. If a file is missing or broken, or a required field is missing or has a bad
value, it doesn't start, and its log (`docker compose logs`) says what is wrong.

## Groups

A dimension whose options are in a folder has one group per file. The file name is the group's id, and the file holds
the group's question and its options:

```json
{
  "label": "Legumes",
  "text": "Legumes?",
  "options": [
    {
      "id": "chickpeas",
      "label": "Chickpeas",
      "terms": ["chickpeas"]
    }
  ]
}
```

| Field | Required | Meaning |
|---|---|---|
| `label` | yes | The group's readable name |
| `text` | no | The question to ask about the group. Default: the label followed by `?` |
| `options` | yes | The options in the group, see below |

Keep a group to at most about 10 options; the vegetables are the deliberate exception. A dimension in a single file
is a plain list of options and has no groups. The quiz asks about a group first and, after a yes, shows its options to
pick from. A group with only one option left to ask is asked as that option.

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
| `notFor` | no | The diets the option doesn't fit: `pescatarian`, `vegetarian`, `vegan`. With one of them picked in the settings, the option is never asked about or searched. Any other value is ignored without an error. Default: fits every diet |
| `goesWith` | no | Group ids the option goes with, see below. Default: goes with everything |

### Goes with

`goesWith` keeps odd pairs out of the searches. Gnocchi, for example, lists cuisine groups:

```json
"goesWith": ["mediterranean", "western-european", "north-american"]
```

The names are group ids, so file names in another dimension's folder. An option from that dimension is then only
searched together with this one if its group is listed. A dimension none of the names belong to is not affected, and a
name that matches no group is ignored without an error. A liked option that fits nothing else is still searched, without
the words it clashes with. If no combination fits at all, they are searched together anyway. This only affects which words
are searched together, not which questions are asked.

### Traits

A trait is a value from 0 to 1: how well "warm", "creamy" and so on fit the option. 1 means very much, 0 means not at
all and 0.5 means either way. They decide how much a "yes" or "no" to a mood question favours the option.

Leave a trait out if the option has no opinion on it; it then counts as 0.5. Use the trait names from
[traits.json](traits.json): a trait that no question there asks about, such as a misspelled one, is ignored without an
error and has no effect.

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

## avoid.json

Lets someone avoid a whole kind of ingredient. Each entry is a word someone may type under the avoided ingredients and
the other words it also covers, which don't have to be options:

```json
"poultry": ["chicken", "turkey", "duck"]
```

The typed word is looked up ignoring case and singular or plural, and still matches as it does without an entry. The
covered words match whole words, singular or plural (words of 4 letters or more also match longer words that start with
them), in option terms and in a recipe's title and ingredients. A covered word that is part of a wanted ingredient is left out, so wanting salmon and avoiding fish keeps salmon. An entry doesn't pull in another entry, so `meat` lists
all its words itself.

This is no guarantee and not meant for allergies: only the listed words are covered, and a recipe can contain an
ingredient without naming it.

## Which files are read

- `dimensions.json`, `traits.json` and `avoid.json`.
- A dimension's options come from every `.json` file directly in the folder `<id>/` if that folder exists, each file a
  group, otherwise from the list in `<id>.json`.
- A missing file, invalid JSON or a missing required field stops the app, and the error names the file.
- Everything else is ignored without an error: other files and folders, hidden files (names starting with a dot), and
  fields the app doesn't know.

So a misspelled file ending (`grains.jsn`), optional field or trait name, or an extra folder that matches no dimension
(`mian/`), has no effect and no error. If a change does nothing, check the spelling. Renaming a dimension's own folder
(`main/` to `mian/`) does stop the app, because `main.json` is then missing.

If you turn a folder back into a single file, a local build may keep the empty folder in `bin/`. The folder wins, so the
app then says the dimension has no options and doesn't start. Delete `bin/` to fix it.
