# depot-player

Plays a game from its folder, or one that's packed in with it.

## Overview

```sh
depot-player <game> [--memory <folder>] [--until-input-ends]
```

| Option | What it does |
| --- | --- |
| `<game>` | The game's folder, or its [`game.xml`](game-xml.md). |
| `--memory` | The folder to keep what games [remember](../games/memory.md) in, instead of the usual one, such as to try a game from the beginning. |
| `--until-input-ends` | Ends the game when standard input ends, saving what it remembers. It's how Depot plays one. |

The window opens at the size the game's shell was designed at, with room for its bar, and gets no smaller than the shell's
`minWidth` and `minHeight`.

What scripts print is on standard output, and what's wrong or left out is on standard error. The exit status is 1 when the
game can't be played.

From a copy of Depot's source:

```sh
cd depot-player
swift run depot-player ../examples/dress-up-zack
```

## A packed game

A game can be packed in with the player as a zip, which makes the two a program of their own. It plays that game, and takes the
options above without a `<game>`.

- The zip is on the end of the program, or in a Mac app, in `Contents/Resources/game.zip`.
- `game.xml` is at the top of the zip, not in a folder. Files can be compressed or not. The zip can't have a comment, or be one of the
  64-bit kind that's for 65,535 files or 4 GB and up.
- It's all read into memory, and nothing is unpacked. Files outside it aren't read, whatever a document names.
- Capitals in names count, as they do on Linux: `Hat.png` isn't `hat.png`.
- One that's damaged isn't played.

On Linux, this makes one, with a player that's been built:

```sh
(cd dress-up-zack && zip -qr ../game.zip .)
cat depot-player game.zip > dress-up-zack-game
chmod +x dress-up-zack-game
```

## See Also

- [Playing and Fixing Mistakes](../games/playing.md)
- [Writing Scripts](../games/scripts.md)
