# Hudini UIX and API reference

Based on Hudini at `a16839a` (2026-12-26), `docs/uiscript/UIX.md`, and the public
sources in `Sources/Hudini/`. The format is a draft that changes on `main`; when a
detail matters, check the checkout and the current `UIX.md`.

## The document model

A `.uix` file is UTF-8 XML with root `<UIScript version="1">`. `version` defaults
to `1`; a newer version refuses the document. `DOCTYPE` is rejected, so only the
five standard XML entities work. No element holds text; text lives in attributes.

- Every element is a direct child of `<UIScript>` unless its section says it holds
  children (`Menu`, `Pane`, `Tab`, `Form`, `Scroll`, `Grid`, `VStack`, `HStack`).
- Controls draw in document order, later on top. Visuals draw before controls.
  Scrolling pages draw after everything not on a page.
- Names are unique among controls, visuals, title bar elements, menus and items,
  panes, tabs, forms, scrolling pages, stacks, and each resource kind. A control
  and an image may share a name.
- Validation is all-or-nothing and throws `UIScriptError` with a line number when
  the error belongs to an element. There is no partial model.
- Unknown elements, unknown `requires` names, and newer versions refuse the
  document. Unknown attributes are ignored and collected in
  `UIScript.ignoredAttributes`; a misspelled attribute is therefore silent until
  you log that list.
- Retired `requires` names `menus`, `sidebar`, `shelf`, and `panes` are accepted
  and mean nothing. Hudini refuses submenus with
  `UIScriptError.unsupportedSubmenu(menu:line:)`. Removed elements `<Shelf>` and
  `<Item>` are refused as unknown elements with a message saying they were removed.
- `UIScript(data: Data, appearance: Appearance? = nil)` and
  `UIScript(contentsOf: URL, appearance: Appearance? = nil)` read XML. The
  appearance supplies shared styles, images, fonts, and scroll bar art.

### Roots

Exactly one of these is required; they are mutually exclusive.

| Root | Required attributes | Notes |
| --- | --- | --- |
| `<Window>` | `width`, `height` | Initial size. Optional `minWidth`, `minHeight` (give both or neither), `resizable` (default `false`). A resizable frame has a bottom-right grip. |
| `<Panel>` | `width`, `height`, `edge` | `edge` is `top` or `bottom`. Optional `minWidth`, `minHeight`, `style`. No title bar, sidebar, panes, tabs, toolbar, or title field. `resizable` is ignored and listed. |
| `<Drawer>` | `width`, `height`, `edge` | `edge` is `left` or `right`. Optional `minWidth`, `minHeight`, `style`. May have toolbar items and tabs; no title, sidebar, panes, or menus. No grip. |
| `<Shell>` | `width`, `height` | Optional `minWidth`, `minHeight`, `modal` (default `false`), `style`. Takes the screen. May have toolbar items, tabs, a sidebar, and menus; no title field. A non-modal shell refuses forms with `default`/`cancel`. |
| `<StatusItem>` | `name` | Optional `title`, `image`; at least one is required. Its document has no menus, controls, visuals, toolbar, title field, sidebar, or tabs. |

The model always exposes `window` (`size`, `minSize`, `isResizable`); for a panel,
drawer, or shell those are the declared size settings. Root-specific properties are
`panelEdge`/`panelStyle`, `drawer`, `shell`, and `statusItem`.

A panel is placed by the host along its edge, using
`UIView.panelOrigin(onScreen:x:)`; it is not wrapped in a `WindowFrame`. A drawer is
opened with `WindowManager.openDrawer(_:handler:)`. A shell is shown with
`WindowManager.showShell(_:modal:handler:)`. A status item is read from
`UIScript.statusItem`; the host puts it in a `MenuBar`.

### Resources and styles

| Element | Attributes |
| --- | --- |
| `<Image>` | `name`; `path` or `assetID` (or both); optional `stateCount` of `1` (default), `4`, or `6`. Four-state images hold equal slices left to right: normal, pressed, hovered, disabled. |
| `<String>` | `name`, `table`, `index`. Resolved once by `UIView`'s `resolveString`; unresolved strings show `table#index`. |
| `<Style>` | `name`; optional `textColor`, `backgroundColor`, `borderColor`, `selectedTextColor`, `highlightedTextColor`, `disabledTextColor`, `selectedBackgroundColor`, `fillColor`, each with an optional `dark` twin; `fontSize`; `font`. |

Style colors are theme roles or `#RRGGBB` / `#RRGGBBAA`. Color roles:
`text`, `secondaryText`, `disabledText`, `highlightedText`, `accent`, `panel`,
`inputBackground`, `border`, `selection`, `good`, `warning`. Size roles:
`caption` (12), `body` (14), `title` (16), `largeTitle` (22); or a positive pixel
size. `font` is `interface`, `monospace`, or `title`; a document style can't name a
font file, but an appearance style can. `dark` twins are ignored on a light theme
and replace their light colors on a dark theme. Hex colors stay exact.

Ready-made styles exist without definition and resolve against the host theme:
`heading`, `value`, `dim`, `primary`, `good`, `warning`. Defining a style with one
of those names replaces it. A `good`/`warning` style also colors a progress bar or
slider fill.

`UIView` also receives appearance styles; a document's own style of the same name
wins. `UIScript.readyMadeStyles` lists the built-ins.

### Position and size

Controls, visuals, boxes, stacks, scrolling pages, and so on share:

| Attribute | Meaning |
| --- | --- |
| `x`, `y` | Required top-left position in window content coordinates (or page coordinates). May be negative. |
| `width`, `height` | Required unless stated otherwise; may not be negative. Image buttons and visuals may take missing dimensions from one image slice. Checkboxes still need both. |
| `edgeOffsetLeft`, `edgeOffsetRight`, `edgeOffsetTop`, `edgeOffsetBottom` | Distance from window edges. Replaces the position on that axis; both sides on an axis stretch the item. Measured from `windowSize`, never below `minWidth`/`minHeight`. |
| `centerOffsetX`, `centerOffsetY` | Offset of the item's center from the window center. `0` centers it; replaces the position on that axis. Rounded left and up. Cannot combine with an edge offset on the same axis. |

Without either offset, the item stays at `x`/`y`. A control in a grid takes none of
these attributes (the grid places it). Content in a stack takes no position; its
width may also be omitted as the stack describes.

### Controls

