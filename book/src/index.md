# Depot

A game designer, for games that are all interface.

![Depot with Dress Up Zack open: the game's files and an outline at the left, Zack's room on the canvas over its text, and the inspector and things to add at the right.](pictures/depot.png)

## Overview

Lay out a game's screens on a canvas, give it pictures, and write short scripts in Lua that say what happens. Press Play, and
it's a game.

Depot is for games you play by pressing, picking, and reading: dress-up games, tycoon games, adventures, and quizzes. Things
that run around and bump into each other need a different kind of engine.

- **What you design is what's played.** The canvas is drawn by [Hudini](https://github.com/tonytins/Hudini), the library that
  draws the game.
- **A game is a folder.** Its screens, scripts, and pictures are ordinary files, which other programs can work on too.
- **The text is always there.** A screen is a [UIScript](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md)
  document, and every change on the canvas is a change to its text. Edit whichever is easier.

Games written in Swift with Hudini read the same documents, so Depot can design their windows too.

## Topics

### Start Here

- [Getting Depot](start/getting-depot.md)
- [Your First Game](start/your-first-game.md)
- [Finding Your Way Around](start/finding-your-way-around.md)

### Designing

- [The Canvas](designing/canvas.md)
- [Stacks and Grids](designing/stacks-and-grids.md)
- [Scenes](designing/scenes.md)
- [Appearances](designing/appearances.md)

### Making Games

- [Games and Their Files](games/files.md)
- [Writing Scripts](games/scripts.md)
- [Remembering Things](games/memory.md)
- [Playing and Fixing Mistakes](games/playing.md)

### Sample Games

- [Lemonade Stand](samples/lemonade-stand.md)
- [Dress Up Zack](samples/dress-up-zack.md)
- [Distro Tycoon](samples/distro-tycoon.md)

### Scripts

- [Script Events](reference/events.md)
- [ui](reference/ui.md)
- [game](reference/game.md)

### Files and Programs

- [game.xml](reference/game-xml.md)
- [depot-player](reference/depot-player.md)
- [depot-render](reference/depot-render.md)
- [Keyboard Shortcuts](reference/shortcuts.md)

### Working on Depot

- [The repository](https://github.com/tonytins/Depot)
- [Depot's docs](https://github.com/tonytins/Depot/blob/main/docs/README.md)
- [Known issues](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md)
- [Roadmap](https://github.com/tonytins/Depot/blob/main/docs/ROADMAP.md)
