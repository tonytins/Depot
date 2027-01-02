import DepotCore
import Foundation
import ZIPFoundation

/// Finds the game that's packed in with the player, which makes the two a program of their own.
///
/// It's a zip: `Contents/Resources/game.zip` in a Mac app, whose signature allows nothing after the program, or on the end of
/// the program anywhere else.
enum PackedGame {
    /// The files of the game packed in with the program at `program`, or `nil` when there isn't one.
    ///
    /// - Throws: ``PackedGameError`` when there is, and it can't be read whole.
    static func files(in program: URL) throws(PackedGameError) -> GameFiles? {
        if let resource = resource(beside: program) {
            guard let zip = try zip(endingAt: contents(of: resource)) else {
                throw .damaged("it isn't a zip")
            }
            return try files(of: zip)
        }
        return try zip(endingAt: contents(of: program)).map { zip throws(PackedGameError) in try files(of: zip) }
    }

    private static func resource(beside program: URL) -> URL? {
        let folder = program.deletingLastPathComponent()
        guard folder.lastPathComponent == "MacOS" else {
            return nil
        }
        let file = folder.deletingLastPathComponent().appendingPathComponent("Resources/game.zip")
        return FileManager.default.fileExists(atPath: file.path) ? file : nil
    }

    private static func contents(of file: URL) throws(PackedGameError) -> Data {
        do {
            return try Data(contentsOf: file, options: .mappedIfSafe)
        } catch {
            throw .unreadable(file.path, reason: error.localizedDescription)
        }
    }

    // A zip ends with a record of this size, when it has no comment: a mark, how many files it has, and how long the list of
    // them is and where it starts, counted from the start of the zip.
    private static let endSize = 22

    /// The zip that `data` ends with, or `nil` when it ends with something else.
    ///
    /// ZIPFoundation opens a program with a zip on its end, and finds no files in it, so it's given the zip by itself.
    private static func zip(endingAt data: Data) throws(PackedGameError) -> Zip? {
        guard data.count >= endSize else {
            return nil
        }
        let end = [UInt8](data.suffix(endSize))
        func number(at offset: Int, bytes: Int) -> Int {
            end[offset ..< offset + bytes].reversed().reduce(0) { $0 << 8 | Int($1) }
        }
        guard end.starts(with: [0x50, 0x4B, 0x05, 0x06]), number(at: 20, bytes: 2) == 0 else {
            return nil
        }
        let size = number(at: 16, bytes: 4) + number(at: 12, bytes: 4) + endSize
        guard size <= data.count else {
            throw .damaged("some of it is missing")
        }
        return Zip(data: Data(data.suffix(size)), count: number(at: 10, bytes: 2))
    }

    private struct Zip {
        let data: Data
        /// How many files and folders it says it has.
        let count: Int
    }

    private static func files(of zip: Zip) throws(PackedGameError) -> GameFiles {
        var files: [String: Data] = [:]
        var found = 0
        do {
            let archive = try Archive(data: zip.data, accessMode: .read)
            for entry in archive {
                found += 1
                guard entry.type != .directory else {
                    continue
                }
                var contents = Data()
                // It adds up what it reads, and leaves comparing that with the zip's own sum to whoever asked.
                guard try archive.extract(entry, consumer: { contents.append($0) }) == entry.checksum else {
                    throw PackedGameError.damaged("\(entry.path) isn't as it was packed")
                }
                guard entry.type == .file, files.updateValue(contents, forKey: entry.path) == nil else {
                    throw PackedGameError.damaged("\(entry.path) is a link, or is there twice")
                }
            }
        } catch let error as PackedGameError {
            throw error
        } catch {
            throw .damaged(String(describing: error))
        }
        // It stops at one it can't make out, and says nothing.
        guard found == zip.count else {
            throw .damaged("it has \(zip.count) files and folders, and only \(found) could be read")
        }
        return GameFiles(packed: files)
    }
}

/// Why the game packed in with the player can't be read.
enum PackedGameError: Error, LocalizedError, Equatable {
    case unreadable(String, reason: String)
    case damaged(String)

    var errorDescription: String? {
        switch self {
        case let .unreadable(path, reason): "Couldn't read \(path): \(reason)"
        case let .damaged(reason): "The game in this program is damaged: \(reason)."
        }
    }
}
