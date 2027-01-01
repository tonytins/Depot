# depot-render

Draws a document with Hudini, and says where everything went.

## Overview

`depot-render` draws a UIScript (`.uix`) or Maxis `.uis` document with [Hudini](https://github.com/tonytins/Hudini),
writes the picture as a PNG, and reports where Hudini placed each visual and control as JSON. Depot draws its canvas
with it, and anything else can too: a script that keeps screenshots of a game's interfaces, a test that checks
nothing overlaps, or another editor.

It needs a display, even though its window stays hidden, since raylib needs one to draw. Without a desktop, run it
on a virtual display such as Xvfb.

## Drawing one document

```sh
depot-render <document> --output <file.png> [--theme depot|depot-light|standard|standard-light] [--title <text>] [--format uix|uis] [--appearance <file>] [--game <folder>] [--tab <name>] [--pane <name>] [--reveal <name>]
```

| Option | What it does |
| --- | --- |
| `<document>` | The document to draw. |
| `-o`, `--output` | Where to write the PNG. Required. |
| `--theme` | The look: `depot` (the default), `depot-light`, or Hudini's own `InterfaceTheme.standard` and `standardLight`, as `standard` and `standard-light`. `depot` and `depot-light` are Depot's own looks, an appearance's dark and light themes over `standard` (`DepotLooks.swift`). |
| `--title` | The title a window's bar shows. Defaults to the document's file name. |
| `--format` | How the document is written. Defaults to `uis` for a `.uis` file, and `uix` for anything else. |
| `--appearance` | A Hudini [appearance](https://tonytins.github.io/Hudini/documentation/hudini/themes-and-appearances/) the document is read with, as a game reads its windows: its images, styles, and fonts, which the document may name without declaring, and its scroll bar art. Its `<Theme>`s apply over the look, as they would in the game: the one without a mode, then the one for the look's mode, `light` for `depot-light` and `standard-light`, and `dark` for `depot` and `standard`. A `.uis` file is read without it. |
| `--game` | The folder of the game the document is in. The [scenes](#scenes) it places can be anywhere in there. Defaults to the document's own folder. |
| `--tab` | The tab to show, by name: its toolbar item shows held down, and only its controls and visuals, and those in no tab, are drawn. Defaults to the document's first. |
| `--pane` | The pane to show, by name, as `--tab` is. Defaults to the document's first. |
| `--reveal` | A control, visual, box, stack, or instance to bring into view on its scrolling page, by name. Pages are at their tops otherwise. Something on no page changes nothing. |

It prints the [frame map](#the-frame-map) on standard output, and anything wrong on standard error.

| Exit status | Meaning |
| --- | --- |
| 0 | Drawn. |
| 1 | It couldn't draw: the document or the appearance couldn't be read or Hudini refuses it, its size can't be drawn, the PNG couldn't be written, or there's no display. |
| 64 | The command line doesn't make sense, such as no document, no `--output`, or `--serve` with a document, `--tab`, `--pane`, or `--reveal`. |

## Serving requests

```sh
depot-render --serve
```

With `--serve`, it keeps its window open and reads one JSON request per line from standard input, answering each
with one line on standard output, so a caller can draw as often as someone types without starting raylib each
time. It runs until standard input ends.

A request is an object with these fields:

| Field | |
| --- | --- |
| `document` | The document's text, for one that isn't saved. |
| `path` | A document on disk. Give `document` or `path`, not both. |
| `format` | `uix` or `uis`. Defaults as on the command line. |
| `theme` | `depot`, `depot-light`, `standard`, or `standard-light`. Defaults to `depot`. |
| `title` | The title a window's bar shows. Defaults to the file name, or nothing. |
| `directory` | The folder image paths start from. Defaults to the document's folder. |
| `appearance` | A Hudini appearance file the document is read with, as `--appearance` is. |
| `game` | The folder of the game the document is in, as `--game` is. Defaults to `directory`. |
| `tab` | The tab to show, as `--tab` is. A tab the document doesn't have is an error. |
| `pane` | The pane to show, as `--pane` is. A pane the document doesn't have is an error. |
| `scroll` | How far down each scrolling page is, in pixels, by the page's name, such as `{"page": 120}`. One that's left out is at its top, and a page goes no further than its end. A name that isn't a page's is an error. |
| `reveal` | A list of names to bring into view on their scrolling pages, one after another, as someone scrolling to each would. A page moves only as far as it must, so naming what was shown last before what's wanted next keeps it from jumping. Pages start from where `scroll` puts them. A name the document doesn't have is an error. |
| `output` | Where to write the PNG. Required. |

```json
{"document": "<UIScript version=\"1\"><Window width=\"200\" height=\"100\"/></UIScript>", "theme": "depot", "output": "/tmp/canvas.png"}
```

Each answer is `{"frames": {...}}`, the frame map, or `{"error": "..."}`, a sentence saying what's wrong. A request
that fails is answered with its error, and the next line is read as usual. Blank lines are skipped.

## Scenes

A document can place others with [`<Instance>`](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#instances).
`depot-render` reads them from disk as they were last saved, each time it draws.

- Their paths start from the document's folder, which for a `document` sent as text is `directory`. Without one, a document
  that places a scene is an error.
- A scene has to be in the game's folder. Without `game`, that's the document's own folder and what's in it.
- A scene that's missing, outside that folder, larger than 4 MiB, or refused by Hudini is an error that names its file.
- Rows come from a game while it runs, so an instance that repeats is drawn with three examples, named `1`, `2`, and `3`,
  with what the scene says in each.
- A document that is a scene itself can be drawn too, with nothing behind it or around it.

## The frame map

Positions are in the picture's pixels, from its top-left corner. A window's picture includes the 30-pixel title bar
Hudini's `WindowFrame` draws, so its controls sit below it, and its sidebar, if it has one, so they sit beside that
too. A drawer's and a shell's have a bar across the top only when there's something to go in it. A drawer's picture is
wider than the drawer by the handle that closes it, on the side that faces the game.

Whatever the document doesn't draw on is clear, such as what's behind a shell without a style.

```json
{
  "kind": "window",
  "width": 200,
  "height": 130,
  "content": {"x": 0, "y": 30, "width": 200, "height": 100},
  "elements": [
    {"name": "ok", "element": "Button", "frame": {"x": 10, "y": 40, "width": 80, "height": 24}, "hidden": false}
  ],
  "missingImages": [],
  "missingStrings": [],
  "ignoredAttributes": ["Button.sparkle (line 3)"],
  "notes": []
}
```

| Field | |
| --- | --- |
| `kind` | `window` for a `<Window>`, drawn in a `WindowFrame`; `panel` for a `<Panel>`, drawn in its style, or on a plain fill without one; `drawer` for a `<Drawer>`; `shell` for a `<Shell>`; `scene` for a `<Scene>`. |
| `width`, `height` | The picture's size. |
| `content` | Where the document's own content is: below any bar, and beside any sidebar or handle. |
| `sidebar` | Where the sidebar is, for a window or shell with one; absent otherwise. Hudini draws it on the left, whatever its `edge`. |
| `tab` | The tab shown, for a document with tabs; absent otherwise. |
| `pane` | The pane shown, for a document with a sidebar of panes; absent otherwise. |
| `elements` | Every box, stack, visual, control, and instance, and every scrolling page, in the order Hudini draws them, so later ones are in front: what's on no page, then each page followed by what's on it. |
| `missingImages` | Images the document names that couldn't be loaded, which Hudini outlines in red. |
| `missingStrings` | Strings the document names, which `depot-render` can't look up yet. |
| `ignoredAttributes` | Attributes Hudini didn't recognize, as `element.attribute (line n)`. One in a scene the document places comes after the scene's path, as `parts/icon.uix: Text.sparkle (line 5)`. |
| `notes` | What a `.uis` file held that Hudini couldn't represent, as `line n: message`, after its path if it's placed as a scene. |

Each element has these fields:

| Field | |
| --- | --- |
| `name` | Its name in the document. |
| `element` | Its element in the document, such as `Button`, `Visual`, `HStack`, `Scroll`, or `Instance`. |
| `frame` | Where Hudini places it. For a control in a grid, that's its cell. On a scrolling page, it can be past the page's edges. |
| `clip` | The part of `frame` its scrolling page shows; absent when the page doesn't cut it off. |
| `hidden` | Whether the picture doesn't show it: it's in a tab or pane that isn't shown, its grid has no cell for it, its page is scrolled away from it, it's a box around an empty stack, or it starts hidden, which only a `.uis` file has. What's in something that isn't shown is hidden too. |
| `rows` | For an instance that repeats, where each row that shows is, as much of it as its page shows. `frame` goes around them all. Absent for anything else. |
| `scrolled`, `scrollable` | For a scrolling page, how far down it is, and how far down it goes, in pixels, which is 0 when all of it fits; absent for anything else. |

A stack draws nothing of its own, so it comes before what it holds. A form has no place of its own, so it isn't listed,
and what it holds is.

An instance is one thing. What's inside is its scene's, and isn't listed.

```json
{"name": "saves", "element": "Instance", "frame": {"x": 180, "y": 20, "width": 130, "height": 196}, "hidden": false,
 "rows": [{"x": 180, "y": 20, "width": 130, "height": 60}, {"x": 180, "y": 88, "width": 130, "height": 60}, {"x": 180, "y": 156, "width": 130, "height": 60}]}
```

Before 2026-12-10, when grids held `<Item>`s, a grid's entry also had `items`, its items' cells. A grid's controls
are elements now, so `depot-render` no longer writes `items`; a reader that still looks for it finds none.

```json
{"name": "tools", "element": "Grid", "frame": {"x": 10, "y": 50, "width": 88, "height": 64}, "hidden": false},
{"name": "road", "element": "Button", "frame": {"x": 10, "y": 50, "width": 42, "height": 30}, "hidden": false}
```

Toolbar items and the title field aren't in `elements` yet.

Since 2026-12-31, `kind` can be `drawer` or `shell`, and `elements` has boxes, stacks, and scrolling pages. A reader from
before finds `element` names it doesn't know, which it can skip.

Since 2027-01-01, a request can have `scroll`, and a page has `scrolled` and `scrollable`. A `depot-render` from before ignores
the one and leaves out the others, so a caller that finds no `scrollable` knows it can't scroll.

Also since 2027-01-01, `kind` can be `scene`, `element` can be `Instance`, and a request can have `game`. A `depot-render`
from before refuses a document with a scene in it.

## Limits

- A document is read only up to 4 MiB, and a picture is from 1 to 8192 pixels on each side.
- Text is drawn in raylib's default font, unless the appearance names
  [fonts](https://tonytins.github.io/Hudini/documentation/hudini/using-fonts/), whose paths are read as files relative
  to the appearance's folder. A font that isn't found draws in the theme's font.
- String references show their table and index, as Hudini shows a string its host can't find.
- Image paths are read as files relative to `directory`, then to the appearance's folder, where an appearance's own
  images are. Images that aren't found are outlined in red.
- Rounded corners are drawn without antialiasing, which a game can turn on.

## See Also

- [Appearances](../designing/appearances.md)
- [The UIScript format](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md)
