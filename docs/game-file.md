# The game file

A game made in Depot is a folder with a `game.xml` in it. The file says what the game is, and everything it names is in
the folder, so the folder is the whole game.

```
dress-up-zack/
  game.xml
  appearance.xml
  closet.uix
  credits.uix
  art/
  fonts/
```

```xml
<?xml version="1.0" encoding="UTF-8"?>
<Game version="1" name="Dress Up Zack" start="closet.uix" appearance="appearance.xml" mode="light"/>
```

| Attribute | Needed | What it says |
| --- | --- | --- |
| `version` | Yes | The version of this format, `1` |
| `name` | Yes | What the game is called, which its window's title bar shows |
| `start` | Yes | The document it starts with, which has to be a `<Shell>` |
| `appearance` | No | The [appearance](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#appearances) every document in the game is read with |
| `mode` | No | `light` or `dark`, which picks the appearance's theme and the Hudini look under it. `dark` unless given |

- Files are named from the game's folder, with `/` between folders. One outside the folder is refused, and so is one that
  isn't there.
- It's UTF-8, and can't have a DOCTYPE.

## Older and newer versions

An attribute or element this version doesn't know is ignored, and the player says so on standard error. That's for
additions a game can do without. Something a game can't be played without takes a new `version`, and an older player
refuses the game, saying why.

## Playing one

```sh
cd depot-player
swift run depot-player ../examples/dress-up-zack
```

The window opens at the size the shell was designed at, with room for its bar, and gets no smaller than the shell's
`minWidth` and `minHeight`. Its tabs work. Nothing else happens when it's pressed yet, since there are no scripts.

What's wrong or left out is on standard error. The exit status is 1 when the game can't be played.
