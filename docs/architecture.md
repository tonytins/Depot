# Architecture

How Depot works now, and where things are. [The design](design.md) says why.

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

## `src/Depot`

The app, in C# with Avalonia, for Linux, macOS, and Windows.

| Where | Holds |
| --- | --- |
| `MainWindow` | The outline, the canvas over the text or the log, and the inspector over the elements to add, and what joins them. `MainWindow.Canvas` has the zoom, the backdrop, dragging, and the designer's commands, `MainWindow.Tabs` the documents open, `MainWindow.Game` the game they're in and its files, `MainWindow.Script` their scripts, `MainWindow.Scenes` the scenes they place, `MainWindow.Play` playing it, `MainWindow.Outside` what other programs change, and `MainWindow.Menus` the menus |
| `WelcomeWindow` | What Depot starts with when it isn't given a document. It says what was chosen, and `App` opens the main window with it |
| `Designer/` | `DesignMap`, where each element was drawn; `FrameDrag` and `FrameEdit`, moving and resizing; `DropPlace`, where something dragged would go; `CanvasOverlay`, what's drawn over the canvas; `DesignEdits`, adding, arranging, duplicating, deleting, and moving in and out of stacks, forms, and pages; `ScriptEdits`, where a script answers a control, over `LuaTokens`; `SceneEdits`, a placed scene's properties, and what a scene offers as one; `ShownParts`, which tab and pane is showing; `PageScroll`, how far each page is scrolled; `LineMark`, which marks the selection's line in the text; and `InspectorPanel` |
| `Parts/` | `PartPicture`, the picture of each kind of element; `AddTray`, the tiles that add them, and `Grain`, their texture; `OutlineRow`; and `FileRow`, a row of a game's files |
| `Rendering/` | The conversation with `depot-render`: `RendererLocation` finds it, as `ProgramLocation` finds either Swift program; `Renderer` keeps it running, `RenderSession` asks and answers, `RenderProtocol` has the messages, and `PreviewQueue` drops pictures nobody needs |
| `Playing/` | Playing a game with `depot-player`: `PlayerLocation` finds it, `GamePlayer` runs it and passes on what it says, and `ScriptMistake` reads which line went wrong |
| `Documents/` | `DocumentFile`, which opens and saves; `OpenDocument`, a document in a tab, or a script by itself, with its undo, its selection, its picture, and its script; `GameFile`, a `game.xml`, read by the same rules as `depot-core`'s `Game`; `GameFiles`, what's in a game's folder; `SceneFiles`, the scenes documents place, and what each lets be changed; `NewGame`, which makes one from the copy in `Starter/`; `BlankDocument`, what a new window, panel, drawer, shell, or scene starts from, and `RecentDocuments`, the list of those opened lately |
| `Logging/` | The log, through NLog, and `DrawNotes`, what Hudini left out of a picture |
| `Menus/` | One list of menus, shown in the desktop's global menu bar, or behind ☰ where there isn't one |
| `WindowTitleBar`, `TitleBarPanel`, `TitleBars`, `MacTitleBar` | The title bar, which is also the toolbar. `TitleBars` decides when it can be the window's own, and `MacTitleBar` centres macOS's buttons in it |
| `App.axaml` | The look: colours and sizes, by role, for light and dark |
| `Words`, `TextKeys`, `uitext/` | The words people read. `uitext/english.dir/_100_depot.cst` has them, and `TextKeys` names them. Built, they're in `uitext/english/` beside Depot |
| `GameDialog`, `NewGameDialog` | A game's settings, and what a new one is called and where it goes |
| `Starter/` | The game a new one starts as, which is a game itself, and is built into Depot |
| `ChangedDialog`, `UnsavedDialog`, `OpenDialog`, `StartupArguments`, `Program` | Asking about changes made here and by another program, unsaved changes, and which document to open, the command line, and starting |

## `src/Depot.Interface`

Reads and edits UIScript. It began as a copy of VentureOS's `Venture.OS.Interface`, and refers to nothing but .NET and
CSTNet.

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

## Packages

`deploy/package.sh` publishes Depot with .NET inside, builds `depot-render` and `depot-player` beside it, adds everyone's licences, and
has Velopack make one package of it. `VelopackApp` runs before anything else in `Program`, since the Windows installer starts
Depot to finish setting up.

## The Swift packages

`depot-core` is over Hudini and raylib-swift. `depot-render` and `depot-player` are over it, and add swift-argument-parser.
`depot-player` also has Nightwing, for Lua. They know nothing of each other.

| Where | Holds |
| --- | --- |
| `depot-core` | `InterfaceDocument`, a document read with its appearance and the scenes it places; `SceneFolder`, which finds those, and only in the game's folder; `WrittenElement`, what's in what in a document, for what Hudini doesn't say of scenes; `Assets`, its pictures and fonts, and the view made with them; `Look`, light or dark and an appearance over the game's; `Game`, a [`game.xml`](../book/src/reference/game-xml.md); and how much room a frame needs around its view |
| `depot-player` | `Opening`, a game's first document and the window it needs; `Player`, the window and its loop; `Session`, the game being played, which needs no window; `Screen`, one document and what a script can do to it, with `Screen+Properties` for the scenes in it; `GameScript`, the scripts' Lua, and the ones they share; `GameData`, the data files they read; `ScriptEvent`, what they're told; `GameMemory`, what's kept between plays; and the command line |

### `depot-render`

| Where | Holds |
| --- | --- |
| `Sources/DepotRender` | `RenderRequest`, what to draw; `Stage`, which sets a document up as a game shows it; `Renderer`, which draws that in a hidden window; `FrameMap`, where everything went; `ExampleRows`, the rows a scene that repeats is drawn with; and `DepotLooks`, Depot's two looks |
| `Sources/depot-render` | The command line, and `--serve` |

All three follow Hudini's `main` branch, each pinned in its own `Package.resolved`. A test in `depot-core` holds them to
the same Hudini and raylib-swift.

## Tests

| Where | Covers |
| --- | --- |
| `tests/Depot.Interface.Tests` | The reader, the schema, and edits to the text |
| `tests/Depot.Tests` | The app, with its window off screen, through `Avalonia.Headless` |
| `depot-core/Tests` | Game files, finding scenes, and that the packages pin the same Hudini |
| `depot-render/Tests` | Requests, looks, and frame maps |
| `depot-player/Tests` | What a game starts with, the size of its window, and games played without one: scripts, their mistakes, the code and data they share, memory, the game new ones start as, Dress Up Zack, and Distro Tycoon's rules and windows |
| `tests/Fixtures` | Hudini's example documents, which every suite reads |
| `examples` | Depot's own examples. `Depot.Interface.Tests` and the tests of `depot-render` and `depot-player` check they're whole |
