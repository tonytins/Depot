# Dress Up Zack

[Dress Up Zack](https://github.com/tonytins/dressupzack), a dress-up game Tony Bark first made in Flash in 2007, made
again in Depot with a new look. His wardrobe has 13 tops, 9 bottoms, and 6 outfits, and every tile shows him with that one
on and the rest of what he's wearing. Press it and he is. An outfit goes on in place of separates, which are kept for when
he's back in them. Pressing the fan stops it. There's no Save button, since what Zack has on is kept by itself. The sounds
of the last version aren't here, because [scripts can't play any yet](../../book/src/reference/game.md#whats-not-there-yet).

![Zack on his mat in a yellow room, in a purple jumper and jeans, beside a blue machine with a tile for each top](closet.png)

```sh
dotnet run --project src/Depot -- examples/dress-up-zack
```

To play it, press Play in Depot, or:

```sh
cd depot-player && swift run depot-player ../examples/dress-up-zack
```

| File | What it is |
| --- | --- |
| `game.xml` | What the game is, and which document it starts with |
| `closet.uix` | The game's screen: the room, Zack, and the wardrobe |
| `parts/zack.uix` | Zack, full size, with a property for each thing he wears and each part of him that moves |
| `parts/tile.uix` | A tile: Zack at half the size, in one piece. `closet.uix` places it once, and the script gives it a row for each piece |
| `parts/kind.uix` | Tops, Bottoms, or Outfits, on the side of the machine |
| `credits.uix` | The credits window: stacks of text on a scrolling page, and a form with a Close button |
| `closet.lua`, `credits.lua` | [What happens](../../book/src/games/scripts.md) in each: the lists of clothes, what's on the tiles, and what moves |
| `art/` | The pictures, with a folder for each list of clothes and for each thing that moves |
| `icon.png` | The game's icon: a jacket, jeans, and briefs from the wardrobe |
| `appearance.xml` | The look they all share, by day and in the evening |

The canvas shows three example tiles, since only the script knows what goes on them. The appearance has a light theme and a
dark one: choose Dark in Game Settings to see the evening.

To add a top, put its picture in `art/tops`, 96×125 like the rest, and a line for it in `closet.lua`. The other clothes
work the same way, in sizes of their own. Ten fit on a page, and more make another.

`closet.uix` is pinned to its edges and its middle, so it fits a larger screen than the 960×510 it was designed at.

## How it was made

The room and the credits were first built with Depot's own window: dragging from the tray, the Insert menu, the outline, and
the inspector. The wardrobe was drawn as a mockup first, and it and its three parts were written as text from that. So were
the appearance, which Depot reads but doesn't design, and the scripts. There's no Swift.

The tiles show Zack himself in each piece, as The Sims 2's Body Shop did. A picture of a shirt by itself doesn't say how it'll
look with the jeans.

Hudini gives every box a thin edge and the same corners. The thick edges here are a box of ink with another inside it, and
the machine's rounder outline is a picture, over a box that gives it its colour by day and in the evening.

## Licences

Take anything here for a game of your own.

- The code, which is the `.uix`, `.lua`, and `.xml` files, is in the public domain under the [Unlicense](LICENSE).
- `art` is from Dress Up Zack, and in the public domain under [CC0 1.0](art/LICENSE), as are `closet.png`, a picture of it, and `icon.png`. The mat is from its Second Edition. The light, the tick, and the machine's outline
  were made for this one.
- `fonts` holds Comic Neue, under the [SIL Open Font License 1.1](fonts/OFL.txt).
