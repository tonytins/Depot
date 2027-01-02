import Foundation

/// The `depot-player` a game is packed in with.
struct PlayerProgram {
    enum System {
        case macOS
        case linux
    }

    let data: Data
    /// The system it's for, which is the one the game is exported to.
    let system: System

    /// Whether it looks for Swift's libraries where it's run, as one built the ordinary way on Linux does. A Mac has them.
    var needsSwift: Bool {
        system == .linux && data.range(of: Data("libswiftCore.so\0".utf8)) != nil
    }

    /// - Throws: ``ExportError``.
    init(at url: URL) throws(ExportError) {
        do {
            data = try Data(contentsOf: url)
        } catch {
            throw .unreadable(url.path, reason: error.localizedDescription)
        }
        // For one kind of Mac, and for both.
        let macs: [[UInt8]] = [[0xCF, 0xFA, 0xED, 0xFE], [0xCA, 0xFE, 0xBA, 0xBE]]
        if macs.contains(where: data.starts(with:)) {
            system = .macOS
        } else if data.starts(with: [0x7F, 0x45, 0x4C, 0x46]) {
            system = .linux
        } else if data.starts(with: [0x4D, 0x5A]) {
            throw .windowsPlayer
        } else {
            throw .notAPlayer(url.path)
        }
    }

    /// The one beside this program, as Depot's package has it.
    static func beside(_ program: URL?) throws(ExportError) -> URL {
        guard let player = program?.resolvingSymlinksInPath().deletingLastPathComponent().appendingPathComponent("depot-player"),
              FileManager.default.fileExists(atPath: player.path) else {
            throw .noPlayer
        }
        return player
    }
}
