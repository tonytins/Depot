# Dress Up Zack

[Dress Up Zack](https://github.com/tonytins/dressupzack), a dress-up game Tony Bark first made in Flash in 2007, made
again in Depot with a new look. The arrows go through 13 tops, 9 bottoms, and 6 outfits, and pressing the fan stops it.
There's no Save button, since what Zack has on is kept by itself. The sounds of the last version aren't here, because
[scripts can't play any yet](../../docs/scripts.md#whats-not-there-yet).

![Zack on his stand in a yellow room, in a purple jumper and jeans, with arrows either side to change them](closet.png)

```sh
dotnet run --project src/Depot -- --appearance examples/dress-up-zack/appearance.xml examples/dress-up-zack/closet.uix
```

To play it, press Play in Depot, or:

```sh
cd depot-player && swift run depot-player ../examples/dress-up-zack
```

| File | What it is |
| --- | --- |
| `game.xml` | What the game is, and which document it starts with |
| `closet.uix` | The game's screen: a shell with a tab for separates and one for whole outfits |
| `credits.uix` | The credits window: stacks of text on a scrolling page, and a form with a Close button |
| `closet.lua`, `credits.lua` | [What happens](../../docs/scripts.md) in each: the lists of clothes, what the arrows do, and what moves |
| `art/` | The pictures, with a folder for each list of clothes and for each thing that moves |
| `appearance.xml` | The look both share, by day and in the evening |

Select something in the `outfits` tab, or its toolbar item, to show that tab. The appearance has a light theme and a dark
one: choose Depot Light from the appearance button to see it by day.

To add a top, put its picture in `art/tops`, 96×125 like the rest, and a line for it in `closet.lua`. The other clothes
work the same way, in sizes of their own.

`closet.uix` is pinned to its edges and its middle, so it fits a larger screen than the 800×450 it was designed at.

## How it was made

Both documents were built with Depot's own window: dragging from the tray, the Insert menu, the outline, and the
inspector. The text was edited by hand twice: to add the two tabs, which the designer can't add yet, and to give the fan its
style. The appearance was written by hand, since Depot reads appearances but doesn't design them, and so were the scripts.
There's no Swift.

## Licences

Take anything here for a game of your own.

- The code, which is the `.uix`, `.lua`, and `.xml` files, is in the public domain under the [Unlicense](LICENSE).
- `art` is from Dress Up Zack, and in the public domain under [CC0 1.0](art/LICENSE), as is `closet.png`, a picture of it.
- `fonts` holds Comic Neue, under the [SIL Open Font License 1.1](fonts/OFL.txt).
