# Remembering Things

Keep what a player has done, from one play to the next.

## Overview

`memory` is the one thing every script in a game shares, and it's still there the next time the game is played. It's
`nil` the first time. Everything else belongs to one script, so two can both have an `on_press`, and is gone when the
game ends.

- It can hold text, numbers, `true` and `false`, and tables of them, but not functions.
- It's saved within about a second of a change, and when the game ends, in `Depot/games/<id>/memory.json` where the
  system keeps programs' data: `~/Library/Application Support` on macOS, and `~/.local/share` on Linux. `id` is the
  game's, from [`game.xml`](../reference/game-xml.md).
- It can be 1 MB when it's saved. The last one that fit is kept.
- A file that can't be understood is renamed and kept, and the game starts afresh. One from a newer Depot, or that can't
  be opened, is left alone, and nothing is saved.
- Two copies of a game being played at once share the file, and the last to save wins.

## Starting with something

Since it's `nil` the first time, give it something to start with at the top of the script:

```lua
memory = memory or { hats = 0 }
```

A game that remembers something new in a later version finds an older memory without it, so give that a start too:

```lua
memory.scarves = memory.scarves or 0
```

## Starting over

To play from the beginning, end the game and delete its `memory.json`. To leave that one alone, play it with another folder to
remember in, as [`depot-player --memory`](../reference/depot-player.md) does.

Two games with the same `id` [share one memory](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-4-games-with-the-same-id-share-what-they-remember).

## See Also

- [Writing Scripts](scripts.md)
- [game.xml](../reference/game-xml.md), for a game's `id`
