# Project Guidelines

## Project Structure

Depot is a designer for the UIScript documents [Hudini](https://github.com/tonytins/Hudini)'s games read, spun off
from Roundhouse, VentureOS's IDE. [docs/design.md](docs/design.md) explains how it's built and why; read it before
changing how Depot and `depot-render` talk, or what Depot holds documents to.

- `src/Depot` is the app, in C# with Avalonia (.NET 10), for Linux, macOS, and Windows. `MainWindow` holds, as
  Roundhouse lays them out, the outline, the canvas over the Text and Log tabs, and the inspector; `Designer/` the
  designer's logic; `Rendering/` the conversation with `depot-render`; `Documents/` opening, saving, and Save As,
  and the blank window and panel new documents start from; `Logging/` the Log tab's log, through NLog; `Menus/` the
  menus, shown in the desktop's global menu bar or behind ☰.
  `WindowTitleBar`, `TitleBarPanel`, and `TitleBars` make the title bar, which is the toolbar, and `MacTitleBar`
  centres macOS's window buttons in it.
  `App.axaml` holds the look; `uitext/english.dir/_100_depot.cst` holds the words, which `Words` reads by the keys
  in `TextKeys`.
- `src/Depot.Interface` is Depot's own copy of VentureOS's `Venture.OS.Interface`: the UIScript reader
  (`UIScript.cs`), `UIDocument`, which edits a document's text in place, and `UIScriptSchema`, the spec's elements and
  attributes, with what Depot doesn't design yet. It references nothing but the BCL and CSTNet.
- `depot-render` is a Swift package over Hudini and raylib-swift that draws a document and reports where everything
  went. Its command line and protocol are in [docs/depot-render.md](docs/depot-render.md).
- `tests/Depot.Interface.Tests` covers `Depot.Interface`, `tests/Depot.Tests` covers the app, driving its window
  off-screen with `Avalonia.Headless`, and `depot-render/Tests` covers `depot-render`. `tests/Fixtures` holds
  Hudini's example documents, which every suite reads.

`deploy` holds the PupNet Deploy settings and the scripts that package Depot with `depot-render`; the README's
Packages section says how to use them.

Never commit build output (`bin/`, `obj/`, `.build/`, `TestResults/`, `artifacts/`).

## Build and Test

```sh
dotnet build Depot.slnx                              # no warnings; they're errors
dotnet test --project tests/Depot.Interface.Tests
dotnet test --project tests/Depot.Tests
(cd depot-render && swift build && swift test)
dotnet run --project src/Depot -- document.uix       # the app, drawing with the depot-render build beside it
```

- `depot-render` and one of Depot's tests need a display. Without a desktop, start Xvfb on a free display, such as
  `:99`, and set `DISPLAY` for the run; that test is skipped without one.
- Building `depot-render` needs raylib's native development libraries (X11 and GL headers on Linux).
- Tests don't prove the app works. When a change affects what Depot shows or how it responds, run it and look:
  on Xvfb, `import -window root` captures the screen and `xdotool` clicks, drags, and types. Say what you checked
  and what you couldn't.

## Rules

### Never lose work

- Saving writes the editor's text exactly, through a temporary file, so a failed save leaves the file as it was.
  Keep it that way.
- Every change to a document, typed or designed, is a change to the editor's text, so Undo takes it back. Designer
  edits go through `UIDocument` and `MainWindow.Apply`, never around them.
- Unsaved changes are asked about before closing or opening another document.
- A failure is reported in the status bar, in the Design Language's plain voice, and Depot carries on. Don't swallow one, or
  show success for something that didn't happen.

### Stay faithful to Hudini

- The canvas is drawn by Hudini, through `depot-render`. Don't draw an approximation in C#.
- Depot holds documents to [the spec](https://github.com/tonytins/Hudini/blob/main/docs/SPEC.md), which Hudini keeps
  and reads all of but submenus, and opens what it doesn't design yet (`UIScriptSchema.NotDesigned`) as text only.
  A designer edit is refused when Hudini wouldn't read the result; the text can say anything.
- `.uis` files are shown, never written.
- Where the selection or an element is depends on `depot-render`'s frame map, not on reading `x` and `y` from the
  document.

### Follow the Venture Design Language

Depot follows the [Venture Design Language](https://github.com/tonytins/VentureOS/tree/main/docs/design-language) as an app outside VentureOS, a cousin rather than one of the
family: its structure, roles, behavior, and voice, in its own paint.

- Draw with the roles in `App.axaml`, such as `secondaryText` or `accent`, not with colors or opacities in code or
  XAML. A hex color is for something that must be exactly that color, such as the canvas's selection blue, and says
  why. `LookTests` checks every role is defined on both palettes, reads on every surface, and agrees with Fluent's
  palette; keep it passing.
- Depot's looks, `depot` and its light twin `depot-light`, which new documents are drawn in, are a Hudini
  appearance in `depot-render/Sources/DepotRender/DepotLooks.swift`. `App.axaml` paints Depot to match; change them
  together.
- Put words in the table, with a key in `TextKeys`, not in code: labels, menus, tooltips, hints, and messages someone
  reads. Programmer errors and the text Depot writes into documents stay in code. `WordsTests` keeps the two in step.

### Tests and the words table

The table exists so its words, and later its translations, change without touching code, so changing them mustn't
break a test.

- Never copy the table's words into a test. Find a menu item or check a message by its key: `Words.Get(TextKeys.…)`
  with the values Depot fills in, or `Said.Pattern(TextKeys.…)` when a value can't be known, such as an exception's
  message.
- Test Depot's side of the table, not CSTNet: every `TextKeys` key is in the table, the XAML names only real keys,
  a missing key shows itself, and the window shows words rather than keys. Don't re-test parsing or `%s`
  formatting.
- An entry no key names is only a warning, since the table may get words ahead of the code. `dotnet test` doesn't
  print xunit's warnings; `dotnet run --project tests/Depot.Tests` does.
- Commands go in the menus (`MainWindow.BuildMenus`). The title bar keeps only what's used constantly or shows what's
  in use.

### Depot.Interface

- It's Depot's copy and can change freely, but the UIScript spec still governs the format. A change to what it
  reads must agree with [the spec](https://github.com/tonytins/Hudini/blob/main/docs/SPEC.md), which Hudini keeps
  in its `docs/SPEC.md`; raise a disagreement rather than diverge quietly.
- Change `UIScriptSchema` with the reader, and `UIScriptSchema.NotDesigned` as the designer learns more of the
  spec.

### depot-render

- Its protocol is for other programs too. Keep additions optional and old requests working; document every field
  in [docs/depot-render.md](docs/depot-render.md).
- Validate requests before reading or drawing: sizes, lengths, and that exactly one document is named.
- Messages go to standard error; standard output carries only the frame map or answers.

### Code

- C#: nullable on, warnings as errors, `///` comments that explain why. Swift: Swift 6 language mode, and the
  package's existing style.
- Keep `MainWindow` the glue. Logic that doesn't need a window goes in `Designer/`, `Rendering/`, `Documents/`, or
  `Depot.Interface`, with tests.
- Tests that touch Avalonia run inside `TestApp.Run`, on Avalonia's thread, including ones that only call a static
  method on a window class.
- A new test should fail without the change it covers; check by breaking the code on purpose, then restore it by
  editing, not with `git checkout`.

### Dependencies

Approved: Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.AvaloniaEdit, AvaloniaEdit.TextMate, and
NLog, at Roundhouse's versions; CSTNet; GitInfo, for the version; xunit.v3, Avalonia.Headless, and Avalonia.Skia for
tests; PupNet Deploy (`pupnet`, a local tool) for packages; and for `depot-render`, Hudini, raylib-swift, and
swift-argument-parser. The owner's own packages and Apple's are approved too. Anything else
needs the owner's approval. Bump versions in a change of their own.

## Keeping Docs Current

Describe only what works today.

- [README.md](README.md) when using, building, or the layout changes.
- [docs/design.md](docs/design.md) when a decision is made or reversed, with a row in its table.
- [docs/depot-render.md](docs/depot-render.md) when the command line, the protocol, or the frame map changes.
- This file when the layout or the rules change.

State breaking changes, dependency changes, and anything you couldn't verify in the commit message. If you notice a
risk outside your task, report it rather than fixing it quietly.

See [REVIEW.md](REVIEW.md) for the review checklist.

## Personal Configuration

Keep personal preferences and machine-specific guidance in git-ignored `*.local` files or directories, such as
`AGENTS.local.md`, rather than here.
