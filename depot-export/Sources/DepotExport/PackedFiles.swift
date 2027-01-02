import Foundation
import ZIPFoundation

/// Writes a game's files as the zip that `depot-player` reads.
enum PackedFiles {
    /// The most files, and bytes, that a zip has without the 64-bit records the player doesn't read.
    static let mostFiles = 65_534
    private static let mostBytes = 0xFFFF_FFFE

    /// - Throws: ``ExportError/tooLarge``, or what went wrong writing it.
    static func write(_ files: [String: Data], to url: URL) throws {
        guard files.count <= mostFiles, files.values.reduce(0, { $0 + $1.count }) <= mostBytes else {
            throw ExportError.tooLarge
        }
        do {
            let archive = try Archive(url: url, accessMode: .create)
            for (path, data) in files.sorted(by: { $0.key < $1.key }) {
                // Most of a game is pictures, which are compressed already.
                try archive.addEntry(
                    with: path, type: .file, uncompressedSize: Int64(data.count), compressionMethod: .none
                ) { position, size in data.subdata(in: Int(position) ..< Int(position) + size) }
            }
        }
        // The names and the list of them take room too.
        let size = try FileManager.default.attributesOfItem(atPath: url.path)[.size] as? Int
        guard let size, size <= mostBytes else {
            throw ExportError.tooLarge
        }
    }
}
