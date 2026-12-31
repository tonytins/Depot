# Trigger evals

`trigger-evals.json` contains 20 realistic prompts: 10 that should load this skill, and 10 near-miss negatives that should not. It is formatted for the skill-creator's `run_loop.py`:

```bash
cd /path/to/skill-creator
python3 -m scripts.run_loop \
  --eval-set /path/to/hudini/evals/trigger-evals.json \
  --skill-path /path/to/hudini \
  --model <model-id> \
  --runs-per-query 3 \
  --max-iterations 5 \
  --results-dir ./trigger-results
```

## What the set covers

Most positives don't say "Hudini", because people rarely do. They describe the game UI, quote an error, or ask about a `.uix` file. They cover:

- adding an interface to a raylib-swift game on `main`
- `UIScriptError` cases such as unknown elements, duplicate names, and unsupported submenus
- clicks passing through a window into the game world
- click-update ordering and `scale.pointer`
- windows placed under the taskbar or work area
- forms with default and cancel buttons
- `InterfaceTheme` and `Appearance` lookups not applying
- images and strings silently missing from a view
- legacy `.uis` conversion notes and `legacyID`
- snapshot tests for controls and scroll positions

The negatives are adjacent but out of scope: plain raylib-swift drawing and input with no UI layer, SwiftUI, Dear ImGui, LÖVE, GTK `.ui` files, Qt Designer, and unrelated XML or game engine UI questions.

## Status

The JSON parses and has 10 positives and 10 negatives. The trigger rate has **not** been measured yet. Run the loop above and record the results here.

When running through a harness other than `claude`, count a trigger only when the event stream shows a skill call naming `hudini` or a read of its `SKILL.md`. Don't count a final answer that just mentions the skill.
