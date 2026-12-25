# Plan: front end redesign ("Picture plate")

- **Status:** approved (2026-12-25)
- **Branch:** `dev/frontend-redesign`, off `main`

## Summary

The app gets the look agreed on 2026-12-24: big type on a full-colour background, recipe photos on round plates, the
tomato logo, and controls that stay in the same place on every screen. Design:
[Picture plate](https://claude.ai/artifact/JwNevZz9zwiSEKJK4QCzPj#page-c).

It also changes how the app works: **Back** is on every screen, a menu replaces the Settings link, picks can be opened
before the last card, and quiz questions can be answered with the arrow keys.

**Out of scope:** backend and API, new menu items besides Settings, drawings or generated images, installing the app as a PWA.

**Read first:** [DESIGN.md](../DESIGN.md) §3 and §7, [CLAUDE.md](../../CLAUDE.md), and the reference in
`docs/plans/frontend-redesign/` (phase 1; removed in phase 6, still in the git history).

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | No and Skip are always left, Yes and Like always right | Today the quiz has Yes on the left and swiping has Like on the right |
| 2 | "Skip to results" sits top right, above the fork | Asked for: it isn't the intended path, so it may be harder to reach |
| 3 | While swiping, "See my picks" uses that same spot and shows once something is liked | Same idea, same place. Swiping can stop early |
| 4 | "Ingredients in mind?" is a tinted tab at the bottom edge that opens a panel | Asked for: more focus, without another white button |
| 5 | A menu button opens a side bar that holds Settings | Asked for: less clutter, room for more items |
| 6 | Back goes one step back everywhere, see the table below | Today it only works inside the quiz |
| 7 | "Start over" is only on the two final screens | It was in the header all the time. Mid-quiz, Back does the job |
| 8 | A recipe counts as seen once it is swiped, not once it is loaded | Otherwise going back, or opening picks early, would lose cards nobody looked at |
| 9 | **Light only: dark mode is dropped for now** | The design has no dark version yet. The current app does follow the system's dark mode |
| 10 | Font Gabarito (OFL), as two font files in the repo with their licence. **No new dependencies** in this plan | Asked for on 2026-12-25: only add what is strictly required. No request to Google, works offline. Characters it lacks use the system font. The licence is served with the app (approved on 2026-12-25) |
| 11 | A recipe without a photo shows an empty plate instead of the 🍽 emoji | No artificial images |
| 12 | "Added to Mealie" and "Already in Mealie" both become "In Mealie" | The buttons are smaller. Either way the recipe is there |
| 13 | Error messages appear just below the header instead of at the bottom | At the bottom they would cover the answer buttons for 10 seconds, over the header they would cover Back and the menu button. Approved on 2026-12-25 |
| 14 | Menu and ingredients panel are native `<dialog>` elements | Focus, Escape and blocking the page behind come with the browser, no new dependency |
| 15 | Layout follows the width of the app, not of the window (container query) | The debug panel takes part of the window on wide screens |
| 16 | One background colour from the first question to the picks, instead of a new one per question | Asked for on 2026-12-25, after trying it: the constant change was distracting. Yellow was already the colour of the picks. Replaces `getGround` from phase 2 |
| 17 | The debug button and panel are on the left, and no space is reserved for the scrollbar. An open dialog fills the scrollbar's width instead | Asked for on 2026-12-25: with reserved space, the debug button and the side bar floated beside the window's edge |

### What Back does

| On | Back goes to |
|---|---|
| First question | hidden |
| Quiz | the previous question, its answer removed (as today) |
| Finding recipes | cancels, and returns to the quiz or the picks, wherever the search started |
| Recipe 2 and later | the previous recipe, its swipe removed |
| First recipe of a batch | the quiz, answers kept |
| Picks, opened early | the recipe you were at |
| Picks, after the last recipe | the last recipe, its swipe removed |
| Picks, when a search found nothing new | the quiz, answers and picks kept |
| Settings | closes them without saving, like Cancel |

### Look

| Token | Value | Used for |
|---|---|---|
| `--ink` | `#3B1647` | text, outlines, main buttons, side bar |
| `--paper` | `#FFFFFF` | plates, No and Skip, input fields, panel |
| `--tint` | `rgb(59 22 71 / 13%)` | ingredients tab |
| `--meter` | `#D2301C` | filled part of the fork |
| `--ground` | yellow `#FFD877`, in the settings blue `#B9DDF2` | background |

The quiz, finding recipes, swiping and the picks share one background colour (decision 16). The wide layout starts at 50rem (800px).

## Steps

The implementer and reviewer take one phase at a time. Each ends with green tests and one commit. Everything is in
`src/frontend` unless noted. **Tests** always means `npm run lint`, `npm test` and `npm run build` there. No phase changes stored data, so
**Migration** is none throughout.

### Phase 1: Back, early picks and seen recipes ✓

State only; the screens keep working as they do now.

- **Files:** `src/session/`: `Session.ts`, `SessionAction.ts`, `sessionReducer.ts` and its test, `useSession.ts`. `SwipeCard.tsx`,
  `SwipeScreen.tsx` and `App.tsx` for the new `swipe` signature. The main session first adds `docs/plans/frontend-redesign/` (screenshots, the
  prototype's markup, the logo and the font files), committed together with this plan.

```ts
case 'back':
  switch (session.phase) {
    case 'quiz':
      return { ...session, answers: session.answers.slice(0, -1) }
    case 'fetching':
      return { ...session, phase: session.fetchingFrom }
    case 'swiping':
      return session.position > 0 ? undoSwipe(session) : returnToQuiz(session)
    case 'results':
      if (session.cards.length === 0) {
        return returnToQuiz(session)
      }
      return session.position < session.cards.length ? { ...session, phase: 'swiping' } : undoSwipe(session)
  }
```

- `fetchingFrom: 'quiz' | 'results'` is new, set by `showMe` and `fetchMore`. `batchFailed` returns there too, instead of
  guessing from `seenUrls`.
- `undoSwipe` moves `position` back by one, removes the last feedback and seen address, and the last like if that swipe
  was one. `returnToQuiz` empties `cards` and lowers `round` by one if there were cards, so the same answers find the same recipes again.
- `batchLoaded` no longer adds to `seenUrls`; `swipe` does.
- `swipe` carries the card's address and is ignored if that isn't the current card. A card that is still flying out when
  Back is pressed would otherwise swipe the wrong recipe.
- `seePicks` (new) goes from swiping to results if something is liked.
- `useSession.back()` also cancels a running search.
- **Tests:** in `sessionReducer.test.ts`, one per row of the Back table, plus `sessionReducer_BackAfterLike_RemovesLikeFeedbackAndSeenUrl`,
  `sessionReducer_BackAfterSkip_KeepsEarlierLikes`, `sessionReducer_SwipeForAnotherCard_ChangesNothing`,
  `sessionReducer_SeePicksWithoutLikes_ChangesNothing`, `sessionReducer_BatchFailed_ReturnsToWhereTheSearchStarted`. The two existing
  `BatchFailed` tests and the `seenUrls` one change with decision 8.
- **Done when:** tests pass, and a full batch swiped to the end sends the same request for "More like this" as before.

### Phase 2: foundation, header and menu (checkpoint) ✓

- **Files:** `src/fonts/` (new: `gabarito-latin.woff2`, `gabarito-latin-ext.woff2`, `OFL.txt`), `index.html`, `public/` (`favicon.svg` replaced, `favicon.ico` and
  `apple-touch-icon.png` new), `src/index.css`, `src/App.tsx`, `src/components/`: `AppHeader.tsx`, `Modal.tsx`, `SideMenu.tsx`, `Icon.tsx` (all new),
  `LoadingScreen.tsx`, `MessageScreen.tsx`, `Snackbar.tsx`. `src/session/getGround.ts` (new, with test) and `Ground.ts` (new).

```tsx
<div className="app" data-ground={settingsOpen ? 'blue' : getGround(session)}>
  <AppHeader onBack={canGoBack ? goBack : undefined} onMenu={() => setMenuOpen(true)} />
  …
</div>
{menuOpen && <SideMenu onClose={() => setMenuOpen(false)} onSettings={openSettings} />}
{session.error && <Snackbar … />}
```

```tsx
export function Modal({ label, className, onClose, children }: ModalProps) {
  const dialog = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const element = dialog.current
    element?.showModal()
    return () => element?.close()
  }, [])

  return (
    <dialog
      ref={dialog}
      className={className}
      aria-label={label}
      onCancel={onClose}
      onClick={(event) => event.target === event.currentTarget && onClose()}
    >
      <div className="modal-content">{children}</div>
    </dialog>
  )
}
```

- `:root:has([data-ground='pink'])` sets `--ground`, so the page behind the app has the same colour when it bounces.
- Header: Back (hidden where the table says so), logo and name in the middle, menu button. While settings are open the menu button is hidden.
- Closing the settings returns to the same place and scroll position as today; focus goes to the menu button.
- Loading and message screens use the big type of the design. The loading one shows the fork filling up, and stands still with reduced motion.
- The snackbar and both dialogs sit outside `.app`: a container query would otherwise make `position: fixed` relative to it.
- The dark colours and `color-scheme: light dark` go (decision 9). The debug panel keeps working in the light colours, and its
  button moves to the middle of the right edge (now the left, see decision 17), where it covers no control.
- **Tests:** `getGround_*` for each phase and for the sixth question starting over at peach.
- **Done when:** Back, menu and settings work with mouse, touch and keyboard at 375 and 1280 wide, no request leaves for a font host,
  and `package.json` and the lock file are unchanged.

### Phase 3: quiz ✓

- **Files:** `App.tsx`, `Modal.tsx`, `public/fonts/OFL.txt` (moved), `sessionReducer.test.ts`, `QuizScreen.tsx`, `IngredientsPanel.tsx` (new, replaces `IngredientFields.tsx`), `ForkMeter.tsx` (new, replaces
  `WarmerMeter.tsx`), `src/components/useArrowKeys.ts` (new, also used by `SwipeCard.tsx`), `src/session/getIngredientsLabel.ts` (new, with test), `index.css`.

```ts
export function useArrowKeys(enabled: boolean, onLeft: () => void, onRight: () => void)
```

- Status and "Skip to results" above the fork, the question below, then No and Yes, "I don't know", and the ingredients tab.
  Wide: question left, the rest right.
- The arrow keys do nothing while a question loads, in a text field, with a key held down, or with a panel, the menu or the settings open.
- The tab says "Ingredients in mind?", "1 ingredient set" or "3 ingredients set". The panel applies its text when it closes, in
  whatever way, instead of on leaving a field: one new question instead of two.
- Long questions wrap and shrink; nothing is cut off at 320 wide or with the text at 200%.
- "That's enough to go on" and "The next question could not be loaded" keep their buttons, in the new look.
- The fork keeps the progress bar's role, label and values for screen readers.
- From the phase 2 review:
  - `OFL.txt` moves from `src/fonts/` to `public/fonts/`, so the build and the Docker image contain it.
  - The snackbar sits just below the header (decision 13), at every width and text size.
  - Errors wait while the ingredients panel is open, as they do for the menu. Their 10 seconds start when it closes.
  - `Modal` closes on an outside click only if the press also started outside, so selecting text can't close the panel.
  - The menu button is not cut off at 375 wide with the text at 200%.
  - The page doesn't shift sideways when a dialog opens on computers with a visible scrollbar (see decision 17).
  - The quiz doesn't start a search behind the open menu or panel.
  - `sessionReducer.test.ts` checks that a new search from the quiz, after an earlier "More like this", returns to the quiz.
- **Tests:** `getIngredientsLabel_*` for none, one and several.
- **Done when:** the quiz can be finished with only the keyboard, and changing ingredients asks for one new question.

### Phase 4: swiping ✓

- **Files:** `SwipeScreen.tsx`, `SwipeCard.tsx`, `RecipeImage.tsx`, `RecipeDetails.tsx`, `index.css`.

```tsx
<div className="top-row">
  <span aria-live="polite">{position + 1} of {cards.length}</span>
  {likedCount > 0 && (
    <button type="button" className="text-button" onClick={onSeePicks}>
      {likedCount === 1 ? 'See my pick' : `See my ${likedCount} picks`} <Icon name="arrowRight" />
    </button>
  )}
</div>
```

- The photo is a round plate that you drag; title, time and source stay below it. The next plate peeks in from the right on phones.
- Dragging distance, flicking, arrow keys and reduced motion stay as they are.
- `likedCount` counts all picks of the session, also those from earlier batches.
- Titles show at most three lines. Buttons stay on screen at 375 × 667.
- **Tests:** covered by phase 1; this phase is layout.
- **Done when:** swipe, Back, "See my picks" and Back again end at the same recipe.

### Phase 5: picks and settings (checkpoint) ✓

- **Files:** `ResultsScreen.tsx`, `AddToMealieButton.tsx`, `SettingsScreen.tsx`, `SettingsForm.tsx`, `MealieFields.tsx`, `index.css`.

```tsx
<a className="button dark" href={card.url} target="_blank" rel="noopener noreferrer" aria-label={`Open ${card.title}`}>
  Open <Icon name="external" />
</a>
```

- Picks: a list on phones, three columns when wide. Each has Open and, with a Mealie connection, Mealie / Adding… / In Mealie.
  The photo opens the recipe too.
- "Start over" and "More like this" stay visible at the bottom, as do Cancel and Save in the settings, above the phone's home bar.
- The settings keep all their fields, texts and checks. Only the look changes, and Cancel is now left of Save.
- From the phase 2 review: pressing Back while the settings are saving must not leave the Mealie buttons on the old connection, and a
  late save must not close settings that were opened again.
- From the phase 4 review: a very long word in a pick's title wraps instead of being cut off.
- **Tests:** existing ones.
- **Done when:** every state of `MessageScreen`, the Mealie button and the connection test looks right at 375 and 1280.

### Phase 5b: settings fixes ✓

Approved on 2026-12-25, from the phase 5 review.

- **Files:** `SettingsScreen.tsx`, `SettingsForm.tsx`, `App.tsx`, `index.css`, and one new helper in `src/settings/` with its test.
- The white fields in the settings get the same dark outline as the ones in the ingredients panel.
- Settings opened while a save is still running wait for it to finish, whether it succeeds or fails, and only then load. They show the
  loading state meanwhile. So they never show the old values, and a second save can't undo the first or remove a new Mealie connection.
- A failed save still shows its message once, and the settings then load what is really saved.
- **Tests:** for the helper: no save running, a running save that succeeds, one that fails, and closing the settings while waiting.
- **Done when:** saving, Back and opening the settings again right away shows the new values.

### Phase 6: clean up, docs and rebuild ✓

- **Files:** `index.css` (unused rules), `docs/DESIGN.md` §3 (flow, Back, settings, when a recipe counts as seen), §7 (font, dialogs).
  `docs/plans/frontend-redesign/` is removed.
- **Tests:** full front end suite and `dotnet test`. Then `docker compose up -d --build` and a smoke test (main session).
- **Done when:** the docs match the app, and it runs on http://localhost:8090.

## Manual testing

- [ ] Go through the whole app on your phone and on a computer.
- [ ] Press Back on every screen and compare with the table.
- [ ] Like two recipes, open your picks early, go back, and finish the batch.
- [ ] Open picks early and press "More like this"; recipes you hadn't swiped can still show up.
- [ ] Open the menu and the ingredients panel; close each with Escape, by tapping outside, and with its button.
- [ ] Open the settings halfway through swiping and close them; you're at the same recipe.
- [ ] Add a recipe to Mealie.
- [ ] Stop the backend and answer a question; the message shows at the top and "Try again" works.

## Concerns

- **Photos** come from recipe sites in every shape. A round crop can cut off a wide photo; phase 4 is the first time real ones are seen in it.
- **Loading and error screens** weren't in the mock-ups. They follow the same look, and the phase 2 checkpoint is the moment to judge them.
- **Browser support:** `<dialog>`, `:has()` and container queries need a browser from 2023 or newer.
- **Component tests:** the front end has tests for logic only, no rendering tests. Layout and focus are checked by hand and by the reviewer.
- **Logo licence:** the logo is redrawn from an existing one. If that came from a logo maker or designer, its licence has to allow changed versions before this is
  public.
- **Security:** nothing new is sent or stored. Bundling the font means visitors' browsers don't contact Google.

## Nearby improvements

None of these are included unless you approve them.

- `components/Snackbar.tsx` and `session/sessionReducer.ts` hold one error at a time, so a second one replaces the first (already noted in
  [add-to-mealie.md](add-to-mealie.md)).
- `src/frontend/package.json` has no rendering tests. A few for Back, the menu and the ingredients panel would catch focus mistakes, at the cost of two dev dependencies.
