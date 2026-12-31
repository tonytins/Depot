---
name: hudini
description: Patterns, APIs, and UIX rules for Hudini, the Swift interface library for raylib-swift games, covering package setup, main-actor isolation, UIScript .uix documents and validation, UIView controls and events, WindowFrame, WindowManager windows, modals, sheets, shells, drawers, menus, forms, InterfaceTheme and Appearance, InterfaceScale, snapshots, and legacy .uis conversion. Use whenever Swift code imports Hudini or builds game UI with UIScript, or when fixing errors like "UIScriptError", "unsupportedSubmenu", "unknownElement", "used before initialization", "main actor-isolated", missing images or strings, windows under a taskbar, or a click passing through a window into the game, even if nobody names Hudini.
---

# Hudini

[Hudini](https://github.com/tonytins/Hudini) is a Swift interface library for games built
with [raylib-swift](https://github.com/tonytins/raylib-swift). Screens are normally
described in UIScript Extended (`.uix`) XML, which Hudini validates into a model, and
drawn by `UIView` inside a `WindowFrame` or a `WindowManager`. The host owns game data,
actions, images, fonts, and textures.

The UIX format is a draft that changes on `main`; the authoritative source is
`docs/uiscript/UIX.md` in the repository. Detailed API and UIX notes are in
[references/uix-and-api.md](references/uix-and-api.md). For raylib itself, use the
`raylib-swift` skill alongside this one.

## Check the version first

- Requirements: Swift 6.3 or newer, macOS 15 or newer on a Mac (raylib-swift's floor),
  and `raylib-swift`.
- The package tracks `main`; there are no tagged releases yet. Read
  `Package.resolved` and the checkout in `.build/checkouts/Hudini/` before relying on a
  detail.
- Building raylib-swift needs its platform's native development libraries. On Ubuntu:
  `libx11-dev libxrandr-dev libxinerama-dev libxcursor-dev libxi-dev libxext-dev
  libgl1-mesa-dev`. Running anything that reads UIScript on Linux also needs
  `libxml2.so.2` (FoundationXML links it at runtime).
- Read `docs/uiscript/UIX.md` and `docs/UISCRIPT.md` before editing a `.uix` or `.uis`
  file; the rules are stricter than they look.
- `UIScriptView` is a deprecated alias for `UIView`. If a file also imports UIKit, write
  `Hudini.UIView`.

## Package setup

```swift
// swift-tools-version: 6.3
import PackageDescription

let package = Package(
    name: "Game",
    platforms: [.macOS(.v15)],
    dependencies: [
        .package(url: "https://github.com/tonytins/Hudini.git", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
    ],
    targets: [
        .executableTarget(
            name: "Game",
            dependencies: [
                .product(name: "Hudini", package: "hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
            ],
            // Puts the game's own code on the main actor, where raylib and Hudini draw.
            swiftSettings: [.defaultIsolation(MainActor.self)]
        ),
    ]
)
```

- Drawing and input types (`UIView`, `WindowFrame`, `WindowManager`, `InterfaceScale`
  and friends) are `@MainActor`. Setting the target's default isolation is the
  simplest way to satisfy that. Without it, mark your own drawing and input code
  `@MainActor`, not just the types. `UIScript`, `Appearance`, and `InterfaceTheme` are
  `Sendable` values that can be built off the main actor.
- **Anti-pattern:** calling Hudini drawing or input APIs from a `Task.detached` or
  background queue to avoid frame hitches. Build documents, themes, and appearances in
  the background, then hand them to the main actor.

## Startup and frame loop

```swift
import Foundation
import Hudini
import Raylib

SetConfigFlags(.msaa4xHint) // before InitWindow
InitWindow(640, 400, "Game")
SetExitKey(.null)           // Escape belongs to the UI, not raylib
SetTargetFPS(60)

let document = """
<UIScript version="1">
  <Window width="260" height="130"/>
  <Text name="name" x="16" y="14" width="228" height="18" text="Player name"/>
  <Form name="player" submit="save" default="save">
    <TextField name="playerName" x="16" y="42" width="228" height="30"
               placeholder="Your name" maximumLength="24"/>
    <Button name="save" x="144" y="88" width="100" height="30" text="Save"/>
  </Form>
</UIScript>
"""

let script = try UIScript(data: Data(document.utf8))
let view = UIView(script: script)
let window = WindowFrame(view: view, title: "New Player")
let windows = WindowManager()
windows.open(window, at: Vector2(x: 40, y: 40)) { event in
    switch event {
    case let .view(.submittedForm(form: "player", texts: texts)):
        print("Hello, \(texts["playerName"] ?? "")")
    case .closeRequested:
        windows.close(window)
    default:
        break
    }
}
view.focus(named: "playerName")

while !WindowShouldClose() {
    let pointer = GetMousePosition()
    let isOverInterface = windows.contains(pointer)
    windows.update()

    // Game world gets what the interface left.
    if IsMouseButtonPressed(.left), !isOverInterface, !windows.hasModal, !windows.tookInput {
        // handle world click
    }

    BeginDrawing()
    ClearBackground(Color(r: 18, g: 22, b: 27, a: 255))
    windows.draw()
    windows.drawTooltip()
    EndDrawing()
}

CloseWindow()
```

Ordering rules that matter:

- Call `SetConfigFlags(...)` and `InitWindow` before loading fonts or images, or creating
  a `UIView` that does (through `loadImage`/`loadFont`), and before measuring text such
  as `fittingHeight`. `SetExitKey(.null)` after `InitWindow` if the UI uses Escape.
  `SetTargetFPS` is conventional.
- The host owns textures and fonts and must unload them before `CloseWindow`.
  `UIView` loads each image/font once during creation, so keep them cached and shared.
- `WindowManager.contains(pointer)` must be checked **before** `windows.update()` to
  decide whether the world receives a click. `tookInput` and `hasModal` are for after
  update. `isOverInterface` is not a substitute for `hasModal`; modal windows block the
  game even when the pointer is elsewhere.
- Share keys with the game carefully. Read `frontWindow?.view?.focusedControl` before
  updating to know whether a field has the keyboard (it covers typing). After updating,
  check `!windows.tookInput && !windows.hasModal` before acting on keys like Space or
  Escape. Call `SetExitKey(.null)` or Escape quits the game.
- Draw the game world first, then the interface on top: `windows.draw()` draws the
  shell, drawer, windows back to front, dimming for modal windows, and open popups and
  shell menus. Call `windows.drawTooltip()` last so nothing covers tooltips.
- Drawing a single `WindowFrame` yourself: `let bounds = window.place(at: ...)`,
  `window.updateWindow(in: bounds)` for events, `window.draw(in: bounds)`, then
  `window.drawPopup(in: bounds)` if needed, then `window.drawTooltip(in: bounds)` last.
  Avoid mixing a frame into a manager that didn't open it.

## UIScript documents

- A document is UTF-8, well-formed XML with root `<UIScript version="1">`. No `DOCTYPE`.
  Every element is a direct child of the root (or of a container that allows children);
  no element holds text, so text goes in attributes and the five standard XML entities
  work.
- Exactly one root chooses the interface kind: `Window`, `Panel`, `Drawer`, `Shell`, or
  `StatusItem`. They are mutually exclusive; e.g. `Window` plus `Panel` is
  `conflictingElements`.
- Names must be unique among controls, visuals, title bar elements, menus and items,
  panes, tabs, forms, scrolling pages, and stacks. Resources have their own namespaces;
  a control and an image may share a name.
- Validation is all-or-nothing and throws `UIScriptError` with a line number when it
  relates to an element. The error can't name the file; wrap it with the file path when
  logging.
- Unknown elements, unknown `requires` features, and newer `version`s refuse the
  document. Unknown attributes are ignored and listed in `UIScript.ignoredAttributes`;
  **log these while developing**, because a misspelled attribute silently does nothing.
- Hudini reads all of version 1 except submenus, which it refuses with
  `unsupportedSubmenu(menu:line:)`. Retired `requires` names (`menus`, `sidebar`,
  `shelf`, `panes`) are accepted.
- **Anti-pattern:** fixing a document by guessing attribute names or nesting. Check
  `UIX.md` and the error case; most structural mistakes (`unknownElement`,
  `unexpectedNesting`, `invalidChild`, `missingAttribute`, `unknownReference`, ...) have
  a specific case with the owning element and line.

### Controls, forms, and layout rules

- Every control has a unique `name`. Common optional attributes: position/size (`x`,
  `y`, `width`, `height`, or edge/center offsets), `style`, `tooltip`, `pane`,
  `legacyID`.
- Text comes from `text="literal"` or `string="resourceName"` (placeholders use
  `placeholder` / `placeholderString`). `image` names an `<Image>` resource for a button
  or checkbox. `overflow` is `wrap`/`shorten` on text and formatted text, only `shorten`
  on a button. `alignment` is `left`/`center`/`right`.
- Controls: `Text`, `FormattedText`, `Button`, `Checkbox`, `Popup`, `TextField`,
  `TextArea`, `List`, `ProgressBar`, `Slider`, `Region`, `Grid`.
- **Forms** tie fields, lists, and a `submit` button into one event:
  - `submit` must name a button in the form. `default` and `cancel` must also name
    buttons in the form and map Enter and Escape to them.
  - Forms inside `Panel`, `Drawer`, or a non-modal `Shell` must not use `default` or
    `cancel`: those surfaces are always present or not exclusive, so they would steal
    Enter/Escape from the game.
  - `submittedForm(form:texts:)` carries the text of every text field and text area in
    the form by name, including empty ones, and secure fields carry their real text. In
    the handler validate input, set a message with `view.setText(_:named:)`, and refocus
    or disable as needed. `setText` and other setters emit no events.
- **Stacks** lay out rows/columns from their content. A stack needs a width (its own
  `width` or left+right offsets); contents must not set positions or edge/center offsets;
  nested stacks are limited by `Stack.maximumDepth`. Boxes can wrap a stack with
  `around="stackName"`; the box must be on the same scrolling page.
- **Grids** place controls in fixed-size cells and don't scroll. Grid children must not
  set position/size/offsets, and the grid must fit every control: excess is
  `gridOverflow(grid:holds:fits:)`.
- **Scrolling pages** cannot nest, and items on them cannot use `edgeOffsetBottom` or
  `centerOffsetY` (the page has no bottom or middle of its own).
- **Tabs, panes, and sidebar** are strict: panes need a sidebar to switch them, a pane
  must choose one declaration form, forms/stacks don't take `pane`, and a tab must be
  named by exactly one toolbar item. Controls inside tabs/panes/stacks can't also name
  a `pane`.
- **Root-specific limits:** `Panel` has no title bar and is placed by the host along
  `panelEdge`; don't wrap it in a `WindowFrame`. `Drawer` has no title bar and slides in
  from a screen side. `Shell` spans the screen and takes no title field. `StatusItem`
  holds nothing else and needs a `title` or `image`.

## UIView

- Create a `UIView` once per screen and keep it. `UIView(script:theme:resolveString:loadImage:loadFont:)`
  resolves strings, images, and fonts during creation. Any it can't resolve appears in
  `missingStrings`, `missingImages`, or `missingFonts`; missing strings draw as
  `table#index`, missing images as a red outline.
- `resolveString` is where a TSO-era host can call SwiftCST's `UIText.textIfPresent`.
  The `theme` must be shared consistently with the frame so colors and fonts match.
- `update(at:)` returns `[UIView.Event]` when used standalone; `WindowFrame.updateWindow(in:)`
  wraps them as `.view(event)`. Events: `pressed(control:)`,
  `toggled(control:isOn:)`, `submitted(control:text:)` (field Enter or selectable-list
  double-click outside a form), `submittedForm(form:texts:)`,
  `changed(control:value:)` (slider moved), `committed(control:value:)` (slider
  released or moved by key), and `selected(control:index:item:)` (selectable list,
  sidebar pane, or popup row).
- **Anti-pattern:** treating a checkbox toggle as already final if the host may refuse
  it. The control already shows the new state; put it back with
  `setSelected(_:named:)` if the host rejects the change.
- Look up controls once at setup and keep references: `list(named:)`,
  `textField(named:)`, `textArea(named:)`, `rows(named:)`/`setRows(_:named:)`,
  `setText(_:named:)`/`text(named:)`, `setValue(_:named:)`/`value(named:)`,
  `setSelected`, `setDisabled`, `setHidden`, `setImage`. These programmatic setters do
  not emit events.
- `setStyle(_:named:)` swaps a control's named style and returns `false` for an
  unknown control or style. `setBounds(_:named:)` moves a control the document left to
  the host; `bounds(named:at:)` reports geometry. `setWindowSize(_:)` updates the size
  that edge offsets measure from; `windowSize` never goes below the document minimum.
- Keyboard and focus: `focus(named:)` gives a field the keyboard at open;
  `focusedControl` is the focused control name (read before update). `focusedSlider`,
  `focusedCheckbox`, `focusedPopup` narrow it to those controls; `clearFocus()` releases
  it. Tab/arrow keys work without code, but the keyboard is the game's until a control
  or a modal window holds it.
- Drawing a view directly: `view.draw(at: origin, drawRegion: { name, bounds in ... })`,
  then `view.drawPopup(at: origin)` and `view.drawTooltip(at: origin)` after every view.
  Draw regions in raylib calls or use the provided bounds; respect the scale (below).
  `drawButton` lets a host draw a button face itself.
- Every view has `theme`. Changing appearance at runtime: set `window.theme` for the
  frame and `window.view?.theme` for the contents (and reload fonts if the scale
  changed).

## WindowFrame and WindowManager

- `WindowFrame(view: title:)` adds a draggable/resizable frame, close and optional
  minimize buttons, title editing, toolbar items, menus, and regions. It can also wrap
  host content with `WindowFrame(title:)` and `drawBackground`.
- `updateWindow(in:)` returns `[WindowFrame.Event]`:
  - `.view(UIView.Event)` for controls, toolbar items, and title submissions.
  - `.closeRequested` and `.minimizeRequested`: these are **requests**. The host decides
    whether to approve, then calls `WindowManager.close(_:)` or `minimize(_:)`. This is
    the place to save, confirm, or refuse.
- `WindowManager` handles stacking, front-window input, modals, sheets, minimizing, work
  area, shells, drawers, menus, popups, and tooltips.
  - `open(_:at:modal:dimsBehind:handler:)` opens a window; `open(_:over:handler:)` opens
    a sheet over a parent. A sheet's parent waits, but the rest of the game and other
    windows continue; `hasModal` stays `false` unless the parent is modal.
  - `hasModal` means pause the game and ignore the world. A modal window sits above all
    others and takes input; modal windows can stack.
  - `workArea` keeps windows clear of your own menu/status bars. Set it when the screen
    layout changes.
  - `close(_:)`, `minimize(_:)`, `restore(_:)`, `bringToFront(_:)`, `center(_:)`,
    `isOpen`, `isMinimized`, `frontWindow`, `windows`, `minimizedWindows`, `bounds(of:)`,
    `window(at:)`, `contains(_:)`.
  - Process every event through the handler passed to `open`; don't poll window state
    for clicks.
  - `showsMenusInWindows` chooses menus inside each window instead of a global bar;
    `shellMenus`, `windowMenusPosition`, `pressMenuItem(named:)` handle menus.
- Shells (`showShell(_:modal:handler:)`, `closeShell()`) cover the whole screen with
  windows over them. Give the shell view the screen size with `view.setWindowSize(_:)`
  before drawing, draw it first, and choose modal vs non-modal based on whether the game
  should wait. `shellOffset` moves the shell without its windows; `shellTakesInput`
  lets a visible shell ignore input. Drawers (`openDrawer(_:handler:)`,
  `closeDrawer()`, `drawerSlideTime`) slide over the game and do not block it.
- **Anti-pattern:** closing a window by calling `windows.close(window)` from inside
  `updateWindow` or by directly mutating state in `.closeRequested` before validating.
  Keep close handling in the handler, use `windows.update()` for managed windows, and
  call `close` only when the host agrees.

## Appearance and themes

- `InterfaceTheme` holds colors, fonts, text sizes, corner radius, and title bar look.
  `.standard` is dark slate with an amber accent; `.standardLight` is its light twin.
  Provide any surface/text color and the derived roles follow the colors you gave, so
  set panel, border, text, and title bar together to keep contrast.
- `Appearance` is a separate XML document (`<Appearance version="1">`) holding images,
  styles, fonts, scroll bar art, and light/dark themes shared by screens.
  `Appearance(contentsOf:)` throws `UIScriptError`. Use
  `InterfaceTheme.withAppearance(_:mode:loadFont:)` to resolve a theme; styles and
  images a document defines override appearance ones with the same name, and only what
  the document uses is copied in.
- Build `UIScript` with `UIScript(data:appearance:)` or
  `UIScript(contentsOf:appearance:)` when documents reference shared appearance styles
  and images.
- For runtime changes, set both `window.theme` and `window.view?.theme`. If fonts
  change, call `view.reloadFonts(_:)` with the new font provider.
- **Anti-pattern:** changing `view.theme` only, or `window.theme` only, and expecting
  the title bar and contents to match.

## InterfaceScale

- `InterfaceScale(factor)` clamps to 1...3 (non-number becomes 1). It draws all of
  Hudini larger while the game world stays in its own units.
- Wrap interface updates, opens, and draws in `scale.apply { ... }`; keep the game world
  and its raylib calls out of it. For input checks inside the interface, use
  `scale.pointer` and `scale.screenSize` instead of `GetMousePosition`,
  `GetScreenWidth`, and `GetScreenHeight`.
- Inside a region or button face, raylib cameras and render textures end the scale.
  Re-wrap what remains to draw in `apply`, or draw in interface units before the camera.
  Use `scale.pixels(under:)` for `BeginScissorMode` and camera/viewport rectangles.
- Offer only scales that fit the least room an interface needs: `scale.fits(room)`.
  Recompute when the screen size changes, otherwise a saved large scale can make the
  settings window unreachable.
- After a scale change: set the new theme on every window and view, call
  `view.reloadFonts(_:)` on every view using `UIScript.FontResource.scaled(by:)`, and
  only then unload the old fonts. Re-run `fittingHeight(margin:)` because wrapping can
  change.

## Snapshots

- `WindowManager.snapshot()` returns `[WindowSnapshot]`; `WindowFrame.snapshot(in:)`
  returns one; `UIView.snapshot(at:)` returns `[ControlSnapshot]`.
- Controls expose `name`, `kind`, `bounds`, `visibleBounds`, `text`, `value`, `rows`,
  `visibleRows`, `rowCount`, `selectedRow`, `isShown`, `isDisabled`, `isSelected`,
  `isFocused`. Windows add title, bounds, front/minimized/modal state, parent index, and
  controls.
- Take snapshots inside `scale.apply` so bounds are in screen pixels where a click
  goes. `visibleBounds` has zero size when a control is clipped or scrolled out of
  view; call `view.scrollIntoView(_:)` to bring it in first. `maximumRows` limits
  rows per snapshot.
- Snapshot tests need no visible window: `SetConfigFlags(.windowHidden)` before
  `InitWindow` is enough for text measurement and drawing. You still need
  `InitWindow` before creating views or measuring text.
- **Anti-pattern:** asserting on pixels or taking a snapshot outside the applied scale
  and then synthesizing clicks from it. Use the snapshot bounds and the same scale the
  game uses.

## Reading `.uis` files

- `UIScript(uisData:)` and `UIScript(uisContentsOf:)` read Maxis `.uis` files into the
  same model. Broken syntax throws `UIScriptError.malformedUIS(line:reason:)`; inspect
  `conversionNotes` for what the model could not represent and `ignoredAttributes` for
  ignored XML attributes.
- Game-specific settings from `SetControlProperties` land in `script.settings`; look
  them up with `setting(named:)` (names ignore case), then read `position`, `number`,
  `numbers`, `string`, etc. `legacyID` preserves the legacy integer `id`; names ignore
  case.
- `.uis` conversion is best effort. Always log `conversionNotes` while integrating a
  new file, and check the notes against what the original screen expected.

## Failure handling and limits

- Wrap loading and report the file name yourself:
  `do { try UIScript(contentsOf: url, appearance: appearance) } catch { print("\(url.lastPathComponent): \(error.localizedDescription)") }`.
- Log `script.ignoredAttributes` in development. A misspelled attribute is not an
  error.
- Log `view.missingStrings`, `view.missingImages`, and `view.missingFonts` once at
  startup. Replace missing resources rather than wondering why a label shows
  `UIText:174`.
- Known gaps: no submenus (`unsupportedSubmenu`); a sidebar doesn't scroll; toolbar
  items that don't switch a tab need a mouse; closing a window has no built-in key;
  text fields keep the caret at the end (no click-to-place caret, arrow movement, or
  selection); tabs and sidebar are reachable from the keyboard via Tab and arrows when
  a `WindowFrame` draws them.

## Verifying

- Run `swift build` and launch the game. For UI checks, run on a virtual display and
  inspect a screenshot; a successful draw isn't proof it looks right.
- Exercise both the document and the host side: load `UIScript` in a test (no window
  needed for parsing/validation), build a `UIView` with `.windowHidden` under
  `InitWindow` for snapshot tests, and drive events with `window.updateWindow(in:)` or
  `view.pressButton(at:origin:)`.
- Test with the real fonts/images the game loads, not only the built-in theme, to catch
  `missingStrings`/`missingImages`/`missingFonts` and scaled-font issues.
- When changing a `.uix` file, run it through `UIScript` validation and check
  `ignoredAttributes`; treat any ignored attribute as a bug unless it is intentional
  forward compatibility.

More detail: [references/uix-and-api.md](references/uix-and-api.md).
