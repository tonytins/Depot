# game

Opens and closes documents, changes the look, and ends the game.

## Overview

| Function | What it does |
| --- | --- |
| `game.open(file, title)` | Opens another document. A shell takes the place of the last. The title is optional, and is for a window's title bar |
| `game.set_look(mode, file)` | Shows the whole game `"light"` or `"dark"`, and with [another appearance](#changing-the-look) over its own. The file is optional |
| `game.close()` | Closes this window or drawer. `on_close` isn't called, since the script knows |
| `game.quit()` | Ends the game |
| `game.data(file)` | Gives what's in a [data file](../games/scripts.md#data-files), as tables |
| `require(script)` | Gives what [another script](../games/scripts.md#sharing-code) returns |
| `print(…)` | Writes a line on standard output |

- Files are named from the game's folder, as they are in [`game.xml`](game-xml.md).
- `game.open`, `game.close`, and `game.quit` happen when the function that called them is done, and can only be used in
  one of the [functions a script hears](events.md), or something it calls.
- Opening a shell puts away the windows and drawer over the last one. They're as they were when that shell is opened
  again, and aren't told `on_open` or `on_close`. Until then they don't hear `on_tick`.
- A document that's closed and opened again is as the player left it.
- Lua's `table`, `string`, `math`, and `utf8` are there. Nothing reaches the network, or files outside the game's folder.

## Changing the look

`game.set_look("dark")` changes every document at once, and what's opened after. Use it in `on_open` to bring back a look
kept in [`memory`](../games/memory.md).

An appearance given with it goes over the game's own, so it can be as small as an accent:

```xml
<Appearance version="1">
  <Theme accent="#8A3A78" accentText="#FFFFFF"/>
</Appearance>
```

Only its themes and fonts are used. Documents keep the styles they were read with, so a style follows the look where its
colours name roles, such as `accent`.

## What's not there yet

Scripts can't play sounds or make menus.

## See Also

- [Script Events](events.md)
- [Appearances](../designing/appearances.md)
- [Lua's own manual](https://www.lua.org/manual/5.5/)
