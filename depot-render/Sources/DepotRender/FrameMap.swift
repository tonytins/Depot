import DepotCore
import Hudini
import Raylib

/// Where Hudini places everything a document draws, so Depot can select and move what it shows.
///
/// Positions are in the picture's pixels, from its top-left corner. A window's picture includes the title bar and
/// sidebar Hudini's `WindowFrame` draws, so its controls sit below the one and beside the other. A drawer's and a shell's
/// include theirs too.
public struct FrameMap: Codable, Sendable, Equatable {
    /// The largest side of a picture, in pixels.
    public static let maximumSide: Float = 8192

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

        /// The part both cover, which has no size when they don't meet.
        func shared(with other: Rect) -> Rect {
            let left = max(x, other.x), top = max(y, other.y)
            let right = min(x + width, other.x + other.width), bottom = min(y + height, other.y + other.height)
            return Rect(x: left, y: top, width: max(0, right - left), height: max(0, bottom - top))
        }
    }

    /// A visual, control, box, stack, or scrolling page.
    public struct Element: Codable, Sendable, Equatable {
        /// Its name in the document.
        public var name: String
        /// Its element in the document, such as `Button`, `Visual`, or `HStack`.
        public var element: String
        /// Where Hudini places it. On a scrolling page, that can be past the page's edges.
        public var frame: Rect
        /// The part of `frame` its scrolling page shows, when the page cuts it off.
        public var clip: Rect?
        /// Whether the picture doesn't show it: it starts hidden, it's in a tab or pane that isn't shown, it's in a
        /// grid that has no cell for it, its page is scrolled away from it, or it's a box around an empty stack. What's
        /// in something that isn't shown isn't either.
        public var hidden: Bool
        /// How far down a scrolling page is, in pixels, and how far down it goes, which is 0 when all of it fits. Nothing
        /// else has either.
        public var scrolled: Float?
        public var scrollable: Float?

        public init(
            name: String, element: String, frame: Rect, clip: Rect? = nil, hidden: Bool, scrolled: Float? = nil,
            scrollable: Float? = nil
        ) {
            self.name = name
            self.element = element
            self.frame = frame
            self.clip = clip
            self.hidden = hidden
            self.scrolled = scrolled
            self.scrollable = scrollable
        }
    }

    /// What the document describes. A panel's picture has no title bar, a drawer's has its handle, and what a shell doesn't
    /// draw on is left clear.
    public var kind: DocumentKind
    /// The picture's size.
    public var width: Float
    public var height: Float
    /// The area the document's own content is drawn in: below any title bar or top bar, and beside any sidebar or
    /// handle.
    public var content: Rect
    /// Where the sidebar is drawn, for a window or shell with one.
    public var sidebar: Rect?
    /// The tab shown, for a document with tabs.
    public var tab: String?
    /// The pane shown, for a document with a sidebar of panes, unless none is.
    public var pane: String?
    /// What isn't on a scrolling page, then each page and what's on it. In both, boxes come first, then stacks, which
    /// draw nothing of their own, then visuals, then controls. Hudini draws in that order, so later ones are in front.
    public var elements: [Element]
    /// Images the document names that couldn't be loaded, which Hudini outlines in red.
    public var missingImages: [String]
    /// Strings the document names that depot-render can't look up, which show their table and index.
    public var missingStrings: [String]
    /// Attributes Hudini didn't recognize and ignored, as `element.attribute (line n)`.
    public var ignoredAttributes: [String]
    /// What a `.uis` file held that Hudini couldn't represent, as `line n: message`.
    public var notes: [String]

    /// Works out where everything on `stage` is drawn. This needs no window, but Hudini's views live on the main actor,
    /// so it runs there too.
    @MainActor
    init(_ stage: Stage) throws {
        let view = stage.view
        let script = stage.script
        kind = stage.kind
        width = stage.size.x
        height = stage.size.y
        guard (1...Self.maximumSide).contains(width), (1...Self.maximumSide).contains(height) else {
            throw RenderError.unsupportedSize(width: width, height: height)
        }
        let content = Rect(stage.content)
        self.content = content
        sidebar = script.sidebar.map {
            Rect(x: content.x - $0.width, y: content.y, width: $0.width, height: content.height)
        }
        tab = view.selectedTab
        pane = view.selectedPane
        elements = Self.elements(on: stage)
        missingImages = view.missingImages
        missingStrings = view.missingStrings
        ignoredAttributes = script.ignoredAttributes.map { "\($0.element).\($0.attribute) (line \($0.line))" }
        notes = script.conversionNotes.map { "line \($0.line): \($0.message)" }
    }

    @MainActor
    private static func elements(on stage: Stage) -> [Element] {
        let view = stage.view
        let script = stage.script
        let origin = Vector2(x: stage.content.x, y: stage.content.y)
        let contents = contents(of: script)
        let away = away(script: script, view: view, origin: origin, contents: contents)
        // Which page everything on one is on, however deep it is in the page's forms, stacks, and grids.
        let pages = script.scrolls.reduce(into: [String: String]()) { pages, scroll in
            for name in held(by: scroll.contents, contents: contents) {
                pages[name] = scroll.name
            }
        }

        func element(_ name: String, _ tag: String) -> Element? {
            guard let bounds = view.bounds(named: name, at: origin) else {
                return nil
            }
            let frame = Rect(bounds)
            let shown = pages[name].flatMap { view.bounds(named: $0, at: origin) }
                .map { frame.shared(with: Rect($0)) } ?? frame
            let isScrolledAway = shown != frame && (shown.width == 0 || shown.height == 0)
            return Element(
                name: name,
                element: tag,
                frame: frame,
                clip: shown == frame ? nil : shown,
                hidden: away.contains(name) || isScrolledAway,
                scrolled: view.scrollOffset(named: name),
                scrollable: furthest(down: name, in: view)
            )
        }
        func elements(onPage page: String?) -> [Element] {
            let boxes = script.boxes.map { ($0.name, "Box") }
            let stacks = script.stacks.map { ($0.name, $0.axis == .horizontal ? "HStack" : "VStack") }
            let visuals = script.visuals.map { ($0.name, "Visual") }
            let controls = script.controls.map { ($0.name, tag(of: $0.type)) }
            return (boxes + stacks + visuals + controls)
                .filter { pages[$0.0] == page }
                .compactMap { element($0.0, $0.1) }
        }
        return elements(onPage: nil) + script.scrolls.flatMap { scroll in
            [element(scroll.name, "Scroll")].compactMap(\.self) + elements(onPage: scroll.name)
        }
    }

    /// How far down a page goes, or `nil` for anything else. Hudini stops at the end, so this goes there and back.
    @MainActor
    private static func furthest(down page: String, in view: UIView) -> Float? {
        guard let now = view.scrollOffset(named: page) else {
            return nil
        }
        defer { view.setScrollOffset(now, named: page) }
        view.setScrollOffset(.greatestFiniteMagnitude, named: page)
        return view.scrollOffset(named: page)
    }

    /// What each container that isn't a tab or pane holds directly, by the container's name.
    private static func contents(of script: UIScript) -> [String: [String]] {
        var contents: [String: [String]] = [:]
        script.forms.forEach { contents[$0.name] = $0.contents }
        script.stacks.forEach { contents[$0.name] = $0.contents }
        script.scrolls.forEach { contents[$0.name] = $0.contents }
        script.controls.forEach { contents[$0.name] = $0.grid?.contents }
        return contents
    }

    /// `names`, and everything in them, however deep.
    private static func held(by names: some Sequence<String>, contents: [String: [String]]) -> Set<String> {
        var held: Set<String> = []
        var waiting = Array(names)
        while let name = waiting.popLast() {
            if held.insert(name).inserted {
                waiting += contents[name] ?? []
            }
        }
        return held
    }

    /// What the picture leaves out: what's hidden, what the tabs and panes that aren't shown hold, controls their grid
    /// has no cell for, everything in any of those, and boxes around a stack with nothing in it.
    @MainActor
    private static func away(script: UIScript, view: UIView, origin: Vector2, contents: [String: [String]]) -> Set<String> {
        let notChosen = script.tabs.filter { $0.name != view.selectedTab }.flatMap(\.contents)
            + (script.sidebar?.panes ?? []).filter { $0.name != view.selectedPane }.flatMap(\.contents)
        // Hudini says which controls it shows, and which cells fit is its own to work out.
        let controls = view.snapshot(at: origin).filter { !$0.isShown }.map(\.name)
        let visuals = script.visuals.map(\.name).filter { view.isHidden(named: $0) }
        var away = held(by: notChosen + controls + visuals, contents: contents)
        for box in script.boxes {
            guard let stack = box.around else {
                continue
            }
            if away.contains(stack) || view.bounds(named: stack, at: origin).map({ $0.height > 0 }) != true {
                away.insert(box.name)
            }
        }
        return away
    }

    /// The element a control is written as.
    static func tag(of type: UIScript.ControlType) -> String {
        switch type {
        case .text: "Text"
        case .formattedText: "FormattedText"
        case .button: "Button"
        case .checkbox: "Checkbox"
        case .popup: "Popup"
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
