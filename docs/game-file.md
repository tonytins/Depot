# The game file

A game made in Depot is a folder with a `game.xml` in it. The file says what the game is, and everything it names is in
the folder, so the folder is the whole game.

```
dress-up-zack/
  game.xml
  appearance.xml
  closet.uix
  closet.lua
  credits.uix
  credits.lua
  art/
  fonts/
```

```xml
<?xml version="1.0" encoding="UTF-8"?>
<Game version="1" name="Dress Up Zack" id="dress-up-zack" start="closet.uix" appearance="appearance.xml" mode="light"/>
```

| Attribute | Needed | What it says |
| --- | --- | --- |
| `version` | Yes | The version of this format, `1` |
| `name` | Yes | What the game is called, which its window's title bar shows |
| `id` | No | What the game's [memory](scripts.md#memory) is kept under: up to 100 letters, digits, dots, dashes, and underscores, starting with a letter or digit. Made from the name unless given, so give one before renaming a game. A name with no plain letters or digits needs one |
| `start` | Yes | The document it starts with, which has to be a `<Shell>` |
| `appearance` | No | The [appearance](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#appearances) every document in the game is read with |
| `mode` | No | `light` or `dark`, which picks the appearance's theme and the Hudini look under it. `dark` unless given |

- Files are named from the game's folder, with `/` between folders. One outside the folder is refused, and so is one that
  isn't there.
- The [scenes](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene) a document places are in the game's folder
  too, by paths that start from the document.
- It's UTF-8, and can't have a DOCTYPE.
- [Scripts](scripts.md) aren't named here. Each is beside its document, with the same name.

## Older and newer versions

An attribute or element this version doesn't know is ignored, and the player says so on standard error. That's for
additions a game can do without. Something a game can't be played without takes a new `version`, and an older player
refuses the game, saying why.

Depot reads the file by the same rules. Its Game Settings change only what they're about, so the rest, a newer version's
additions included, stays. A game that's renamed there is given the id it had.

## Playing one

```sh
cd depot-player
swift run depot-player ../examples/dress-up-zack
```

The window opens at the size the shell was designed at, with room for its bar, and gets no smaller than the shell's
`minWidth` and `minHeight`. Its tabs work by themselves, and [its scripts](scripts.md) do the rest.

`--until-input-ends` ends the game when standard input does, saving what it remembers. It's how Depot plays one.

`--memory <folder>` keeps what games remember in another folder, such as to try one from the beginning.

What scripts print is on standard output, and what's wrong or left out is on standard error. The exit status is 1 when the
game can't be played.
