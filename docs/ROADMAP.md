# Depot roadmap

What's done, what's next, and what's open. The reasons are in [the designs](design/README.md).

Releases ship when they work, not on a date.

| Release | What it's for | Stage |
| --- | --- | --- |
| 0.1 | Designing windows and panels on a canvas Hudini draws, with grids, appearances, new documents, and packages | Built, not released |
| 0.2 | Everything Hudini reads now, in a window designed again | Built, not released |
| 0.3 | Playing what's designed: a game is a folder, with scripts, and Zack is the first | Built, not released |
| 0.4 | Distro Tycoon, remade in Depot | Built, not released |
| 0.5 | Scenes: a part made once, and placed in other documents | Built, not released |
| 0.6 | Exporting a game as a program of its own, with the player inside | Being built |

## Being built: 0.6

A game can be given to someone who doesn't have Depot: an app on a Mac, or one program on Linux, with `depot-player` and the
game in it. [The design](design/2027-01-01-export-design.md) has the reasons.

- [x] Phase 1: Scaffolding. A `depot-export` package, and one place that reads a game's files.
- [x] Phase 2: Playing a packed game, from memory.
- [x] Phase 3: Exporting, from a command line.
- [x] Phase 4: A game's settings in a tab, over the text of its `game.xml`, and a game's icon.
- [ ] Phase 5: Export Game in Depot, `depot-export` in Depot's package, and the guide.

Windows comes once the player has been built there.

## Built: 0.5

[Hudini](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md#scene) reads scenes now: a part of an interface in a
document of its own, which other documents place, and can repeat for each row a game gives it. Depot draws, plays, and
designs them, and both of its games are made from them.

- [x] Phase 1: Catching up with Hudini. Its newest version, and the known issues it settles: pages scroll with the wheel, and
  windows stay off a shell's launcher.
- [x] Phase 2: Drawing and playing scenes. They're found in the game's folder, an instance is selected as one thing, and
  scripts set its properties and give it rows.
- [x] Phase 3: Designing scenes. Making one, placing it, its properties in the inspector, and opening it from where it's placed.
- [x] Phase 4: Distro Tycoon, from scenes. It looks the same, in far fewer parts.
- [x] Phase 5: Dress Up Zack's wardrobe. Zack wears each piece in a grid of tiles, in place of stepping through them with arrows.
  Depot offers to open the game a document is from.

A new scene made from what's selected, and a script of a scene's own, are for later.

## Built: 0.4

[Distro Tycoon](https://github.com/tonytins/DistroTycoon2), remade in Depot beside the Swift one, which stays as it is
until the new one is better. It looks like a Linux desktop, with a bar along the top and a launcher down the side. The
distro is made in Studio, a window with a tab for each step: Start, Software, Configuration, and Build.

The player's own computer and the distro they're making are two systems. System Settings changes the first, and can move
it to another system. Test Drive swaps the screen for the second, in an emulator, to see what changed and find issues
before users do.

- [x] Phase 1: Shared scripts and data. A script can use another, and read a data file.
- [x] Phase 2: Filling the screen. Scripts fill lists and popups, change the look while playing, and keep windows clear of
  the bar. Windows are put away while another system has the screen.
- [x] Phase 3: The rules. Packages, issues, releases, and the ways to release, in Lua, with tests and no windows.
- [x] Phase 4: The desktop. Studio, Hubbub, Terminal, System Settings, and the news, playable from naming a distro to
  releasing it.
- [x] Phase 5: Bases, Test Drive, and balance. What a distro starts from, the emulator, and numbers balanced over simulated games.
  Each desktop environment has a layout of its own.

Contributors, money, and rivals are for later.

## Built: 0.3

Depot makes games that are all interface: dress-up games, tycoon games, adventures, and quizzes. Things that run
around and bump into each other are a different engine, and aren't planned. A document by itself still opens as it does
now.

- [x] Phase 1: Core and player. `depot-core` holds what drawing and playing share, `game.xml` says what a game is, and
  `depot-player` opens one, without scripts.
- [x] Phase 2: Scripts, in Lua, through [Nightwing](https://github.com/tonytins/Nightwing). They hear what's pressed,
  change pictures and words, and remember things between plays, the way CityLimits' do.
- [x] Phase 3: Games in Depot. New Game, the game's files over the outline, several documents in tabs, scripts beside the
  text, and a Play button.
- [x] Phase 4: Zack plays. He's finished without any Swift, apart from his sounds, which scripts can't play yet.

## Built: 0.2

- [x] Phase 1: Guidance. The rules for working on Depot, and how it looks and behaves, brought up to date.
- [x] Phase 2: Mockups. The main window, a welcome window, and working with stacks, to choose from.
- [x] Phase 3: Catching up with Hudini. Its newest version, and the elements Depot didn't read: `<HStack>`, `<VStack>`,
  `<Box>`, `<Checkbox>`, `<Popup>`, `<Form>`, `<Scroll>`, `<Drawer>`, and `<Shell>`.
- [x] Phase 4: The new window and the welcome window, built from the mockups that were chosen.
- [x] Phase 5: Dress Up Zack. The interface of [an old game](https://github.com/tonytins/dressupzack), made again in Depot
  from nothing, as [an example](../examples/dress-up-zack/README.md) and a test. It counts how often the text has to be
  edited by hand, and times the canvas.

## Later, and not decided

- A picture behind a shell's canvas, such as a screenshot of the game, to see a main menu over what it'll cover. It
  would be for looking at only, and never written in the document.
- What Dress Up Zack was slow to make without: adding a tab, a style, or an image by itself, and pinning something to an
  edge or the middle in one step.
- Status items, which open as text only.
- Making the Windows packages, and trying Depot there.
- Sounds in games. They're easy to add, but they're large, and finding good ones is work of its own.
- The rest of [what's not there yet](design/2026-11-25-depot-design.md#whats-not-there-yet), and [the known issues](known-issues.md).
