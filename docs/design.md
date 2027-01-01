# Design

Why Depot is built the way it is, and what it leaves out, for anyone working on it. [Architecture](architecture.md) says what
the parts are, and how they talk.

## Why

- **Some games are all interface.** A dress-up game or a tycoon game needs screens, pictures, and something to happen when a
  button is pressed. It doesn't need an engine for things that move, or a program written from nothing.
- **Hudini needed a designer of its own.** Hudini's games have their own themes and fonts, so a canvas drawn by anything else
  would only be close to what the game shows. Hudini draws Depot's, so it's the same.

## Goals

1. Make a whole game, and play it, without leaving Depot.
2. Show a document as the game will, redrawn as it's changed.
3. Design it by hand: select, move, resize, add, and undo any of it.
4. Save without loss. Comments, spacing, and the order of attributes stay as they were written.
5. Design the windows of games written in Swift with Hudini, too.
6. Show Maxis `.uis` files, which Hudini reads, without changing them.
7. Run on Linux, macOS, and Windows.

## Non-goals

- An engine for things that move and bump into each other. The games Depot makes are all interface.
- Running a game's scripts for the canvas. The canvas shows a document as it starts, and `depot-player` plays.
- Writing `.uis` files.
- Submenus, the one part of the spec Hudini doesn't read yet. Menus and status items, which Hudini reads, are meant to come.

## Anti-goals

Depot fails, even if it works, if:

- **The canvas drifts from Hudini.**
- **Saving damages files.** Rewriting, reordering, or dropping what it doesn't understand, even once.
- **The designer makes documents Hudini refuses.**
- **It becomes the only way to write a document.** The text is always there, and every change is a change to it.

## Decisions

These are the ones that hold now. When one changes, its row does too, with the new date.
[The log up to 0.5](archive/decisions-0.5.md) has how they came about, and the ones that were reversed. What was decided about
an example is in its own README.

### How it's put together

| Decision | Why | Since |
| --- | --- | --- |
| Depot is in C# with Avalonia, from Roundhouse's designer, and its canvas is drawn by a Swift program. | The canvas has to be Hudini's own. Nearly everything else, such as editing without loss, already existed in C#. | 2026-11-25 |
| Depot keeps its own copy of the UIScript reader, rather than sharing a package. | It can change with Depot. The spec keeps the format in step. | 2026-11-25 |
| The Swift side is three packages: `depot-core`, and `depot-render` and `depot-player` over it. A test holds them to the same Hudini and raylib-swift. | What's designed is what plays, since one core opens both. Two that pinned different Hudinis would draw differently without a word. | 2026-12-31 |
| Playing is a program of its own, not a part of Depot or `depot-render`. | A script that goes wrong can't take unsaved work with it, and the canvas never runs a game's code. | 2026-12-31 |
| Depot is under the MPL 2.0, and the Swift packages under the BSD 3-Clause License. | A game ships with the player in it, and shouldn't have to take on Depot's licence. The player uses the core, so that goes with it. | 2026-12-31 |
| Releases before 1.0 have no feature bands. | They're small enough without them. | 2026-12-31 |

### Reading documents

| Decision | Why | Since |
| --- | --- | --- |
| Documents are held to the spec Hudini keeps. What Depot doesn't design yet, menus and status items, opens as text only. | One spec says what the format is. | 2026-12-10 |
| The reader says what each thing is in: the nearest tab, pane, form, page, stack, and grid. | That decides which attributes it can have, and the inspector and the designer have to agree with the reader on it. | 2026-12-31 |
| From an appearance, Depot reads only the names and where things sit. Hudini checks the rest as it draws. | A document that names a shared style can't be read without it. Two full readers could disagree. | 2026-11-25 |
| `UIScript` doesn't read the scenes a document places. The inspector does, to offer their properties. | Hudini reads them each time it draws, and says what's wrong. A field still has to know whether a property takes words, a picture, or a number. | 2027-01-01 |
| `.uis` files open read-only. | They're shown for The Sims Online's interfaces, and writing them is left alone. | 2026-11-25 |

