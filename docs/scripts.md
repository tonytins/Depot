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
| `ui.set_value(name, value)` | Sets a slider or progress bar to a number, or a checkbox, button, toolbar item, or pane to `true` or `false`. Turning on a tab's toolbar item shows the tab. For a popup it's the name of a row, and for a list which one, counting from 1. `nil` picks nothing |
| `ui.value(name)` | Gives it. Nothing picked in a list or popup is `nil` |
| `ui.set_shown(name, shown)` | Shows or hides something, a placed [scene](#scenes) included. What's in the title bar can't be hidden |
| `ui.set_enabled(name, enabled)` | Turns a button, checkbox, popup, slider, toolbar item, the title field, or everything in a placed scene on or off |
| `ui.set_rows(name, rows)` | Fills a [list or popup](#lists-and-popups), or gives a [scene that repeats](#rows) its rows |
| `ui.set_property(name, property, value)` | Sets a [property](#scenes) of a placed scene |
| `ui.property(name, property)` | Gives it, with what the player typed or moved. Pictures and rows can't be read |
| `ui.set_window_area(name)` | Keeps all of every window inside something on a shell, such as a `<Region>` between its bars, as they open and are dragged, and as the game's window changes size. One that's too large for it starts at its top left. `nil` gives them the whole screen, where they can hang past the edges |
| `ui.set_image(name, file)` | Shows a picture in a visual or button, scaled to fit. `nil` puts back the document's own. A button with an `image` in the document shows the picture alone, and any other shows it over its style's background and border |
| `game.open(file, title)` | Opens another document. A shell takes the place of the last. The title is optional, and is for a window's title bar |
| `game.set_look(mode, file)` | Shows the whole game `"light"` or `"dark"`, and with [another appearance](#changing-the-look) over its own. The file is optional |
| `game.close()` | Closes this window or drawer. `on_close` isn't called, since the script knows |
| `game.quit()` | Ends the game |
| `game.data(file)` | Gives what's in a [data file](#data-files), as tables |
| `require(script)` | Gives what [another script](#sharing-code) returns |
| `print(…)` | Writes a line on standard output |

- Files are named from the game's folder, as they are in [`game.xml`](game-file.md).
- `game.open`, `game.close`, and `game.quit` happen when the function that called them is done, and can only be used in
  one of the functions above, or something it calls.
- Opening a shell puts away the windows and drawer over the last one. They're as they were when that shell is opened
  again, and aren't told `on_open` or `on_close`. Until then they don't hear `on_tick`.
- A document that's closed and opened again is as the player left it.
- Lua's `table`, `string`, `math`, and `utf8` are there. Nothing reaches the network, or files outside the game's folder.

## Lists and popups

```lua
ui.set_rows("packages", { "Fir", "Mailinator" })
ui.set_rows("kind", {
  "Everything",
  { name = "web", title = "Browsers", detail = "For the web", figure = 3, disabled = false },
})
```

- A list's rows are text. A popup's are text, or a table with a `name`, which is what `ui.value` and `on_change` give,
  and any of the rest. `style` names a style for the figure's colour. No two can have the same name.
- What's picked stays picked if it's still there. In a list, that goes by its words.
- Only a list with `selectable="true"` can have something picked.

## Scenes

A document can place a [scene](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene), a part with a
document of its own, with `<Instance>`. What the scene says can be changed are its properties:

```xml
<Scene width="92" height="60"/>
<Property name="title" sets="caption.text"/>
<Property name="picture" sets="art.image"/>
```

```lua
ui.set_property("mail", "title", "3 new")
ui.set_property("mail", "picture", "art/mail-new.png")
```

| A property that sets | Takes |
| --- | --- |
| `text` | Text or a number |
| `image` | A picture's file, from the game's folder, or `nil` for the document's own |
| `style` | The name of a style in the script's own document or the appearance |
| `value` | A number |
| `shown`, `enabled`, `selected` | `true` or `false` |
| `rows` | [Rows](#rows) |

Every placed scene has `shown` and `enabled` as well, which are what `ui.set_shown` and `ui.set_enabled` change.

What's pressed in one is heard by the script of the document that places it, with the instance's name first: `open` in
`mail` is `mail/open`. Nothing else in a scene can be changed or read by those names, so a scene can be rearranged without
breaking a script. A scene has no script of its own, and `game.open` can't open one by itself.

### Rows

An instance with `repeats="true"` is placed once for each row it's given, and not at all until then:

```lua
ui.set_rows("saves", {
  { name = "first", set = { title = "Maple Linux", picture = "art/maple.png" } },
  { name = "second", set = { title = "Birch" } },
})

function on_press(it)
  local save = it.name:match("^saves/(.-)/open$")
  if save then ui.set_property("saves/" .. save, "title", "Opened") end
end
```

- Each row has a `name`, and `set` has its properties. Text by itself is a row with only a name. No two can have the same
  name, and none can have a `/` in it.
- A row is `saves/first` to every function that takes a placed scene.
- Giving rows again adds, removes, and reorders them by name. One that's still there keeps what isn't in its `set`.
- A mistake in any row leaves all of them as they were.
- A document can have 10,000 parts, with everything in its rows counted.

## Changing the look

`game.set_look("dark")` changes every document at once, and what's opened after. Use it in `on_open` to bring back a look
kept in `memory`.

An appearance given with it goes over the game's own, so it can be as small as an accent:

```xml
<Appearance version="1">
  <Theme accent="#8A3A78" accentText="#FFFFFF"/>
</Appearance>
```

Only its themes and fonts are used. Documents keep the styles they were read with, so a style follows the look where its
colours name roles, such as `accent`.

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

- Sounds and menus.
- A script changing a document other than its own.