| Element | Purpose and extra attributes |
| --- | --- |
| `<Text>` | Text at its position. `text` or `string`; `alignment` (`left`/`center`/`right`, default left); `overflow` (`wrap` or `shorten`). |
| `<FormattedText>` | Text on a styled background with an inset. Same text attributes as `<Text>`. |
| `<Button>` | Clickable button. `text` or `string`; `image`; `alignment` (default center); `overflow` only `shorten`. |
| `<Checkbox>` | Checked/unchecked box with label. `text` or `string`; pair `image` with `checkedImage` for custom box art. A click anywhere reports `toggled`; starts unchecked. |
| `<Popup>` | Button that opens a list of host-supplied rows. `placeholder` or `placeholderString`. Host provides rows and pick via `setRows`/`setPicked`; picking reports `selected`. |
| `<TextField>` | Single-line entry. `text`/`string`, `placeholder`/`placeholderString`, `maximumLength` (default 256), `readOnly`, `secure` (default `false`), `alignment`. |
| `<TextArea>` | Multi-line entry. Same as text field plus `follows` (default `false`); default max 65,536. Enter inserts a newline. `secure` and `selectable` are refused here. |
| `<List>` | Host-filled scrollable list. `text`/`string` is its initial first item; `selectable` (default `false`). Non-selectable lists are logs that stick to the end. |
| `<ProgressBar>` | Filled in proportion to a value. `minValue` (default 0), `maxValue` (default 1). |
| `<Slider>` | Track and thumb. `minValue`, `maxValue`, optional `step` (positive, at most the range). Runs along its longer side. Snaps to `minValue + n * step`. |
| `<Region>` | Rectangle the host draws into. No extra attributes. |
| `<Grid>` | Control cell layout. `cellWidth`, `cellHeight`, optional `spacing` (default 8). See below. |

Common optional control attributes: `style`, `legacyID` (integer), `tooltip` (the
name of a `<String>`), and `pane` (only where the pane rules allow it).

- Text is always literal `text`/`placeholder` or a `<String>` reference
  `string`/`placeholderString`; give one, not both.
- `overflow` defaults to letting text run past the edge. `wrap` keeps explicit line
  breaks and wraps at words; `shorten` cuts each line with `...`. The host can still
  read the full text.
- `secure` text fields show `*` and still report the real text to the host and to
  forms.
- `readOnly` fields never take focus or typing but can be changed by the host.
- A `<Button>` may hand its face to the host with `UIView.drawButton`; the host's
  drawing replaces the document image. `setImage` gives a button or visual a host
  texture.
- `orientation` is not a slider attribute; it is ignored and listed. Old `scrolls`
  and `direction` attributes refuse with `retiredScrolling`.

### Boxes, stacks, grids, and scrolling pages

**Boxes** draw filled, outlined rectangles before all visuals and controls. Without
`around`, they take position/size and need `width`/`height`. With `around="stackName"`
they follow that stack; `padding` (default 0) applies only with `around`. A box takes
no input but still counts as interface for click blocking. Boxes sit in the root, a
tab, a pane, a form, or a scrolling page, never in a stack or grid. Position, size,
or offsets beside `around` refuse; `padding` without `around` refuses.

**Stacks** are `<VStack>` (column) and `<HStack>` (row). Both take `name`, optional
`spacing` (default 8), and only the outermost stack takes `x`, `y`, optional edge or
center offsets. `<HStack>` also takes `align` (`top`/`center`/`bottom`, default
top). A stack in no other stack needs a `width`, or both left and right edge offsets.

- In a `<VStack>`, children without `width` fill the stack's width. In an `<HStack>`,
  children without `width` split the remaining room equally. An empty stack keeps its
  room and acts as a spacer.
- Height comes from content: text without `height` is as tall as its wrapped lines, a
  grid is as tall as its last shown row, and a stack is as tall as its contents.
  Everything else needs `height`. A stack takes no `height`; `edgeOffsetBottom` alone
  grows upward from it.
- A stack holds controls, visuals, and other stacks up to 16 deep
  (`UIScript.Stack.maximumDepth`). It refuses a form, grid, scrolling page, or
  resources. Children take no positions, offsets, `tab`, or `pane`.
- Hidden children give up their room and spacing. A stack draws nothing and does not
  scroll; content can run past its edge.

**Grids** place controls in fixed cells, left to right then down, in document order.
Children take no position/size/offsets, no `tab`, and no `pane`; they fill their cell.
A grid holds only controls (not visuals, grids, resources, or containers) and does
not scroll. Too many controls is `gridOverflow(grid:holds:fits:)`. If a resized grid
loses cells, controls that no longer fit are hidden. Grids draw nothing themselves.

**Scrolling pages** are `<Scroll>` with `name`, required `x`, `y`, `width`, `height`,
and optional edge/center offsets. They hold controls, visuals, boxes, stacks, and
forms. They can sit in the root, a tab, a pane, or a form, but not nest, sit in a
stack, or sit in a grid. Content on a page may not use `edgeOffsetBottom` or
`centerOffsetY`. The page is as long as its content; when it overflows it draws a
scroll bar on the right and is narrower by the bar width. The page keeps its scroll
position; use `scrollToTop(named:)` when reopening and `scrollIntoView(_:)` to bring
something into view.

### Forms and keyboard

A `<Form>` groups submission: `name` (required), optional `submit` (button name),
`default` and `cancel` (button names), and `clears` (default `false`).

- A form holds controls, visuals, stacks, and scrolling pages; it sits in the root,
  a tab, a pane, or a scrolling page. Forms do not nest, sit in a stack or grid, or
  take `tab`/`pane`, and controls inside them take no `pane`.
- `submit`, `default`, and `cancel` must name buttons in the form or its grids,
  stacks, or pages. They may name the same button. A disabled submit button prevents
  submission by any route.
- Submitting reports `submittedForm(form:texts:)` with every text field and text
  area's text (including empty and secure fields). Individual field/list `submitted`
  and the submit button's `pressed` are not also reported.
- `default` and `cancel` map Enter and Escape to a click on those buttons. In a modal
  window or shell they work as expected. In a `<Panel>`, `<Drawer>`, or non-modal
  `<Shell>` they refuse the document (`formKeyInPanel`, `formKeyInDrawer`,
  `formKeyInShell`): those surfaces coexist with the game.
- `clears` empties non-read-only text fields/areas after submission and leaves focus
  with the field being typed in.

Keyboard rules:

- Tab/Shift+Tab visit buttons, checkboxes, sliders, popups with rows, selectable
  lists with items, and editable text fields/areas in document order, skipping
  hidden/disabled controls and wrapping. They also stop at scrollable lists, read-only
  text areas, and pages that have more to show; arrows/Home/End scroll those.
- In a `WindowFrame`, Tab also stops at the selected tab's row and the sidebar. Left
  and Right switch tabs; Up and Down switch sidebar panes; Home and End jump to the
  ends. A view alone does not draw tabs/sidebar and therefore does not include them.
- Space/Enter press a focused button. In a selectable list, arrows/Home/End move the
  selection and Enter submits it. Text editing keys belong to the field until a click
  elsewhere; Escape gives the keyboard back when no `cancel` button takes it.
- A modal window or shell lets Tab work immediately. In a non-modal window or the
  shell, Tab belongs to the game until a click gives a control the keyboard.
