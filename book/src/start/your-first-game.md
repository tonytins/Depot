# Your First Game

Make a game that counts hats, and remembers how many you have.

## Overview

The game has one screen, with a line of text and a button. Making it takes you through most of Depot: a shell, a stack, a few
controls, a script, and Play.

![The finished screen in Depot: the words No hats over an Add a Hat button, on a blue background, with the button selected.](../pictures/first-game-design.png)

If Depot isn't running yet, start with [Getting Depot](getting-depot.md).

## Make the game

1. Choose **File ▸ New Game…**, or **Game** in the welcome window.
2. Name it `Hats`, choose where it goes, and press **Create**.

Depot makes a folder named `hats` and opens it. There's a [lemonade stand](../samples/lemonade-stand.md) in it already, so
there's something to play. This game doesn't use it, apart from its colours.

## Give it a screen

1. Press **+** over the files, and choose **New Shell**. A shell is a whole screen.
2. Save it with **File ▸ Save**, as `hats.uix`, in the game's folder.
3. Press **Game Settings…**, choose `hats.uix` beside **Starts with**, and press **Save**.

`hats.uix` is now marked **Start** in the files, so it's what Play opens.

## Design it

1. Click the canvas, which selects the shell. In the inspector, make its **Width** `480` and its **Height** `320`, and choose
   **sky** for its **Style**.
2. Under **Add**, click **VStack**. A stack lines up what's in it, so there's nothing to place by hand.
3. With the stack selected, click **Text**. It goes in the stack. Name it `count`, make its **Text** `No hats`, and choose **till**
   for its **Style**.
4. Click **Button**, which goes under the text. Name it `addHat`, and make its **Text** `Add a Hat`.

The names matter, since they're what the script calls things. The styles are in the game's `appearance.xml`, and
[Appearances](../designing/appearances.md) says how to make your own.

What you did is in the text under the canvas, too:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<UIScript version="1">
  <Shell width="480" height="320" style="sky"/>
  <VStack name="vStack" x="160" y="160" width="160">
    <Text name="count" text="No hats" style="till"/>
    <Button name="addHat" height="24" text="Add a Hat"/>
  </VStack>
</UIScript>
```

## Say what happens

1. Select the button. In the inspector, beside **When it's pressed**, press **Add to Script**. The script opens under the
   canvas, with a place for what the button does:

   ```lua
   function on_press(it)
     if it.name == "addHat" then

     end
   end
   ```

2. Replace all of it with this:

   ```lua
   memory = memory or {}
   memory.hats = memory.hats or 0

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

- `memory` is kept from one play to the next. The first two lines give it a start, since there's nothing in it the first time.
- `show` puts the number of hats in the text named `count`.
- `on_open` is called when the screen opens, and `on_press` when a button is pressed.

## Play it

1. Press **Play** (F5). It saves the document and its script, and the game opens in a window of its own.
2. Press **Add a Hat** a few times.
3. Press **Stop** (Shift+F5), then **Play** again. Your hats are still there.

![The game being played: 3 hats, over the Add a Hat button.](../pictures/first-game-playing.png)

If nothing happens when you press the button, look in **Log**, under the canvas.
[Playing and Fixing Mistakes](../games/playing.md) says how to read it.

## Things to try

- With one hat, it says "1 hats". Fix that in `show`.
- Add a button that takes a hat away, and stops at none. Its name goes in another `if` in `on_press`.
- Turn the button off at ten hats, with [`ui.set_enabled`](../reference/ui.md).

When you're done with the lemonade stand, its files can go. **Game ▸ Open the Game's Folder** shows them, and Depot doesn't delete
files itself. Keep `appearance.xml`, which has the styles this game uses.

## See Also

- [Finding Your Way Around](finding-your-way-around.md)
- [Stacks and Grids](../designing/stacks-and-grids.md)
- [Writing Scripts](../games/scripts.md)
- [Lemonade Stand](../samples/lemonade-stand.md), for a game with more going on
