import Foundation
#if canImport(FoundationXML)
import FoundationXML
#endif
import Hudini

/// A game made in Depot: a folder of documents and art, with a `game.xml` that says what it is.
///
/// Everything the game file names is inside the folder, so the folder is the whole game, and can be moved or shared.
public struct Game: Sendable, Equatable {
    /// The name of the file that makes a folder a game.
    public static let fileName = "game.xml"
    /// The newest version of the game file read.
    public static let supportedVersion = 1

    /// What the game is called, which its window's title bar shows.
    public let name: String
    /// What tells the game apart from others, which what it remembers is kept under. It's made from the name when the file
    /// doesn't say, so a game that's renamed needs one to go on remembering.
    public let id: String
    /// The game's folder.
    public let folder: URL
    /// What reads the files in it.
    public let files: GameFiles
    /// The document it starts with.
    public let start: URL
    /// The appearance its documents share.
    public let appearance: URL?
    /// The PNG picture it's known by, which its window and its exported app have, or `nil` for none that can be used.
    public let icon: URL?
    /// Whether it starts light or dark, which picks the appearance's theme.
    public let mode: Appearance.Theme.Mode
    /// What the file says that this version doesn't know, as `Element.attribute (line n)` or `Element (line n)`, and an icon that
    /// can't be used, with the reason. The game plays without it.
    public let ignored: [String]

    /// Reads a game from its folder, or from its `game.xml`.
    ///
    /// - Throws: ``GameError``, or ``DocumentError`` when the file can't be read.
    public init(contentsOf url: URL) throws {
        var isFolder: ObjCBool = false
        let exists = FileManager.default.fileExists(atPath: url.path, isDirectory: &isFolder)
        let file = isFolder.boolValue ? url.appendingPathComponent(Self.fileName) : url
        if exists, isFolder.boolValue, !FileManager.default.fileExists(atPath: file.path) {
            throw GameError.notAGame(url.path)
        }
        try self.init(data: GameFiles.onDisk.data(at: file), folder: file.deletingLastPathComponent())
    }

    /// Reads a packed game.
    ///
    /// - Throws: ``GameError``.
    public init(packed files: GameFiles) throws {
        let file = GameFiles.packedFolder.appendingPathComponent(Self.fileName)
        guard files.contains(file) else {
            throw GameError.notAGame("The packed game")
        }
        try self.init(data: files.data(at: file), folder: GameFiles.packedFolder, files: files)
    }

    /// Reads a game file's text, for the game in `folder`, whose files `files` reads.
    ///
    /// - Throws: ``GameError``.
    public init(data: Data, folder: URL, files: GameFiles = .onDisk) throws {
        let root = try GameFileReader.root(of: data)
        guard root.name == "Game" else {
            throw GameError.invalid("its root element must be <Game>, not <\(root.name)>", line: root.line)
        }
        guard let written = root["version"], let version = Int(written), version >= 1 else {
            throw GameError.invalid("<Game> needs a version, such as version=\"1\"", line: root.line)
        }
        guard version <= Self.supportedVersion else {
            throw GameError.tooNew(version: version)
        }
        guard let name = root["name"]?.trimmingCharacters(in: .whitespacesAndNewlines), !name.isEmpty else {
            throw GameError.invalid("<Game> needs a name", line: root.line)
        }
        guard let start = root["start"] else {
            throw GameError.invalid("<Game> needs a start, the document it opens with", line: root.line)
        }
        guard let id = root["id"].map({ Self.isID($0) ? $0 : nil }) ?? Self.id(from: name) else {
            throw GameError.invalid(
                "<Game> needs an id of up to 100 letters, digits, dots, dashes, and underscores, starting with a letter or digit",
                line: root.line
            )
        }
        var mode = Appearance.Theme.Mode.dark
        if let written = root["mode"] {
            guard let known = Appearance.Theme.Mode(rawValue: written) else {
                throw GameError.invalid("mode is \"\(written)\", and has to be light or dark", line: root.line)
            }
            mode = known
        }

        self.name = name
        self.id = id
        self.folder = folder
        self.files = files
        self.mode = mode
        func file(_ path: String, as attribute: String) throws -> URL {
            do {
                return try Self.file(path, in: folder, of: files)
            } catch {
                throw GameError.invalid("\(attribute) is \(error.reason)", line: root.line)
            }
        }
        self.start = try file(start, as: "start")
        appearance = try root["appearance"].map { try file($0, as: "appearance") }
        var unusable: [String] = []
        // It's how the game looks from outside, so there's a game without it.
        do {
            icon = try root["icon"].map { try Self.iconFile($0, in: folder, of: files) }
        } catch {
            icon = nil
            unusable.append("Game.icon (line \(root.line)), since \(error.localizedDescription)")
        }
        let known: Set = ["version", "name", "id", "start", "appearance", "icon", "mode"]
        ignored = unusable + root.attributes.keys.filter { !known.contains($0) }.sorted().map { "Game.\($0) (line \(root.line))" }
            + root.children.map { "\($0.name) (line \($0.line))" }
    }

    /// Reads one of the game's documents, with its appearance.
    ///
    /// - Throws: ``DocumentError``.
    public func document(at url: URL) throws -> InterfaceDocument {
        try InterfaceDocument(contentsOf: url, appearance: appearance, game: folder, files: files)
    }

    /// Reads the document the game starts with.
    ///
    /// - Throws: ``DocumentError``, or ``GameError/startIsntAShell(_:)``.
    public func startDocument() throws -> InterfaceDocument {
        let document = try document(at: start)
        // Anything else needs a screen under it, which is what a shell is.
        guard DocumentKind(of: document.script) == .shell else {
            throw GameError.startIsntAShell(start.lastPathComponent)
        }
        return document
    }

