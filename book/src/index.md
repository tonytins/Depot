# Depot

Design interfaces for games, and make whole games out of them.

![Depot with Dress Up Zack open: the game's files and an outline at the left, Zack's room on the canvas over its text, and the inspector and things to add at the right.](pictures/depot.png)

## Overview

Depot is a designer for [UIScript](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md), the documents that
games made with [Hudini](https://github.com/tonytins/Hudini) read their windows from. Hudini draws the canvas too, so what
you design is what the game shows.

- **Design by hand or by text.** Every change on the canvas is a change to the document's text, which is always there to
  edit.
- **Make a whole game.** A game that's all interface, such as a dress-up game or a tycoon game, needs only documents,
  pictures, and scripts in Lua. Depot plays it with a button.

Depot runs on macOS and Linux. It's written for Windows too, but
[nobody has tried it there](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-12-depot-is-untried-on-windows).

## Topics

This guide is being written. Until a page is here, these have what's known:

- [The game file](https://github.com/tonytins/Depot/blob/main/docs/game-file.md): what a game is, and how it's played.
- [Scripts](https://github.com/tonytins/Depot/blob/main/docs/scripts.md): what a script hears, can do, and remembers.
- [depot-render](https://github.com/tonytins/Depot/blob/main/docs/depot-render.md): drawing a document from the command
  line, or from a program of your own.

To work on Depot itself, start with [the repository](https://github.com/tonytins/Depot).
