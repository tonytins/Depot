# Distro Tycoon

Run your own Linux distro: a larger game, with its rules apart from its windows.

![A Linux desktop with a bar along the top and a launcher down the left. Studio is open, choosing the software in a distro called Tuxedo.](../pictures/distro-tycoon.png)

## Overview

Choose what's in the distro, ship it, and deal with what its users find wrong. It shows what a game needs as it grows:

- [scripts that others share](../games/scripts.md#sharing-code), for the rules and for the words;
- a [data file](../games/scripts.md#data-files) with all of its packages;
- many windows over one shell, and a second shell for the emulator;
- an [appearance](../designing/appearances.md) for each accent, chosen in the game.

Read [Lemonade Stand](lemonade-stand.md) and [Dress Up Zack](dress-up-zack.md) first, since this is the longest of the three.

## Opening it

It's in Depot's repository, in `examples/distro-tycoon`. From the repository's folder:

```sh
dotnet run --project src/Depot -- examples/distro-tycoon
```

In Depot, choose its `game.xml` with **File ▸ Open…**. Then press **Play** (F5).

## What to look at

| File | What it is |
| --- | --- |
| `rules.lua` | What each day does to a distro and its users. It knows nothing of windows |
| `desk.lua` | What the windows share: what's remembered, the days, and Undo |
| `words.lua` | What the scripts say, in one place to reword or translate |
| `packages.json` | The software a distro can have, and what can be wrong with it |
| `studio.uix`, `studio.lua` | Where the distro is made, with a tab for each step |
| `desktop.uix`, `desktop/` | The player's computer, with a scene for each way it's laid out |

With the rules apart, thousands of games can be played with no window open, which is how the game was balanced.

## Things to try

- Change a number at the top of `rules.lua`.
- Add a package to `packages.json`, in order of its name.

[Its README](https://github.com/tonytins/Depot/blob/main/examples/distro-tycoon/README.md) says how the game plays, what each field
of a package does, and why it's made the way it is. Its code is under the GNU General Public License, version 3, so a game made
from it has to be too.

## See Also

- [Writing Scripts](../games/scripts.md)
- [Remembering Things](../games/memory.md)
- [Scenes](../designing/scenes.md)
