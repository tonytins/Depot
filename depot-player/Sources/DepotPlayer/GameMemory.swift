import DepotCore
import Foundation
import Nightwing

/// Where what a game remembers is kept between plays: a file of its own, by the game's id.
struct GameMemory {
    /// The most kept, in bytes, so a table that only grows is noticed before the file fills a disk.
    static let mostBytes = 1 << 20
    private static let supportedVersion = 1

    let file: URL

    /// - Parameter folder: Where every game's memory is kept.
    init(of game: Game, in folder: URL) {
        file = folder.appendingPathComponent(game.id, isDirectory: true).appendingPathComponent("memory.json")
    }

    /// The folder games' memories are kept in: `Depot/games`, where the system keeps programs' data.
    static func defaultFolder() throws -> URL {
        try FileManager.default.url(for: .applicationSupportDirectory, in: .userDomainMask, appropriateFor: nil, create: false)
            .appendingPathComponent("Depot/games", isDirectory: true)
    }

    private struct Contents: Codable {
        var version: Int
        var memory: LuaValue
    }

    private struct Version: Decodable {
        var version: Int
    }

    /// What was kept, or `nil` for nothing yet.
    ///
    /// - Throws: ``MemoryError``, which says what happened to the file.
    func load() throws(MemoryError) -> LuaValue {
        guard FileManager.default.fileExists(atPath: file.path) else {
            return .nil
        }
        let data: Data
        do {
            data = try Data(contentsOf: file)
        } catch {
            throw .cantRead(file.path, reason: error.localizedDescription)
        }
        if let version = try? JSONDecoder().decode(Version.self, from: data).version, version > Self.supportedVersion {
            throw .tooNew(file.path)
        }
        if let contents = try? JSONDecoder().decode(Contents.self, from: data) {
            return contents.memory
        }
        // Out of the way, since playing on would write over it.
        let aside = file.deletingLastPathComponent().appendingPathComponent("memory-unreadable-\(UUID()).json")
        do {
            try FileManager.default.moveItem(at: file, to: aside)
        } catch {
            throw .cantRead(file.path, reason: error.localizedDescription)
        }
        throw .setAside(aside.path)
    }

    /// Keeps `memory` in place of what was there, whole or not at all.
    func save(_ memory: LuaValue) throws {
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys, .withoutEscapingSlashes]
        let data = try encoder.encode(Contents(version: Self.supportedVersion, memory: memory))
        guard data.count <= Self.mostBytes else {
            throw MemoryError.tooLarge(bytes: data.count)
        }
        try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
        try data.write(to: file, options: .atomic)
    }
}

/// Why what a game remembers couldn't be brought back or kept.
enum MemoryError: Error, LocalizedError, Equatable {
    /// The file is there, and couldn't be opened. It's left alone.
    case cantRead(String, reason: String)
    /// A newer Depot wrote it. It's left alone.
    case tooNew(String)
    /// It isn't something Depot wrote, so it was renamed, and the game starts afresh.
    case setAside(String)
    case tooLarge(bytes: Int)

    /// Whether the file is still there, and saving would write over it.
    var leavesFile: Bool {
        switch self {
        case .cantRead, .tooNew: true
        case .setAside, .tooLarge: false
        }
    }

    var errorDescription: String? {
        switch self {
        case let .cantRead(path, reason):
            "Couldn't read what the game remembers, so nothing will be saved. \(path): \(reason)"
        case let .tooNew(path):
            "A newer Depot saved what the game remembers, so nothing will be saved over it. \(path)"
        case let .setAside(path):
            "What the game remembers couldn't be understood, so it starts afresh. The old file is \(path)"
        case let .tooLarge(bytes):
            "The game's memory is \(bytes) bytes, more than the \(GameMemory.mostBytes) that can be saved."
        }
    }
}
