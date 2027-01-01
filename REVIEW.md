# Review Guide

Use this checklist when reviewing a change to Depot. The rules it checks against are in
[Contributing](docs/contributing.md).

## Before reviewing

- Read the change description and the relevant code, tests, and docs. If it names a phase of
  [the roadmap](docs/ROADMAP.md), check that it does what that phase says.
- Identify what the change is meant to do for someone designing an interface.
- Run `dotnet build Depot.slnx` and both .NET test suites, and `swift test` in all three Swift packages when one changes. Run
  `tests/Depot.Tests` with a display, so the test that draws through `depot-render` isn't skipped.
- When the change affects what Depot shows or how it responds, run it and look, as
  [Contributing](docs/contributing.md#build-and-test) says. Report checks that couldn't be run.

## Review checklist

- Does the behaviour match the stated intent, including empty documents, documents Hudini refuses, `.uis` files, and
  sizes at or past a limit?
- **Work:** Can the change lose someone's work? Does saving still write the text exactly, and leave the file as it was
  when it fails? Is every edit a change to the text that Undo takes back? Are unsaved changes still asked about?
  Can it save over what another program changed?
- **Failures:** Is every new failure reported, with Depot carrying on? Can `depot-render` hang Depot, or a late answer be
  shown for the wrong document?
- **Faithfulness:** Is the canvas still drawn by Hudini, and does the selection still come from the frame map?
- **Format:** Can a designer edit make a document Hudini refuses? Do the reader, `UIScriptSchema`, and
  [the spec](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md) still agree? Is what Depot doesn't
  recognize kept?
- **Games:** Do the canvas and the player still open a document through `depot-core`? Do older games still play, and is what's
  new in `game.xml` ignored or refused by older players on purpose?
- **Scripts:** Does a script that fails, never ends, or names something that isn't there get reported, with the game going
  on? Is what a game remembers never lost or written over by a mistake? Is it all in [the guide](book/src/games/scripts.md)?
- **Protocol:** Do older requests and frame maps still work? Is every new field in
  [its reference](book/src/reference/depot-render.md)? Are requests checked before anything is read or drawn?
- **Dead ends:** Can someone get stuck? Can the text still be edited, and Undo still used, from every state the change
  adds? Does what can't be used stay in place, turned off, with the reason said once?
- **Friction:** Does the common job take fewer steps than before, or at least no more? Do the selection and the scroll
  position survive an edit, a redraw, and an undo? Does it ask a question where Undo would do?
- **Keyboard:** Can everything the change adds be done without the mouse? Is it plain which part has the keyboard?
- **Look:** Does it draw with the roles in `App.axaml`, in light and dark? Is anything said by colour alone? Does it fit
  at the smallest size the window allows?
- **Words:** Are they in the table, and in [Depot's voice](docs/contributing.md#words)? Is every command in the menus? Does a test
  copy the table's words, or re-test CSTNet, rather than check Depot by its keys?
- **Concerns:** Does each decision have one owner? Has logic that doesn't need a window gone into `MainWindow`?
- **Threads:** Does code that touches Avalonia run on its thread, tests included?
- **Dependencies:** Are new packages or version bumps approved, called out, and in a change of their own?
- **Tests:** Do focused tests cover the change and a failure, and would a new test fail without it?
- **Docs:** Are the documents under [Docs](docs/contributing.md#docs) right after the change, and
  do they describe only what works? Is a problem it leaves behind, or settles, in
  [the known issues](docs/known-issues.md)?

## Writing review comments

- Report concrete correctness, data-loss, compatibility, usability, or missing-test concerns. Don't block on style.
- Make each comment specific and actionable: the smallest relevant location, the impact, and a useful next step.
- Prioritize findings by impact:
  - **Blocking**: loses or damages someone's document, crashes Depot in normal use, or stops it building.
  - **High**: breaks designing, saving, or drawing, leaves someone stuck, lets the designer make a document Hudini
    refuses, or breaks the `depot-render` protocol for existing callers.
  - **Medium**: a limited but meaningful behaviour, usability, or reliability issue, or docs describing something that
    isn't true.
  - **Low**: a small edge case or non-blocking improvement.
- If no actionable issues remain, say so and note any important checks that weren't run.

## Credits

This guide is adapted from [Hudini's review guide](https://github.com/tonytins/Hudini/blob/main/REVIEW.md), through
VentureOS and CityLimits.
