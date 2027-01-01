# The 0.2 window

**Status:** built, all five phases. **For:** 0.2. **Date:** 2026-12-31.

0.2 reads everything Hudini does but menus, and has a main window designed again around it. Dress Up Zack was made in it, to see whether
it holds up.

## Why

- **Hudini had moved on.** Depot refused nine of its elements, stacks and forms among them.
- **Windows are made of stacks now.** The window was laid out for things with a position each, and putting one in a stack meant typing it.
- **Depot opened on an empty document.** Most of the time, someone comes back to one they had open.

## Goals

- Design stacks, boxes, forms, scrolling pages, drawers, and shells by hand.
- Give the canvas the most room, with the outline deep enough to follow a stack.
- Find what was open last, with the appearance it needs.
- Make something real with it, and count what the designer couldn't do.

## Non-goals

- **Menus and status items.**
- **Running anything.** That's [0.3](2026-12-31-games-design.md).

## What was considered

The window was chosen from mockups.

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Under the canvas | One pane, shown with buttons, that can be hidden | Tabs, which can't all be away |
| Putting things in stacks | Dragging, and two commands that work from the keyboard | A list of places to choose from |
| A new thing with something selected | It goes in the selection, or beside it | Always directly in the document, as before, which meant moving it in afterwards |
| Drawers and shells on the canvas | Through Hudini's own `WindowManager` | Drawing them in `depot-render`, which would only be close |
| Starting without a document | A welcome window | An untitled document, as before |

## The window

- **The outline is at the left, the canvas over the text in the middle, and the inspector over a tray of things to add at the right.**
- **Each kind of element has a small picture,** the same wherever it's shown. The tiles that add them are lightly textured, and the rest of
  the window is plain. A depot is where the parts are kept.
- **The tray has fifteen elements.** That's what fits in three columns without scrolling. The rest are in the Insert menu.
- **The canvas can be zoomed,** and a shell without a style can be shown on dark or light, since what's behind it is the game.
- **The welcome window lists what was open lately,** with the appearance each was read with. Losing the list loses no work, so one that can't
  be read is started again.

## Designing

- **Move In and Move Out** work alike for stacks, grids, forms, pages, tabs, and panes. What leaves a stack keeps the place it was drawn at.
- **Something free dragged over a stack goes in it,** unless it was over that stack to begin with. Something laid over one on purpose can
  still be moved about.
- **A drag changes the edge or centre offset where there is one,** and the position with it. Hudini goes by the offset, and the position
  is for readers from before offsets.
- **Renaming something renames what refers to it.** Hudini refuses a name nothing has. A copy of a stack or form refers to its own contents.
- **The reader says what each thing is in.** That decides which attributes it can have, so the inspector and the designer ask the reader.
- **A new grid has three placeholder buttons.** A new stack, page, or form is empty.

## Drawing

**Each document is drawn on black and on white,** and what's clear is worked out from the difference. raylib blends into a clear picture as
if it were a screen, which left words thin over a shell, and raylib-swift doesn't have raylib's own setting for it.

## Phases

1. **Guidance:** the rules for working on Depot.
2. **Mockups:** the main window, the welcome window, and stacks.
3. **Catching up with Hudini.**
4. **The new window and the welcome window.**
5. **Dress Up Zack.**

## Once it was built

- **Zack's text was edited by hand once,** to add two tabs, which the designer can't add.
- **From an edit to its picture** took a median of 122 ms for his room and 48 ms for the credits, drawn in software in a container.
- **Making him turned up three faults,** in the style list, in minimum sizes, and in where the text scrolled on Undo. Each was fixed, with a
  test.

## Still open

Adding a tab, a style, or an image by itself, and pinning something to an edge in one step. They're in
[the roadmap](../ROADMAP.md#later-and-not-decided).
