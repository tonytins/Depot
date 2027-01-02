# Project Guidelines for Coding Agents

## Project structure

Depot is a game designer by Tony Bark, for games that are all interface. A game is a folder of UIScript documents, scripts
in Lua, and pictures, played with [Hudini](https://github.com/tonytins/Hudini). Depot also designs the windows of games
written in Swift with Hudini. The app is written in C# with Avalonia, and its canvas is drawn by Hudini itself, through a
Swift program called `depot-render`.

This file is for coding agents. [The docs](docs/README.md) and [the guide](book/src/index.md) are the guidelines for people, and
have the last word where this differs. Read the page for the work at hand rather than all of them.

| Working on | Read |
| --- | --- |
| Finding where something lives | [docs/architecture.md](docs/architecture.md) |
| Why it's built this way | [docs/design](docs/design/README.md) |
| What comes next | [docs/ROADMAP.md](docs/ROADMAP.md) |
| What's already known to be wrong | [docs/known-issues.md](docs/known-issues.md) |
| Building or checking a change | [Build and test](#build-and-test) and [Visual checks](#visual-checks) |
| How Depot looks, behaves, or reads | [Interface](#interface), [User experience](#user-experience), and [Voice](#voice) |
| The canvas, or how Depot and `depot-render` talk | [depot-render](book/src/reference/depot-render.md) and [Staying faithful to Hudini](#staying-faithful-to-hudini) |
| The reader, the inspector, or a new element | [The spec](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md) and [The format](#the-format) |
| Opening, saving, or undo | [Never lose work](#never-lose-work-outranks-feature-work) |
| What a game is, `depot-player`, or `depot-export` | [game.xml](book/src/reference/game-xml.md), [depot-player](book/src/reference/depot-player.md), and [depot-export](book/src/reference/depot-export.md) |
| Scripts, or what a game remembers | [Writing Scripts](book/src/games/scripts.md), and what it links to |
| Packages | [deploy/README.md](deploy/README.md) |
| Reviewing a change | [REVIEW.md](REVIEW.md) |

- `src/Depot` is the app. It holds the window, and the designer, rendering, documents, logging, and menus in folders of
  their own.
- `src/Depot.Interface` reads UIScript, and edits a document's text in place. It refers to nothing but .NET and CSTNet.
- `depot-core` is a Swift package that opens a document or a game, with its appearance, pictures, and fonts. It opens no
  window, and knows nothing of scripts.
- `depot-render` is a Swift package over the core that draws a document with Hudini, and says where everything went.
- `depot-player` is a Swift package over the core that plays a game, and runs its scripts.
- `depot-export` is a Swift package over the core that makes a game into a program of its own, with the player in it.
- `tests/` covers both .NET projects, and each Swift package has its own `Tests`. `tests/Fixtures` holds Hudini's
  example documents, which every suite reads.
- `examples/` holds documents made in Depot, with their art. Change one in Depot, since that's what it shows off.
- `src/Depot/Starter` is the lemonade stand a new game can start as. `depot-player`'s tests play it.
- `book/` is the guide for people using Depot, made with mdBook and published to GitHub Pages. `docs/` is for people
  working on it.
- `deploy/` makes Depot's packages, with Velopack. It has the licences that go in them, so a new dependency is added there too. One of
  `depot-player`'s is also added to `depot-export/Sources/DepotExport/Licences.txt`, which goes with exported games.
- `.agents/skills/` holds the guides to .NET, Swift, raylib-swift, and Hudini.

## Build and test

```sh
dotnet build Depot.slnx                              # no warnings; they're errors
dotnet test --project tests/Depot.Interface.Tests
dotnet test --project tests/Depot.Tests
for p in depot-core depot-render depot-player depot-export; do (cd $p && swift build && swift test); done    # after a change to any
mdbook build book && book/check-links.py             # the guide, in artifacts/book
dotnet run --project src/Depot -- document.uix       # the app, drawing with the depot-render build beside it
```

- `depot-render` and one of Depot's tests need a display, and the test is skipped without one.
- Building the Swift packages needs raylib's native development libraries, such as the X11 and GL headers on Linux. `depot-player` needs zlib's there too.
- Passing tests don't prove Depot works. When a change affects what it shows or how it responds, run it and look.
- A new test fails without the change it covers. Check by breaking the code on purpose, then put it back by editing, not
  with `git checkout`, which has thrown away real work.
- A test fails because something is broken, not because a label or a colour was changed on purpose.
- Tests that touch Avalonia run inside `TestApp.Run`, on Avalonia's thread, even ones that only call a static method on
  a window class.
- Report the checks that ran, and anything important that couldn't be checked.

## C# and Swift

- Follow the `dotnet-guidelines` skill for C#, and `swift-guidelines`, `raylib-swift`, and `hudini` for the Swift packages.
  They're in `.agents/skills`. Where they disagree with this file, this file wins.
- In C#, nullable is on and warnings are errors. Swift uses the Swift 6 language mode.
- Comments say why, not what: `///` on types and members.
- `MainWindow` is the glue. Logic that doesn't need a window goes in `Designer/`, `Rendering/`, `Documents/`, or
  `Depot.Interface`, with tests.
- The Swift packages follow Hudini's `main` branch, each pinned in its own `Package.resolved`. Update them all together,
  since a test holds them to the same one. Read the pinned checkout in `depot-render/.build/checkouts`, since `main` may
  have moved on.

## Dependencies

Approved:

- Tony Bark's own packages, such as CSTNet, Hudini, raylib-swift, and Nightwing.
- Apple's packages, such as swift-argument-parser.
- ZIPFoundation, for packed games.
- Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.AvaloniaEdit, AvaloniaEdit.TextMate, and NLog.
- GitInfo for the version, and Velopack for packages, with its tool, `vpk`, at the same version.
- libxml2, inside the Linux programs, since Swift's Foundation needs it. Its version and checksum are in `deploy/libxml2.sh`.
- mdBook for the guide. Its version and checksum are in `.github/workflows/book.yml`.
- For tests, xunit.v3, Avalonia.Headless, and Avalonia.Skia.

Anything else needs Tony Bark's approval. A new dependency or a version bump is a change of its own, called out in the
commit message.

## Staying faithful to Hudini

What's designed is what the game draws. That's the reason Depot exists.

- **Hudini draws the canvas,** through `depot-render`. Never draw an approximation of a control in C#.
- **The canvas and the game open documents the same way,** through `depot-core`. What both need goes there, not in one of
  them.
- **Hudini says where things are.** The selection comes from `depot-render`'s frame map, not from reading `x` and `y` in
  the document.
- **A designer edit is read back as Hudini would read it,** and refused if Hudini wouldn't. The text can say anything.
- **`.uis` files are shown, never written.**
- **`depot-render`'s protocol is for other programs too.** Keep additions optional and old requests working. Check a
  request's sizes and lengths, and that it names exactly one document, before reading or drawing.
- **Standard output carries only the frame map or answers.** Messages go to standard error.
- When Hudini is missing something reusable, raise it with Hudini rather than patch a copy.

## The format

Hudini keeps [the UIScript spec](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md), and Depot follows it.

- `UIScript.cs` reads the format, and `UIScriptSchema` says what the inspector can offer. Change them together.
- What Depot reads but doesn't design is in `UIScriptSchema.NotDesigned`, and a document with it opens as text only,
  saying why. Take an element out of there once it can be designed.
- When the spec and the reader disagree, say so. Don't diverge quietly.
- Refuse a document that can't be read, and say what's wrong and on which line. Never show a guess.
- Keep what Depot doesn't recognize. An attribute it can't read stays in the text and shows under Other.

## Interface

For what isn't said here, go by [Apple's guidelines](https://developer.apple.com/design/human-interface-guidelines).

- **Let the canvas lead.** It has the most room and the plainest background, and nothing of Depot's on it is mistaken for
  the game's. Tools go beside it and keep their places, whatever is selected.
- **The accent is for state:** what's chosen or focused, and the button that answers. It never decorates. The selection's
  blue is only for the selection.
- **One thing is selected everywhere:** on the canvas, in the outline, in the inspector, and in the text. Selecting
  something that's out of sight shows it.
- **One action is one step of undo:** a whole drag, not each pixel. Escape stops a drag, and everything is as it was.
- **Say a problem once, where it happened.** The status bar has what just happened, and the log keeps the rest. A dialog is
  only for a question that has to be answered before going on.
- **Draw with roles,** such as `secondaryText` or `accent`, from `App.axaml`. A hex colour in code is for something that
  must be exactly that colour, such as the canvas's selection blue, and says why.
- **Depot's colours are its window's alone,** in `App.axaml`, and `LookTests` holds the roles to their contrast. The canvas
  draws in Hudini's standard look, light or dark, under the game's appearance.
- **Every command is in the menus** (`MainWindow.BuildMenus`). The title bar keeps only what's used constantly, or shows
  what's in use.
- **Words go in the table,** `src/Depot/uitext/english.dir/_100_depot.cst`, with a key in `TextKeys`: labels, menus,
  tooltips, hints, and messages. Programmer errors, and the text Depot writes into documents, stay in code.
- **Tests never copy the table's words,** so words and translations can change without breaking one. Find a menu item or
  check a message by its key, with `Words.Get(TextKeys.…)`, or `Said.Pattern(TextKeys.…)` when a value can't be known.
- **Test Depot's side of the table, not CSTNet.** An entry no key names is only a warning, which
  `dotnet run --project tests/Depot.Tests` prints and `dotnet test` doesn't.

## Golden Rules

### Design process

- **Iterate.** A first design or name is a draft. Rebuild clumsy parts as understanding improves.
- **Ask when a decision is open**, and explain the reasoning behind what you suggest. A request that starts a discussion
  ("discuss", "brainstorm", a question) gets an answer, not code.
- **Try a window as a mockup first.** Tony Bark decides how Depot looks and feels, and it's cheaper to change a picture.
- **Do one thing.** Give each type, control, and command one clear purpose. Split separate jobs instead of growing an old
  one with unrelated options.
- **Let real use shape it.** Hudini's games are what Depot is for. Try a feature on one of their documents, and let that
  change it.
- **Keep it simple.** When approaches meet the same need, prefer the one with fewer parts, assumptions, and special
  cases. Keep complexity when a real requirement needs it, and don't add machinery for a feature nobody has decided on.
- **Say what you're unsure of**: assumptions, unchecked behaviour, and what needs testing.

### Never lose work (outranks feature work)

- **The text is the only copy.** The canvas, the outline, and the inspector are read from it. Every change, typed or
  designed, is a change to the editor's text, so Undo takes it back. Designer edits go through `UIDocument` and
  `MainWindow.Apply`, never around them.
- **Save exactly what's written,** through a temporary file, so a failed save leaves the file as it was. Comments,
  spacing, and the order of attributes stay as they were.
- **Ask before unsaved changes are lost,** by closing or by opening another document.
- **Never save over another program's change** without asking. `DocumentFile.Save` refuses, and `MainWindow.Outside` asks.
- **Report every failure and carry on.** Don't swallow one, substitute a silent default, or show success for something
  that didn't happen.
- **Check what crosses a boundary:** files, what's typed in a field, `depot-render`'s answers, and sizes, before using
  them.
- **Don't wait on drawing.** Bound every wait on `depot-render`, and never show a late answer for another document.
- A new kind of failure needs a focused test that triggers it.

### User experience

Someone will try the odd thing. Have an answer for it, leave them a way out, and take away friction that isn't part of
designing.

**Foresee it.** Before calling a feature done, try it:

- with an empty document, one Hudini refuses, a `.uis` file, and one with hundreds of elements;
- with nothing selected, and with the window itself selected;
- twice in a row, halfway through a drag, and while the text has a mistake in it;
- on something another part of the document depends on, such as a style, a tab, or a pane that's in use;
- where it can't apply, such as dragging something whose place Hudini decides.

Then let it work when it does no harm, or refuse it before anything changes and say why where they tried it.

**Leave no dead ends.**

- A mistake in the text never locks someone out: the text can always be edited, and Undo always works.
- Turn off what can't be used now, and leave it where it is, so nothing jumps. Say why once.
- Keep the last good picture on show while the text can't be drawn, and make it plain that it's old.
- When something goes wrong outside Depot, such as `depot-render` missing, say what still works and what would fix it.

**Respect their time.**

- Prefer Undo to a question. Ask only about what can't be undone, and say what would be lost.
- Offer what the document already has, such as its styles and tabs, instead of asking someone to type a name.
- Take what's clearly right in another form. Refuse the rest beside the field, and keep what was typed.
- Keep the selection, the scroll position, and what's shown through an edit, a redraw, and an undo.
- Do the common job ten times in a row: add a control, place it, and name it. Fix what grates by the tenth.

**Let everyone in.**

- Everything the mouse can do, the keyboard can too, and it's plain which part has the keyboard.
- Never rely on colour alone to say something.
- Don't need fine aim. Whatever can be dragged can also be typed or nudged.

Report a dead end or friction you notice outside the task rather than fixing it quietly.

### Separate concerns

When a design gets complicated, look for two jobs being done as one. Pull them apart into pieces that each decide one
thing. `PreviewQueue` decides which picture is drawn next and knows nothing of the window, and `Renderer` draws it and
knows nothing of the queue.

- **Give each decision one owner**, and have everything else ask it. Two places that both decide will disagree.
- **Split by what changes for different reasons:** what a document says, how it's drawn, how it's edited, and what Depot
  calls things.
- **Keep the rule apart from what carries it out**, so the rule can be tested with no window open.
- **Pass plain values across the line.** If one side has to know how the other works, the line is in the wrong place.
- **Add a piece before another case.** When a third kind joins a rule written for two, take the rule out first, and the
  new kind becomes one more value handed to it.
- **Split when there are two concerns, not to be tidy.** A layer that only passes things along separates nothing.

### Reduce cognitive complexity

- Write code a reader can follow without holding too much in mind.
- Make the flow easy to follow: avoid deep nesting, hidden control flow, and compressed logic.
- Keep necessary complexity visible rather than hiding it behind indirection or shorter syntax.
- Refactor when the result is easier to understand, not merely shorter, and keep the behaviour.

### Voice

Trust the reader. Lead with the outcome, explain only what matters, and stop. Write in Canadian English: docs, comments,
and everything a person reads. Names in code follow .NET and Swift, such as `Color`.

How an agent writes what a person using Depot reads. Tony Bark and other developers write it however they like.

- Say what happened, and add only the context someone can't see. Leave out advice, tips, jokes, blame, and apologies.
- Label things, and leave the teaching to the guide. Depot never explains how to use what's plainly on the screen, as in
  `To choose a colour, click a colour`, and has no tours or steps.
- When someone would be stuck otherwise, state the fact that gets them out, such as where Depot looks for a missing
  program, rather than tell them what to do.
- Keep hints short, such as `Nothing selected.`
- Don't name Hudini, or expect anyone to know how Depot works inside. Say `Depot can't read that`, not `Hudini wouldn't
  read that`. Name a part such as `depot-render` only when someone needs the name to fix what's wrong.
- Name the thing: the file, the element, the line.
- Buttons, menu items, tabs, and window titles are in title case. Labels, descriptions, and questions are in sentence
  case.
- Name a button for what it does, such as `Don't Save`, not `No`.
- Say what a choice would lose. That's context, not advice.
- Use the format's names for its parts, such as Popup or Drawer, since they're what someone writes in the text.

### Credits

Describe Depot in its own terms. Credit a larger inspiration once, in the README or the design note, and directly derived
code beside it, in a comment.

### Visual checks

Look at every change to what Depot shows. If DistroBox, Docker, or Apple Container are available, run anything that opens
a window within a container, on a display number that's free, and never on the owner's desktop.

```sh
Xvfb :99 -screen 0 1400x900x24 -nolisten tcp &
export DISPLAY=:99
```

`import` captures the window, and `xdotool` clicks, drags, and types. Look in light and in dark, and at the smallest size
the window allows. macOS's title bar and global menu can't be checked this way, so say so. If none of these are
available, stop and say so.

## Versions and releases

`GitInfo.txt` holds the base version, and the last number counts the commits since it changed.

- **Before 1.0,** releases are `0.2`, `0.3`, and so on, with no feature bands. An agent can bump the minor version in the
  first commit of a release the roadmap has planned.
- **From 1.0,** the last number uses feature bands: `1xx`, `2xx`, and so on.
- **The major version** is Tony Bark's to bump.
- Say so in the commit message when the version changes.
- Split a release into phases, usually three to five, each of which leaves Depot working. Name the release and phase at
  the end of a commit's subject, such as `(0.2, phase 1)`.
- Tony Bark decides what a release holds, what it's called, and when it ships.

## Keeping docs current

Describe only what works today. Plans belong in the roadmap.

- [README.md](README.md) when what Depot is, or how it's built, changes. It's for someone deciding whether to try it, so how
  to use Depot goes in the guide. Never keep text in a comment there.
- [The guide](book/src/SUMMARY.md) when what someone using Depot sees or does changes. A page that isn't written yet has
  no link in `SUMMARY.md`. Link to files outside `book/src` by their address on GitHub.
- [docs/ROADMAP.md](docs/ROADMAP.md): tick what landed. Leave scope to Tony Bark.
- [docs/architecture.md](docs/architecture.md) when a part is added, moved, or depends on something new.
- [docs/design](docs/design/README.md) before a larger change, with a design of its own, and when a smaller decision is made or
  reversed, in the design it belongs to. Its README says how to write one. The archive isn't added to.
- [docs/known-issues.md](docs/known-issues.md): a problem that outlasts the work that found it, and one that's settled.
  It says how to write one.
- The guide's reference pages are the only account of what they cover:
  - [game.xml](book/src/reference/game-xml.md), [depot-player](book/src/reference/depot-player.md), and
    [depot-export](book/src/reference/depot-export.md);
  - what scripts [hear](book/src/reference/events.md), what [`ui`](book/src/reference/ui.md) and
    [`game`](book/src/reference/game.md) do, and what they [remember](book/src/games/memory.md);
  - [depot-render](book/src/reference/depot-render.md)'s command line, protocol, and frame map;
  - [shortcuts](book/src/reference/shortcuts.md).
- [deploy/README.md](deploy/README.md) when how packages are made or opened changes.
- [docs/contributing.md](docs/contributing.md) and [REVIEW.md](REVIEW.md) when the rules change, and this file with them. People
  are never sent to this file, so what they need to know goes in the docs.

State breaking changes, new dependencies, and anything you couldn't check in the commit message. If you notice a risk
outside your task, report it rather than fixing it quietly, and suggest it for the known issues.

Never commit build output, such as `bin/`, `obj/`, `.build/`, `TestResults/`, or `artifacts/`.

## Personal configuration

Keep personal preferences and machine-specific guidance in git-ignored `*.local` files or folders, such as
`AGENTS.local.md` or `stash.local/`, rather than here. Check for relevant local guidance before environment-specific
work.
