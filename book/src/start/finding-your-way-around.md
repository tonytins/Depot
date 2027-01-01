# Finding Your Way Around

What's in Depot's window, and how documents are opened and saved.

## Overview

| Part | Where | What it's for |
| --- | --- | --- |
| Files | Top left, in a game | The game's documents, scripts, pictures, and fonts |
| Outline | Left | Everything in the document, and what's in what |
| Canvas | Middle | The document as the game draws it |
| Text, Script, and Log | Under the canvas | The document's text, its script, and what was said about them |
| Inspector | Right | What can be changed about the selection |
| Add | Bottom right | What can be added |

Selecting something selects it everywhere: on the canvas, in the outline, in the inspector, and in the text.

The menus are in the desktop's own menu bar where it has one, such as macOS's or KDE's, and behind **☰** where it doesn't.

## The bar under the canvas

It says what the selection is in, and sets the zoom. **Text**, **Script**, and **Log** each show or hide their pane, and
**⇕** gives that pane the whole middle.

For a shell or a scene, **Backdrop** puts dark or light behind it, in place of the game.

## Documents

A game is made of documents, and each is one of these:

| Document | What it is |
| --- | --- |
| Shell | The whole screen. A game starts with one |
| Window | Opens over the game |
| Panel | A bar along an edge of the screen |
| Drawer | Slides in from a side |
| Scene | A part that [other documents place](../designing/scenes.md) |

**File** has a command to start each. With more than one open, each has a tab, with an undo of its own.

## Saving

**Save** writes the text exactly as it is, comments and spacing included. Text with a mistake in it can be saved too, and the
status bar says what's wrong.

An untitled document can't find pictures until it's saved, since they're looked for beside it.

When another program changes a file that's open, Depot shows the new one, and Undo brings back the old. If it was changed in
Depot too, Depot asks which to go on with.

## When a document can't be drawn

The last picture stays, faded, until the text can be read again. The status bar says what's wrong, with a button that goes to
the line.

These open as text only, or can't be changed:

- Documents with menus or status items, which Depot doesn't design yet, open as text only.
- Maxis `.uis` files, from The Sims Online, are shown and never written.

## See Also

- [The Canvas](../designing/canvas.md)
- [Keyboard Shortcuts](../reference/shortcuts.md)
