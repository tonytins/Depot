import DepotCore
import Foundation
import Hudini

/// What to draw and where to put the picture: one line of `depot-render --serve`'s input, or its command line.
///
/// A request names its document by `path`, or carries its text in `document`, which is how Depot draws text that
/// hasn't been saved. Exactly one of the two is given.
public struct RenderRequest: Codable, Sendable, Equatable {
    /// The document's text, for a document that isn't on disk, or isn't saved.
    public var document: String?
    /// A document on disk.
    public var path: String?
    /// How the document is written. Without it, a path ending in `.uis` is a `.uis` file, and anything else UIScript.
    public var format: DocumentFormat?
    /// The look to draw in, `depot` unless given.
    public var theme: ThemeName?
    /// The title a window's bar shows, the document's file name unless given.
    public var title: String?
    /// The folder the document's image paths are relative to, the document's own folder unless given.
    public var directory: String?
    /// The folder of the game the document is in, which the scenes it places have to be in. Without it, they have to be in
    /// the document's own.
    public var game: String?
    /// A Hudini appearance file the document is read with, as a game reads its windows. Its image paths are relative
    /// to its own folder. A `.uis` file reads without one.
    public var appearance: String?
    /// The tab to show, by name, the document's first unless given. Its toolbar item shows held down, and only its
    /// controls and visuals, and those in no tab, are drawn.
    public var tab: String?
    /// The pane to show, by name, the document's first unless given, as the tab is.
    public var pane: String?
    /// How far down each scrolling page is, in pixels, by the page's name. One that's left out is at its top, and a page
    /// goes no further than its end.
    public var scroll: [String: Float]?
    /// What to bring into view on its scrolling page, by name, one after another as someone scrolling to each would.
    /// Each page starts from where `scroll` puts it.
    public var reveal: [String]?
    /// Where to write the PNG.
    public var output: String

    public init(
        document: String? = nil,
        path: String? = nil,
        format: DocumentFormat? = nil,
        theme: ThemeName? = nil,
        title: String? = nil,
        directory: String? = nil,
        game: String? = nil,
        appearance: String? = nil,
        tab: String? = nil,
        pane: String? = nil,
        scroll: [String: Float]? = nil,
        reveal: [String]? = nil,
        output: String
    ) {
        self.document = document
        self.path = path
        self.format = format
        self.theme = theme
        self.title = title
        self.directory = directory
        self.game = game
        self.appearance = appearance
        self.tab = tab
        self.pane = pane
        self.scroll = scroll
        self.reveal = reveal
        self.output = output
    }

    /// The document read, checked, and ready to draw.
    public struct Resolved: Sendable {
        public let document: InterfaceDocument
        /// The look asked for, before the document's appearance goes over it.
        public let look: InterfaceTheme
        public let title: String
        /// The toolbar item of the tab to show, or `nil` for the document's first.
        public let tabItem: String?
        /// The pane to show, or `nil` for the document's first.
        public let pane: String?
        /// How far down each scrolling page is, by its name.
        public let scroll: [String: Float]
        /// What to bring into view on its scrolling page, in order.
        public let reveal: [String]
        public let output: URL

        /// Shows the requested tab, pane, and part of each page in `view`, which is made from `document`, with
        /// ``ExampleRows`` where its instances repeat.
        @MainActor
        public func show(in view: UIView) {
            ExampleRows.fill(view, of: document.script)
            if let tabItem {
                view.setSelected(true, named: tabItem)
            }
            if let pane {
                view.setSelected(true, named: pane)
            }
            scroll.forEach { view.setScrollOffset($0.value, named: $0.key) }
            // What repeats is where its rows are.
            reveal.forEach { view.scrollIntoView(ExampleRows.names(of: $0, in: view).first ?? $0) }
        }
    }

