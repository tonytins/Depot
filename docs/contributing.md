# Contributing

How to build Depot, check a change, and keep it in step with the rest.

Bug reports and changes are welcome on [GitHub](https://github.com/tonytins/Depot/issues). For anything large, open an issue first, so
nobody builds something Depot isn't meant to do. [The roadmap](ROADMAP.md) has what's planned, and
[the designs](design/README.md) have why things are as they are.

## Build and test

[Getting Depot](../book/src/start/getting-depot.md) has what to install. Then, from the repository's folder:

```sh
dotnet build Depot.slnx                              # warnings are errors
dotnet test --project tests/Depot.Interface.Tests
dotnet test --project tests/Depot.Tests
for p in depot-core depot-render depot-player depot-export; do (cd $p && swift build && swift test); done    # after a change to any
mdbook build book && book/check-links.py             # the guide, in artifacts/book
dotnet run --project src/Depot -- document.uix       # the app
```

`depot-render`'s tests need a display, and so does one of Depot's, which is skipped without one. A test that
[times out](known-issues.md#dp-18-depots-tests-time-out-now-and-then) is worth running again by itself.

Passing tests don't show that Depot works. When a change affects what it shows or how it responds, run it and look: in light and in
dark, and at the smallest size the window allows.

## What a change keeps to

- **Hudini draws the canvas.** What's designed is what the game draws, so nothing in C# imitates a control.
- **The text is the only copy.** Every change, typed or designed, is a change to the document's text, so Undo takes it back. It's saved
  exactly as it's written.
- **Nobody loses work.** Ask before unsaved changes go, and never save over what another program changed.
- **A failure is said, and Depot carries on.** Nothing stands in for what didn't happen.
- **A new test fails without the change it's for.**
- **A new dependency is agreed first,** and is a change of its own.

[Architecture](architecture.md) says where things are. [The review guide](../REVIEW.md) has the questions a change is checked against.

## How Depot looks

[Apple's guidelines](https://developer.apple.com/design/human-interface-guidelines) cover what isn't here.

- The canvas leads. Tools go beside it, and keep their places whatever is selected.
- The accent is for what's chosen or focused, and the button that answers. It never decorates.
- One action is one step of undo.
- A problem is said once, where it happened. A dialog is only for a question that has to be answered first.
- Colours have names, such as `secondaryText`, in `App.axaml`.
- Every command is in the menus, and everything the mouse does, the keyboard does too.

## Words

What people read is in a table, `src/Depot/uitext/english.dir/_100_depot.cst`, with a key in `TextKeys`. Tests go by the key, so words
can change without breaking one.

- Say what happened, and name the file, the element, or the line. Leave out advice, jokes, and apologies.
- Say what to do about it only when someone would be stuck otherwise.
- Buttons, menu items, tabs, and window titles are in title case. The rest is in sentence case.
- Docs and words are in Canadian English. Names in code follow .NET and Swift.

## Docs

They describe what works today. Plans go in the roadmap.

| When this changes | Change this |
| --- | --- |
| What someone using Depot sees or does | [The guide](../book/src/index.md), which is the only account of scripts, `game.xml`, `depot-player`, and `depot-render` |
| What Depot is, or how it's built | [The README](../README.md) |
| A part is added, or moved | [Architecture](architecture.md) |
| A decision is made, or reversed | [The design](design/README.md) it belongs to |
| A problem outlasts the work that found it, or is settled | [Known issues](known-issues.md) |
| How packages are made | [Packaging](../deploy/README.md) |
