# Depot roadmap

What's done, what's next, and what's open. The reasons are in [the design](design.md).

Releases ship when they work, not on a date.

| Release | What it's for | Stage |
| --- | --- | --- |
| 0.1 | Designing windows and panels on a canvas Hudini draws, with grids, appearances, new documents, and packages | Built, not released |
| 0.2 | Everything Hudini reads now, in a window designed again | Built, not released |
| 0.3 | Playing what's designed: a game is a folder, with scripts, and Zack is the first | Built, not released |
| 0.4 | Distro Tycoon, remade in Depot | Planned |

## Planned: 0.4

[Distro Tycoon](https://github.com/tonytins/DistroTycoon2), remade in Depot beside the Swift one, which stays as it is
until the new one is better. It needs several windows, menus, tables of words, data files, and something in place
of the dock and the news that slides in, which it draws in Swift. Packing a game up to share would fit here too.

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
- The rest of [what's not there yet](design.md#whats-not-there-yet), and [the known issues](known-issues.md).