- A click on a button does not give it keyboard focus, so the next Space is still the
  game's.

### Title bar, tabs, panes, and sidebar

- `<ToolbarItem>`: `name`, `title`, optional `tab`. Items sit at the right of the
  title bar in document order (last is rightmost). Press reports `pressed` on the
  press. An item with `tab` selects that tab; if it already is the selected tab, it
  drags the window and reports nothing.
- `<TitleField>`: `name`, optional `placeholder`. At most one, and only for a view
  (not panel/drawer/shell/status item). Clicking starts editing; Enter reports
  `submitted` with the typed text; Escape or clicking elsewhere cancels; clicking a
  toolbar item keeps the edit. `UIText`-style `title`/`placeholder` here are literal,
  not string references.
- `<Tab>`: `name` only; holds controls, visuals, and forms. Each tab must be named by
  exactly one toolbar item's `tab`, and that item must name an existing tab. The first
  tab in document order starts selected. A tab may be empty.
- `<Sidebar>`: `name` and positive `width`; at most one; holds nothing. Its rows are
  the document's panes. Panes without a sidebar refuse; a sidebar with no panes
  refuses. It sits beside content, outside the window's `width`; the frame makes the
  window wider by its width.
- `<Pane>`: `name`, `title`; holds controls, visuals, and forms. The first pane starts
  selected. Controls/visuals directly in the root show for every pane. Either nest
  contents in `<Pane>` or declare `<Pane name="..."/>` and give controls/visuals
  `pane="name"`, not both. A control inside a tab, pane, form, or stack cannot name
  another pane.
- A control/visual can be in a tab or a pane, not both. Switching a tab or pane never
  overrides an explicit host hide.

### Menus and status items

`<Menu>` has `name`, `title` or `string`, optional `hotkey` (one letter or digit),
and optional `role` (`file`, `edit`, `view`, `help`) for a top-level menu only.

- Nested form: put `<MenuItem>`, `<MenuSeparator>`, and sub-`<Menu>` directly inside.
- Flat form: declare menus at the root and give items/separators a `menu="name"`
  attribute. A menu uses one form or the other. A flat item refused if its menu has
  contents; nested items must not carry `menu`.
- `<MenuItem>` needs `name` and `title`/`string`; optional `hotkey` (while its menu is
  open) and `shortcut` (global, e.g. `Ctrl+Shift+S`). Shortcut syntax: `Ctrl`, `Alt`,
  `Shift` in any order, `+`, then one letter/digit, with at least `Ctrl` or `Alt`.
  Duplicate shortcuts ignore case and refuse the document. Hotkeys are unique per
  menu/bar ignoring case. Menus and items need unique names document-wide.
- The spec allows nested submenus; Hudini refuses any submenu with
  `unsupportedSubmenu(menu:line:)`.
- `MenuItem` and `Menu` titles can be string references. A chosen item reports
  `pressed` with its name, however it was invoked. Menu checks, enabled state, Alt
  hotkeys, shortcuts, and roles are host responsibilities through `MenuBar` and
  `WindowManager`.

A `<StatusItem>` becomes a button in the bar's right end (`MenuBar.statusItems`).
Its `image` is an `<Image>` name and is drawn as a symbol in the text color. A press
reports `pressed` with the item's name. The host opens any panel/menu under it.

### Events

`UIView.Event` cases:

| Event | Reported when |
| --- | --- |
| `.pressed(control:)` | Button, toolbar item, menu item, or status item chosen. |
| `.toggled(control:isOn:)` | Checkbox changed; it already shows the new state, so restore with `setSelected(_:named:)` if the host refuses it. |
| `.submitted(control:text:)` | Text field in no form submitted (Enter), or selectable list item double-clicked outside a form. |
| `.submittedForm(form:texts:)` | Form submitted by Enter in a field, its submit button, or a double-click in one of its selectable lists. |
| `.changed(control:value:)` | Slider moved by drag, track click, or key. |
| `.committed(control:value:)` | Slider released after a drag, or moved by key; final value. A drag reports even if it ended at its starting value. |
| `.selected(control:index:item:)` | Different row chosen in a selectable list (`item` is `nil`), sidebar pane (`item` is pane name), or popup (`item` is row name). |

The host's `setText`, `setValue`, `setSelected`, `setRows`, `setPicked`, `setHidden`,
`setDisabled`, etc. do not emit events.

### UIScriptError cases

Grouped by where they come from; all carry enough context to fix the document. Use
`error.localizedDescription` for a readable message, and add the file name yourself.

- Reading/format: `unsupportedEncoding`, `doctypeNotAllowed`,
  `malformed(line:column:)`, `malformedUIS(line:reason:)`, `invalidRoot`,
  `unsupportedVersion`, `invalidAppearanceRoot`, `unsupportedAppearanceVersion`,
  `unexpectedAppearanceElement`, `unsupportedFeature`, `unknownElement`,
  `unexpectedNesting`, `invalidChild`, `unexpectedText`, `missingElement`,
  `conflictingElements`, `duplicateElement`.
- Attributes/values: `missingAttribute`, `invalidAttribute`,
  `conflictingAttributes`, `invalidWindowSize`, `invalidMinimumWindowSize`,
  `invalidFontSize`, `duplicateName`, `invalidImageResource`, `invalidStateCount`,
  `invalidImage`, `invalidOverflow`, `invalidCheckedImage`,
  `unpairedCheckboxImage`, `missingSize`, `invalidFrame`, `unknownReference`,
  `invalidPlaceholder`, `invalidMaximumLength`, `invalidReadOnly`, `invalidFollows`,
  `invalidSecure`, `invalidSelectable`, `retiredScrolling`, `invalidValueRange`,
  `invalidStep`.
- Roots and containers: `notAllowedInPanel`, `notAllowedInDrawer`,
  `notAllowedInShell`, `notAllowedInStatusItem`, `unsupportedStatusItem`,
  `statusItemWithoutTitleOrImage`, `unsupportedSidebar`, `placedGridControl`,
  `gridOverflow`, `placedStackContent`, `missingStackWidth`, `stacksTooDeep`,
  `nestedScroll`, `bottomOffsetInScroll`, `centerOffsetInScroll`, `boxAcrossScroll`,
  `panesWithoutSidebar`, `paneUsesBothForms`, `containedControlNamesPane`,
  `paneAttributeOnForm`.
- Forms/tabs/menus: `invalidFormSubmit`, `invalidFormButton`, `formKeyInPanel`,
  `formKeyInDrawer`, `formKeyInShell`, `tabAttributeOnControl`, `tabWithoutItem`,
  `tabWithSeveralItems`, `unsupportedSubmenu`, `duplicateTheme`,
  `nestedMenuEntryNamesMenu`, `menuUsesBothForms`, `duplicateHotkey`,
  `duplicateShortcut`.

## Swift API map

