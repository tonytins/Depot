import Foundation
import Hudini
import Raylib

/// A UIScript or `.uis` document, read with the appearance its game's documents share, and where its files are.
///
/// The canvas and the player both open documents this way, so what's designed is what plays.
public struct InterfaceDocument: Sendable {
    /// What Hudini read.
    public let script: UIScript
    /// The appearance it was read with, whose themes and fonts it's shown in, or `nil` for none or a `.uis` file.
    public let appearance: Appearance?
    /// What's written in it, in order, for one that places scenes, and nothing for any other.
    public let written: [WrittenElement]
    /// The folder its own images are relative to.
    public let imageDirectory: URL?
    /// The appearance's folder, where its fonts are, and its images when the document's folder hasn't them.
    public let appearanceDirectory: URL?

    /// The largest document or scene read, in bytes, far beyond any real interface, so a runaway one is refused rather than read.
    public static let maximumSize = 4 * 1024 * 1024

    /// Reads a document on disk, and the scenes it places. Its images are relative to its own folder unless
    /// `imageDirectory` says otherwise.
    ///
    /// - Parameter game: The folder of the game it's in, which its scenes have to be in too, or `nil` for its own.
    /// - Throws: ``DocumentError``, saying which file it's about.
    public init(
        contentsOf url: URL, format: DocumentFormat? = nil, appearance: URL? = nil, imageDirectory: URL? = nil, game: URL? = nil
    ) throws {
        let data = try Self.data(at: url)
        let folder = url.deletingLastPathComponent()
        try self.init(
            data: data,
            format: format ?? DocumentFormat(of: url),
            appearance: appearance,
            imageDirectory: imageDirectory ?? folder,
            scenes: SceneFolder(ofDocumentIn: folder, game: game)
        )
    }

    /// Reads a document from its text.
    ///
    /// - Parameters:
    ///   - appearance: The appearance's file. A `.uis` file is read without one, though it still has to be readable.
    ///   - imageDirectory: The folder the document's images are relative to. Without one, they're looked for only in the
    ///     appearance's.
    ///   - scenes: Where the scenes it places are. Without it, a document that places one is refused.
    /// - Throws: ``DocumentError``.
    public init(
        data: Data, format: DocumentFormat = .uix, appearance url: URL? = nil, imageDirectory: URL? = nil, scenes: SceneFolder? = nil
    ) throws {
        guard data.count <= Self.maximumSize else {
            throw DocumentError.tooLarge(bytes: data.count)
        }
        let shared: Appearance?
        do {
            shared = try url.map { try Appearance(contentsOf: $0) }
        } catch {
            throw DocumentError.unreadableAppearance(url?.path ?? "", reason: error.localizedDescription)
        }
        do {
            script = try format == .uis ? UIScript(uisData: data) : UIScript(data: data, appearance: shared) { path in
                guard let scenes else {
                    throw SceneError.noFolder
                }
                return try scenes.data(at: path)
            }
        } catch {
            throw DocumentError.unreadableDocument(error.localizedDescription)
        }
        written = script.instances.isEmpty && script.repeaters.isEmpty ? [] : WrittenElement.all(in: data)
        appearance = format == .uis ? nil : shared
        self.imageDirectory = imageDirectory
        appearanceDirectory = url?.deletingLastPathComponent()
    }

    /// Reads a file's contents.
    ///
    /// - Throws: ``DocumentError/unreadable(_:reason:)``.
    public static func data(at url: URL) throws -> Data {
        do {
            return try Data(contentsOf: url)
        } catch {
            throw DocumentError.unreadable(url.path, reason: error.localizedDescription)
        }
    }

    /// The theme it's shown in: `look`, then the appearance's own themes over it, the one for any look and the one for
    /// this look's mode, then the appearance's fonts.
    public func theme(over look: InterfaceTheme, loadFont: (UIScript.FontResource) -> Font?) -> InterfaceTheme {
        appearance.map { look.withAppearance($0, mode: look.isDark ? .dark : .light, loadFont: loadFont) } ?? look
    }
}

/// How a document is written.
public enum DocumentFormat: String, Codable, Sendable, CaseIterable {
    /// UIScript, the XML format Hudini keeps the spec of.
    case uix
    /// Maxis' interface script, which Hudini reads and Depot only shows.
    case uis

    /// The format a file's extension says: `.uis` for that, and UIScript for anything else.
    public init(of url: URL) {
        self = url.pathExtension.lowercased() == "uis" ? .uis : .uix
    }
}

/// What a document describes, by its root element.
public enum DocumentKind: String, Codable, Sendable {
    /// A `<Window>`, in a frame with a title bar.
    case window
    /// A `<Panel>`, pinned to a screen edge, with no title bar.
    case panel
    /// A `<Drawer>`, against its edge with the handle that closes it.
    case drawer
    /// A `<Shell>`, which takes the whole screen.
    case shell
    /// A `<Scene>`, which other documents place, with nothing of its own around it.
    case scene

    public init(of script: UIScript) {
        self = switch script.role {
        case .window, .statusItem: .window
        case .panel: .panel
        case .drawer: .drawer
        case .shell: .shell
        case .scene: .scene
        }
    }
}

/// Why a document couldn't be read.
public enum DocumentError: Error, LocalizedError, Equatable {
    /// Its file couldn't be read.
    case unreadable(String, reason: String)
    /// Hudini refuses it.
    case unreadableDocument(String)
    /// Its appearance couldn't be read, or Hudini refuses it.
    case unreadableAppearance(String, reason: String)
    /// It's larger than ``InterfaceDocument/maximumSize``.
    case tooLarge(bytes: Int)

    public var errorDescription: String? {
        switch self {
        case let .unreadable(path, reason):
            "Couldn't read \(path): \(reason)"
        case let .unreadableDocument(reason):
            "Hudini can't read the document: \(reason)"
        case let .unreadableAppearance(path, reason):
            "Hudini can't read the appearance \(path): \(reason)"
        case let .tooLarge(bytes):
            "The document is \(bytes) bytes, more than the \(InterfaceDocument.maximumSize) Depot reads."
        }
    }
}
