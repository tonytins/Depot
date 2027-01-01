import Foundation

/// Where the scenes a document places are found: by paths from its own folder, and never outside its game's.
///
/// A game that reached outside its folder would break when it's moved, or show a file it has no business with.
public struct SceneFolder: Sendable, Equatable {
    /// The folder of the document that places them.
    public let document: URL
    /// The game's folder, which the document is in.
    public let game: URL

    /// - Parameter game: The game's folder, or `nil` for a document that isn't in one, whose scenes have to be in its own.
    public init(ofDocumentIn document: URL, game: URL? = nil) {
        self.document = document
        self.game = game ?? document
    }

    /// Reads the scene at a path from the document.
    ///
    /// - Throws: ``SceneError``, or ``DocumentError`` when the file can't be read or is too large.
    func data(at path: String) throws -> Data {
        let url = try file(path)
        let size = try? url.resourceValues(forKeys: [.fileSizeKey]).fileSize
        if let size, size > InterfaceDocument.maximumSize {
            throw DocumentError.tooLarge(bytes: size)
        }
        return try InterfaceDocument.data(at: url)
    }

    private func file(_ path: String) throws(SceneError) -> URL {
        let root = game.standardizedFileURL.pathComponents
        let start = document.standardizedFileURL.pathComponents
        guard start.starts(with: root) else {
            throw .outsideGame
        }
        var parts = Array(start.dropFirst(root.count))
        for part in path.split(separator: "/") {
            guard part == ".." else {
                parts.append(String(part))
                continue
            }
            guard parts.popLast() != nil else {
                throw .outsideGame
            }
        }
        let url = parts.reduce(game) { $0.appendingPathComponent($1) }
        var isFolder: ObjCBool = false
        guard FileManager.default.fileExists(atPath: url.path, isDirectory: &isFolder), !isFolder.boolValue else {
            throw .missing
        }
        return url
    }
}

/// Why a scene can't be read, said after its path.
enum SceneError: Error, LocalizedError, Equatable {
    case outsideGame
    case missing
    /// The document is text that isn't saved anywhere.
    case noFolder

    var errorDescription: String? {
        switch self {
        case .outsideGame: "it has to be in the game's folder, or beside a document that isn't in a game."
        case .missing: "there's no such file."
        case .noFolder: "the document has no folder to find it in until it's saved."
        }
    }
}