All drawing and input types below are `@MainActor`. `UIScript`, `Appearance`, and
`InterfaceTheme` are `Sendable` values. Put the target's own code on the main actor
with `swiftSettings: [.defaultIsolation(MainActor.self)]` where possible.

### UIScript

```swift
public struct UIScript: Sendable {
    public static let supportedVersion = 1
    public static let supportedFeatures: Set<String> = []
    public static let retiredFeatures: Set<String> = ["menus", "sidebar", "shelf", "panes"]
    public static let retiredElements: Set<String> = ["Shelf", "Item"]
    public static let readyMadeStyles: [String: Style]

    public init(data: Data, appearance: Appearance? = nil) throws
    public init(contentsOf url: URL, appearance: Appearance? = nil) throws
    public init(uisData data: Data) throws          // legacy Maxis .uis
    public init(uisContentsOf url: URL) throws      // legacy Maxis .uis

    public let version: Int
    public let requiredFeatures: [String]
    public let window: Window
    public let panelEdge: PanelEdge?
    public let panelStyle: String?
    public let drawer: Drawer?
    public let shell: Shell?
    public let resources: Resources
    public let styles: [String: Style]
    public let visuals: [Visual]
    public let boxes: [Box]
    public let controls: [Control]
    public let toolbarItems: [ToolbarItem]
    public let titleField: TitleField?
    public let tabs: [Tab]
    public let forms: [Form]
    public let stacks: [Stack]
    public let scrolls: [Scroll]
    public let sidebar: Sidebar?
    public let menus: [Menu]
    public let statusItem: StatusItem?
    public let settings: [String: Setting]          // from legacy .uis
    public let ignoredAttributes: [IgnoredAttribute]
    public let scrollBar: Appearance.ScrollBar?
    public let conversionNotes: [ConversionNote]    // from legacy .uis

    public func control(named: String) -> Control?
    public func visual(named: String) -> Visual?
    public func box(named: String) -> Box?
    public func stack(named: String) -> Stack?
    public func scroll(named: String) -> Scroll?
    public func style(for control: Control) -> Style?
    public func setting(named: String) -> Setting?  // case-insensitive
}
```

- `IgnoredAttribute` has `element`, `attribute`, `line`. `ConversionNote` has
  `element`, `name`, `line`, `message`.
- `Setting` has `name`, `line`, `image`, `position`, `size`, and accessors
  `string(_:)`, `number(_:)`, `numbers(_:)` for `SetControlProperties` values.
- Styles expose `colors`, `darkColors`, `size`, `font`, `fontName`, fixed color/size
  conveniences, `resolved(in:)`, `textColor(for:)`. `StyleColor` can be a fixed
  `Color` or a `ColorRole`; `StyleSize` a fixed size or `SizeRole`.
- `Control` is a value with `name`, `type`, `legacyID`, `frame`, `style`, `text`,
  `placeholder`, `image`, `checkedImage`, `tooltip`, `maximumLength`, `isReadOnly`,
  `isSecure`, `isSelectable`, `alignment`, `overflow`, `valueRange`, `step`,
  `follows`, `grid`, `isInitiallyHidden`.

### UIView

```swift
public final class UIView {
    public typealias UIScriptView = UIView   // deprecated alias

    public init(
        script: UIScript,
        theme: InterfaceTheme = .standard,
        resolveString: (UIScript.StringResource) -> String? = { _ in nil },
        loadImage: (UIScript.ImageResource) -> Texture2D? = { _ in nil },
        loadFont: (UIScript.FontResource) -> Font? = { _ in nil }
    )

    public var theme: InterfaceTheme
    public func setStyle(_ style: String?, named name: String) -> Bool
    public func reloadFonts(_ loadFont: (UIScript.FontResource) -> Font?)

    public let missingImages: [String]
    public let missingStrings: [String]
    public private(set) var missingFonts: [String]
    public private(set) var windowSize: Vector2

    public private(set) var focusedSlider: String?
    public private(set) var focusedCheckbox: String?
    public private(set) var focusedPopup: String?
    public var focusedControl: String?
    public private(set) var selectedPane: String?
    public private(set) var selectedTab: String?
    public private(set) var openPopup: String?
    public private(set) var tookInput: Bool

    public func update(at origin: Vector2) -> [Event]
    public func draw(
        at origin: Vector2,
        drawRegion: (_ name: String, _ bounds: Rectangle) -> Void = { _, _ in }
    )
    public func drawPopup(at origin: Vector2)
    public func drawTooltip(at origin: Vector2)

    public func list(named:) -> TextList?
    public func textField(named:) -> TextField?
    public func textArea(named:) -> TextArea?
    public func text(named:) -> String?
    public func setText(_:named:)
    public func value(named:) -> Float?
    public func setValue(_:named:)
    public func rows(named:) -> [PopupRow]?
    public func setRows(_:named:)
    public func picked(named:) -> String?
    public func setPicked(_:named:)
    public func setHidden(_:named:)
    public func isHidden(named:) -> Bool
    public func setDisabled(_:named:)
    public func isDisabled(named:) -> Bool
    public func setSelected(_:named:)
    public func isSelected(named:) -> Bool
    public func setImage(_ texture: Texture2D?, named name: String)
    public func setBounds(_ bounds: Rectangle, named name: String)
    public func bounds(named: String, at origin: Vector2) -> Rectangle?
    public func setWindowSize(_ size: Vector2)
    public func fittingHeight(margin: Float = 0) -> Float
    public func panelOrigin(onScreen screen: Vector2, x: Float = 0) -> Vector2?
    public func focus(named name: String) -> Bool
    public func clearFocus()
    public func scrollToTop(named name: String)
    public func scrollIntoView(_ name: String)
    public func containsPoint(_ point: Vector2, origin: Vector2) -> Bool
    public func closePopup()
    public func pressButton(at point: Vector2, origin: Vector2) -> Event?
    public var drawButton: ((_ name: String, _ bounds: Rectangle, _ state: UIScript.ButtonState) -> Bool)?
    public var popupArea: Rectangle?
    public let menus: [UIScript.Menu]
}
```

- `resolveString`, `loadImage`, and `loadFont` run once during creation, for every
  resource; the host owns returned textures/fonts and unloads them before
  `CloseWindow`. Cache them so several windows share one texture/font.
- A missing string stays as `table#index` (for example `UIText:174`) and appears in
  `missingStrings`; a missing image draws a red outline and appears in
  `missingImages`; a missing font falls back to the theme font and appears in
  `missingFonts`.
- `resolveString` receives the `StringResource` with `table` and `index`. A TSO
  table like `UIText:174` yields id `174`; pass that and `index` to SwiftCST's
  `UIText.textIfPresent(for:key:)`.
- `setText` only affects labels and editable text controls. `setValue` clamps to the
  slider/progress range and snaps a slider to its step. `setBounds` overrides a
  document position; for a stack child it removes the child from the stack; for a
  page it measures from the page's corner.
