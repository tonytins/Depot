# Games and Their Files

Start a game, and add what it's made of.

## Overview

A game is a folder:

```
lemonade-stand/
  game.xml          What the game is, and where it starts
  appearance.xml    The look its documents share
  main.uix          A document
  main.lua          Its script
  art/              Pictures
```

Everything in the game is in its folder, so it can be moved, copied, or kept in Git.

## Starting one

Choose **File ▸ New Game…**, and give it a name, a place, and a size. **Start from** has two choices:

- **Lemonade stand** is [a small game](../samples/lemonade-stand.md) that already plays. Change it into your own, or take it apart
  to see how it works.
- **Empty screen** is a blank shell, with the lemonade stand's colours and styles in its `appearance.xml`.

## Opening one

Choose its `game.xml` with **File ▸ Open…**. It takes the place of the game or documents that were open.

A document opened by itself is drawn without its game's appearance, and may not find its scenes. When it's part of a game, Depot
offers to open that.

## The list of files

Each document has its script under it. Click either one to open it. Double-click a picture or a font to open it in another
program.

**+** starts a document, adds one scripts share, or copies pictures into the game's `art` folder. It never replaces a picture
that's there.

Pictures can be PNG, BMP, GIF, or QOI files.
[JPEGs don't work](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-6-jpeg-pictures-arent-listed).

## Game settings

**Game ▸ Game Settings** opens the game's [`game.xml`](../reference/game-xml.md) in a tab, and so does clicking the game at the top of the
list. Its settings are where a document has its canvas, with the text under them:

| Setting | What it is |
| --- | --- |
| Name | What the game is called |
| Id | What the game [remembers](memory.md) is kept under. Changing it starts players over |
| Icon | A PNG in the game's folder. The list of files shows it beside the game |
| Starts with | The document the game opens, which has to be a shell |
| Appearance | The [look](../designing/appearances.md) all its documents share |
| Mode | Whether it's light or dark |

Each change is made in the text, so Undo takes it back, and it counts once the file is saved. A game that's renamed keeps its id.

While the text has a mistake in it, the settings can't be changed, and the status bar says what's wrong. A game whose `game.xml` can't be
read opens as that file, to be fixed there.

## See Also

- [Writing Scripts](scripts.md)
- [Appearances](../designing/appearances.md)
- [game.xml](../reference/game-xml.md)
