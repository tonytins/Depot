# Writing Scripts

Say what happens in a game, in Lua.

## Overview

A script is a [Lua](https://www.lua.org/manual/5.5/) file beside a document, with the same name: `hats.lua` is the script of
`hats.uix`. A document doesn't need one.

This document has a line of text and a button:

```xml
<UIScript version="1">
  <Shell width="480" height="320"/>
  <Text name="count" x="20" y="20" width="200" height="20" text="No hats"/>
  <Button name="addHat" x="20" y="52" width="100" height="28" text="Add a Hat"/>
</UIScript>
```

Its script counts:

```lua
memory = memory or { hats = 0 }

local function show()
  ui.set_text("count", memory.hats .. " hats")
end

function on_open()
  show()
end

function on_press(it)
  if it.name == "addHat" then
    memory.hats = memory.hats + 1
    show()
  end
end
```

`on_open` and `on_press` are two of the [things a script hears](../reference/events.md). [`ui`](../reference/ui.md) changes the
document, [`game`](../reference/game.md) opens others, and [`memory`](memory.md) is still there the next time the game is
played.

A script is read once, the first time its document is opened. After that, its functions are called when something happens.

## Starting one

In a game, choose **Script** in the bar under the canvas, and type. The file is made when it's first saved. Saving saves the
document and its script together.

To go from a control to its script, select it. Under **Script**, the inspector says which line answers it, and goes there. When
nothing does, **Add to Script** writes a place for it.

Depot finds those by the names it can see in the script. One that a script puts together from pieces isn't found.

Renaming a control [doesn't rename it in the script](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-3-renaming-a-control-doesnt-rename-it-in-the-script).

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
  others see. It's gone when the game ends, so what has to last goes in [`memory`](memory.md).
- What it makes outside that table is its own.
- It has `memory`, `require`, `game.data`, and `print`. It has no document, so it has no `ui`, and nothing else from
  `game`. Give its functions what they need.
- Two that need each other as they're read are refused.

**File ▸ New Shared Script...** makes one. Depot lists it under Documents, and opens it in a tab of its own.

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
- It's only read. What a game changes goes in [`memory`](memory.md).

## See Also

- [Script Events](../reference/events.md), [ui](../reference/ui.md), and [game](../reference/game.md)
- [Playing and Fixing Mistakes](playing.md)
- [stand.lua](https://github.com/tonytins/Depot/blob/main/src/Depot/Starter/stand.lua), from the lemonade stand a new game starts as, which is a good one to read first
