# game.xml

Says what a game is, and where it starts.

## Overview

A game is a folder with a `game.xml` in it. Everything the file names is in the folder, so the folder is the whole game.

```
dress-up-zack/
  game.xml
  appearance.xml
  closet.uix
  closet.lua
  credits.uix
  credits.lua
  icon.png
  art/
  fonts/
```

```xml
<?xml version="1.0" encoding="UTF-8"?>
<Game version="1" name="Dress Up Zack" id="dress-up-zack" start="closet.uix" appearance="appearance.xml" mode="light"
  icon="icon.png"/>
```

| Attribute | Needed | What it says |
| --- | --- | --- |
| `version` | Yes | The version of this format, `1` |
| `name` | Yes | What the game is called, which its window's title bar shows |
| `id` | No | What the game's [memory](../games/memory.md) is kept under: up to 100 letters, digits, dots, dashes, and underscores, starting with a letter or digit. Made from the name unless given, so give one before renaming a game. A name with no plain letters or digits needs one |
| `start` | Yes | The document it starts with, which has to be a `<Shell>` |
| `appearance` | No | The [appearance](../designing/appearances.md) every document in the game is read with |
| `mode` | No | `light` or `dark`, which picks the appearance's theme and the Hudini look under it. `dark` unless given |
| `icon` | No | A PNG for the game's icon, which is best square, and 1024×1024. An [exported](depot-export.md) Mac app has it, and so does the game's window on Linux |

- Files are named from the game's folder, with `/` between folders. One outside the folder is refused, and so is one that
  isn't there. An icon that can't be used is ignored instead, and the player says so.
- The [scenes](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene) a document places are in the game's folder
  too, by paths that start from the document.
- It's UTF-8, and can't have a DOCTYPE.
- [Scripts](../games/scripts.md) aren't named here. Each is beside its document, with the same name.

## Older and newer versions

An attribute or element this version doesn't know is ignored, and the player says so on standard error. That's for
additions a game can do without. Something a game can't be played without takes a new `version`, and an older player
refuses the game, saying why.

Depot reads the file by the same rules. [Game Settings](../games/files.md#game-settings) change only what they're about, so the rest, a newer version's
additions included, stays. A game that's renamed there is given the id it had.

## See Also

- [Games and Their Files](../games/files.md)
- [depot-player](depot-player.md)
