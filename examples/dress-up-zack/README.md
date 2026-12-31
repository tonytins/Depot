# Dress Up Zack

The interface of [Dress Up Zack](https://github.com/tonytins/dressupzack), a dress-up game Tony Bark first made in Flash
in 2007, designed again in Depot with a new look. It's only the interface: the arrows need a game behind them.

![Zack on his stand in a yellow room, in a purple jumper and jeans, with arrows either side to change them](closet.png)

```sh
dotnet run --project src/Depot -- --appearance examples/dress-up-zack/appearance.xml examples/dress-up-zack/closet.uix
```

| File | What it is |
| --- | --- |
| `closet.uix` | The game's screen: a shell with a tab for separates and one for whole outfits |
| `credits.uix` | The credits window: stacks of text on a scrolling page, and a form with a Close button |
| `appearance.xml` | The look both share, by day and in the evening |

Select something in the `outfits` tab, or its toolbar item, to show that tab. The appearance has a light theme and a dark
one: choose Depot Light from the appearance button to see it by day.

`closet.uix` is pinned to its edges and its middle, so it fits a larger screen than the 800×450 it was designed at.

## How it was made

Both documents were built with Depot's own window: dragging from the tray, the Insert menu, the outline, and the
inspector. The text was edited by hand once, to add the two tabs, which the designer can't add yet. The appearance was
written by hand, since Depot reads appearances but doesn't design them.

## Licences

- `art` is from Dress Up Zack, and in the public domain under [CC0 1.0](art/LICENSE).
- `fonts` holds Comic Neue, under the [SIL Open Font License 1.1](fonts/OFL.txt).
