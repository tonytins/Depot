# Scenes

Make a part once, and place it in as many documents as need it.

## Overview

A scene is a document that other documents place, such as an icon, a card, or a row in a list of saved games. Change the scene,
and it changes everywhere it's placed.

## Making one

1. Choose **File ▸ New Scene**, and design it like any other document.
2. Select a part that should be different each time, such as its caption.
3. Under **Properties** in the inspector, give what changes a name, such as `title` beside **Text**.
4. Save it in the game's folder.

`title` is now a property, and everything else is the same wherever the scene goes.

## Placing one

Choose **Insert ▸ Scene**, or drag it from the game's files onto the canvas. The document has to be saved first, since a scene
is found by its path from there.

A placed scene is selected, moved, and resized as one thing, and the inspector has its properties. It keeps the scene's size
until it's given one of its own.

Double-click it to open the scene. The canvas shows a scene as it was last saved.

## Repeating one

With `repeats="true"`, a placed scene is a row for each thing a script gives it. The canvas shows three examples, since only
the script knows how many there are. [Rows](../reference/ui.md#rows) says how to give them.

## What to know

- A scene has no script. What's pressed in it is heard by the script of the document that places it.
- Scripts can change a scene's properties, and nothing else inside it.
- Renaming a property
  [doesn't rename it where the scene is placed](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-17-renaming-stops-at-a-scenes-edge).

## See Also

- [Scenes in scripts](../reference/ui.md#scenes)
- [Scenes in the UIScript format](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene)
