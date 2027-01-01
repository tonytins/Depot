# The 0.3 games

**Status:** built, all four phases, and documented in [the guide](../../book/src/games/files.md). **For:** 0.3. **Date:** 2026-12-31.

0.3 makes whole games in Depot, as long as they're all interface. It's where Depot went from a designer of windows to a game designer.

## Why

- **Dress Up Zack was nearly a game.** He needed only something to happen when an arrow was pressed.
- **The parts were ready.** Hudini could show a whole screen, and [Nightwing](https://github.com/tonytins/Nightwing) could run Lua.
- **Writing a Swift program for each game** is a lot to ask for a button that changes a picture.

This reversed one of the first design's non-goals, which was running a game's logic.

## Goals

- A game is a folder, with nothing in it that only Depot can read.
- What's designed is what's played.
- Scripts that hear what's pressed, change what's shown, and remember things.
- Zack, finished, without any Swift.
- A document by itself still opens as it did.

## Non-goals

- **Rooms, sprites, and collision.** They'd need an engine Hudini isn't meant to be.
- **Safety from games by people you don't trust.** The limits on scripts are for mistakes.
- **Sounds.** Finding good ones is work of its own.

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Where a game is played | In a program of its own, `depot-player` | In Depot, where a script that goes wrong could take unsaved work with it. In `depot-render`, which would have the canvas run a game's code |
| How the two draw alike | A package under both, `depot-core` | Each opening documents its own way |
| The language | Lua, as CityLimits is scripted | |
| Which script goes with what | The one with the document's name | Saying so in `game.xml` |
| A file another program changed | Compare the text | Compare times, which asks about files that were only touched |
| Starting a game | A lemonade stand that already plays, or from 2027-01-01, an empty screen | An empty folder, or a screen with one button, which was built first |
| Licence | MPL 2.0 for Depot, BSD 3-Clause for the Swift packages | GPL 3.0, as before. A game ships with the player in it, and would have to take it on |

## What a game is

- **A folder** with `game.xml`, documents, scripts, and art.
- **It starts with a shell,** in Hudini's standard look under its own appearance. Anything else needs something under it.
- **Open in Depot, it decides the look and the appearance.** One chosen only for looking at would show something the game won't.
- **A new one is written under a hidden name,** and moved into place once it's whole. It's never put in a folder that's there.

## Scripts

- **A game has one Lua.** Each script has its own functions, since two documents both need an `on_press`. `memory` is shared, and is what's
  saved.
- **What a script asks `game` for is done once its function has finished,** and dropped if it failed. A document opened halfway through
  would run its own script inside the first one's.
- **A script that fails is reported, and the game goes on.** Someone playing can still use the rest.
- **Naming something that isn't there is a failure.** Hudini does nothing for a name it doesn't know, which would hide a typing mistake.
- **Time goes by in seconds,** so a game plays the same at any frame rate. A script that fails at it isn't told again until its document is
  opened again, or the mistake would be reported sixty times a second.

## Working on one

- **Each document has a tab.** Its script is in the pane under the canvas, and is saved with it. What a button does is written beside the
  button. A lone document shows no tab.
- **Depot finds where a script answers a control by splitting it into words,** not by reading Lua, since it's often half typed. It writes a
  place for one only when asked.
- **Play saves everything first.** The player reads the folder, and anything else would play a game that isn't the one on screen.
- **Depot stops a game by closing its standard input,** and by force after three seconds. It works the same on every system, lets the game
  save, and ends it if Depot is gone.
- **What another program changed is taken in as an edit** when nothing here would be lost, and asked about when something would.

## Phases

1. **Core and player,** without scripts.
2. **Scripts.**
3. **Games in Depot:** new games, their files, tabs, and Play.
4. **Zack plays.**

## Once it was built

- **Splitting `depot-core` out changed nothing that's drawn.** 102 pictures and frame maps were the same, byte for byte.
- **Zack's Save button went.** A game's memory is kept by itself.
- **`on_tick` came after the phases,** with the lemonade stand, which needed customers to come by on their own.

- **A new game can start empty,** from 2027-01-01. The lemonade stand was the only choice, and someone with a game in mind had to clear it
  away by hand. It's still the one offered first. An empty game has its appearance, since Depot doesn't design one, and a background, so
  the first words added can be read.

## Risks

- **The packages could drift apart,** each with its own pin of Hudini. Two that differ would draw differently without a word, so a test
  checks that they're the same.
- **Two games made with the same name share what they remember.**
  [DP-4](../known-issues.md#dp-4-games-with-the-same-id-share-what-they-remember) has it.
