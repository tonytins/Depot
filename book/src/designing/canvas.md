# The Canvas

Add things to a document, and put them where they go.

## Overview

The canvas shows the document as the game draws it. Click something to select it. What can't be clicked, such as a style or a
toolbar item, can be selected in the outline.

Every change can be undone, and a whole drag is one change.

## Adding

Click a tile under **Add**, or drag it to its place. The **Insert** menu has those and the rest, such as a form or a toolbar
item.

What's added without dragging goes in the selection when that can hold it, and beside it otherwise. It starts in
the middle, or in the nearest room under or over what's there already.

## Moving and resizing

- **Drag** something to move it, or a handle to resize it. Escape stops a drag, and puts it back.
- **The arrow keys** move it by a pixel, and by 10 with Shift.
- **Bring Forward** and **Send Backward**, under Arrange, change what's in front.
- **Duplicate** copies it, with everything inside.

Windows and panels resize by their right and bottom edges.

What's in a [stack or a grid](stacks-and-grids.md) is placed by that, so it's moved along it instead.

## The inspector

It has the attributes of the selection. Enter finishes a field, and an empty field removes the attribute.

Renaming something renames it wherever the document refers to it. A change Depot can't read isn't made, and the status bar
says why.

Attributes Depot doesn't recognize are kept as they were written, under **Other**.

## Tabs, panes, and pages

The canvas shows one tab and one pane at a time, as a game does. Select something in another one, and it shows that one.

A scrolling page scrolls with the wheel. Page Up and Page Down scroll it too, when it or something on it is selected.

## See Also

- [Stacks and Grids](stacks-and-grids.md)
- [Scenes](scenes.md)
- [Keyboard Shortcuts](../reference/shortcuts.md)
- [The UIScript format](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md), for what each attribute does
