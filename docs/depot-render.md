# depot-render

`depot-render` draws a UIScript (`.uix`) or Maxis `.uis` document with [Hudini](https://github.com/tonytins/Hudini),
writes the picture as a PNG, and reports where Hudini placed each visual and control as JSON. Depot draws its canvas
with it, and anything else can too: a script that keeps screenshots of a game's interfaces, a test that checks
nothing overlaps, or another editor.

It needs a display, even though its window stays hidden, since raylib needs one to draw. Without a desktop, run it
on a virtual display such as Xvfb.

## Drawing one document

```sh
depot-render <document> --output <file.png> [--theme depot|depot-light|standard] [--title <text>] [--format uix|uis] [--appearance <file>] [--tab <name>] [--pane <name>]
```

| Option | What it does |
| --- | --- |
| `<document>` | The document to draw. |
| `-o`, `--output` | Where to write the PNG. Required. |
| `--theme` | The look: `depot` (the default), `depot-light`, or `standard`, Hudini's own `InterfaceTheme.standard`. `depot` and `depot-light` are Depot's own looks, an appearance's dark and light themes over `standard` (`DepotLooks.swift`). |
| `--title` | The title a window's bar shows. Defaults to the document's file name. |
| `--format` | How the document is written. Defaults to `uis` for a `.uis` file, and `uix` for anything else. |
| `--appearance` | A Hudini [appearance](https://github.com/tonytins/Hudini/blob/main/docs/UISCRIPT.md#appearances) the document is read with, as a game reads its windows: its images, styles, and fonts, which the document may name without declaring, and its scroll bar art. Its `<Theme>`s apply over the look, as they would in the game: the one without a mode, then the one for the look's mode, `light` for `depot-light` and `dark` for `depot` and `standard`. A `.uis` file is read without it. |
| `--tab` | The tab to show, by name: its toolbar item shows held down, and only its controls and visuals, and those in no tab, are drawn. Defaults to the document's first. |
| `--pane` | The pane to show, by name, as `--tab` is. Defaults to the document's first. |

It prints the [frame map](#the-frame-map) on standard output, and anything wrong on standard error.

| Exit status | Meaning |
| --- | --- |
| 0 | Drawn. |
| 1 | It couldn't draw: the document or the appearance couldn't be read or Hudini refuses it, its size can't be drawn, the PNG couldn't be written, or there's no display. |
| 64 | The command line doesn't make sense, such as no document, no `--output`, or `--serve` with a document, `--tab`, or `--pane`. |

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
| `theme` | `depot`, `depot-light`, or `standard`. Defaults to `depot`. |
| `title` | The title a window's bar shows. Defaults to the file name, or nothing. |
| `directory` | The folder image paths start from. Defaults to the document's folder. |
| `appearance` | A Hudini appearance file the document is read with, as `--appearance` is. |
| `tab` | The tab to show, as `--tab` is. A tab the document doesn't have is an error. |
| `pane` | The pane to show, as `--pane` is. A pane the document doesn't have is an error. |
| `output` | Where to write the PNG. Required. |

```json
{"document": "<UIScript version=\"1\"><Window width=\"200\" height=\"100\"/></UIScript>", "theme": "depot", "output": "/tmp/canvas.png"}
```

Each answer is `{"frames": {...}}`, the frame map, or `{"error": "..."}`, a sentence saying what's wrong. A request
that fails is answered with its error, and the next line is read as usual. Blank lines are skipped.

## The frame map

Positions are in the picture's pixels, from its top-left corner. A window's picture includes the 30-pixel title bar
Hudini's `WindowFrame` draws, so its controls sit below it, and its sidebar, if it has one, so they sit beside that
too.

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
| `kind` | `window` for a `<Window>`, drawn in a `WindowFrame`; `panel` for a `<Panel>`, drawn on a plain fill. |
| `width`, `height` | The picture's size. |
| `content` | Where the document's own content is: below the title bar and beside the sidebar, or all of a panel. |
| `sidebar` | Where the sidebar is, for a window with one; absent otherwise. Hudini draws it on the left, whatever its `edge`. |
| `tab` | The tab shown, for a document with tabs; absent otherwise. |
| `pane` | The pane shown, for a document with a sidebar of panes; absent otherwise. |
| `elements` | The visuals, then the controls, in the order Hudini draws them, so later ones are in front. `element` is the element's name in the document, such as `Button`, `Grid`, or `Visual`. A grid is one element, with `items` listing its items' cells (below); `hidden` is set for one the picture doesn't show: one in a tab or pane that isn't shown, or one that starts hidden, which only a `.uis` file has. |
| `missingImages` | Images the document names that couldn't be loaded, which Hudini outlines in red. |
| `missingStrings` | Strings the document names, which `depot-render` can't look up yet. |
| `ignoredAttributes` | Attributes Hudini didn't recognize, as `element.attribute (line n)`. |
| `notes` | What a `.uis` file held that Hudini couldn't represent, as `line n: message`. |

A grid's entry also has `items`, the items that show, in order, each as `{"index": 0, "frame": {...}}`. `index` is
the item's place among the grid's `<Item>` elements, from 0, since an item needn't have a name, and `frame` is its
cell, without the title under it or the ring around a chosen item. Hudini lays items out in rows and scrolls them, so
an item scrolled out of view has no entry, and a grid with no items showing has an empty list. Other elements have no
`items`, and a reader that doesn't know the field can ignore it.

```json
{"name": "tools", "element": "Grid", "frame": {"x": 10, "y": 50, "width": 94, "height": 72}, "hidden": false,
 "items": [{"index": 0, "frame": {"x": 13, "y": 53, "width": 42, "height": 30}}]}
```

Toolbar items and the title field aren't in `elements`, since Hudini doesn't say where it draws them.

## Limits

- A document is read only up to 4 MiB, and a picture is from 1 to 8192 pixels on each side.
- Text is drawn in raylib's default font, unless the appearance names
  [fonts](https://github.com/tonytins/Hudini/blob/main/docs/UISCRIPT.md#fonts), whose paths are read as files relative
  to the appearance's folder. A font that isn't found draws in the theme's font.
- String references show their table and index, as Hudini shows a string its host can't find.
- Image paths are read as files relative to `directory`, then to the appearance's folder, where an appearance's own
  images are. Images that aren't found are outlined in red.
- Rounded corners are drawn without antialiasing, which a game can turn on.
