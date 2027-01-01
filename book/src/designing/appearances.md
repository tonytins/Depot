# Appearances

Give every document in a game the same colours, styles, and fonts.

## Overview

An appearance is one XML file with what a game's documents share:

```xml
<Appearance version="1">
  <Theme cornerRadius="12"/>
  <Theme mode="light" accent="#2F6B3A" panel="#FFF9E3" text="#3A2E12"/>
  <Theme mode="dark" accent="#F2CF4A" panel="#2B2A1F" text="#FBF3D6"/>

  <Style name="till" textColor="accent" font="title" fontSize="largeTitle"/>
</Appearance>
```

The theme without a mode is for both, and the other two are for light and dark. A document can use the `till` style without
having one of its own. What an appearance leaves out is Hudini's standard look.

Depot reads appearances and draws with them, but doesn't design them. Edit one in a text editor, and the canvas follows.

## In a game

A game names its appearance, and whether it's light or dark, in **Game ▸ Game Settings…**. The canvas and the game both use
them.

A script can change the look while the game is played, with [`game.set_look`](../reference/game.md#changing-the-look).

## Without a game

A document opened by itself is drawn in Depot's own look, until another is chosen from the appearance's button in the title
bar. The same menu chooses an appearance. A document that uses an appearance's styles or images can't be read without it.

From the command line:

```sh
dotnet run --project src/Depot -- --appearance path/to/appearance.xml path/to/document.uix
```

After another program changes an appearance that was chosen this way,
[choose it again](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-5-an-appearance-changed-elsewhere-isnt-read-again).

## See Also

- [Themes and Appearances](https://tonytins.github.io/Hudini/documentation/hudini/themes-and-appearances/), in Hudini's guides, for
  everything one can hold
- [Designing a Good Interface](https://tonytins.github.io/Hudini/documentation/hudini/designing-a-good-interface/), in Hudini's
  guides