- `focusedControl` is the control with the keyboard (or the selected tab's toolbar
  item / selected pane while arrow keys switch rows). Read it before `update` when
  sharing keys with the game. `tookInput` is true when the view consumed the frame's
  input (typing, control activation, Tab, page scroll, popup, etc.).
- `fittingHeight(margin:)` returns the lowest shown edge plus `margin`; bottom- and
  center-anchored items are excluded because they move with the window. Pass the
  result to `setWindowSize(_:)`, clamped by your own limit.
- `panelOrigin(onScreen:x:)` returns the top-left for a top/bottom panel after you
  set the panel's stretched `windowSize`; `nil` for a non-panel document.
- `setStyle` returns `false` and changes nothing for an unknown control or style;
  `nil` restores the document style. It preserves text, value, focus, and selection.
- `draw(at:drawRegion:)` draws background, visuals, controls, and scrolling pages in
  order; `drawPopup` draws the open popup list; `drawTooltip` draws the tooltip.
  Call popup and tooltip after all views. `drawRegion` is called for each visible
  `<Region>` with screen bounds; on a scrolling page it is skipped when fully out of
  view and clipped when partly visible unless it takes over scissoring.
- `drawButton` returns whether the host drew the button face. It is called for
  buttons with `name`, screen `bounds`, and `ButtonState` (`normal`, `pressed`,
  `hovered`, `disabled`).

### WindowFrame

```swift
public final class WindowFrame {
    public static let titleHeight: Int = 30
    public static let sidebarRowHeight: Int = 28
    public static let gripSize: Float = 16
    public static let menuBarHeight: Int = 24

    public convenience init(
        view: UIView,
        title: String = "",
        maximumTitleLength: Int = 256
    )
    public convenience init(
        title: String,
        maximumTitleLength: Int = 80,
        theme: InterfaceTheme = .standard
    )   // wraps host-drawn content; view is nil

    public let view: UIView?
    public let menuBar: MenuBar?
    public var title: String
    public var theme: InterfaceTheme
    public var showsMenuBar: Bool          // menus under the title bar
    public var isInFront: Bool
    public var showsCloseButton: Bool      // default true; drawer handle when false on a drawer
    public var showsMinimizeButton: Bool   // default false
    public var allowsTitleEditing: Bool    // host-content frames only
    public var drawRegion: ((_ name: String, _ bounds: Rectangle) -> Void)?
    public var drawBarBackground: ((_ bounds: Rectangle) -> Void)?
    public var drawBackground: ((_ bounds: Rectangle) -> Void)?
    public var validateTitle: ((String) -> String?)?
    public private(set) var isEditingTitle: Bool
    public private(set) var titleValidationMessage: String?
    public var toolbarItems: [String]      // host-content frames
    public var selectedToolbarIndex: Int?  // host-content frames
    public var workArea: Rectangle?
    public var isResizable: Bool
    public private(set) var isResizing: Bool
    public var isDragging: Bool

    public static func content(in bounds: Rectangle) -> Rectangle
    public func viewBounds(in bounds: Rectangle) -> Rectangle
    public func menuBarBounds(in bounds: Rectangle) -> Rectangle?
    public var hasMenuBar: Bool
    public func place(at start: Vector2) -> Rectangle
    public func place(size: Vector2, at start: Vector2) -> Rectangle
    public func isResizeGrip(at point: Vector2, in bounds: Rectangle) -> Bool
    public func updateWindow(in bounds: Rectangle) -> [Event]
    public func snapshot(in bounds: Rectangle) -> WindowSnapshot
    public func draw(in bounds: Rectangle)
    public func drawPopup(in bounds: Rectangle)
    public func drawTooltip(in bounds: Rectangle)

    public enum Event: Equatable, Sendable {
        case view(UIView.Event)
        case closeRequested
        case minimizeRequested
    }
}
```

- `place(at:)` / `place(size:at:)` compute the full frame rectangle for a start
  corner, adjusting for the title bar and keeping the window on screen where
  possible. Use that rectangle for `updateWindow`, `draw`, `drawPopup`, and
  `drawTooltip`.
- `updateWindow(in:)` runs the title bar, menus, resize grip, and the view's
  controls. A frame around a view takes its toolbar items and title field from the
  document; `toolbarItems`/`selectedToolbarIndex`/`allowsTitleEditing` are for
  host-content frames.
- `.closeRequested` and `.minimizeRequested` are requests. The host approves by
  calling `WindowManager.close(_:)` / `minimize(_:)`; nothing closes itself. A sheet
  or a drawer closed by its parent/handle reports `closeRequested` similarly.
- Standalone framing: `let bounds = frame.place(at: ...)`, update, `draw(in:)`, then
  `drawPopup(in:)` if a popup can be open, then `drawTooltip(in:)`. Do not also
  manage that frame with a `WindowManager`.
- `validateTitle` returns an error message and leaves `titleValidationMessage` set;
  return `nil` to accept the edit. The frame repaints the title bar with the
  validation message while the edit stays active.
- `drawRegion` must be set for regions in a manager-managed window; the frame passes
  it through to `UIView.draw`. `drawBackground` is called only for drawers, and
  `drawBarBackground` only for a shell with a bar; neither is called for ordinary
  windows.

### WindowManager

```swift
public final class WindowManager {
    public typealias Handler = (WindowFrame.Event) -> Void
    public struct Event: Equatable {
        public let window: WindowFrame
        public let event: WindowFrame.Event
    }

    public init()
    public var workArea: Rectangle?
    public var showsMenusInWindows: Bool = false
    public var shellMenus: [UIScript.Menu] = []
    public var windowMenusPosition: UIScript.Menu.Position = .end
    public var shellOffset: Vector2 = .zero
    public var shellTakesInput = true

    public var windows: [WindowFrame]              // back to front, minimized included
    public var minimizedWindows: [WindowFrame]     // sheets excluded
    public var frontWindow: WindowFrame?
    public var hasModal: Bool
    public var drawer: WindowFrame?
    public var drawerSlideTime: Float = 0.2
    public var drawerProgress: Float
    public var drawerBounds: Rectangle?
    public var shell: WindowFrame?
    public var isShellModal: Bool
    public var hasOpenPopup: Bool
    public private(set) var tookInput: Bool

    public func open(
        _ window: WindowFrame,
        at start: Vector2? = nil,
        modal: Bool = false,
        dimsBehind: Bool = false,
        handler: Handler? = nil
    )
    @discardableResult
    public func open(_ window: WindowFrame, over parent: WindowFrame, handler: Handler? = nil) -> Bool
    @discardableResult
    public func close(_ window: WindowFrame) -> Bool
    @discardableResult
    public func minimize(_ window: WindowFrame) -> Bool
    public func restore(_ window: WindowFrame)
    public func bringToFront(_ window: WindowFrame)
    @discardableResult
    public func center(_ window: WindowFrame) -> Bool
    public func isOpen(_ window: WindowFrame) -> Bool
    public func isMinimized(_ window: WindowFrame) -> Bool
    public func sheet(of window: WindowFrame) -> WindowFrame?
    public func parent(of window: WindowFrame) -> WindowFrame?
    public func bounds(of window: WindowFrame) -> Rectangle?
    public func window(at point: Vector2) -> WindowFrame?
    public func contains(_ point: Vector2) -> Bool
    public func pressMenuItem(named name: String) -> Event?

    @discardableResult
    public func showShell(_ frame: WindowFrame, modal: Bool? = nil, handler: Handler? = nil) -> Bool
    @discardableResult
    public func closeShell() -> Bool
    @discardableResult
    public func openDrawer(_ frame: WindowFrame, handler: Handler? = nil) -> Bool
    @discardableResult
    public func closeDrawer() -> Bool

    public func update() -> [Event]
    public func draw()
    public func drawShell()
    public func drawDrawer()
    public func drawShellMenus()
    public func drawTooltip()

    public func snapshot() -> [WindowSnapshot]
    public func shellSnapshot() -> WindowSnapshot?
    public func drawerSnapshot() -> WindowSnapshot?
}
```

