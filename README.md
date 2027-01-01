# Depot

Depot (working title) is a designer for the [UIScript](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md)
documents that [Hudini](https://github.com/tonytins/Hudini)'s games read. It's a spin-off of Roundhouse,
VentureOS' IDE, and draws its canvas with Hudini itself, so what you see is what you get.

<!--
Depot shows the canvas over a document's text, which can be hidden, and redraws the canvas as you type, in the look you choose:
Depot's own, its light twin, or Hudini's standard one. You design on the canvas, and every change is a change to
the text, which you can always edit by hand. It edits and saves UIScript (`.uix`) documents, and shows Maxis
`.uis` files without changing them.

Depot holds documents to the UIScript spec, which Hudini keeps and reads all of but submenus. Depot doesn't design
menus or status items yet, so a document with them opens as text only, saying why, as does one Hudini would refuse.

## Using Depot

```sh
dotnet run --project src/Depot -- path/to/document.uix
```

Without a document, Depot starts with its welcome window, which lists the games and documents opened or saved
lately and starts a new game, window, panel, drawer, or shell. A document on the list opens with the appearance it was last read with. The list is in
`Depot/recent.json`, in the folder the system gives a program for its data, such as `~/.local/share` on Linux.

Depot's commands are in its menus: in the desktop's global menu bar where it has one, such as KDE's or macOS's, and
behind ☰ at the left of the title bar where it doesn't. The title bar also holds Undo, Redo, and the appearance, whose
button has the looks too.

The outline is at the left, the canvas in the middle over the text, and the inspector at the right over the elements to
add. The bar under the canvas says what the selection is in, sets the zoom, and shows or hides the text and the log. For a
shell the game shows through, it also puts dark or light behind the canvas.

File ▸ New Window (Ctrl+N) and File ▸ New Panel (Ctrl+Shift+N) start an untitled document: a blank 320×240 window,
or a 1024×160 panel along the bottom of the screen. New Drawer and New Shell start a drawer from the left edge, and a
shell, which covers the whole screen. File ▸ Open (Ctrl+O) opens a document. With more than one open, each has a tab,
with its own undo; Ctrl+Tab goes to the next, Ctrl+W closes one, and File ▸ Save All (Ctrl+Alt+S) saves them all. File ▸ Save
As… (Ctrl+Shift+S) saves under a new name, adding `.uix` to a name without an extension, and Save on an untitled
document asks for a name the same way. Until it's saved, an untitled document can't find images or strings beside
it, and the status bar says so. File ▸ Save (Ctrl+S) saves the text exactly as it's written, even text Hudini
won't read, which the status bar then warns of. The status bar also says what Hudini ignores or can't find, and
why a document can't be drawn; while it can't, the last picture stays, faded. The log keeps what Hudini
ignored or couldn't find as it appears, and what `depot-render` says on standard error.

When another program changes a document or script that's open, Depot shows the new one once you're back, and Undo brings
back the old. If it was changed in Depot too, Depot asks which to go on with, and doesn't save over the other until then.

### Games

File ▸ New Game… makes a game: a folder named after it, with a screen, its script, an appearance, and the `game.xml` that
says what it is. It starts as the lemonade stand from [Hudini's tutorial](https://tonytins.github.io/Hudini/tutorials/hudini/),
which plays as it is, so there's something to change from the start. The welcome window's first tile does the same.

Depot opens a [game](docs/game-file.md) from its `game.xml` with File ▸ Open, or from its folder on the command line. A
game takes the place of what's open, and its files are listed over the outline: its documents, each with its
[script](docs/scripts.md) under it, and its pictures, fonts, and appearance. Click a document or a script to open it.
Double-click anything else to open it in the computer's own program for it. The + adds documents, and copies pictures into
the game's `art` folder without replacing any.

A document opened by itself is drawn without its game's appearance, and can't always find its scenes. When there's a game in
its folder or one above, Depot offers to open that, and goes back to the document in it. So does File ▸ Open This Document's
Game.

The canvas draws a game's documents as they're played, with the game's appearance over Hudini's own light or dark look.
Game ▸ Game Settings changes those, the game's name, and the document it starts with.

A document's script is in the pane under the canvas, beside the text and the log. The inspector says which line answers the
selection, and goes to it. Add to Script writes a place for one that nothing answers yet. ⇕ gives the pane the whole
middle, and Ctrl+Shift+E does too. A script's file is made when something in it is first saved. Save saves a document and
its script together, and Undo takes back whichever was worked on last.

Play (F5) saves everything that's changed and plays the game in a window of its own, with `depot-player`. Stop (Shift+F5)
ends it, and what it remembers is saved. What its scripts print, and what goes wrong, is in the log. The first mistake in a
script marks it in the files, and the status bar has a button that goes to its line.

### On the canvas


- Click to select a control, a picture, or the window, a grid's controls among them; between a grid's controls
  selects the grid. The outline selects anything, such as a style or a toolbar item, which Hudini doesn't report a
  frame for.
- The canvas shows one tab and one pane at a time, the first of each, as a game does. Selecting something in another
  one, the tab or pane itself, or the toolbar item that switches a tab shows that one instead, and the status bar
  says which is showing.
- Drag to move, or drag a handle to resize. The outline follows the pointer at once, and Hudini's picture as soon
  as it's drawn. The window and panel resize by their right and bottom edges.
- Drag something onto a stack or a grid to put it there, or along one to move it; a line shows where it goes. Escape
  stops a drag, and otherwise selects what the selection is in.
- The arrow keys move by a pixel, with Shift by 10. Delete deletes, Ctrl+D duplicates with everything inside, and Ctrl+]
  and Ctrl+[ move in front of or behind the next control.
- What's in a stack or a grid is placed by it. Ctrl+] and Ctrl+[ move it a place later or earlier, as do the arrow keys
  along a stack. In a stack, the right and bottom edges resize it.
- Ctrl+Shift+] moves the selection into the nearest stack, grid, form, page, tab, or pane beside it, and Ctrl+Shift+[
  moves it back out.
- Click a tile under Add, or drag it to its place on the canvas. The Insert menu has those and the rest, such as a form,
  a toolbar item, or a title field. What's added without dragging goes in what's selected if that can hold it, and beside it otherwise. A box added with a
  stack selected goes around the stack, and a new grid starts with three placeholder buttons.
- File ▸ New Scene starts a [scene](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene), a part
  that other documents place. Insert ▸ Scene places one, and so does dragging it from the game's files onto the canvas.
- A placed scene is selected, moved, and resized as one thing, and the inspector has its properties. Double-click it, or
  press Ctrl+Shift+O, to open the scene. It's drawn as it was last saved, and one that repeats is drawn with three example
  rows.
- In a scene, the inspector has the parts of what's selected that can be changed where the scene is placed. Name one to
  make it a property.
- A scrolling page scrolls with the wheel, with Page Up and Page Down when it or something on it is selected, and to what's
  selected in the outline.
- The inspector edits the selection's attributes; an empty field removes one. Attributes Hudini doesn't read are
  kept under Other.
- Undo (Ctrl+Z) and Redo (Ctrl+Shift+Z) take back any change, typed or designed; a whole drag is one change.

A game can read its windows with a Hudini [appearance](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#appearances):
one file holding the images, styles, and scroll bar art they share. A window that names a shared style or image
doesn't read without it, so Depot can read and draw documents with one too. In a game, that's the game's. Otherwise, choose it from the appearance button
in the title bar or View ▸ Appearance, or start Depot with it:

```sh
dotnet run --project src/Depot -- --appearance path/to/appearance.xml path/to/document.uix
```

Depot then designs such a window, and draws it with the appearance's scroll bar art and fonts, and in its colors
where it has a `<Theme>`, as the game does: its light theme in the light looks, and its dark one in the others. A `.uis` file
is read without one, as Hudini reads it.

Depot draws with `depot-render`, which it looks for in this order: the path in `DEPOT_RENDER`, beside Depot itself,
the newer of `depot-render/.build/release` and `depot-render/.build/debug` in the checkout Depot runs from, and the
`PATH`. Without it, Depot edits text but can't draw. It looks for `depot-player` the same way, with `DEPOT_PLAYER`.

## Layout

- `src/Depot`: the app, in C# with Avalonia, for Linux, macOS, and Windows.
- `src/Depot.Interface`: Depot's own copy of the UIScript reader and the document model it edits through, taken
  from VentureOS's `Venture.OS.Interface`, held to the spec (`UIScriptSchema`).
- `depot-core`: a Swift package that opens documents and games, for the next two.
- `depot-render`: a Swift package that draws a document with Hudini, for the canvas.
- `depot-player`: a Swift package that plays a game.
- `tests`: the tests for both .NET projects, and `tests/Fixtures`, Hudini's example documents, which every suite
  reads; `depot-render`'s tests are in its package.
- `examples`: games made in Depot, to open and look around in.
- `deploy`: the script that makes its packages, with its icon and the licences that go in them.
-->
## depot-render

`depot-render` draws a UIScript or `.uis` document with Hudini, writes the picture as a PNG, and prints where Hudini
placed each visual and control as JSON. Depot keeps it running with `--serve`, and other programs can use it too.

```sh
depot-render budget.uix --output budget.png                       # in the depot look
depot-render budget.uix --output budget.png --theme depot-light   # or standard, Hudini's own
```

Its options, protocol, and limits are in [its reference](docs/depot-render.md).

## depot-player

`depot-player` plays a game: a folder with a [`game.xml`](docs/game-file.md) that names the document it starts with. It's
the start of making whole games in Depot. [Scripts](docs/scripts.md) in Lua, beside the documents, say what happens, and
what they remember is kept between plays. For now, they're written in an editor of your own.

```sh
cd depot-player
swift run depot-player ../examples/dress-up-zack
```

## Building

Depot needs the .NET 10 SDK; the Swift packages need Swift 6.3 and raylib's native development libraries, and build
against Hudini's `main` branch. On macOS, they need macOS 15 or later, as raylib-swift does.

```sh
dotnet build Depot.slnx
dotnet test --project tests/Depot.Interface.Tests
dotnet test --project tests/Depot.Tests
for p in depot-core depot-render depot-player; do (cd $p && swift build && swift test); done
```

## Packages

`deploy/package.sh` makes Depot's package for the computer it's run on, in `artifacts/packages`, with .NET, `depot-render`, and
`depot-player` inside, so nothing else needs installing. [Velopack](https://velopack.io) puts it together.

```sh
deploy/package.sh            # a zipped app on a Mac, an AppImage on Linux, or an installer and a zip on Windows
deploy/package.sh osx-x64    # on a Mac, for the other kind of Mac
```

Each has to be made on its own system, since Swift builds `depot-render` and `depot-player` only for the one it's on. It needs what
building does, plus `mksquashfs` on Linux, from `squashfs-tools`, and Git Bash on Windows. It builds in `artifacts/build`, or
the folder `DEPOT_BUILD` names, and the version is `GitInfo.txt`'s plus the commits since it changed.

The packages [aren't signed](docs/known-issues.md#dp-13-the-packages-arent-signed), so macOS and Windows warn before opening one. On
a Mac, try to open Depot once, then choose Open Anyway in System Settings ▸ Privacy & Security. It needs macOS 15 or later. Nobody has
made [the Windows ones](docs/known-issues.md#dp-12-depot-is-untried-on-windows) yet. Depot never looks for updates, and its icon is a
placeholder.

## Examples

- [Dress Up Zack](examples/dress-up-zack/README.md) is an old dress-up game, made again in Depot without any Swift.
- [Distro Tycoon](examples/distro-tycoon/README.md), about running a Linux distro, is made again on a desktop of its own, with an
  emulator to try each release in.

## Documentation

- [docs/ROADMAP.md](docs/ROADMAP.md): what's done, and what's next.
- [docs/architecture.md](docs/architecture.md): the parts of Depot, and how they work together.
- [docs/design.md](docs/design.md): why Depot is built this way, and what it leaves out.
- [docs/known-issues.md](docs/known-issues.md): what's wrong, and what to do meanwhile.
- [docs/game-file.md](docs/game-file.md): what a game is, and how it's played.
- [docs/depot-render.md](docs/depot-render.md): `depot-render`'s command line, protocol, and frame map.
- [AGENTS.md](AGENTS.md) and [REVIEW.md](REVIEW.md): how to work on Depot, and how changes are reviewed.

## License

Depot is licensed under the [Mozilla Public License 2.0](LICENSE), apart from what has a licence of its own beside it:

- `depot-core`, `depot-render`, and `depot-player` are under the [BSD 3-Clause License](depot-core/LICENSE).
- [Dress Up Zack](examples/dress-up-zack/README.md#licences) is in the public domain, its code under the Unlicense and its
  art under CC0 1.0. Its font is under the SIL Open Font License.
- [Distro Tycoon](examples/distro-tycoon/README.md#licence) is under the
  [GNU General Public License, version 3](examples/distro-tycoon/LICENSE), and its art under CC0 1.0. Its fonts are under the
  SIL Open Font License.
- The lemonade stand new games start as is in the public domain, so a game made from it is yours: its code under the
  [Unlicense](src/Depot/Starter/LICENSE) and its art under [CC0 1.0](src/Depot/Starter/art/LICENSE).
- `tests/Fixtures`, Hudini's examples, are under [Hudini's BSD 3-Clause License](tests/Fixtures/LICENSE).

Copies from before 31 December 2026 were under the GNU General Public License, version 3, and still are.
