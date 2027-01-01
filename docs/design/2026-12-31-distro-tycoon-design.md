# The 0.4 Distro Tycoon

**Status:** built, all five phases. **For:** 0.4. **Date:** 2026-12-31.

0.4 makes [Distro Tycoon](https://github.com/tonytins/DistroTycoon2) again in Depot, beside the Swift one. This is what the game asked of
Depot. What was decided about the game itself is in [its README](../../examples/distro-tycoon/README.md#why-its-made-this-way).

## Why

- **Zack is one screen.** A tycoon game has rules, a list of packages, and a desktop with several windows.
- **Each script stood alone.** Every window of a tycoon game needs the same rules.

## Goals

- Rules in Lua that can be tested without a window.
- A desktop with a bar and a launcher that windows stay clear of.
- Two systems, the player's own and the one they're making, each with its own look.
- The Swift game stays as it is until this one is better.

## Non-goals

- **Contributors, money, and rivals.**
- **Packing a game up to share.**

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Sharing code | `require`, as Lua does elsewhere | |
| Lists of things | JSON, which other programs can write, and the original's packages already were | A table in a shared script |
| Where windows can go | Inside something the shell names, placed on the canvas like the rest | Numbers in a script, which wouldn't follow the game's window |
| A look's appearance | Over the game's own, so an accent is one line in a file | In place of it, which takes a copy of the whole appearance for each |

## How it works

- **A shared script is read once, and has no `ui`.** A game's rules are easier to test when they can't touch a window.
- **Opening a shell puts away what's over the last one,** and brings it back with it. A shell is a place, such as another computer's screen.
  The emulator would have had the desktop's windows over it.
- **A script without a document has a tab of its own,** where it has the whole middle.
- **All of a window stays in the room a shell gives it,** from 2027-01-01. Hudini could keep only part of one there before, so the player
  moved windows back to the middle when the game's own shrank. A shell that names no room leaves them free to hang off the screen.

## Phases

1. **Shared scripts and data.**
2. **Filling the screen:** lists, looks, and room for windows.
3. **The rules,** with tests and no windows.
4. **The desktop.**
5. **Bases, Test Drive, and balance.**

## Once it was built

- **The numbers changed.** The Swift game's were unbalanced when they were played for two simulated years.
- **A great deal was written out twice.** The desktop and the emulator took 209 elements, mostly icons. That's what
  [the 0.5 scenes](2027-01-01-scenes-design.md) are for.

## Risks

- **The balance comes from simulated games.** Nobody had played it through by hand when it was built.
