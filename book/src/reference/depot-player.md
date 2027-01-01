# depot-player

Plays a game from its folder.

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

## See Also

- [Playing and Fixing Mistakes](../games/playing.md)
- [Writing Scripts](../games/scripts.md)
