# Playing and Fixing Mistakes

Play a game as you make it, and find out what went wrong.

## Overview

**Play** (F5) saves everything that's changed, and plays the game in a window of its own. **Stop** (Shift+F5) ends it, and what it
remembers is saved.

A game that can't be saved isn't played, since what's played is what's in the folder.

## Finding a mistake

When a script makes a mistake, the game goes on, and the log says what went wrong and where:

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

The first mistake marks its script in the files, and the status bar has a button that goes to its line. Whatever the script
says with `print` is in the log too. **Log**, in the bar under the canvas, shows it.

## Playing without Depot

[`depot-player`](../reference/depot-player.md) plays a game by itself, from its folder. Packing one up for other people isn't
there yet.

## See Also

- [Writing Scripts](scripts.md)
- [Remembering Things](memory.md)
