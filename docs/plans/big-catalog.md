# Plan: the big option list

- **Status:** approved (2026-12-29)
- **Branch:** `dev/big-catalog`, off `main`
- **Mock-up:** https://claude.ai/artifact/JwNevZz9zwiSEKJK4QCzPj#page-b

## Summary

The quiz goes from 33 to 203 options: 102 mains (was 16), 57 cuisines (was 8) and 44 formats (was 9), all in groups. It also gets 4 new mood questions (7 today). The options are the files in `catalog/`.

Almost all of this is catalog files. There are three small code changes: one rule that avoids odd pairs such as "indonesian gnocchi", avoiding a whole kind of ingredient, and lower tiles on phones.

**Out of scope:** photos on tiles, the first setup screen, groups inside groups, more time options.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | 102 mains, not 300 | Things recipes are often named after. Rarer ones can be typed under "Ingredients in mind?". More can be added later without code |
| 2 | Formats get groups too | 44 formats asked one by one would be far too many |
| 3 | At most 10 tiles per group, except the vegetables with 20 | The user's wish: one question, "Any particular veggies?". Its tiles scroll |
| 4 | Legumes and tofu are kept simple | The user's wish for legumes: just chickpeas, lentils and beans |
| 5 | Still at most 3 mood questions per quiz, now picked from 11 | More variety between quizzes without making them longer |
| 6 | Keep asking 5 more questions after the first yes | The user asked for about 5 or 6, and variety over a short quiz. Simulated: about 34 screens per quiz (26 today) |
| 7 | A format can name the cuisine groups it goes with (`goesWith`). Without it, it goes with everything | Without this rule about 4 in 10 simulated searches paired a format with a cuisine it doesn't belong to |
| 8 | On phones: lower tiles and the tile screen's question on one line | Shows 8 whole tiles instead of 4 on a phone, and 4 instead of none on a short one |
| 9 | Avoiding a whole kind (fish, shellfish, seafood, poultry, beef, pork, meat, cheese, nuts) covers everything of that kind, in the questions and in the recipes. Added on 2026-12-29, approved by the user | With separate options, avoiding fish left salmon and tuna |

## Phases

### Phase 1: mains and cuisines ✓

**Files:** `catalog/main/*.json` (15 files), `catalog/cuisine/*.json` (10 files), `catalog/README.md` (examples that name files that move, and the advice on group size).

- Every option that exists today keeps its id.
- `notFor` is set on everything that isn't vegan, so diets keep working.

**Tests:** none new, because tests don't read the real catalog.
**Done when:** all tests pass, the app starts, and quizzes with no diet and with vegan end normally.

### Phase 2: formats, mood questions and matching pairs ✓

**Files:** `catalog/format.json` becomes `catalog/format/` (7 files); `catalog/traits.json`; `AnswerOption`, `QueryPlanner` (Domain); the catalog loader (Api); `catalog/README.md`; tests next to the existing ones.

```json
{ "id": "gnocchi", "label": "Gnocchi", "terms": ["gnocchi"],
  "goesWith": ["mediterranean", "western-european", "north-american"] }
```

In `QueryPlanner`, right after the combinations with enough terms are picked and before scores are looked at:

```csharp
var fitting = eligible.Where(c => GoTogether(c.Selections)).ToList();
eligible = fitting.Count > 0 ? fitting : eligible;
```

- `goesWith` holds group ids. If an option with `goesWith` is combined with an option from another dimension, and at least one of the names is a group of that dimension, that other option's group must be one of the names. A dimension none of the names belong to is not affected, and a name that matches no group is ignored. Nothing hard-codes the word "cuisine".
- This only chooses which liked things are searched together. It never changes which questions are asked, and if no combination fits, they are searched together anyway.
- A liked option must not be lost (added after the first review, where about a third of simulated quizzes had a yes that was never searched). If a liked option is in none of the fitting combinations, it is also searched without the options it clashes with: "mushrooms stir fry" instead of "mushrooms italian stir fry".
- New mood questions: "Something crispy?", "Lots of sauce?", "Smoky or grilled?", "Something you rarely eat?".

