import Foundation
import Hudini

/// Reads the files a game, or a document that isn't in one, is made of.
///
/// Documents, scenes, appearances, scripts, data, pictures, and fonts are all read here, and nowhere else, so where a game
/// is kept is this type's business alone.
public struct GameFiles: Sendable, Equatable {
    /// Files where they are on disk.
    public static let onDisk = GameFiles(packed: nil)
    /// The folder a packed game's files are in, as far as anything that names one can tell. There's no such folder on disk.
    public static let packedFolder = URL(fileURLWithPath: "/game", isDirectory: true)

    // A packed game's files, by their paths from its folder, or `nil` for files on disk.
    private let packed: [String: Data]?

    /// The files of a packed game, which are all there are. Nothing on disk is read, whatever a document names.
    ///
    /// - Parameter files: Their contents, by their paths from the game's folder, with `/` between folders.
    public init(packed files: [String: Data]) {
        packed = files
    }

    private init(packed: [String: Data]?) {
        self.packed = packed
    }

    /// Whether there's a file at `url`, and not a folder.
    public func contains(_ url: URL) -> Bool {
        if let packed {
            return Self.path(of: url).flatMap { packed[$0] } != nil
        }
        var isFolder: ObjCBool = false
        return FileManager.default.fileExists(atPath: url.path, isDirectory: &isFolder) && !isFolder.boolValue
    }

    /// A file's contents.
    ///
    /// - Parameter limit: The most bytes it can have, which is checked before it's read.
    /// - Throws: ``DocumentError/unreadable(_:reason:)``, or ``DocumentError/tooLarge(bytes:)``.
    public func data(at url: URL, limit: Int = .max) throws(DocumentError) -> Data {
        if let packed {
            guard let path = Self.path(of: url), let data = packed[path] else {
                throw .unreadable(url.path, reason: "There's no such file in the game.")
            }
            guard data.count <= limit else {
                throw .tooLarge(bytes: data.count)
            }
            return data
        }
        // A file that can't say its size is read, and fails there if it has to.
        if let size = try? url.resourceValues(forKeys: [.fileSizeKey]).fileSize, size > limit {
            throw .tooLarge(bytes: size)
        }
        do {
            return try Data(contentsOf: url)
        } catch {
            throw .unreadable(url.path, reason: error.localizedDescription)
        }
    }

    // Where a packed file is from the game's folder, or `nil` for somewhere that isn't in it.
    private static func path(of url: URL) -> String? {
        let folder = packedFolder.standardizedFileURL.pathComponents
        let parts = url.standardizedFileURL.pathComponents
        return parts.starts(with: folder) ? parts.dropFirst(folder.count).joined(separator: "/") : nil
    }

    /// An appearance.
    ///
    /// - Throws: ``DocumentError/unreadableAppearance(_:reason:)``.
    func appearance(at url: URL) throws(DocumentError) -> Appearance {
        let data: Data
        do {
            data = try self.data(at: url)
        } catch let .unreadable(_, reason) {
            throw .unreadableAppearance(url.path, reason: reason)
        }
        do {
            return try Appearance(data: data)
        } catch {
            throw .unreadableAppearance(url.path, reason: error.localizedDescription)
        }
    }
}
