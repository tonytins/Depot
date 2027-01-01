# Scripts

A script says what happens in a game. It's a [Lua](https://www.lua.org/manual/5.5/) file beside a document, with the
same name: `closet.lua` is the script of `closet.uix`. A document doesn't need one.

```lua
memory = memory or { hats = 0 }

function on_open()
  ui.set_text("count", memory.hats .. " hats")
end

function on_press(it)
  if it.name == "addHat" then
    memory.hats = memory.hats + 1
    ui.set_text("count", memory.hats .. " hats")
  elseif it.name == "credits" then
    game.open("credits.uix", "Credits")
  end
end
```

A script is read once, the first time its document is opened. After that, `depot-player` calls its functions when
something happens. [Dress Up Zack](../examples/dress-up-zack/closet.lua) has two.

## What a script hears

Each of these is a function the script can have. It's given one table, called `it` here.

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

The lemonade stand that New Game starts with has one of these for nearly everything. Its
[stand.lua](../src/Depot/Starter/stand.lua) is the one to read first.

## What a script can do

A script changes its own document, by the names in it.

| Function | What it does |
| --- | --- |
| `ui.set_text(name, text)` | Sets the words of a text, button, checkbox, field, or the title field |
| `ui.text(name)` | Gives them |
| `ui.set_value(name, value)` | Sets a slider or progress bar to a number, or a checkbox, button, toolbar item, or pane to `true` or `false`. Turning on a tab's toolbar item shows the tab |
| `ui.value(name)` | Gives it, or the name of what's picked in a popup |
| `ui.set_shown(name, shown)` | Shows or hides something. What's in the title bar can't be hidden |
| `ui.set_enabled(name, enabled)` | Turns a button, checkbox, popup, slider, toolbar item, or the title field on or off |
| `ui.set_image(name, file)` | Shows a picture in a visual or button, scaled to fit. `nil` puts back the document's own. A button shows it over its style's background and border, so give it a style with both clear, `#00000000`, for the picture alone |
| `game.open(file, title)` | Opens another document. A shell takes the place of the last. The title is optional, and is for a window's title bar |
| `game.close()` | Closes this window or drawer. `on_close` isn't called, since the script knows |
| `game.quit()` | Ends the game |
| `game.data(file)` | Gives what's in a [data file](#data-files), as tables |
| `require(script)` | Gives what [another script](#sharing-code) returns |
| `print(…)` | Writes a line on standard output |

- Files are named from the game's folder, as they are in [`game.xml`](game-file.md).
- `game.open`, `game.close`, and `game.quit` happen when the function that called them is done, and can only be used in
  one of the functions above, or something it calls.
- A document that's closed and opened again is as the player left it.
- Lua's `table`, `string`, `math`, and `utf8` are there. Nothing reaches the network, or files outside the game's folder.

## Sharing code

What more than one document needs goes in a script of its own, which has no document, and returns what it has to give:

```lua
-- rules.lua
local rules = {}

function rules.price(hats)
  return hats * 5
end

return rules
```

```lua
-- shop.lua
local rules = require("rules")

function on_open()
  ui.set_text("price", "$" .. rules.price(memory.hats))
end
```

- It's named from the game's folder, without `.lua`, such as `require("rules")` or `require("shop/rules")`.
- It's read once, the first time a script asks for it. All of them get the same table, so what one changes there, the
  others see. It's gone when the game ends, so what has to last goes in [`memory`](#memory).
- What it makes outside that table is its own.
- It has `memory`, `require`, `game.data`, and `print`. It has no document, so it has no `ui`, and nothing else from
  `game`. Give its functions what they need.
- Two that need each other as they're read are refused.

File > New Shared Script makes one. Depot lists it under Documents, and opens it in a tab of its own.

## Data files

A list of things, such as what a shop sells, can be a JSON file, which other programs can write too:

```json
{ "hats": [{ "name": "Bowler", "price": 12 }, { "name": "Beret", "price": 8 }] }
```

```lua
local shop = game.data("shop.json")
print(#shop.hats, shop.hats[1].name)
```

- Each call reads the file again, and gives tables of its own, so read it once, outside a function.
- Lists count from 1, as all of Lua's do. A name that's `null` isn't there, and a `null` in a list is refused, since Lua
  would end the list at it.
- It's only read. What a game changes goes in `memory`.

## Memory

`memory` is the one thing every script in a game shares, and it's still there the next time the game is played. It's
`nil` the first time. Everything else belongs to one script, so two can both have an `on_press`, and is gone when the
game ends.

- It can hold text, numbers, `true` and `false`, and tables of them, but not functions.
- It's saved within about a second of a change, and when the game ends, in `Depot/games/<id>/memory.json` where the
  system keeps programs' data: `~/Library/Application Support` on macOS, and `~/.local/share` on Linux. `id` is the
  game's, from [`game.xml`](game-file.md).
- It can be 1 MB when it's saved. The last one that fit is kept.
- A file that can't be understood is renamed and kept, and the game starts afresh. One from a newer Depot, or that can't
  be opened, is left alone, and nothing is saved.
- Two copies of a game being played at once share the file, and the last to save wins.

## When something goes wrong

The player says what and where on standard error, and the game goes on:

```
depot-player: closet.lua:4: closet.uix has nothing named "fann"
```

- What the function did before it failed stays done. What it asked `game` for isn't.
- A script that can't be read leaves its document showing, with nothing behind it.
- One that fails in `on_tick` isn't told of the time again until its document is opened again, so it's said once.
- A script that does too much work in one go is stopped, so an endless loop can't hang the game. That's about a million
  of Lua's steps, which is plenty for ordinary work. All of a game's scripts can use 32 MB together.
- Documents that open each other forever are stopped after 100.

These limits are for mistakes. They don't make it safe to play a game from someone you don't trust.

## What's not there yet

- Sounds, menus, and filling a list or popup from a script.
- A script changing a document other than its own.