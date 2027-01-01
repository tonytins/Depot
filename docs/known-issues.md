# Known issues

What's wrong with Depot, slow, or not to be relied on yet, and what's known about each. Plans are in
[the roadmap](ROADMAP.md), and what Depot doesn't do yet is in [the design](design.md#whats-not-there-yet).

| Id | Issue | Kind | Status |
| --- | --- | --- | --- |
| [DP-1](#dp-1-typing-a-size-leaves-the-position-behind) | Typing a size leaves the position behind | Bug | Open |
| [DP-2](#dp-2-a-buttons-background-shows-behind-a-scripts-picture) | A button's background shows behind a script's picture | Hudini | Open |
| [DP-3](#dp-3-renaming-a-control-doesnt-rename-it-in-the-script) | Renaming a control doesn't rename it in the script | Limit | Open |
| [DP-4](#dp-4-games-with-the-same-id-share-what-they-remember) | Games with the same `id` share what they remember | Limit | Open |
| [DP-5](#dp-5-an-appearance-changed-elsewhere-isnt-read-again) | An appearance changed elsewhere isn't read again | Limit | Open |
| [DP-6](#dp-6-jpeg-pictures-arent-listed) | JPEG pictures aren't listed | Limit | Open |
| [DP-7](#dp-7-toolbar-items-cant-be-selected-on-the-canvas) | Toolbar items can't be selected on the canvas | Limit | Open |
| [DP-8](#dp-8-the-wheel-doesnt-scroll-a-page-on-the-canvas) | The wheel doesn't scroll a page on the canvas | Hudini | Open |
| [DP-9](#dp-9-dragging-out-of-a-stack-onto-the-window-does-nothing) | Dragging out of a stack onto the window does nothing | Limit | Open |
| [DP-10](#dp-10-shortcuts-use-ctrl-on-macos) | Shortcuts use Ctrl on macOS | Bug | Open |
| [DP-11](#dp-11-corners-are-jagged-on-the-canvas) | Corners are jagged on the canvas | Limit | Open |
| [DP-12](#dp-12-depot-is-untried-on-windows) | Depot is untried on Windows | Risk | Open |
| [DP-13](#dp-13-the-packages-arent-signed) | The packages aren't signed | Limit | Open |
| [DP-14](#dp-14-depot-doesnt-edit-scripts-without-a-document) | Depot doesn't edit scripts without a document | Limit | Fixed |
| [DP-15](#dp-15-a-window-can-be-dragged-over-a-shells-launcher) | A window can be dragged over a shell's launcher | Hudini | Open |

## Open

### DP-1: Typing a size leaves the position behind

**Kind:** bug · **Seen:** 2026-12-31, 0.3

Typing a new width or height for something held by its middle, or by its right or bottom edge, leaves its `x` or `y` as it was in the text. It's
drawn in the right place, since Hudini goes by the offset. A reader from before offsets would have it to one side.

**Known so far:** dragging an edge keeps the two in step, in `FrameEdit`. The inspector changes only the attribute that was typed.

**Meanwhile:** type the position too, or drag the edge.

### DP-2: A button's background shows behind a script's picture

**Kind:** Hudini · **Seen:** 2026-12-31, 0.3

A button with an `image` shows only that. Once a script gives it another with `ui.set_image`, Hudini draws the new one over the button's background and
border, so a box appears behind it. Dress Up Zack's fan had one.

**Known so far:** Hudini means to, and its `setImage` says so. A button whose document already gives it an image could skip the background.

**Meanwhile:** give the button a style with both clear, as [the guide to scripts](scripts.md#what-a-script-can-do) says.

### DP-3: Renaming a control doesn't rename it in the script

**Kind:** limit · **Seen:** 2026-12-31, 0.3

What refers to it in the document is renamed with it. The script isn't, and stops answering it.

**Known so far:** Depot finds where a script answers a control, but not every other place it's named. Names put together by a script can't be found at all.

### DP-4: Games with the same `id` share what they remember

**Kind:** limit · **Seen:** 2026-12-31, 0.3

Two games made with the same name in different places have the same `id`, so the second starts where the first left off.

**Meanwhile:** change the `id` in one's `game.xml`.

### DP-5: An appearance changed elsewhere isn't read again

**Kind:** limit · **Seen:** 2026-12-31, 0.3

When another program changes the appearance chosen for a document by itself, the canvas keeps the old one. A game's appearance is read again.

**Meanwhile:** choose it again.

### DP-6: JPEG pictures aren't listed

**Kind:** limit · **Seen:** 2026-12-31, 0.3

A JPEG in a game's folder isn't among its pictures, and a document that uses one draws without it.

**Known so far:** raylib, as Hudini builds it, leaves out reading them.

**Meanwhile:** save it as a PNG.

### DP-7: Toolbar items can't be selected on the canvas

**Kind:** limit · **Seen:** 2026-11-25, 0.1

Clicking a toolbar item or the title field on the canvas doesn't select it. The outline does.

**Known so far:** Hudini reports where it draws them now, and `depot-render` doesn't pass that on yet.

### DP-8: The wheel doesn't scroll a page on the canvas

**Kind:** Hudini · **Seen:** 2026-12-31, 0.2

A scrolling page moves only to show what's selected on it.

**Known so far:** Hudini has no public way for a program to say how far a page is scrolled.

### DP-9: Dragging out of a stack onto the window does nothing

**Kind:** limit · **Seen:** 2026-12-31, 0.2

Something dragged out of a stack and let go of over the bare window stays in the stack.

**Meanwhile:** Move Out takes it out.

### DP-10: Shortcuts use Ctrl on macOS

**Kind:** bug · **Seen:** 2026-11-25, 0.1

Depot's shortcuts are with Ctrl everywhere, where a Mac's are with Command.

### DP-11: Corners are jagged on the canvas

**Kind:** limit · **Seen:** 2026-11-25, 0.1

Rounded corners are drawn without antialiasing. A game can turn it on, so one that does looks smoother than its canvas.

### DP-12: Depot is untried on Windows

**Kind:** risk · **Seen:** 2026-12-10, 0.1

Depot is written for Windows too, and nobody has run it there. `depot-render` and `depot-player` haven't been built there either, and without them Depot
can't draw or play. Its packages need them, so nobody has made those.

### DP-13: The packages aren't signed

**Kind:** limit · **Seen:** 2026-12-31, 0.3

macOS refuses to open Depot until someone allows it in System Settings, and Windows may warn about it.

**Known so far:** signing takes a paid developer account for each.

**Meanwhile:** [the README](../README.md#packages) says how to allow it.

### DP-15: A window can be dragged over a shell's launcher

**Kind:** Hudini · **Seen:** 2026-12-31, 0.4

`ui.set_window_area` keeps a window's title bar below a bar along the top. Dragged sideways, a window can still cover something down the left or
right of a shell, and its own close button can go off the screen.

**Known so far:** Hudini keeps only enough of a title bar inside the area to drag it back by.

**Meanwhile:** drag it back.

## Closed

### DP-14: Depot doesn't edit scripts without a document

**Kind:** limit · **Seen:** 2026-12-31, 0.4 · **Fixed:** 2026-12-31, `a1e0e9f`

A script that others use opened in another program, and not at the line a mistake was on. A tab had to have a document. One can now be a script by
itself.

## Keeping it

- **What goes in:** something that's still there when the work that found it is over. What's found and fixed together only needs its commit.
- **The kinds:** a *bug* does the wrong thing. Something *slow* does the right thing too late. A *limit* works, up to a point. A *risk* hasn't gone wrong
  yet, or nobody has seen it. *Hudini* is for what has to be fixed there.
- **An id is for good.** The next issue takes the next number, and none is used again. Commits, tests, and comments can name one, such as `DP-1`.
- **Say what was seen,** with the date and the version. Keep what's known apart from what's a guess.
- **When it's settled,** move it to Closed as *fixed*, with the cause and the commit, or *kept*, with the reason it's staying as it is. It's never deleted,
  since what fixed it can help with the next one.
- **GitHub's issues** are for what other people report. One that lasts gets an id here, with a link to it.

The way it's kept comes from [Rhodium's](https://github.com/tonytins/Rhodium/blob/main/docs/known-issues.md).