    /// The look the game's appearance goes over: Hudini's standard one, light or dark.
    public var look: InterfaceTheme {
        mode == .dark ? .standard : .standardLight
    }

    /// The file a game means by a path, which is from its folder.
    ///
    /// A game that reached outside its folder would break when it's moved, or show a file it has no business with.
    ///
    /// - Throws: ``PathError`` when it isn't in the folder, or isn't there.
    public func file(_ path: String) throws(PathError) -> URL {
        try Self.file(path, in: folder, of: files)
    }

    private static func file(_ path: String, in folder: URL, of files: GameFiles) throws(PathError) -> URL {
        let parts = path.split(separator: "/", omittingEmptySubsequences: false)
        guard !path.isEmpty, !path.hasPrefix("/"), !parts.contains("..") else {
            throw .outside(path)
        }
        let url = folder.appendingPathComponent(path)
        guard files.contains(url) else {
            throw .missing(path)
        }
        return url
    }

    private static func iconFile(_ path: String, in folder: URL, of files: GameFiles) throws(PathError) -> URL {
        let url = try file(path, in: folder, of: files)
        guard url.pathExtension.lowercased() == "png" else {
            throw .notAPNG(path)
        }
        return url
    }

    /// Why a path isn't one of a game's files, or not one that can be used.
    public enum PathError: Error, LocalizedError, Equatable {
        case outside(String)
        case missing(String)
        case notAPNG(String)

        var reason: String {
            switch self {
            case let .outside(path): "\"\(path)\", and has to be a file in the game's folder"
            case let .missing(path): "\"\(path)\", which isn't in the game's folder"
            case let .notAPNG(path): "\"\(path)\", and has to be a PNG picture"
            }
        }

        public var errorDescription: String? {
            switch self {
            case let .outside(path): "\"\(path)\" has to be a file in the game's folder"
            case let .missing(path): "\"\(path)\" isn't in the game's folder"
            case let .notAPNG(path): "\"\(path)\" has to be a PNG picture"
            }
        }
    }

    // It names a folder, on every system.
    private static func isID(_ text: String) -> Bool {
        text.count <= 100 && text.first.map { $0.isASCII && ($0.isLetter || $0.isNumber) } == true
            && text.allSatisfy { $0.isASCII && ($0.isLetter || $0.isNumber || "._-".contains($0)) }
    }

    /// `Dress Up Zack!` as `dress-up-zack`, or `nil` for a name with nothing in it that an id can have.
    private static func id(from name: String) -> String? {
        let words = name.lowercased().split { !($0.isASCII && ($0.isLetter || $0.isNumber)) }
        let id = String(words.joined(separator: "-").prefix(100))
        return isID(id) ? id : nil
    }
}

/// Why a game couldn't be read.
public enum GameError: Error, LocalizedError, Equatable {
    /// The folder has no game file.
    case notAGame(String)
    /// The game file is for a newer Depot.
    case tooNew(version: Int)
    /// The game file says something that can't be right.
    case invalid(String, line: Int?)
    /// The game starts with a window, panel, or drawer.
    case startIsntAShell(String)

    public var errorDescription: String? {
        switch self {
        case let .notAGame(path):
            "\(path) has no \(Game.fileName), so it isn't a game."
        case let .tooNew(version):
            "\(Game.fileName) is version \(version), and this reads up to \(Game.supportedVersion). A newer Depot made it."
        case let .invalid(reason, line):
            "\(Game.fileName)\(line.map { ", line \($0)" } ?? ""): \(reason)."
        case let .startIsntAShell(file):
            "The game starts with \(file), which isn't a <Shell>. A game's first document has to take the whole screen."
        }
    }
}

/// Reads the game file's XML, one level deep.
private final class GameFileReader: NSObject, XMLParserDelegate {
    struct Element {
        let name: String
        let attributes: [String: String]
        let line: Int
        var children: [Element] = []

        subscript(attribute: String) -> String? { attributes[attribute] }
    }

    private var root: Element?
    private var depth = 0

    static func root(of data: Data) throws -> Element {
        guard data.count <= InterfaceDocument.maximumSize else {
            throw DocumentError.tooLarge(bytes: data.count)
        }
        // XMLParser expands a document's own entities, which a small file can use to fill the memory. UTF-16 could hide
        // one from this check.
        guard !data.contains(0), String(data: data, encoding: .utf8) != nil else {
            throw GameError.invalid("it isn't UTF-8 text", line: nil)
        }
        guard data.range(of: Data("<!DOCTYPE".utf8)) == nil else {
            throw GameError.invalid("it can't have a DOCTYPE", line: nil)
        }
        let reader = GameFileReader()
        let parser = XMLParser(data: data)
        parser.shouldResolveExternalEntities = false
        parser.delegate = reader
        guard parser.parse(), let root = reader.root else {
            throw GameError.invalid("it isn't well-formed XML", line: max(1, parser.lineNumber))
        }
        return root
    }

    func parser(
        _ parser: XMLParser, didStartElement name: String, namespaceURI: String?, qualifiedName: String?,
        attributes: [String: String] = [:]
    ) {
        let element = Element(name: name, attributes: attributes, line: parser.lineNumber)
        if depth == 0 {
            root = element
        } else if depth == 1 {
            root?.children.append(element)
        }
        depth += 1
    }

    func parser(_ parser: XMLParser, didEndElement name: String, namespaceURI: String?, qualifiedName: String?) {
        depth -= 1
    }
}