### The canvas

| Decision | Why | Since |
| --- | --- | --- |
| Depot's looks, `depot` and `depot-light`, are an appearance kept in `depot-render`. | The look is Depot's, and an appearance can say one, so Hudini needn't carry it. | 2026-12-10 |
| An appearance's themes go over the chosen look: the shared one, then the one for light or dark. | The canvas shows what the game draws. | 2026-12-10 |
| The canvas shows the tab and pane of the selection. | Selecting already says what someone is working on. A tab strip of Depot's own would be a second drawing of what Hudini draws. | 2026-11-26 |
| `depot-render` shows drawers and shells through Hudini's `WindowManager`, and a drawer's picture has its handle. | Only a manager lays one out. Drawing them itself would be an approximation. | 2026-12-31 |
| `depot-render` draws each document on black and on white, and works out what's clear from the difference. | raylib blends into a clear picture as if it were a screen, which left words thin over a shell. raylib-swift doesn't have raylib's own setting for it. | 2026-12-31 |
| The canvas can be zoomed, and a shell without a style can be shown on dark or light. | A shell is as large as a screen, and what's behind it is the game, which Depot doesn't have. | 2026-12-31 |
| A request says how far down each page is, then what to `reveal` from there. | The wheel needs the first. Depot doesn't know how far down something is until it's drawn, so it needs the second. | 2027-01-01 |
| Pressing something on the canvas never scrolls its page. | What's pressed is in view. Moving the page took it out from under the pointer. | 2027-01-01 |
| The canvas draws three example rows where a scene repeats, and a scene that's open and unsaved as it was last saved. | Only a game has rows, and without some there's nothing to select. What's saved is what the game would show. | 2027-01-01 |
| Pictures have a smaller copy for each halving, and don't repeat past their edges. Nothing changes at a picture's own size or larger. | Shrunk pictures were rough, with a line of the far side along an edge. Smoothing every size would blur art that's meant to be crisp. | 2027-01-01 |

### Designing

| Decision | Why | Since |
| --- | --- | --- |
| A drag changes the edge or centre offset where there is one, and the position with it. | Hudini places it by the offset. The position is for readers from before offsets. | 2026-12-31 |
| What's in a grid fills its cell. It's selected like anything else, and isn't moved or resized. | Hudini decides where it goes, so its order is all there is to arrange. | 2026-12-10 |
| Something new goes in what's selected, or beside it. A new grid has three placeholder buttons, and a new stack, page, or form is empty. | One rule for everything that holds things. A window made of stacks would otherwise need it all moved in afterwards. | 2026-12-31 |
| Move In and Move Out work alike for stacks, grids, forms, pages, tabs, and panes. What leaves a stack keeps the place it was drawn at. | Two commands work from the keyboard, and need no list to choose from. | 2026-12-31 |
| Something free dragged over a stack goes in it, unless it was over that stack to begin with. | It's how a window made of stacks is put together. Something laid over one on purpose can still be moved about. | 2026-12-31 |
| Renaming something renames what refers to it in the document. A copy of a stack or form refers to its own contents. | Hudini refuses a name nothing has, so a stack with a box around it couldn't be renamed. | 2026-12-31 |

### The window

