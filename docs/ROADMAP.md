# Depot roadmap

What's done, what's next, and what's open. The reasons are in [the design](design.md).

Releases ship when they work, not on a date.

| Release | What it's for | Stage |
| --- | --- | --- |
| 0.1 | Designing windows and panels on a canvas Hudini draws, with grids, appearances, new documents, and packages | Built, not released |
| 0.2 | Everything Hudini reads now, in a window designed again | Under way |

## Under way: 0.2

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
- Menus and status items, which open as text only.
- A macOS package, which PupNet Deploy doesn't make, and a check of the Windows ones, which haven't been built.
- The rest of [what's not there yet](design.md#whats-not-there-yet).
