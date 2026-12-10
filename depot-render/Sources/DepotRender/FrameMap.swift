import Hudini
import Raylib

/// Where Hudini places everything a document draws, so Depot can select and move what it shows.
///
/// Positions are in the picture's pixels, from its top-left corner. A window's picture includes the title bar and
/// sidebar Hudini's `WindowFrame` draws, so its controls sit below the one and beside the other.
public struct FrameMap: Codable, Sendable, Equatable {
    /// The largest side of a picture, in pixels.
    public static let maximumSide: Float = 8192

    /// What the document describes.
    public enum Kind: String, Codable, Sendable {
        /// A `<Window>`, drawn in a `WindowFrame`.
        case window
        /// A `<Panel>`, pinned to a screen edge, with no title bar.
        case panel
    }

    /// A rectangle in the picture.
    public struct Rect: Codable, Sendable, Equatable {
        public var x: Float
        public var y: Float
        public var width: Float
        public var height: Float

        public init(x: Float, y: Float, width: Float, height: Float) {
            self.x = x
            self.y = y
            self.width = width
            self.height = height
        }

        init(_ rectangle: Rectangle) {
            self.init(x: rectangle.x, y: rectangle.y, width: rectangle.width, height: rectangle.height)
        }
    }

    /// One visual or control.
    public struct Element: Codable, Sendable, Equatable {
        /// Its name in the document.
        public var name: String
        /// Its element in the document, such as `Button` or `Visual`.
        public var element: String
        /// Where Hudini draws it.
        public var frame: Rect
        /// Whether the picture doesn't show it: it starts hidden, it's in a tab or pane that isn't shown, or it's in a
        /// grid that isn't shown or has no cell for it.
        public var hidden: Bool
    }

    public var kind: Kind
    /// The picture's size.
    public var width: Float
    public var height: Float
    /// The area the document's own content is drawn in: below the title bar and beside the sidebar for a window,
    /// everything for a panel.
    public var content: Rect
    /// Where the sidebar is drawn, for a window with one.
    public var sidebar: Rect?
    /// The tab shown, for a document with tabs.
    public var tab: String?
    /// The pane shown, for a document with a sidebar of panes, unless none is.
    public var pane: String?
    /// The visuals, then the controls, in the order they're drawn.
    public var elements: [Element]
    /// Images the document names that couldn't be loaded, which Hudini outlines in red.
    public var missingImages: [String]
    /// Strings the document names that depot-render can't look up, which show their table and index.
    public var missingStrings: [String]
    /// Attributes Hudini didn't recognize and ignored, as `element.attribute (line n)`.
    public var ignoredAttributes: [String]
    /// What a `.uis` file held that Hudini couldn't represent, as `line n: message`.
    public var notes: [String]

    /// Works out where `view`, made from `script`, draws everything. This needs no window, but Hudini's views live on
    /// the main actor, so it runs there too.
    @MainActor
    public init(script: UIScript, view: UIView) throws {
        kind = script.panelEdge == nil ? .window : .panel
        let titleHeight = kind == .window ? Float(WindowFrame.titleHeight) : 0
        let sidebarWidth = kind == .window ? script.sidebar?.width ?? 0 : 0
        width = view.windowSize.x + sidebarWidth
        height = view.windowSize.y + titleHeight
        guard (1...Self.maximumSide).contains(width), (1...Self.maximumSide).contains(height) else {
            throw RenderError.unsupportedSize(width: width, height: height)
        }
        // Where the view goes is Hudini's to say, so the map can't drift from what's drawn.
        let area = kind == .window
            ? WindowFrame(view: view).viewBounds(in: Rectangle(x: 0, y: 0, width: width, height: height))
            : Rectangle(x: 0, y: 0, width: width, height: height)
        content = Rect(area)
        sidebar = sidebarWidth > 0 ? Rect(x: 0, y: titleHeight, width: sidebarWidth, height: view.windowSize.y) : nil
        tab = view.selectedTab
        pane = view.selectedPane

        let origin = Vector2(x: area.x, y: area.y)
        let away = Self.away(script: script, view: view, origin: origin)
        func element(_ name: String, _ tag: String) -> Element? {
            guard let bounds = view.bounds(named: name, at: origin) else {
                return nil
            }
            return Element(name: name, element: tag, frame: Rect(bounds), hidden: view.isHidden(named: name) || away.contains(name))
        }
        elements = script.visuals.compactMap { element($0.name, "Visual") }
            + script.controls.compactMap { element($0.name, Self.tag(of: $0.type)) }
        missingImages = view.missingImages
        missingStrings = view.missingStrings
        ignoredAttributes = script.ignoredAttributes.map { "\($0.element).\($0.attribute) (line \($0.line))" }
        notes = script.conversionNotes.map { "line \($0.line): \($0.message)" }
    }

    /// What the picture leaves out though it isn't hidden by name, as the spec says a host hides it: what the tabs and
    /// panes that aren't shown hold, and what a grid holds when the grid isn't shown or has no cell for it. A grid
    /// sits in a tab or pane, never the other way round, so tabs and panes are settled before grids.
    @MainActor
    static func away(script: UIScript, view: UIView, origin: Vector2) -> Set<String> {
        var away = Set(
            script.tabs.filter { $0.name != view.selectedTab }.flatMap(\.contents)
                + (script.sidebar?.panes ?? []).filter { $0.name != view.selectedPane }.flatMap(\.contents)
        )
        for control in script.controls {
            guard let grid = control.grid else {
                continue
            }
            if away.contains(control.name) || view.isHidden(named: control.name) {
                away.formUnion(grid.contents)
                continue
            }
            // Hudini says which cells fit the grid as it's drawn, which can be smaller than its document says.
            guard let bounds = view.bounds(named: control.name, at: origin) else {
                continue
            }
            let fits = grid.capacity(width: bounds.width, height: bounds.height)
            away.formUnion(grid.contents.dropFirst(fits))
        }
        return away
    }

    /// The element a control is written as.
    static func tag(of type: UIScript.ControlType) -> String {
        switch type {
        case .text: "Text"
        case .formattedText: "FormattedText"
        case .button: "Button"
        case .textField: "TextField"
        case .textArea: "TextArea"
        case .list: "List"
        case .slider: "Slider"
        case .progressBar: "ProgressBar"
        case .region: "Region"
        case .grid: "Grid"
        }
    }
}