**Tests:** a format with `goesWith` isn't paired with another group's cuisine; without the field it pairs with anything; if nothing fits, searches are still made; an unknown name is ignored; a liked option that fits no other like is still searched, without the one it clashes with; the loader reads the field.
**Done when:** all tests pass, and a quiz with likes from several cuisines gives six searches without mismatched pairs.

### Phase 3: avoiding a whole kind ✓

**Files:** new `catalog/avoid.json`; the catalog and its loader; one new type in the Domain, used by `TasteCalculator` and `CandidateValidator`; `catalog/README.md`; `docs/DESIGN.md` §4.5 and §5.3; tests next to the existing ones.

`avoid.json` lists, for a word someone may type, the other words it also covers. They don't have to be options:

```json
{
  "pork": ["bacon", "pancetta", "guanciale", "ham", "prosciutto", "sausage", "bratwurst", "chorizo"],
  "nuts": ["peanut", "cashew", "walnut", "almond", "pecan", "pistachio", "hazelnut", "macadamia"]
}
```

- The typed word is looked up ignoring case and singular or plural.
- What the user typed keeps matching exactly as today. The covered words match as whole words, singular or plural, so avoiding pork doesn't throw out a hamburger because of "ham".
- A specific wish wins over an avoided kind (added after the first review): wanting salmon and avoiding fish keeps salmon and leaves out the rest. Without this, no recipes were found at all.
- The file is read like the other catalog files: missing or broken stops the app, and nothing else is checked.
- The docs say that this is no guarantee and not meant for allergies.

**Tests:** avoiding fish leaves out a salmon option and a recipe with salmon in its ingredients; "ham" from pork doesn't match "hamburger"; singular and plural both work; a wanted salmon survives avoiding fish, in the questions and in the recipes; a word that isn't in the file behaves as today.
**Done when:** all tests pass.

### Phase 4: phone tiles, docs and rebuild ✓ · checkpoint

**Files:** `src/frontend/src/index.css`; `docs/DESIGN.md` §4 and §5.1.

- Below the existing 50rem width: tiles at least 3.5rem high instead of 4.75rem, with 0.375rem 1rem padding, 1.25rem corners and line height 1.15 (long labels such as "Cheddar and Parmesan" fit on two lines), and the tile screen's question ("Which ones sound good?") on one line: 32px on a 390px wide phone, 30.5px on 375px. Computers and the yes/no questions stay as they are.
- Rebuild the local app and play whole quizzes with and without a diet.

**Done when:** all checks pass, and the fork, buttons and ingredients tab don't move between a yes/no question and its tiles.

**Migration:** none in any phase, nothing is stored.

## Manual testing

- [ ] Play two or three quizzes. Does the length feel fine?
- [ ] Do the group questions make sense when you read them quickly?
- [ ] Look at the six searches in the debug panel. Does any pair look odd?
- [ ] Vegan: no meat, fish, egg or cheese is asked about.
- [ ] Avoid "fish" under "Ingredients in mind?". No salmon or tuna is asked about, and no salmon recipes show up.
- [ ] The veggies on your phone: is scrolling through 20 tiles fine?

## Concerns

- With 102 mains, one quiz finds a bit over half of what someone likes.
- A no to "Any particular veggies?" skips all 20 at once. Recipes with vegetables still show up.
- `goesWith` covers formats and cuisines only, so "mussels jamaican slaw" is still possible.
- The mood values are estimates.
- "Beans" also matches "green beans", and avoiding egg still removes eggplant, as today.
- How many recipes the rarer options find is not tested.
- With 5 or 6 yeses in one part of the meal, six searches can't always cover every yes and avoid odd pairs too. About 1 in 5 to 1 in 3 simulated quizzes with random answers still miss one in a batch. With 3 yeses per part none is missed. The next batch picks up about two thirds of the missed ones.
- Some simulated quizzes, up to about 1 in 7, stop at the limit of 40 questions. The time question is still asked.
- Avoiding a kind covers only the words in `avoid.json`. It also throws out harmless recipes, such as cauliflower steaks when beef is avoided.

## Nearby improvements

None.
