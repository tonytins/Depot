# Depot: design

> **Status:** working title, built 2026-11-25 · **Spun off from:** [Roundhouse](https://github.com/tonytins/VentureOS/blob/main/docs/design/2026-11-18-roundhouse-design.md), VentureOS's IDE

Depot is a designer for the UIScript documents [Hudini](https://github.com/tonytins/Hudini)'s games read. This note
says what it is, why it's built the way it is, and what it leaves out, for anyone working on it.

## Why

- **Hudini needed its own designer.** Roundhouse designs UIScript for VentureOS, and draws its canvas with
  VentureOS's code. A game draws with Hudini, in Swift and raylib, with its own themes and font, so Roundhouse's
  canvas would only ever be an approximation of what the game shows.
- **Faithful by construction.** Depot's canvas is drawn by Hudini itself, through `depot-render`, so what you design
  is what the game draws.

## Goals

1. Open a `.uix` document and see it as Hudini draws it, over its text, redrawn as you type.
2. Design it visually: select, move, and resize; an outline and an inspector; a library to add from; Undo and Redo
   for every change.
3. Save without loss: comments, attribute order, and spacing stay as written, apart from what was changed.
4. Show Maxis `.uis` files, which Hudini reads, without changing them.
5. Run on Linux, macOS, and Windows.

## Non-goals

- An engine for things that move and bump into each other. The games Depot makes are all interface.
- Running a game's scripts for the canvas. The canvas shows a document as it starts, and `depot-player` plays.
- Writing `.uis` files.
- Submenus, the one part of the spec Hudini doesn't read yet. Menus and status items, which Hudini reads, are meant
  to come.

## Anti-goals

Depot fails, even if it works, if:

- **The canvas drifts from Hudini.** It's drawn by Hudini, in looks Hudini reads from appearances, so it can't.
- **Saving damages files.** Rewriting, reordering, or dropping what it doesn't understand, even once.
- **The designer makes documents Hudini refuses.** Every designer edit is read back as Hudini would read it before
  it's made.
- **It becomes the only way to write a document.** The text is always a click away under the canvas, and every
  change is a change to it.

## How it's built

[Architecture](architecture.md) says what the parts are, and how they talk.

## Decisions

| Date | Decision | Why |
| --- | --- | --- |
| 2026-11-25 | A C#/Avalonia shell from Roundhouse, with a Swift renderer, rather than a fork drawing with VentureOS's painter or a designer written on Hudini. | The canvas has to be Hudini's own, and nearly everything else (lossless editing, the designer, the text editor) already existed in C#. |
| 2026-11-25 | Depot keeps its own copy of `Venture.OS.Interface`, rather than a shared package. | So it can evolve with Depot. The UIScript spec keeps the format in step, and the VentureOS HIG the look; nothing in code ties the copies together. |
| 2026-11-25 | Documents are held to the spec's Hudini subset, not to Hudini's current release. | Where Hudini lags, such as the scroll sliders the spec dropped, Depot follows the spec and Hudini catches up. |
| 2026-11-25 | `.uis` files open read-only. | Hudini reads them for The Sims Online's interfaces; Depot shows them, and leaves writing them alone. |
| 2026-11-25 | The default look is Hudini's `InterfaceTheme.depot`, which Depot wears too. | CityLimits' blue-slate and amber, softened after Adwaita by way of the VentureOS HIG. It lives in Hudini so a game can draw exactly what Depot shows. |
| 2026-11-25 | Save writes the text as typed, even text Hudini refuses, and warns. | As Roundhouse does, so work in progress can always be saved. Designer edits can't leave the subset. |
| 2026-11-25 | Documents can be read and drawn with a Hudini appearance, chosen in the window or with `--appearance`. | A game reads its windows with one, and a window that names a shared style or image is refused without it. Depot's reader takes only the appearance's names; Hudini checks the rest when depot-render draws, so the two can't disagree. |
| 2026-11-26 | Tabs and a sidebar of panes are inside the subset: the reader reads `<Tab>` and a toolbar item's `tab`, and `HudiniSubset` lets in `<Sidebar>` and `<Pane>`, refusing a sidebar that holds controls or has no panes, and skips a sidebar's `edge`. | The spec gained `<Tab>` on 2026-11-25 and Hudini reads both. Depot's reader reads the whole spec, as VentureOS's would, so tabs are read here first; VentureOS's own reader refuses them until it's caught up. |
| 2026-11-26 | The canvas shows the tab and pane of the selection: selecting something in one, the tab or pane itself, or a tab's toolbar item shows it, and anything else leaves what's shown. One that the text no longer has is let go of. | Selection already says what someone is working on, so it needs no tab strip of Depot's own, which would be a second, C# drawing of what Hudini draws. Letting go of a renamed tab keeps a typo from turning into a render error. |
| 2026-11-26 | depot-render draws the tab and pane a request names, the first of each unless it names one, and the frame map says where the sidebar is and which are shown; what they leave out is `hidden`. | A designer has to show every tab of a document, not only the one a game opens on. The fields are optional both ways, so a caller from before them gets the map it always did. |
| 2026-11-25 | An appearance's fonts are read and drawn: `<Font>` and `<Fonts>` are accepted, and depot-render loads font files relative to the appearance's folder. | Hudini's appearances now name a game's fonts, and its demo's does. Depot's reader checks only where they sit and their names; Hudini checks the rest when drawing. |
| 2026-11-27 | Depot's window draws with the Venture Design Language's color and type roles, defined for light and dark in `App.axaml`, and a test checks every role is defined, reads on every surface, and agrees with Fluent's palette. | The Design Language asks an app to draw with roles, not scattered colors, so its look can change in one place. It's the first step of bringing Depot in line with it, before the title bar and menus. |
| 2026-11-27 | The title bar is the toolbar, with the document's name centred and Windows-style window buttons, using Roundhouse's rule for when it can be the title bar and its code, copied rather than shared. | The Design Language merges the toolbar into the title bar. Windows-style buttons, as Sims1Pkg has, since Depot targets Hudini's games, not VentureOS. .NET has no package as light as a Swift one, so the code is copied until sharing it is worth a package. |
| 2026-11-27 | Depot's commands are in menus, File, Edit, Insert, Arrange, View, and Help, shown in the desktop's global menu bar where there is one and behind ☰ where there isn't, from one list, as Roundhouse does. Open and Save leave the title bar; Undo, Redo, Add, the look, and the appearance stay, since they're used most or show what's in use. | The Design Language asks for the standard menus. A ☰ button keeps the title bar uncluttered. On X11, Avalonia now draws the frame where the bar is the title bar, so the window manager's own buttons don't show beside Depot's. |
| 2026-11-27 | Depot's words are in a CST table, `src/Depot/uitext/english.dir/_100_depot.cst`, read beside the app through CSTNet, with `TextKeys` naming every key and `{local:Words …}` for XAML. English only. Programmer errors and the text Depot writes into documents stay in code. | The Design Language keeps words in a table so a label changes without a rebuild, as Sims1Pkg does. A language layer, as Sims1Pkg's, is a few lines once there's a translation to lay over it. |
| 2026-11-27 | `docs/hig.md` is gone. Depot follows the [Venture Design Language](https://github.com/tonytins/VentureOS/tree/main/docs/design-language) directly; where its look differs, `App.axaml` says why beside the value, and AGENTS.md has the rules. | The page was left over from the spin-off, written against the VentureOS HIG before it became the Design Language. A second copy of the look's values drifted from `App.axaml`; the values and their reasons now live in one place. |
| 2026-11-27 | Tests check Depot against the words table by key, never by copying its words, and don't re-test CSTNet. An entry no key names is a warning, not a failure. | The table is there so words and translations change without touching code; tests that pinned the English failed whenever a label was reworded. CSTNet is tested on its own. A word may land in the table before the code that uses it. |
| 2026-12-02 | Depot reads `<Grid>` and `<Item>` as Hudini does, ahead of the spec's Hudini section, which still says Hudini refuses them. A grid is drawn and selected whole on the canvas, but the library doesn't add one yet. | Hudini reads grids since 2026-11-26, and a document Hudini reads shouldn't be refused by its designer. The spec's Hudini section needs to catch up; until it does, `HudiniSubset` says where Depot follows Hudini instead. A new grid is nothing without its items, so adding one waits for the designer to edit items. |
| 2026-12-02 | depot-render follows Hudini's and raylib-swift's main branches onto macOS 15 and the main actor: `FrameMap` and showing a tab or pane run on the main actor, and so do its tests. | raylib-swift guards its log handler with a `Mutex`, which needs macOS 15, and puts raylib's functions on the main actor, as Hudini's views now are. depot-render already ran its drawing on the main thread, so only the annotations changed. |
| 2026-12-03 | The window is laid out as Roundhouse's: the outline at the left, the canvas in the middle over tabs of the text and the log, and the inspector at the right. | The canvas is what's designed, so it gets the middle and the most room; the text stays a click away under it, where Roundhouse keeps it, so the two apps read alike. |
| 2026-12-03 | The Log tab shows, through NLog, what depot-render says on standard error and what Hudini left out of each picture, each note once, when it appears. Each window has its own log, kept in memory, of the newest 2000 lines. | The status bar shows only the latest picture's notes, and depot-render's standard error was only seen when it failed. NLog as Roundhouse uses it. A note at every redraw would bury the rest while typing. No log files, since nothing yet needs one after Depot closes. |
| 2026-12-03 | On macOS, the bar keeps 70 points clear for the window's buttons, and gives the window an empty compact `NSToolbar` through the Objective-C runtime, so macOS centres the buttons in a title bar the bar then matches. | Avalonia 12 reports no width for macOS's buttons, so the bar's items sat under them, and leaves them at the top of a taller title bar with no setting to move them. Avalonia 11 added such a toolbar itself. If adding it fails, the bar keeps its 42 points, clear of the buttons. |
| 2026-12-03 | Depot starts untitled when no document is named, and File ▸ New makes an untitled window, from Roundhouse's blank template, or a 1024×160 bottom panel. Save on an untitled document is Save As, which adds `.uix` to a bare name and replaces an existing file once the system dialog has asked. `.uis` files are never a Save As target. | Depot could only edit files that already existed, and stood in for a new one with a bundled `blank.uix`. Panels get their own command because Hudini draws them, unlike Roundhouse. The system dialog already asks before replacing a file, so Depot doesn't ask twice. |
| 2026-12-03 | On macOS, Save As offers no file-type filter. | macOS knows no type for `.uix`, so with a filter its save dialog added the extension again, saving `chat.uix.uix`. Without one it keeps the name as typed, and Depot adds `.uix` to a bare name. |
| 2026-12-04 | Grids are designed: the library adds one with three placeholder items, Insert ▸ Grid Item adds more, and a grid's items are selected on the canvas, arranged by Ctrl+] and Ctrl+[, duplicated, and deleted. depot-render reports each showing item's cell, from Hudini's `ItemGrid.cell(of:in:)`, as an optional `items` list on the grid's entry. Items aren't moved or resized. | A new grid with no items shows nothing to design, and an empty one stays valid for a game that fills it. Where an item is drawn is Hudini's to say, so its cell comes from Hudini, added there for Depot, rather than Depot redoing its layout. Items are known by their place, since they needn't have names. Hudini places items in rows, so their order is all there is to arrange. Supersedes the 2026-12-02 row's "the library doesn't add one yet". |
| 2026-12-10 | Depot follows Hudini's menus milestone (Ocelot): Depot's appearance reader accepts `<Theme>`, checking only its place, one per mode, and that `mode` is `light` or `dark`, and leaves its values to Hudini when depot-render draws. | Hudini's appearances can hold their look since then, and the PearOS and Opal demos' do, so Depot refused them. The reader already left the scroll bar's numbers and the fonts to Hudini, so the two can't disagree. |
| 2026-12-10 | Depot's looks, `depot` and `depot-light`, are an appearance kept in depot-render (`DepotLooks.swift`), applied to Hudini's `.standard`, rather than Hudini's `InterfaceTheme.depot` and `.depotLight`. Reverses the 2026-11-25 row on where the look lives. | The look is Depot's, and Hudini can now say one in an appearance, so Hudini needn't carry it. A test matched the two value for value before Hudini drops its copies. |
| 2026-12-10 | An appearance's `<Theme>`s apply over the chosen look on the canvas: the shared one, then the one for the look's mode, which is dark for `depot` and `standard` and light for `depot-light`. | The canvas shows what the game draws, and a game with an appearance draws in its colors. The look still picks light or dark, as a game's own setting would. |
| 2026-12-10 | Grids hold controls, as Hudini's do since b3da5c9: a control in a grid fills its cell, is selected like any other, isn't moved or resized, and shows no frame or pane in the inspector. A new grid starts with three placeholder buttons, and Insert ▸ Button in Grid adds one. depot-render drops `items`; a grid's controls are elements of their own. | Hudini replaced `<Item>` with controls, so items' cells, titles, and colors have nothing left to describe. Selecting from depot-render's frames still holds, since each control now has one. Supersedes the 2026-12-02 and 2026-12-04 rows. |
| 2026-12-10 | Documents are held to the spec Hudini keeps in `docs/SPEC.md`, not to a Hudini subset of VentureOS's spec, and `HudiniSubset` is folded into `UIScriptSchema`. What Depot doesn't design yet, menus and status items, opens as text only. | VentureOS is being archived, and its spec came back to Hudini trimmed to what Hudini reads, but for submenus, so the subset and the spec describe the same format. Supersedes the 2026-11-25 row on the Hudini subset. |
| 2026-12-10 | Packages are built with PupNet Deploy: an AppImage on Linux, and an installer and a zip on Windows, each with `depot-render` built for the same architecture, with Swift's runtime linked in, beside Depot. The version comes from GitInfo (`GitInfo.txt`, from 0.1.100). | Depot already looks for `depot-render` beside itself first, so a package needs no settings. A static Swift runtime means nothing else to install. PupNet has no macOS package, and Swift doesn't cross-build `depot-render`, so each architecture is packaged on its own. |
| 2026-12-31 | Depot follows guidelines of its own, `docs/hig.md`, rather than the Venture Design Language, whose roles stay in `App.axaml`. They hold behaviour, never colours or sizes. Supersedes the 2026-11-27 row on `docs/hig.md`. | VentureOS is being archived, and Rhodium's guidelines, which took over from its own, are written for Rhodium. The first `docs/hig.md` drifted by copying the look's values, so those stay in one place, held by `LookTests`. |
| 2026-12-31 | Hudini's spec is `docs/uiscript/UIX.md`, where it was `docs/SPEC.md`. Depot reads it as of Hudini `4287c86`, and refuses the nine elements added since until it catches up. | Hudini split its two formats into a page each. The roadmap has the catching up. |
| 2026-12-31 | Releases before 1.0 have no feature bands, so 0.1.1xx is followed by 0.2. | Bands split a 1.x release into parts, and 0.x releases are small enough without them. |
| 2026-12-31 | The new main window is the Workbench: the outline at the left, the canvas over the text in the middle, and the inspector at the right with the elements to add under it. A button hides the text. | Chosen from mockups. It keeps every part in sight, and the outline can show how deep stacks go. Someone who never reads the text can put it away. |
| 2026-12-31 | Each kind of element has a small picture, the same wherever it's shown, with its name beside it. The buttons that add them are flat, padded, and lightly textured. The rest of the window stays plain. | A depot is where the parts are kept, and a designer for games can have some character. Keeping it to the parts leaves the canvas and the words clear. |
| 2026-12-31 | The canvas can be zoomed, and a shell without a style can be shown on dark or light. | A shell is as large as a screen, and what's behind it is the game, which Depot doesn't have. |
| 2026-12-31 | `depot-render` shows drawers and shells through Hudini's `WindowManager`, and a drawer's picture has its handle. | Only a manager lays one out, and drawing them itself would be an approximation. |
| 2026-12-31 | `depot-render` draws each document on black and on white, and works out what's clear from the difference. | raylib blends into a clear picture as if it were a screen, which left words thin over a shell, and let the canvas show through them on a window. raylib-swift doesn't have raylib's own setting for it. |
| 2026-12-31 | A request names what to `reveal` rather than how far each page is scrolled. | Hudini scrolls to something by name, and doesn't let its host set how far. |
| 2026-12-31 | The reader follows Hudini `a16839a`, and reads all of it but menus. Each thing says what it's in: the nearest tab, pane, form, page, stack, and grid. | Who places something decides which attributes it can have, and the inspector and the designer have to agree with the reader on that. Working it out once, while reading, keeps them from disagreeing. |
| 2026-12-31 | Something new goes in what's selected, or beside it, rather than always directly in the document. "Button in Grid" is gone, since adding a button with a grid selected does it. A new stack, page, or form is empty. | One rule for grids, stacks, forms, pages, tabs, and panes. A window made of stacks would otherwise need everything moved in after it's added. |
| 2026-12-31 | Move In and Move Out put something in what's beside it, and take it out, for stacks, grids, forms, pages, tabs, and panes alike. What leaves a stack keeps the place it was drawn at. | Two commands work from the keyboard and need no list to choose from. Dragging into a stack comes with the new window. |
| 2026-12-31 | A drag changes the edge or centre offset where there is one, and the position with it. | Hudini places it by the offset, so changing only the position did nothing. The position is for readers from before offsets. |
| 2026-12-31 | Renaming something in the inspector renames what refers to it in the document, and a copy of a stack or form refers to its own contents. | Hudini refuses a name nothing has, so a stack with a box around it couldn't be renamed. |
| 2026-12-31 | The text and the log are shown with two buttons in the bar under the canvas, not in tabs. The looks are in the appearance's menu. | Tabs can't both be away, and the canvas needs the room. A look and an appearance answer the same question, which is how the canvas is drawn. |
| 2026-12-31 | The tray has fifteen elements. The rest, `<FormattedText>`, `<Region>`, `<Form>`, `<ToolbarItem>`, and `<TitleField>`, are only in the Insert menu. | Three columns of what's used most fit without scrolling, and those five are added once in a document, if at all. |
| 2026-12-31 | Something free dragged over a stack goes in it, unless it was over that stack to begin with. | It's how a window made of stacks is put together. Something laid over a stack on purpose can still be moved about. |
| 2026-12-31 | Without a document, Depot starts with a welcome window, rather than untitled. The documents opened lately are kept in a JSON file with the appearance each was read with. Supersedes how Depot starts in the 2026-12-03 row. | Most of the time someone comes back to a document they had open. A game's window often can't be read without its appearance, so opening one alone would only give an error. Losing the list loses no work, so one that can't be read is started again. |
| 2026-12-31 | Depot is to make whole games, as long as they're all interface: a folder with `game.xml`, documents, scripts in Lua, and art. Reverses the non-goal of running a game's logic. | Dress Up Zack needed only something to happen when an arrow is pressed. Hudini and Nightwing are ready for that. Rooms, sprites, and collision would need an engine that Hudini isn't meant to be. |
| 2026-12-31 | The Swift side is three packages, as CityLimits' are: `depot-core`, which `depot-render` and `depot-player` both use. A test holds them to the same Hudini and raylib-swift. | What's designed is what plays, since one core opens both. Each package pins its own Hudini, and two that differ would draw differently without a word, so that's checked. |
| 2026-12-31 | Playing is a program of its own, not a part of Depot or of `depot-render`. | A script that goes wrong can't take someone's unsaved work with it, and the canvas never runs a game's code. |
| 2026-12-31 | Depot is under the MPL 2.0, where it was under the GPL 3.0. The Swift packages are under the BSD 3-Clause License. | A game is shipped with the player in it, and shouldn't have to take on Depot's licence. The player uses the core, so that goes with it. |
| 2026-12-31 | A game starts with a shell, in Hudini's standard look, light or dark, under its own appearance. | A shell takes the whole screen, and anything else needs something under it. The standard look is what a game gets when it doesn't choose one. |
| 2026-12-31 | Games are scripted in Lua, through Nightwing, with a script beside each document of the same name. | CityLimits is scripted that way already. Going by the name means nothing has to say which script goes with what. |
| 2026-12-31 | A game has one Lua, where each document's script has its own functions, and `memory` is shared. | Two documents both need an `on_press`. One shared table is enough for what a game knows, and it's the same one that's saved. |
| 2026-12-31 | What a script asks `game` for is done once its function has finished, and dropped if it failed. | A document that opened halfway through a function would run its own script inside the first one's. |
| 2026-12-31 | A script that fails is reported, and the game goes on. | Someone playing can still use the rest, and close it. Someone making it sees the file and line. |
| 2026-12-31 | A script naming something its document doesn't have is an error. | Hudini does nothing for a name it doesn't know, which would hide a typing mistake. |
| 2026-12-31 | Several documents can be open in one window, each in a tab. Opening or starting one adds a tab, rather than taking the last one's place. Closing the window asks once about all of them. | A game is several documents, and going between two of them meant closing one. A lone document shows no tab, so it looks as it did. |
| 2026-12-31 | A script shares the pane under the canvas with the text and the log, and that pane can have the whole middle. It's in its document's tab, and is saved with it. | What a button does is written beside the button. The two are one thing to whoever makes them, so there's no telling which of two tabs is unsaved. |
| 2026-12-31 | Depot finds where a script answers a control by splitting it into words, not by reading Lua, and writes a place for one only when asked. | It has to find a function and a name in it, in a script that's often half typed. The player says what's wrong with a script. |
| 2026-12-31 | A game open in Depot decides the look and the appearance, from its `game.xml`, which Game Settings changes. | The canvas has to show what the game will. A look chosen for looking at would make it show something else. |
| 2026-12-31 | Play saves everything first, and a game that can't be saved isn't played. Otherwise, Depot saves only when it's asked. | The player reads the folder. Playing what was last saved, or a copy, would be a game that isn't the one on screen. |
| 2026-12-31 | Depot stops a game by closing its standard input, and by force after three seconds. | It works the same on every system, lets the game save what it remembers, and ends the game if Depot is gone. |
| 2026-12-31 | A new game is a folder that already plays, a lemonade stand kept in the source as a game of its own. It's written under a hidden name and moved into place once it's whole, and never into a folder that's there. | Something small that works shows how the parts fit: windows, pictures, a clock, scripts, and memory. Hudini's own tutorial makes the same stand in Swift, so the two can be read side by side. It's easier to change than an empty folder is to fill, and `depot-player`'s tests play the same one people get. A failure leaves nothing behind. |
| 2026-12-31 | A file another program has changed is taken in as an edit when there are no unsaved changes to it, and asked about when there are. Saving compares the file with what was opened, and refuses to replace anything else. | Games are worked on in several programs at once. Comparing text, not times, means a file that was only touched isn't asked about. As an edit, either choice can be undone. |
| 2026-12-31 | A script hears time go by through `on_tick`, in seconds since the last time, while its document is showing. One that fails isn't told again until its document is opened again. | A game where nothing happens until something's pressed is a form. Seconds play the same at any frame rate, and a mistake would otherwise be reported sixty times a second. |

## What's not there yet

- An appearance chosen for a document by itself isn't read again when another program changes it. A game's is.
- Renaming a control doesn't rename it in the script.
- Typing a new width or height for something held by its middle leaves its position as it was in the text. It's drawn in
  the right place, since Hudini goes by the offset, but a reader from before offsets would have it a little to one side.
- Two games with the same `id`, such as two made with the same name in different places, share what they remember.
- JPEG pictures aren't listed in a game, since raylib isn't built to read them.
- Text is drawn in raylib's default font, since a game loads its own and Depot doesn't know which.
- String references show their table and index; Depot doesn't read string tables yet.
- Toolbar items and the title field are selected from the outline. Hudini now reports where it draws them, and `depot-render`
  doesn't pass it on yet.
- A scrolling page on the canvas is scrolled by selecting something on it, not with the wheel. Hudini has no public way for
  a host to say how far a page is scrolled.
- Something dragged out of a stack onto the bare window stays in the stack. Move Out takes it out.
- Keyboard shortcuts use Ctrl, including on macOS.
- Corners on the canvas are drawn without antialiasing.
- Menus, which Hudini now reads, aren't designed yet, so a document with them opens as text only.
- Windows packages are set up but haven't been built, since `depot-render` hasn't been built on Windows. There's no
  macOS package, which PupNet doesn't make, and the packages' icon is a placeholder.
