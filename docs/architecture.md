# Architecture

How Depot works now, and where things are. [The designs](design/README.md) say why.

## Depot and `depot-render`

```
┌──────────────── Depot (C#, Avalonia) ────────────────┐        ┌──── depot-render (Swift) ────┐
│ text editor ─┐                                       │  JSON  │                              │
│              ├─ UIDocument (Depot.Interface) ────────┼──────▶ │ Hudini reads and draws it    │
│ designer ────┘   held to the spec                    │ line in│ in a hidden raylib window    │
│   DesignMap ◀── frame map ◀──────────────────────────┼─────── │ PNG + frame map              │
│   canvas    ◀── PNG                                  │line out│                              │
└──────────────────────────────────────────────────────┘        └──────────────────────────────┘
```

Depot is the app, and `depot-render` draws for it. Depot keeps `depot-render` running with `--serve`, sends it the text on
each pause in typing, and gets back a picture and a frame map, which says where Hudini placed each control.
[Its reference](../book/src/reference/depot-render.md) has the protocol.

The frame map matters as much as the picture. It's matched to the document's elements by name, so the selection lines up
with what's drawn.

Drawing takes a moment, so nothing waits for it. During a drag, the selection follows the pointer and the picture catches
up. The text changes once, when the drag ends. While typing, only the newest text waits to be drawn.

## How a change happens

1. The designer asks `DesignEdits` or `FrameEdit` for a change, or someone types.
2. `UIDocument` makes a designer's change in the text, leaving everything else as it was written.
3. The result is read as Hudini would read it. A designer's change that Hudini would refuse isn't made, and the status bar
   says why. Typing isn't held back.
4. The new text goes in the editor, as one step of undo.
5. The outline and inspector are read from the text, and the canvas is drawn again.

## Depot, the app

`src/Depot` is in C# with Avalonia, for Linux, macOS, and Windows.

### The windows

`MainWindow` is the outline, the canvas over the text or the log, the inspector over the elements to add, and what joins them.
It's split by what each part looks after:

| File | Looks after |
| --- | --- |
| `MainWindow.Canvas` | The zoom, the backdrop, dragging, and the designer's commands |
| `MainWindow.Tabs` | The documents that are open |
| `MainWindow.Game` | The game they're in, and its files |
| `MainWindow.Script` | Their scripts |
| `MainWindow.Scenes` | The scenes they place |
| `MainWindow.Play` | Playing the game |
| `MainWindow.Outside` | What other programs change |
| `MainWindow.Menus` | The menus |

The rest of the app's own folder:

| Where | Holds |
| --- | --- |
| `Program`, `StartupArguments` | Starting, and the command line |
| `WelcomeWindow` | What Depot starts with when it isn't given a document. It says what was chosen, and `App` opens the main window with it |
| `NewGameDialog` | What a new game is called, where it goes, and what it starts from |
| `OpenDialog`, `UnsavedDialog`, `ChangedDialog` | Choosing a document, and asking about changes made here or by another program |
| `WindowTitleBar`, `TitleBarPanel` | The title bar, which is also the toolbar |
| `TitleBars`, `MacTitleBar` | When it can be the window's own title bar, and centring macOS's buttons in it |
| `App.axaml` | The look: colours and sizes, by role, for light and dark |
| `Words`, `TextKeys`, `uitext/` | The words people read, in `uitext/english.dir/_100_depot.cst`, and a name for each. Built, they're in `uitext/english/` beside Depot |
| `Starter/` | The lemonade stand a new game can start as, which is built into Depot |

### `Designer/`

Changes made on the canvas and in the inspector.

| Type | What it does |
| --- | --- |
| `DesignMap` | Knows where each element was drawn |
| `DesignEdits` | Adds, arranges, duplicates, and deletes, and moves things in and out of stacks, forms, and pages |
| `FrameDrag`, `FrameEdit` | Work out a drag, and write the move or the new size |
| `DropPlace` | Says where something dragged would go |
| `CanvasOverlay` | Draws what's over the canvas, such as the selection |
| `InspectorPanel` | Shows and changes the selection's attributes |
| `SceneEdits` | Changes a placed scene's properties, and what a scene offers as one |
| `ScriptEdits`, `LuaTokens` | Find where a script answers a control, and add a place for it to |
| `ShownParts`, `PageScroll` | Keep which tab and pane is showing, and how far each page is scrolled |
| `LineMark` | Marks the selection's line in the text |

### `Documents/`

What's opened, saved, and kept.

| Type | What it does |
| --- | --- |
| `DocumentFile` | Opens and saves |
| `OpenDocument` | Is what a tab holds: a document with its script, undo, selection, and picture, or a script by itself |
| `GameFile` | A game that can be played, read from its `game.xml` |
| `GameText` | What a `game.xml`'s text says, right or wrong, and changing it in place. It has the same rules as `depot-core`'s `Game` |
| `GameFiles` | Lists what's in a game's folder |
| `SceneFiles` | Finds the scenes documents place, and what each lets be changed |
| `NewGame` | Makes a game, from the copy in `Starter/` or with an empty screen |
| `BlankDocument` | Has what a new window, panel, drawer, shell, or scene starts from |
| `RecentDocuments` | Keeps the list of those opened lately |

### The other folders

