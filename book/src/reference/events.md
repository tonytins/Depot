# Script Events

What a script hears while a game is played.

## Overview

Each of these is a function a script can have. None is needed. It's given one table, called `it` here.

| Function | When | What's in `it` |
| --- | --- | --- |
| `on_open` | The document has been opened, and wasn't showing before | Nothing |
| `on_close` | The player closed the window or drawer | Nothing |
| `on_tick` | Time has gone by, many times a second while the document is showing | `seconds`, since the last time |
| `on_press` | A button or toolbar item was pressed | `name` |
| `on_change` | A checkbox, slider, popup, list, or pane changed | `name`, and `value` |
| `on_submit` | Return was pressed in a text field with something in it, or an item in a list was double-clicked | `name`, and `text` |
| `on_submit` | A form was submitted, which a field or list in one does instead | `name`, the form's, and `texts`, with each field's text under its name |

`value` is `true` or `false` for a checkbox, a number for a slider, and the name of the item that was picked for a popup
or a pane. Where items have no names, as in a list, it's which one, counting from 1. A slider says so over and over as
it's dragged.

`on_tick` says at most 1 second, however long it's been, such as after the computer was asleep. Add `seconds` up rather
than count the calls, which come as fast as the screen is drawn.

What's pressed inside a placed [scene](ui.md#scenes) has the scene's name in front, such as `mail/open`.

## See Also

- [Writing Scripts](../games/scripts.md)
- [ui](ui.md) and [game](game.md), for what to do about it
- [stand.lua](https://github.com/tonytins/Depot/blob/main/src/Depot/Starter/stand.lua), the lemonade stand's script, which has nearly all of these