    /// Reads the document the request names, refusing a request that doesn't make sense.
    public func resolve() throws -> Resolved {
        guard !output.isEmpty else {
            throw RenderError.invalidRequest("it doesn't say where to write the picture (output)")
        }

        let folder = directory.map { URL(fileURLWithPath: $0, isDirectory: true) }
        let gameFolder = game.map { URL(fileURLWithPath: $0, isDirectory: true) }
        let appearanceURL = appearance.map { URL(fileURLWithPath: $0) }
        let pathURL = path.map { URL(fileURLWithPath: $0) }
        let read: InterfaceDocument
        switch (document, pathURL) {
        case let (text?, nil):
            read = try InterfaceDocument(
                data: Data(text.utf8), format: format ?? .uix, appearance: appearanceURL, imageDirectory: folder,
                scenes: folder.map { SceneFolder(ofDocumentIn: $0, game: gameFolder) }
            )
        case let (nil, url?):
            read = try InterfaceDocument(
                contentsOf: url, format: format, appearance: appearanceURL, imageDirectory: folder, game: gameFolder
            )
        case (nil, nil):
            throw RenderError.invalidRequest("it names no document (document or path)")
        case (_?, _?):
            throw RenderError.invalidRequest("it gives both a document and a path; give one")
        }
        let script = read.script

        // A tab is shown by selecting the toolbar item that names it, as a click on it would.
        var tabItem: String?
        if let tab {
            guard let item = script.toolbarItems.first(where: { $0.tab == tab }) else {
                throw RenderError.invalidRequest("it shows the tab \"\(tab)\", which the document doesn't have")
            }
            tabItem = item.name
        }
        if let pane, script.sidebar?.panes.contains(where: { $0.name == pane }) != true {
            throw RenderError.invalidRequest("it shows the pane \"\(pane)\", which the document doesn't have")
        }
        let placed = Set(
            script.boxes.map(\.name) + script.stacks.map(\.name) + script.scrolls.map(\.name)
                + script.visuals.map(\.name) + script.controls.map(\.name) + script.instances.map(\.name)
                + script.repeaters.map(\.name)
        ).filter { !script.isInside($0) }
        if let name = reveal?.first(where: { !placed.contains($0) }) {
            throw RenderError.invalidRequest("it reveals \"\(name)\", which the document doesn't have")
        }

        // In an order of their own, so the same request always names the same one.
        if let name = scroll?.keys.sorted().first(where: { script.scroll(named: $0) == nil || script.isInside($0) }) {
            throw RenderError.invalidRequest("it scrolls \"\(name)\", which isn't a page in the document")
        }

        return Resolved(
            document: read,
            look: (theme ?? .depot).theme,
            title: title ?? pathURL?.deletingPathExtension().lastPathComponent ?? "",
            tabItem: tabItem,
            pane: pane,
            scroll: scroll ?? [:],
            reveal: reveal ?? [],
            output: URL(fileURLWithPath: output)
        )
    }
}

/// A look a document can be drawn in.
public enum ThemeName: String, Codable, Sendable, CaseIterable {
    /// Hudini's standard look, what a game gets when it doesn't choose one.
    case standard
    /// Its light twin, what a light game gets.
    case standardLight = "standard-light"
    /// The look Depot gives new documents.
    case depot
    /// The light twin of `depot`.
    case depotLight = "depot-light"

    /// The look: one of Hudini's standard ones, or one of Depot's own (`DepotLooks`).
    public var theme: InterfaceTheme {
        switch self {
        case .standard: .standard
        case .standardLight: .standardLight
        case .depot: DepotLooks.theme(.dark)
        case .depotLight: DepotLooks.theme(.light)
        }
    }
}

/// Why a document that reads couldn't be drawn. One that doesn't read is a `DocumentError`.
public enum RenderError: Error, LocalizedError, Equatable {
    /// The request doesn't make sense.
    case invalidRequest(String)
    /// The document's size can't be drawn.
    case unsupportedSize(width: Float, height: Float)
    /// raylib couldn't open its window, usually because there's no display.
    case noDisplay
    /// raylib couldn't make or save the picture.
    case drawingFailed(String)

    public var errorDescription: String? {
        switch self {
        case let .invalidRequest(reason):
            "The request can't be drawn: \(reason)."
        case let .unsupportedSize(width, height):
            "The document is \(width) by \(height) pixels; depot-render draws from 1 to \(FrameMap.maximumSide) on each side."
        case .noDisplay:
            "Couldn't open a window to draw in. depot-render needs a display, such as an Xvfb one, even though its window stays hidden."
        case let .drawingFailed(reason):
            "Couldn't draw the document: \(reason)."
        }
    }
}

extension RenderRequest {
    /// Says what's wrong with a request line that didn't decode, in words rather than Codable's.
    public static func explain(_ error: DecodingError) -> String {
        func field(_ path: [any CodingKey]) -> String {
            path.map(\.stringValue).joined(separator: ".")
        }
        switch error {
        case let .keyNotFound(key, _):
            return "The request has no \(key.stringValue)."
        case let .typeMismatch(_, context), let .valueNotFound(_, context):
            return "The request's \(field(context.codingPath)) isn't the right kind of value."
        case let .dataCorrupted(context) where !context.codingPath.isEmpty:
            let choices = field(context.codingPath) == "theme"
                ? ThemeName.allCases.map(\.rawValue)
                : DocumentFormat.allCases.map(\.rawValue)
            return "The request's \(field(context.codingPath)) isn't one depot-render knows; it takes "
                + choices.joined(separator: ", ") + "."
        case .dataCorrupted:
            return "The request isn't a JSON object on one line."
        @unknown default:
            return "The request isn't one depot-render understands."
        }
    }
}
