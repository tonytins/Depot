# ui

Reads and changes the script's own document.

## Overview

Everything here goes by the names in the document. Naming something that isn't there is an error.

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

Files are named from the game's folder, as they are in [`game.xml`](game-xml.md).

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

## See Also

- [Script Events](events.md)
- [Scenes](../designing/scenes.md), for making one in Depot
- [The UIScript format](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md), for every element and attribute
