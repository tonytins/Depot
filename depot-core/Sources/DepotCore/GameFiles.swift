import Foundation
import Hudini

/// Reads the files a game, or a document that isn't in one, is made of.
///
/// Documents, scenes, appearances, scripts, data, pictures, and fonts are all read here, and nowhere else, so where a game
/// is kept is this type's business alone.
public struct GameFiles: Sendable, Equatable {
    /// Files where they are on disk.
    public static let onDisk = GameFiles()

    /// Whether there's a file at `url`, and not a folder.
    public func contains(_ url: URL) -> Bool {
        var isFolder: ObjCBool = false
        return FileManager.default.fileExists(atPath: url.path, isDirectory: &isFolder) && !isFolder.boolValue
    }

    /// A file's contents.
    ///
    /// - Parameter limit: The most bytes it can have, which is checked before it's read.
    /// - Throws: ``DocumentError/unreadable(_:reason:)``, or ``DocumentError/tooLarge(bytes:)``.
    public func data(at url: URL, limit: Int = .max) throws(DocumentError) -> Data {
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