| Decision | Why | Since |
| --- | --- | --- |
| The outline is at the left, the canvas over the text in the middle, and the inspector over the things to add at the right. | Chosen from mockups. Every part is in sight, and the canvas has the most room. | 2026-12-31 |
| The text, script, and log share a pane, shown with buttons in the bar under the canvas. It can be hidden, or have the whole middle. | Tabs can't all be away, and the canvas needs the room. | 2026-12-31 |
| Each kind of element has a small picture, the same wherever it's shown. The buttons that add them are lightly textured, and the rest of the window is plain. | A depot is where the parts are kept. Keeping the character to the parts leaves the canvas and the words clear. | 2026-12-31 |
| The tray has fifteen elements. The rest are only in the Insert menu. | Three columns of what's used most fit without scrolling. | 2026-12-31 |
| The title bar is the toolbar. Commands are in menus, in the desktop's global menu bar or behind ☰, from one list. | It keeps the bar to what's used constantly. | 2026-11-27 |
| On macOS, the window has an empty `NSToolbar`. | macOS then centres its buttons in the taller bar, which Avalonia has no setting for. If adding it fails, the bar keeps clear of them. | 2026-12-03 |
| Depot draws with named colour and type roles, in `App.axaml`, and a test holds them to their contrast. | The look changes in one place. | 2026-11-27 |
| There's no page of interface guidelines. [AGENTS.md](../AGENTS.md#interface) has the few rules nothing else says, and Apple's cover the rest. | Two such pages drifted from the program they described. | 2026-12-31 |
| Depot's words are in a CST table. Tests go by its keys, and never copy the words. | Words and translations can change without touching code. | 2026-11-27 |
| The log says each of Hudini's notes once, as it appears. It's kept in memory, up to 2000 lines. | A note at every redraw would bury the rest while typing. Nothing needs the log after Depot closes. | 2026-12-03 |

### Opening and saving

| Decision | Why | Since |
| --- | --- | --- |
| Save writes the text as typed, even text Hudini refuses, and warns. | Work in progress can always be saved. | 2026-11-25 |
| Without a document, Depot starts with a welcome window, which lists what was opened lately and the appearance each was read with. | Most of the time, someone comes back to something they had open. Losing the list loses no work, so one that can't be read is started again. | 2026-12-31 |
| On macOS, Save As has no file-type filter. | macOS knows no type for `.uix`, and with a filter it added the extension twice. | 2026-12-03 |
| Each document has a tab. Opening one adds a tab, and a lone document shows none. | A game is several documents. | 2026-12-31 |
| A file another program has changed is taken in as an edit when there are no unsaved changes to it, and asked about when there are. Text is compared, not times. | Games are worked on in several programs at once. As an edit, either choice can be undone. | 2026-12-31 |
| A document opened without its game opens as asked, with an offer of the game. Not Now lasts until Depot is closed. | Someone may only want the one document. Drawn alone, one made from scenes often can't be read at all. | 2027-01-01 |

### Games

| Decision | Why | Since |
| --- | --- | --- |
| A game is a folder with `game.xml`, documents, scripts, and art, as long as it's all interface. | Hudini and Lua are enough for that. Rooms, sprites, and collision would need an engine Hudini isn't meant to be. | 2026-12-31 |
| A game starts with a shell, in Hudini's standard look under its own appearance. | A shell takes the whole screen, and anything else needs something under it. | 2026-12-31 |
| A game open in Depot decides the look and the appearance. | One chosen only for looking at would make the canvas show something the game won't. | 2026-12-31 |
| A new game already plays. It's written under a hidden name, moved into place once it's whole, and never put in a folder that's there. | Something small that works shows how the parts fit, and is easier to change than an empty folder is to fill. A failure leaves nothing behind. | 2026-12-31 |
| Play saves everything first, and a game that can't be saved isn't played. | The player reads the folder. Anything else would play a game that isn't the one on screen. | 2026-12-31 |
| Depot stops a game by closing its standard input, and by force after three seconds. | It works the same on every system, lets the game save what it remembers, and ends the game if Depot is gone. | 2026-12-31 |
| Opening a shell puts away what's over the last one, and brings it back with it. | A shell is a place, such as another computer's screen. | 2026-12-31 |
| All of a window stays in the room a shell gives windows, which the shell names. A shell that names none leaves them free to hang off the screen. | The room is placed on the canvas like the rest, and its edges follow the game's window. | 2027-01-01 |

### Scripts