`open(_:at:modal:dimsBehind:handler:)` returns `Void` and preconditions that the
frame was made with `WindowFrame(view:)`. Without `at`, it cascades down and right
from the work-area center, wrapping after six windows. A modal window cannot be
minimized.

- `workArea` is the game's usable screen rectangle. Windows open inside it and the
  manager keeps them clear of a shell's bar/sidebar and drawers. Set it when your
  own HUD bars, screen size, or interface scale change. A frame without a work area
  falls back to the full screen.
- `open(_:over:handler:)` opens a sheet over its parent. The parent waits except
  for its title bar; the rest of the game and other windows continue. A sheet stays
  centered over its parent, follows its drags, can't be minimized, and closes when
  the parent closes (with `closeRequested` delivered to the sheet's handler). A
  parent has one sheet at a time; opening another replaces it. It returns `false`
  if the parent isn't open or is itself a sheet, the window already exists
  elsewhere, or the frame has no view.
- `hasModal` means pause the game and ignore the world. Modal windows stay above
  non-modal ones and can stack. A sheet over a modal parent is modal too. `draw()`
  draws `theme.overlay` over everything drawn so far for a modal window opened with
  `dimsBehind: true`.
- `contains(_:)` must be called **before** `update()` to decide whether a press
  belongs to the interface. It covers showing windows, drawers, the shell, a shell's
  own content, an open popup (everywhere, so a click beside the list only closes it),
  and an open drawer's whole slide area. `tookInput` and `hasModal` are for after
  update.
- `update()` handles windows first, then the drawer, then the shell: front-window
  stacking, focus, popup capture, dragging/resizing, typing, forms, menus, tab/pane
  rows, and drawer slide/handle/Escape. Each event is delivered to that window's
  handler and also returned in order. A click on a window brings it (and its sheet
  pair) forward unless a modal is open. A window opened inside a handler waits for
  the next frame.
- `draw()` order: shell, drawer (after its slide), showing windows back to front,
  modal dimming before each `dimsBehind` window, the front window's popup list, then
  `drawShellMenus()` (shell/drawer popups and shell menu drops). `drawTooltip()` must
  be called last, after everything.
- `showsMenusInWindows == false` shows menus in a global bar (shell bar / `MenuBar`);
  `true` shows each window's menus under its title bar. `windowMenusPosition` chooses
  whether document menus come before or after host menus. `pressMenuItem(named:)`
  delivers a host-picked menu item to the front window as `.pressed`, returning the
  delivered `Event` or `nil`.
- Shells: `showShell` lays the shell out to the screen less its bar and sidebar and
  puts windows above it. Replacing a shell doesn't notify the old handler. A modal
  shell takes clicks that no window takes and Tab immediately; a non-modal shell
  takes only clicks on its content/style and leaves Tab to the game. The host must
  give the shell a button to leave; players can't close it. `shellTakesInput = false`
  lets a showing shell ignore input; `shellOffset` shifts it without shifting windows.
- Drawers: `openDrawer` accepts only a document whose root is `<Drawer>`. The drawer
  spans the work area height minus a shell's bar/sidebar, sits under windows and
  over the shell, slides over `drawerSlideTime` seconds, and keeps clicks off the
  game while sliding. Its controls answer once `drawerProgress` reaches 1. Escape
  and its handle report `closeRequested` unless one of its controls consumed Escape;
  check `tookInput` first. `drawerBounds` is the area covered now, which the game
  can move out of its way. `drawerSlideTime = 0` removes animation.
- `minimizedWindows` excludes sheets. `restore(_:)` restores a minimized window (and
  its sheet) and `bringToFront(_:)` raises a window. `center(_:)` recenters within
  the work area.

### Themes and appearances

```swift
public struct InterfaceTheme: Sendable {
    public init(/* accent, page, panel, border, text, secondaryText, titleBar,
                  titleText, good, error, fonts, textSizes, cornerRadius,
                  isDark, ... */)
    public static let standard: InterfaceTheme       // dark slate, amber accent
    public static let standardLight: InterfaceTheme
    public static let depot: InterfaceTheme
    public static let depotLight: InterfaceTheme

    public var accent: Color
    public var accentText: Color
    public var inputBackground: Color
    public var page: Color
    public var good: Color
    public var selectedItem: Color
    public var menuHighlight: Color
    public var menuHighlightedText: Color
    public var overlay: Color
    public var error: Color
    public var panel: Color
    public var border: Color
    public var text: Color
    public var secondaryText: Color
    public var titleBar: Color
    public var windowShadow: Color
    public var font: Font?
    public var monospaceFont: Font?
    public var titleFont: Font?
    public var fontSpacing: Float
    public var textSizes: TextSizes
    public var cornerRadius: Float
    public var isDark: Bool
    // plus titleText, backTitleBar, backTitleText, chosenTab, chosenTabText,
    // selectedItemText, closeButton, closeMark, minimizeButton, minimizeMark,
    // menuShadow, panelBottom, titleBarBottom

    public func withFonts(from appearance: Appearance,
                          loadFont: (UIScript.FontResource) -> Font?) -> InterfaceTheme
    public func withAppearance(_ appearance: Appearance,
                               mode: Appearance.Theme.Mode?,
                               loadFont: (UIScript.FontResource) -> Font?) -> InterfaceTheme
    public func drawText(_ text: String, x: Int, y: Int, size: Int, color: Color)
    public func textWidth(of text: String, size: Int) -> Int
    public func wrappedLines(for text: String, size: Int, maximumWidth: Int) -> [String]
    public func fitted(_ text: String, size: Int, in room: Float) -> String
    public func fillRectangle(_ bounds: Rectangle, _ color: Color)
    public func outlineRectangle(_ bounds: Rectangle, _ color: Color, thickness: Float = 1)
}
```

- Setting any of `panel`, `panelBottom`, `inputBackground`, `text`,
  `secondaryText`, `titleBar`, or `titleBarBottom` makes the look custom: `page`,
  `titleText`, `backTitleText`, and `chosenTab` then follow those colors instead of
  the standard look. Set the rest of the surface/text colors together so contrast
  holds.
- `TextSizes`: `title` 16, `label` 14, `body` 14, `button` 14, `input` 14, `tooltip`
  12, `problem` 12, `largeTitle` 22. All positive; `TextSizes` precondition-fails
  on non-positive values.
- `standardLight` is the light twin; `Appearance` themes with `mode="light"` apply on
  top of whatever theme you start from, so start from `standardLight` for a light
  look unless the appearance sets every light color itself.

`Appearance` is a separate XML document with root `<Appearance version="1">`:

```xml
<Appearance version="1">
  <Image name="scrollUp" path="scroll/up.png" stateCount="4"/>
  <Font name="text" path="fonts/Rounded.ttf" size="32"/>
  <Fonts default="text" monospace="mono" title="bold"/>
  <Style name="price" textColor="accent" font="title" fontSize="title"/>
  <Theme mode="light" accent="#7A3E9D" panel="#F4EEF8" .../>
  <Theme mode="dark" accent="#C79AE0" panel="#2A2031" .../>
  <ScrollBar width="15" up="scrollUp" down="scrollDown" thumb="scrollThumb" thumbCap="6"/>
</Appearance>
```

- `Appearance` allows only `Image`, `Style`, `Font`, `Fonts`, `ScrollBar`, and
  `Theme` under its root. `Font` takes `name`, `path`, `size` (positive).
  `Fonts` takes `default`, `monospace`, `title` references; `interface`,
  `monospace`, and `title` are reserved and can't be `<Font>` names. A document
  style can only use `interface`, `monospace`, or `title`; an appearance style can
  name any `<Font>`.
- `<Theme>` has optional `mode` (`light`/`dark`), hex colors for
  `InterfaceTheme`'s color names, `cornerRadius`, `fontSpacing`, and the size
  attributes `titleSize`, `labelSize`, `bodySize`, `buttonSize`, `inputSize`,
  `tooltipSize`, `problemSize`, `largeTitleSize`. A theme without `mode` applies to
  both looks; the mode theme applies after it. Two themes with the same mode refuse
  with `duplicateTheme`.
- `<ScrollBar>`: `width` (default 15), `up`, `down`, `thumb`, `thumbCap`, `track`, or
  `slider` (one packed image: top three quarters track, bottom quarter thumb; cannot
  combine with `thumb`/`track`/`thumbCap`/`width`). Missing parts draw plainly.
- `withAppearance(_:mode:loadFont:)` applies the shared theme, mode theme, and
  fonts. `Appearance(data:)` / `Appearance(contentsOf:)` throw `UIScriptError` (the
  parser shares the validation errors).
- A window's own style/image of the same name wins whole over the appearance's. Only
  styles/images the document uses are pulled in; all appearance styles and their
  fonts are available to `setStyle` at runtime.
- Runtime look changes: set `window.theme` (title bar/frame) **and**
  `window.view?.theme` (contents). If fonts change, also call
  `view.reloadFonts(loadFont)`. For `FormLayout`, set the layout's and its controls'
  themes separately because it doesn't own its controls.

### InterfaceScale

```swift
public struct InterfaceScale: Sendable, Equatable {
    public static let normal = InterfaceScale(1)
    public static let range: ClosedRange<Float> = 1...3
    public let factor: Float
    public init(_ factor: Float)                 // clamps to 1...3; NaN becomes 1
    public var screenSize: Vector2               // interface units, MainActor
    public var pointer: Vector2                 // interface units, MainActor
    public func fits(_ room: Vector2) -> Bool   // MainActor
    public func pixels(under bounds: Rectangle) -> Rectangle
    public func apply<Result>(_ body: () throws -> Result) rethrows -> Result
}
```

Wrap interface update/open/draw work in `scale.apply { ... }`, including snapshots,
and keep the game world outside. Use `scale.pointer`, `scale.screenSize`, and
`scale.fits(room)` inside instead of `GetMousePosition`, `GetScreenWidth`, and
`GetScreenHeight`. `apply` composes the modelview matrix so controls, frames,
popups, and tooltips draw larger; nested `apply` bodies use the inner scale without
multiplying. Raylib cameras/render textures reset the transform, so re-enter
`apply` for interface-unit drawing after a camera, and use `scale.pixels(under:)`
for scissor rectangles and viewports. Changing scale does not automatically relayout
windows to fit; call `fits(room)` and offer only scales that fit the least room the
interface needs. After a change, update every window/view theme and call
`reloadFonts` with `FontResource.scaled(by:)`; unload old fonts only after
everything stops drawing with them. `fits(room)` checks the current screen.

### Snapshots

`WindowManager.snapshot()` returns all showing windows (frame parts and controls),
`WindowFrame.snapshot(in:)` one window, `UIView.snapshot(at:)` one view's controls.
Take snapshots inside `scale.apply` so bounds are in screen pixels where clicks go.

- `ControlSnapshot`: `name`, `kind`, `bounds`, `visibleBounds`, `text`, `value`,
  `rows` (first `ControlSnapshot.maximumRows` = 100), `visibleRows`
  (`[ControlSnapshot.Row]` with `index`, `text`, `bounds`), `rowCount`,
  `selectedRow`, `isShown`, `isDisabled`, `isSelected`, `isFocused`.
- `ControlSnapshot.Kind` raw values: `text`, `formattedText`, `button`, `checkbox`,
  `popup`, `textField`, `textArea`, `list`, `slider`, `progressBar`, `region`,
  `grid`, `closeButton`, `minimizeButton`, `title`, `titleField`, `toolbarItem`,
  `sidebarRow`, `menu`.
- `visibleBounds` is the part in view; it has zero size when a scrolling page has
  clipped a control away. Call `scrollIntoView(_:)` first, then snapshot. Boxes and
  stacks are not listed; their contents are.
- Hidden controls are still listed with `isShown == false`. Secure fields omit
  `text`. A popup's list appears as `visibleRows` only while open.
- `WindowSnapshot`: `title`, `bounds`, `isFront`, `isMinimized`, `isModal`,
  `parentIndex` (for a sheet), `controls`. Minimized windows have no controls.
- Snapshot tests need `InitWindow` before measuring text or creating/drawing views,
  but no visible window: `SetConfigFlags(.windowHidden)` before `InitWindow` is
  enough. Hold a click or key for a frame or two when synthesizing input, since
  raylib polls once per frame.

### Other host helpers

- `ConfirmPanel(theme:)`: `show(title:message:confirmTitle:cancelTitle:defaultAnswer:)`,
  `update() -> Answer` (`pending`/`confirmed`/`cancelled`), `draw()`, `isOpen`,
  `bounds`, `theme`. Enter gives `defaultAnswer`, Escape cancels. It draws its own
  overlay and modal frame; call update before draw each frame.
- `NoticePanel(theme:)`: `show(title:message:)`, `update() -> Bool` (true when
  dismissed), `draw()`, `isOpen`, `bounds`, `theme`. Enter, Escape, clicking Okay, or
  close dismisses.
- `FormLayout`: vertically stacked labeled fields for host-owned controls. Build
  with `fields: [FormLayout.Field]`, insets/spacings, `footerHeight`, `theme`; call
  `layout(in:)`, then read `fields` (`label`, `labelPosition`, `controlBounds`) and
  `buttonRowCorner`; `drawLabels(theme:)` draws labels. Its protocol
  `FormLayoutControl` requires `formHeight`, `bounds`, and `place(in:)`.
- `ButtonRow`: bottom-right aligned buttons. `rowHeight`, `buttonIndex(at:endingAt:labels:enabled:theme:)`, and
  `draw(labels:endingAt:mousePosition:enabled:theme:)`; the pointer highlights the
  enabled button under it.
- `IconToolbar`: bottom-left icon buttons. `bounds(itemCount:in:inset:)`,
  `buttonBounds(at:itemCount:in:inset:)`, `buttonIndex(at:itemCount:in:inset:)`,
  and `draw(itemCount:selectedIndex:mousePosition:in:inset:theme:showsBackground:drawIcon:)`.
  The host owns icons and selection; `drawIcon` receives index, bounds, and color.
- `MenuBar(menus:theme:)`: draws and drives menus plus `statusItems`, with
  `update(in:)`, `draw(in:)`, `open(menuNamed:)`, `close()`, `setDisabled`,
  `setChecked`, `setSelected(_:inGroup:)`, `isDisabled`, `isChecked`,
  `isSelected`, and `shortcutLabel`; `emphasizesFirstMenu`, `dropDownArea`,
  `drawStatusItem` customize it. `UIScript.Menu.merging(_:into:at:)` and
  `withUniqueHotkeys(_:settlingLast:)` help combine host and document menus.

### Legacy `.uis`

`UIScript(uisData:)` / `UIScript(uisContentsOf:)` read Maxis `.uis` into the same
model. Only broken syntax throws (`malformedUIS(line:reason:)`); most mismatches become
`conversionNotes` (unsupported tags/values, images it can't resolve, controls with no
size) and `ignoredAttributes`. The host should log both while integrating a file.

- Names ignore case, as in the original files. A control's legacy `id` becomes
  `legacyID`. Colors/fonts on a control become a style named after the control.
- `SetControlProperties` values become `UIScript.settings`, looked up by
  case-insensitive `setting(named:)`. `DialogSize` with a size sets the window;
  otherwise the window fits stated control sizes (not image-derived sizes).
- A setting with an image and position becomes a hidden `<Visual>`; one with
  position and size becomes a hidden `<Region>`. Show them with
  `view.setHidden(false, named:)`.
- Legacy quirks to expect: lists/text areas own their scroll bars (old sliders or
  arrows placed beside them do nothing and should be hidden); a slider's image is
  ignored and it gets a plain track/thumb; slider orientation follows the longer
  side; only `alignment=3` (center) is understood.
- `.uis` text references resolve through the same `resolveString` closure; SwiftCST's
  `UIText` reads the tables. Example:

```swift
let text = UIText(gameData: installURL.appendingPathComponent("gamedata"))
let script = try UIScript(uisContentsOf: uisURL)
let view = UIView(script: script) { resource in
    guard let id = resource.table.split(separator: ":").last.flatMap({ Int($0) }) else {
        return nil
    }
    return try? text.textIfPresent(for: id, key: resource.index)
}
```

## A correct host loop

```swift
let scale = InterfaceScale(1)   // in a real game, chosen with fits(room)
windows.workArea = Rectangle(
    x: 0, y: 0, width: scale.screenSize.x, height: scale.screenSize.y
)

while !WindowShouldClose() {
    // Interface input is in interface units. Check hover before update.
    let isOverInterface = windows.contains(scale.pointer)
    scale.apply { windows.update() }

    // The world gets what the interface left; world positions stay in raylib units.
    if IsMouseButtonPressed(.left), !isOverInterface,
       !windows.hasModal, !windows.tookInput {
        let worldPoint = GetMousePosition()
        // handle world click
    }

    // World keys: read focusedControl before update if sharing keys with the interface.
    if IsKeyPressed(.space), !windows.hasModal, !windows.tookInput,
       windows.frontWindow?.view?.focusedControl == nil {
        // handle game key
    }

    BeginDrawing()
    ClearBackground(Color(r: 18, g: 22, b: 27, a: 255))
    // draw the world here, unscaled
    scale.apply {
        windows.draw()
        windows.drawTooltip()   // always last
    }
    EndDrawing()
}
```

Keep world drawing out of `scale.apply`; wrap only the interface's update/open/draw
calls. The one exception is content a game draws inside a region or button face,
which is already inside Hudini's scale.

## Common failure map

| Symptom | Cause |
| --- | --- |
| `UIScriptError.unknownElement` or `invalidChild` | Guessed element or nesting. Check `UIX.md`; elements are strict. |
| A misspelled attribute does nothing | Unknown attributes are ignored, not errors. Log `script.ignoredAttributes`. |
| String shows `UIText:174` | `resolveString` returned `nil`; see `view.missingStrings`. |
| Image shows a red outline | `loadImage` returned `nil`; see `view.missingImages`. |
| Window opens under a HUD bar | Set `windows.workArea` to the usable rectangle. |
| Click passes through a window into the game | Check `windows.contains(pointer)` before `update()`, and `hasModal`/`tookInput` after. |
| Escape quits the game | `SetExitKey(.null)` after `InitWindow`. |
| Game key also acts on a focused control | Read `frontWindow?.view?.focusedControl` before `update()`; check `tookInput` after. |
| Nothing draws / crashes on open | `InitWindow` must precede loading fonts/images or measuring text. |
| Main-actor error | Missing `.defaultIsolation(MainActor.self)` or `@MainActor` on your drawing code. |
| `UIView` ambiguous | Another module (UIKit) also defines it; write `Hudini.UIView`. |
| Linux stops about `libxml2.so.2` | Install/ship libxml2; FoundationXML links it at runtime. |
| Tab doesn't reach tabs or sidebar rows | Only a `WindowFrame` (or manager) draws and adds those rows to the Tab order; a bare `UIView` does not. |
| Title bar and contents look mismatched after theme change | Set both `window.theme` and `window.view?.theme` (and reload fonts after a scale change). |
