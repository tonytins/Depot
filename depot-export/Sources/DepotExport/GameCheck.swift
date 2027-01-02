import DepotCore
import Foundation

/// Reads a game as it'll be once it's packed, since someone who's opened it by its icon won't see what's wrong.
@MainActor
struct GameCheck {
    /// The game, read from what's packed.
    let game: Game
    /// What's wrong that it can still start with, such as another document that can't be read.
    private(set) var problems: [String] = []

    /// - Parameters:
    ///   - files: What's packed, by its paths from the game's folder.
    ///   - original: The game in its folder, which it was read from.
    /// - Throws: What the game can't start with.
    init(of files: [String: Data], from original: Game) throws {
        let packed = GameFiles(packed: files)
        // What's wrong with this has nothing to do with packing.
        _ = try original.startDocument()
        do {
            game = try Game(packed: packed)
            _ = try game.startDocument()
        } catch {
            throw ExportError.onlyInItsFolder(reason: error.localizedDescription)
        }
        problems = game.ignored.map { "\(Game.fileName): ignored \($0)" }

        let byLowercase = Dictionary(files.keys.map { ($0.lowercased(), $0) }) { first, _ in first }
        for path in files.keys.sorted() where path.lowercased().hasSuffix(".uix") || path.lowercased().hasSuffix(".uis") {
            do {
                let document = try game.document(at: GameFiles.packedFolder.appendingPathComponent(path))
                for missing in Assets.missing(from: document, over: game.look, in: packed) {
                    problems.append("\(path): \(missing) isn't in the game\(Self.hint(missing, among: byLowercase))")
                }
            } catch {
                problems.append("\(path): \(error.localizedDescription)")
            }
        }
    }

    // A Mac finds Hat.png for hat.png, so the two look alike to whoever made it there.
    private static func hint(_ path: String, among files: [String: String]) -> String {
        let name = (path as NSString).lastPathComponent
        let near = files.filter { ($0.key as NSString).lastPathComponent == name.lowercased() }.values.sorted()
            .first { ($0 as NSString).lastPathComponent != name }
        return near.map { ", though \($0) is" } ?? ""
    }
}
