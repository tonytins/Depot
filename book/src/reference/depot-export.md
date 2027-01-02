# depot-export

Makes a game into a program of its own, with the player in it. Whoever gets it needs neither Depot nor the game's folder.

## Overview

```sh
depot-export <game> [--output <folder>] [--player <file>]
```

| Option | What it does |
| --- | --- |
| `<game>` | The game's folder, or its [`game.xml`](game-xml.md). |
| `--output`, `-o` | The folder to make it in, which is made if it isn't there. Without it, nothing is made, and the files the game would have in it are listed. |
| `--player` | The [`depot-player`](depot-player.md) to put in it. It's the one beside `depot-export` unless given. |

Where the game was made, or the list of files, is on standard output. What's left out, and what's wrong that the game can still start
with, is on standard error. The exit status is 1 when it isn't made.

From a copy of Depot's source, on a Mac:

```sh
(cd depot-player && swift build -c release)
cd depot-export
swift run depot-export ../examples/dress-up-zack --output ~/Desktop --player ../depot-player/.build/release/depot-player
```

On Linux, the player needs Swift's libraries and libxml2 inside it. In `depot-player`:

```sh
../deploy/libxml2.sh ~/libxml2
PKG_CONFIG_PATH=~/libxml2 swift build -c release --static-swift-stdlib -Xlinker -L$HOME/libxml2
```

Without Swift's, the game only runs where Swift is installed, and `depot-export` says so. Without libxml2, it doesn't start on newer
systems, such as Ubuntu 26.04 and Fedora 45, and `depot-export` doesn't notice.

## What's made

It's for the system its player is for, and named after the game. What a file's name can't have, such as `:` or `/`, turns into `-`.

| System | What | What's in it |
| --- | --- | --- |
| macOS | `Dress Up Zack.app` | The player, the game, its icon, and `Licences.txt`. It has to be made on a Mac, which signs it |
| Linux | A folder, `Dress Up Zack` | One program of the same name, and `Licences.txt` |

A Mac app's icon is made from the [`icon`](game-xml.md) the game names, and is macOS's plain one without it. macOS puts a picture with
clear edges on a tile of its own. A Linux program's file has no icon, but the game's window does.

Keep `Licences.txt` with the game. It has the licences of what the player is made with, which ask for that.

An earlier export in the same place is replaced, once the new one is whole. Anything else there is left alone, and so is an export
with something added to its folder. A game can't be exported into its own folder.

## What goes in

Every file in the game's folder, apart from hidden ones, and personal ones named `*.local` or `*.local.*`. Scripts name files as they
run, so what a game never uses can't be known. A link stops the export.

Anyone can take a game's files out again. Exporting doesn't hide them.

## What's checked

The game is read as it'll be once it's packed.

- One that can't start isn't exported.
- Another document that can't be read is reported, and so is a picture or font a document names that isn't there. The game is still made.
- Capitals in names count in an exported game, and they don't in a folder on most Macs. `Hat.png` named as `hat.png` is reported when a
  document names it. What a script names isn't known until it runs.

Scripts aren't run or checked.

## Giving it to someone

- **macOS** blocks a downloaded game until it's allowed: after trying to open it once, choose Open Anyway in System Settings ▸ Privacy
  & Security. It needs macOS 15 or later, and the kind of Mac the player was built for.
- **Linux** needs X11, or XWayland, and the same kind of processor. It's been played on Ubuntu 24.04 and 26.04, and
  Fedora 45. A system older than the one the player was built on may not run it.
- **Windows** isn't supported yet.

## See Also

- [depot-player](depot-player.md)
- [Games and Their Files](../games/files.md)
