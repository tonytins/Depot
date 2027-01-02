import DepotCore
import Foundation

/// What an exported game has in it: every file in its folder, apart from hidden and personal ones.
///
/// Scripts name files as they run, so which of the rest a game never uses can't be known.
struct GameContents: Equatable {
    /// The files, by their paths from the game's folder, in order.
    private(set) var files: [String] = []
    /// What's left out. A folder stands for everything in it.
    private(set) var leftOut: [String] = []

    /// - Throws: ``ExportError``.
    init(of game: Game) throws(ExportError) {
        try add(folder: "", of: game.folder)
        files.sort()
        leftOut.sort()
    }

    private mutating func add(folder path: String, of game: URL) throws(ExportError) {
        let folder = path.isEmpty ? game : game.appendingPathComponent(path, isDirectory: true)
        let names: [String]
        do {
            names = try FileManager.default.contentsOfDirectory(atPath: folder.path)
        } catch {
            throw .unreadable(folder.path, reason: error.localizedDescription)
        }
        for name in names {
            let item = path.isEmpty ? name : "\(path)/\(name)"
            guard !Self.isPrivate(name) else {
                leftOut.append(item)
                continue
            }
            let type: FileAttributeType?
            do {
                // It's about a link itself, and not what the link is to.
                type = try FileManager.default.attributesOfItem(atPath: folder.appendingPathComponent(name).path)[.type] as? FileAttributeType
            } catch {
                throw .unreadable(item, reason: error.localizedDescription)
            }
            switch type {
            case .typeRegular: files.append(item)
            case .typeDirectory: try add(folder: item, of: game)
            default: throw .notAFile(item)
            }
        }
    }

    // Hidden, such as .git and .DS_Store, or someone's own, such as stash.local and notes.local.md.
    private static func isPrivate(_ name: String) -> Bool {
        let name = name.lowercased()
        return name.hasPrefix(".") || name.hasSuffix(".local") || name.contains(".local.")
    }
}

/// Why a game can't be exported.
enum ExportError: Error, LocalizedError, Equatable {
    case unreadable(String, reason: String)
    /// It's a link, or something else that isn't a file or a folder.
    case notAFile(String)

    var errorDescription: String? {
        switch self {
        case let .unreadable(path, reason): "Couldn't read \(path): \(reason)"
        case let .notAFile(path): "\(path) is a link, or something else that isn't a file or folder, so it can't be exported."
        }
    }
}
