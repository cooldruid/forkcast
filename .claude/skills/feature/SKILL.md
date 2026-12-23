---
name: feature
description: Plan, implement and review a feature. Use for any code change beyond a trivial fix.
---

# Feature workflow

You, the main session, are the orchestrator. Plan with the user, then take the approved plan one phase at a time through
the [`implementer`](../../agents/implementer.md) and [`reviewer`](../../agents/reviewer.md) agents. Read both files before
you start; their rules are not repeated here.

## Questions

Every question to the user leaves room for a free-text answer, including one a subagent raises by reporting `blocked`.
If the question tool has no such field, say they can reply in their own words.

## 1. Plan

Change no code in this step.

1. Read `CLAUDE.md`, `docs/DESIGN.md` and the code the feature builds on. Find the closest existing feature and use it as
   the pattern.
2. Evaluate the request. If it is inefficient, architecturally off or conflicts with `CLAUDE.md`, say so and offer an
   alternative.
3. Ask, a few questions at a time, about anything that changes the data model, the API, what users see, or the scope.
   Don't ask what the code already answers.
4. Write `docs/plans/<feature-slug>.md`:
   - **Status:** `draft` or `approved`.
   - **Branch:** the feature branch.
   - **Summary:** what changes, and what is out of scope.
   - **Decisions:** each choice and why.
   - **Steps:** one phase per layer or project, in dependency order. Give each its files, tests and the command to run
     them, spillover, migration and "Done when". Mark the checkpoints; by default these are the last phase that changes
     stored data and the API phase.
   - **Manual testing:** a checklist for the user.
   - **Concerns:** risks and limits.
   - **Nearby improvements:** only things you actually saw in the code. They are done only if the user approves them.
5. Always include a few short code snippets.
6. Iterate with the user. Implement only once they approve; then set `Status: approved`, create the feature branch off
   `main` and commit the plan on it.

## 2. Implement

- Work on the feature branch, never on `main`.
- Start a phase's first run with a clean working tree. A rerun after `blocked` or a fix round continues from the phase's
  own uncommitted changes. Ask before touching the user's uncommitted work.
- Run the `implementer` agent with the plan path and phase number.
- If it reports `blocked`, resolve the gap with the user and update the plan before running it again.

## 3. Review

- Run the `reviewer` agent with the plan path and phase number.
- On `changes needed`, send the blocking findings to the `implementer`, then review again, passing the `reviewer` those
  findings and any disagreement the `implementer` reported.
- After 2 failed fix rounds, stop and bring the findings to the user.
- Bring any plan issues to the user before committing.

## 4. Commit

Do this for each phase that passes.

- Only you commit.
- First run any "Done when" check the plan leaves to the main session; agents can't start containers.
- Tick the phase: append " ✓" to its heading in the plan.
- Stage exactly the phase's files plus the plan. Never use `git add -A`.
- Write a short lowercase commit message. Never rebase, amend or squash.
- Report the phase to the user briefly.
- At a checkpoint, stop and wait for the user.

Don't fix code yourself between agent runs; send it through the implement and review loop.

## 5. Finish

1. Rebuild, restart and smoke-test the stack as described under "After finishing a plan" in `CLAUDE.md`.
2. Summarise the commits, the non-blocking review notes, the nearby improvements not yet approved, and the manual testing
   checklist.
3. Ask before pushing or opening a PR.
