# Dress Up Zack

Pick what Zack wears, in a room that moves.

![Zack on his mat in a yellow room, in a purple jumper and jeans, beside a blue machine with a tile for each top.](../pictures/dress-up-zack.png)

## Overview

Every tile in the wardrobe shows Zack with that piece on. It was a Flash game first, and here it shows:

- [scenes](../designing/scenes.md), with properties for what changes about them;
- one tile in the document, which the script gives a row for each piece of clothing;
- pictures that move, from a script;
- a screen pinned to its edges and its middle, so it fits larger ones.

## Opening it

It's in Depot's repository, in `examples/dress-up-zack`. From the repository's folder:

```sh
dotnet run --project src/Depot -- examples/dress-up-zack
```

In Depot, choose its `game.xml` with **File ▸ Open…**. Then press **Play** (F5).

## What to look at

| File | What it is |
| --- | --- |
| `parts/tile.uix` | The tile, which is a good first look at a scene. Its properties say what Zack has on in it |
| `closet.uix` | The room, Zack, and the wardrobe, which places the tile once |
| `closet.lua` | The lists of clothes, what's on the tiles, and what moves |
| `credits.uix` | Text on a page that scrolls |

The canvas shows three example tiles, since only the script knows what goes on them.

## Things to try

- Choose **Dark** for the **Mode** in **Game Settings…**, to see the room in the evening.
- Add a top: put its picture in `art/tops`, 96×125 like the rest, and a line for it in `closet.lua`.
- Change something in `parts/tile.uix`, and every tile has it.

[Its README](https://github.com/tonytins/Depot/blob/main/examples/dress-up-zack/README.md) has the rest of its files, how it was
made, and its licences.

## See Also

- [Scenes](../designing/scenes.md)
- [Distro Tycoon](distro-tycoon.md)