| Decision | Why | Since |
| --- | --- | --- |
| Scripts are in Lua, through Nightwing, each beside the document it's named after. | CityLimits is scripted that way already. Nothing has to say which script goes with what. | 2026-12-31 |
| A game has one Lua. Each script has its own functions, and `memory` is shared and saved. | Two documents both need an `on_press`. One table is enough for what a game knows. | 2026-12-31 |
| What a script asks `game` for is done once its function has finished, and dropped if it failed. | A document opened halfway through a function would run its own script inside the first one's. | 2026-12-31 |
| A script that fails is reported, and the game goes on. Naming something that isn't there is a failure. | Someone playing can still use the rest. Hudini does nothing for a name it doesn't know, which would hide a typing mistake. | 2026-12-31 |
| Time goes by in seconds through `on_tick`. A script that fails there isn't told again until its document is opened again. | Seconds play the same at any frame rate. A mistake would otherwise be reported sixty times a second. | 2026-12-31 |
| Scripts share code with `require`, which reads a file once and gives it no `ui`. | A game's rules are easier to test when they can't touch a window. | 2026-12-31 |
| Data files are JSON. | Other programs can write it. | 2026-12-31 |
| A look's appearance goes over the game's own, rather than in place of it. | An accent is then one line in a file. | 2026-12-31 |
| A script is in its document's tab, and saved with it. One without a document has a tab of its own. | What a button does is written beside the button. There's one place to write each. | 2026-12-31 |
| Depot finds where a script answers a control by splitting it into words, not by reading Lua, and writes a place for one only when asked. | The script is often half typed. The player says what's wrong with it. | 2026-12-31 |

### Scenes

| Decision | Why | Since |
| --- | --- | --- |
| Scenes are found only in the game's folder, or the document's own when it isn't in a game. | The folder is the whole game. One that reached outside it would break when it's moved. | 2027-01-01 |
| A placed scene is selected as one thing, and a script can't reach inside it. | It can be rearranged without breaking what uses it. | 2027-01-01 |
| A scene has no script. The document that places it hears what's pressed in it. | Hudini already says what was pressed and where. Scripts of their own are for later, if a game needs them. | 2027-01-01 |
| `ui.set_rows` gives a scene its rows, with their properties under `set`. | It's one idea, a row for each thing. `set` keeps a property called `name` apart from the row's own name. | 2027-01-01 |
| A property is made by naming a part of what it changes, in the inspector. | `caption.text` is for a file to say. Someone designing already has the caption selected. | 2027-01-01 |
| A placed scene has no size of its own until it's given one, except in a row. | It follows the scene's size when that changes. A row shares its room among what has no width, which would stretch it. | 2027-01-01 |

### Packages

| Decision | Why | Since |
| --- | --- | --- |
| Packages are made with Velopack, by one script, and nothing looks for updates. | It makes one for every system Depot is for. | 2026-12-31 |
| The package is called `TonyBark.Depot`. | On Windows it's installed in a folder of that name, beside the one Depot keeps games' memories in, which is `Depot`. Uninstalling deletes it. | 2026-12-31 |

### Docs

| Decision | Why | Since |
| --- | --- | --- |
| Depot is called a game designer. | It's what it has become since games came in. | 2027-01-01 |
| The guide for people using Depot is a book, in `book/`. What's for people working on it is in `docs/`. | They're after different things. The guide was in the README, which was too long for anyone deciding whether to try Depot. | 2027-01-01 |
| mdBook makes the book, and a script of Depot's own checks its links. | Depot is mostly C#, so DocC doesn't fit. mdBook doesn't check links, and a short script needs no other tool. | 2027-01-01 |

## What's not there yet

What's wrong or limited in what is there is in [the known issues](known-issues.md).

- String references show their table and index. Depot doesn't read string tables yet.
- A placed scene's words from a string table, and whether it repeats from a list a game gives, are set in the text. A new
  scene can't be made from what's selected.
- Menus, which Hudini reads, aren't designed yet, so a document with them opens as text only.
- Depot has no icon of its own. Its packages have a placeholder.
