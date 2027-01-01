# Lemonade Stand

Set a price, sell lemonade, and squeeze some more: a game to start your own from.

![A lemonade stand on a lawn with five cups on its counter, and a window with the money, a slider for the price, and two buttons.](../pictures/lemonade-stand.png)

## Overview

It's small enough to read in one sitting, and shows:

- a shell, with windows that open over it;
- a slider and buttons that a script answers;
- something that happens by itself, as customers come by;
- [`memory`](../games/memory.md) that every script in the game shares;
- an [appearance](../designing/appearances.md) for day and evening.

## Opening it

Choose **File ▸ New Game…**, leave **Start from** at **Lemonade stand**, and press **Create**. The copy it makes is yours. Press **Play** (F5) to play it.

Its files are also [in the repository](https://github.com/tonytins/Depot/tree/main/src/Depot/Starter).

## What to look at

| File | What it is |
| --- | --- |
| `main.uix` | The lawn and the stand, which the game starts with |
| `main.lua` | Gives `memory` its start, opens the stand's window, and shows a cup on the counter for each one left |
| `stand.uix`, `stand.lua` | The window with the price and the buttons, and how the stand is run. Read this script first |
| `book.uix`, `book.lua` | The Book, which lists what was bought and sold |
| `question.uix`, `question.lua` | Asks before the stand closes |
| `appearance.xml` | The colours and styles they share |

`stand.lua` has the customers in `on_tick`, the price in `on_change`, and the buttons in `on_press`. Each one changes `memory`, then
calls `show`, which puts what's in `memory` on the screen.

`main.lua` never hears about a sale. It reads `memory.cups` for itself, so the two scripts don't need to know about each other.

## Things to try

- Change `BATCH_COST` in `stand.lua`, and see how the price has to change with it.
- Choose **Dark** for the **Mode** in **Game Settings…**, and it's evening.
- Change `wait`, so that customers give up on a stand that charges too much.
- Add a button that buys a sign, and have customers come sooner once there is one.

## Licence

It's in the public domain under the [Unlicense](https://github.com/tonytins/Depot/blob/main/src/Depot/Starter/LICENSE), so what
you make from it is yours.

## See Also

- [Your First Game](../start/your-first-game.md)
- [Script Events](../reference/events.md)
- [Dress Up Zack](dress-up-zack.md)
