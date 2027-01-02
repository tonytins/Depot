# Depot

**Status:** built, and [the architecture](../architecture.md) says how it works. **For:** all of Depot, from 0.1. **Date:** 2026-11-25, with
games added 2026-12-31.

Depot is a game designer, for games that are all interface. It began as a designer for [Hudini](https://github.com/tonytins/Hudini)'s
windows, and grew into one for whole games.

## Why

- **Hudini needed a designer of its own.** Roundhouse, VentureOS's IDE, draws its canvas with VentureOS's code. A game draws with
  Hudini, with its own themes and fonts, so Roundhouse's canvas would only ever be close to what the game shows.
- **Most of a designer already existed.** Roundhouse could edit a document without losing anything, and had an outline, an inspector,
  and a text editor.
- **Some games are all interface.** A dress-up game needs screens, pictures, and something to happen when a button is pressed. It
  doesn't need an engine for things that move, or a program written from nothing. [The 0.3 games](2026-12-31-games-design.md) has more.

## Goals

- Show a document as the game will, redrawn as it's changed.
- Design it by hand: select, move, resize, add, and undo any of it.
- Save without loss. Comments, spacing, and the order of attributes stay as they were written.
- Make a whole game, and play it, without leaving Depot.
- Design the windows of games written in Swift with Hudini, too.
- Show Maxis `.uis` files, which Hudini reads, without changing them.
- Run on Linux, macOS, and Windows.

## Non-goals

- **An engine for things that move and bump into each other.**
- **Running a game's scripts for the canvas.** The canvas shows a document as it starts.
- **Writing `.uis` files.**
- **Submenus,** the one part of the spec Hudini doesn't read yet.

Depot fails, even if it works, if the canvas drifts from Hudini, if saving ever damages a file, if the designer makes a document Hudini
refuses, or if it becomes the only way to write one.

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| How the canvas draws | With Hudini, in a Swift program Depot talks to | VentureOS's painter, which would only be close. A designer written on Hudini, which means writing the text editor and everything around it again |
| What an edit changes | The text, with everything else read from it again | A model that's written back out, which loses comments and spacing |
| The UIScript reader | Depot's own copy of VentureOS's | A shared package. The spec keeps the two in step, and each can change |
| Work Hudini refuses | It can be saved, with a warning | Holding it back until it's right, which could lose it |
| What a document without a game is drawn in | Hudini's standard look, light or dark, from 2027-01-01 | A look of Depot's own, which was in Hudini first, and in an appearance of Depot's from 2026-12-10. Hudini and games bring their own now |

## How it's put together

- **Depot** is the app, in C# with Avalonia.
- **`Depot.Interface`** reads UIScript, and edits a document's text in place.
- **`depot-render`** draws. Depot keeps it running, sends it the text on each pause in typing, and gets back a picture and a frame map,
  which says where Hudini placed each thing.

**The frame map matters as much as the picture.** The selection comes from it, so it lines up with what's drawn.

**Nothing waits for drawing.** During a drag, the selection follows the pointer and the picture catches up. While typing, only the
newest text waits to be drawn.

## Reading and drawing

- **Documents are held to the spec Hudini keeps.** What Depot doesn't design yet opens as text only. Until 2026-12-10, they were held
  to the part of VentureOS's spec that Hudini read.
- **From an appearance, Depot reads only the names and where things sit.** A document that names a shared style can't be read without
  it. Hudini checks the rest as it draws, since two full readers could disagree.
- **An appearance's themes go over the chosen look:** the shared one, then the one for light or dark, as in a game.
- **The canvas shows the tab and pane of the selection.** Selecting already says what someone is working on, and a tab strip of Depot's
  own would be a second drawing of what Hudini draws.
- **What's in a grid fills its cell.** It's selected like anything else, and only its order can be changed, since Hudini decides where
  it goes.

## The window's frame

- **The title bar is the toolbar.** Commands are in menus, in the desktop's global menu bar or behind ☰, from one list.
- **On macOS, the window has an empty `NSToolbar`.** macOS then centres its buttons in the taller bar, which Avalonia has no setting for.
  If adding it fails, the bar keeps clear of them.
- **Depot draws with named roles,** such as `accent`, in `App.axaml`. The look changes in one place, and a test holds them to their contrast.
- **Words are in a CST table,** and tests go by its keys. They can change, or be translated, without touching code.
- **The log says each of Hudini's notes once,** as it appears, and keeps 2000 lines in memory. One at every redraw would bury the rest.
- **On macOS, Save As has no file-type filter.** macOS knows no type for `.uix`, and added the extension twice.
- **There's no page of interface guidelines,** from 2026-12-31. Two of them drifted from the program they described.
  [Contributing](../contributing.md#how-depot-looks) has the few rules nothing else says.

## Packages and versions

Settled 2026-12-31:

- **Velopack makes the packages,** by one script, for every system Depot is for. PupNet Deploy came first, and makes nothing for macOS.
  Nothing looks for updates.
- **The package is called `TonyBark.Depot`.** On Windows, it's installed in a folder of that name, beside the one Depot keeps games'
  memories in, which is `Depot`. Uninstalling deletes it.
- **Releases before 1.0 have no feature bands.** They're small enough without them.

## Risks

- **Hudini moves on.** Depot follows its `main` branch, so each catch-up can bring something the reader refuses. The pins change
  together, and a test checks that they agree.
- **Two languages, and a program in between.** Either side can be missing, or stop. Every wait on `depot-render` has a limit, and the text
  can be edited without it.
- **Not every system has been tried.** [The known issues](../known-issues.md#dp-12-depot-is-untried-on-windows) say which.

## What's not there yet

What's wrong or limited in what is there is in [the known issues](../known-issues.md).

- String references show their table and index. Depot doesn't read string tables yet.
- Menus and status items, which Hudini reads, aren't designed yet, so a document with them opens as text only.
- A placed scene's words from a string table, and whether it repeats from a list a game gives, are set in the text. A new
  scene can't be made from what's selected.
- Depot has no icon of its own. Its packages have a placeholder.