| Where | Holds |
| --- | --- |
| `Rendering/` | The conversation with `depot-render`. `RendererLocation` finds it, `Renderer` keeps it running, `RenderSession` asks and answers, `RenderProtocol` has the messages, and `PreviewQueue` drops pictures nobody needs |
| `Playing/` | Playing a game with `depot-player`. `PlayerLocation` finds it, `GamePlayer` runs it and passes on what it says, and `ScriptMistake` reads which line went wrong |
| `Parts/` | The picture of each kind of element, the tiles that add them, and the rows of the outline and the files |
| `Logging/` | The log, through NLog, and what Hudini left out of a picture |
| `Menus/` | One list of menus, shown in the desktop's global menu bar, or behind ☰ where there isn't one |

## Depot.Interface, the reader

`src/Depot.Interface` reads and edits UIScript. It refers to nothing but .NET and CSTNet.

| Where | Holds |
| --- | --- |
| `UIScript` | The reader, which reads a whole document or says what's wrong with it, and where |
| `UIScriptLayout` | What holds other things: stacks, boxes, scrolling pages, forms, and the place each thing is in |
| `UIScriptScenes` | Scenes, where they're placed, and their properties. It doesn't read the scenes a document places, which Hudini checks as it draws |
| `UIDocument` | A document's exact text, and changes made in place |
| `UIScriptSchema` | The elements and attributes the inspector offers, and what Depot doesn't design yet |
| `HudiniAppearance` | The names of an appearance's images and styles, which a document can use. Hudini checks the rest |
| `Xml/` | Reading and editing the XML underneath |
| `Strings/` | References to string tables |

## The Swift packages

`depot-core` is over Hudini and raylib-swift. `depot-render`, `depot-player`, and `depot-export` are over it, and add swift-argument-parser.
`depot-player` also has Nightwing, for Lua, and ZIPFoundation, for packed games. They know nothing of each other.

They all follow Hudini's `main` branch, each pinned in its own `Package.resolved`. A test in `depot-core` holds them to
the same Hudini and raylib-swift.

### `depot-core`

| Type | What it does |
| --- | --- |
| `Game` | Reads a [`game.xml`](../book/src/reference/game-xml.md) |
| `GameFiles` | Reads every file a game or a document is made of |
| `InterfaceDocument` | Reads a document with its appearance and the scenes it places |
| `SceneFolder` | Finds those scenes, and only in the game's folder |
| `WrittenElement` | Says what's in what in a document, for what Hudini doesn't say of scenes |
| `Assets` | Has its pictures and fonts, and the view made with them |
| `Look` | Is light or dark, and an appearance over the game's |

It also says how much room a frame needs around its view.

### `depot-render`

| Type | What it does |
| --- | --- |
| `RenderRequest` | Says what to draw |
| `Stage` | Sets a document up as a game shows it |
| `Renderer` | Draws that in a hidden window |
| `FrameMap` | Says where everything went |
| `ExampleRows` | Has the rows a scene that repeats is drawn with |
| `DepotLooks` | Has Depot's two looks |

The command line and `--serve` are in `DepotRender.swift`.

### `depot-player`

| Type | What it does |
| --- | --- |
| `PackedGame` | Finds the game that's packed in with the player, and reads it |
| `Opening` | Finds a game's first document, and the window it needs |
| `Player` | Runs the window and its loop |
| `Session` | Is the game being played, and needs no window |
| `Screen` | Is one document, and what a script can do to it. `Screen+Properties` has the scenes in it |
| `GameScript` | Runs the scripts' Lua, and the ones they share |
| `ScriptEvent` | Is what scripts are told |
| `GameData`, `GameMemory` | Read data files, and keep what's remembered between plays |

The command line is in `DepotPlayer.swift`.

### `depot-export`

It makes a game into a program of its own: a copy of `depot-player`, with the game packed in.
[Its reference](../book/src/reference/depot-export.md) has the rest. It adds ZIPFoundation too.

| Type | What it does |
| --- | --- |
| `GameContents` | Finds the files an exported game has, and what's left out |
| `GameCheck` | Reads the game as it'll be once it's packed, and says what's wrong |
| `PlayerProgram` | Is the player that goes in, and says which system it's for |
| `PackedFiles` | Writes the zip |
| `Export` | Makes the app or folder, and puts it in place |
| `MacIcon` | Makes a Mac app's icon from a game's PNG, with macOS's ImageIO |

`Licences.txt` is built into the program.

The command line is in `DepotExport.swift`.

## Packages

`deploy/package.sh` publishes Depot with .NET inside, builds `depot-render` and `depot-player` beside it, adds everyone's
licences, and has Velopack make one package of it. `VelopackApp` runs before anything else in `Program`, since the Windows
installer starts Depot to finish setting up. [Its page](../deploy/README.md) says how to make one.

## The book

`book/` is [the guide](../book/src/index.md) for people using Depot, made with mdBook. `book/check-links.py` checks the links in
the built one. On GitHub, a workflow does both for every change, and publishes what's on `main`.

## Tests

| Where | Covers |
| --- | --- |
| `tests/Depot.Interface.Tests` | The reader, the schema, and edits to the text |
| `tests/Depot.Tests` | The app, with its window off screen, through `Avalonia.Headless` |
| `depot-core/Tests` | Game files, finding scenes, and that the packages pin the same Hudini |
| `depot-export/Tests` | What an exported game has in it, how it's made and replaced, and what's checked first |
| `depot-render/Tests` | Requests, looks, and frame maps |
| `depot-player/Tests` | What a game starts with, the size of its window, and games played without one: packed games, scripts, their mistakes, the code and data they share, memory, the game new ones start as, Dress Up Zack, and Distro Tycoon's rules and windows |
| `tests/Fixtures` | Hudini's example documents, which every suite reads |
| `examples` | Depot's own examples. `Depot.Interface.Tests` and the tests of `depot-render` and `depot-player` check they're whole |
