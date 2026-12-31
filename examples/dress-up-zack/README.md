# Dress Up Zack

The interface of [Dress Up Zack](https://github.com/tonytins/dressupzack), a dress-up game Tony Bark first made in Flash
in 2007, designed again in Depot with a new look. The tabs, Credits, and Exit work so far. The arrows and Save
don't do anything yet.

![Zack on his stand in a yellow room, in a purple jumper and jeans, with arrows either side to change them](closet.png)

```sh
dotnet run --project src/Depot -- --appearance examples/dress-up-zack/appearance.xml examples/dress-up-zack/closet.uix
```

To play what there is of it:

```sh
cd depot-player && swift run depot-player ../examples/dress-up-zack
```

| File | What it is |
| --- | --- |
| `game.xml` | What the game is, and which document it starts with |
| `closet.uix` | The game's screen: a shell with a tab for separates and one for whole outfits |
| `credits.uix` | The credits window: stacks of text on a scrolling page, and a form with a Close button |
| `closet.lua`, `credits.lua` | [What happens](../../docs/scripts.md) in each. Zack is left in separates or an outfit, whichever he was in last |
| `appearance.xml` | The look both share, by day and in the evening |

Select something in the `outfits` tab, or its toolbar item, to show that tab. The appearance has a light theme and a dark
one: choose Depot Light from the appearance button to see it by day.

`closet.uix` is pinned to its edges and its middle, so it fits a larger screen than the 800×450 it was designed at.

## How it was made

Both documents were built with Depot's own window: dragging from the tray, the Insert menu, the outline, and the
inspector. The text was edited by hand once, to add the two tabs, which the designer can't add yet. The appearance was
written by hand, since Depot reads appearances but doesn't design them.

## Licences

Take anything here for a game of your own.

- The code, which is the `.uix`, `.lua`, and `.xml` files, is in the public domain under the [Unlicense](LICENSE).
- `art` is from Dress Up Zack, and in the public domain under [CC0 1.0](art/LICENSE), as is `closet.png`, a picture of it.
- `fonts` holds Comic Neue, under the [SIL Open Font License 1.1](fonts/OFL.txt).
