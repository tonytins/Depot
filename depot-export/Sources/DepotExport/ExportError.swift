import Foundation

/// Why a game can't be exported.
enum ExportError: Error, LocalizedError, Equatable {
    case unreadable(String, reason: String)
    /// It's a link, or something else that isn't a file or a folder.
    case notAFile(String)
    /// The game plays from its folder, and wouldn't once it's packed.
    case onlyInItsFolder(reason: String)
    /// It's more than a plain zip can hold.
    case tooLarge
    /// There's no `depot-player` beside this program, and none was named.
    case noPlayer
    case notAPlayer(String)
    case windowsPlayer
    /// A Mac app is signed by a program only a Mac has.
    case needsAMac
    /// The export would go in the game's own folder.
    case insideTheGame(String)
    /// Something that isn't an earlier export is where this one goes.
    case occupied(String)
    case cantWrite(reason: String)
    case cantSign(reason: String)

    var errorDescription: String? {
        switch self {
        case let .unreadable(path, reason):
            "Couldn't read \(path): \(reason)"
        case let .notAFile(path):
            "\(path) is a link, or something else that isn't a file or folder, so it can't be exported."
        case let .onlyInItsFolder(reason):
            "The game plays from its folder, and wouldn't once it's exported, where capitals in names count. \(reason)"
        case .tooLarge:
            "The game is too large to export. It can have up to \(PackedFiles.mostFiles) files, and 4 GB in all."
        case .noPlayer:
            "There's no depot-player beside depot-export. Name one with --player."
        case let .notAPlayer(path):
            "\(path) isn't a program for macOS or Linux, so it isn't a depot-player."
        case .windowsPlayer:
            "That's a program for Windows, which games can't be exported to yet."
        case .needsAMac:
            "A game for macOS has to be exported on a Mac, which signs it."
        case let .insideTheGame(path):
            "\(path) is in the game's folder, so the next export would have this one in it. Export it somewhere else."
        case let .occupied(path):
            "\(path) is there already, and isn't only an earlier export, so it was left alone."
        case let .cantWrite(reason):
            "Couldn't write the export: \(reason)"
        case let .cantSign(reason):
            "Couldn't sign the app: \(reason)"
        }
    }
}
