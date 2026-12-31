import ArgumentParser
import DepotCore
import DepotPlayer
import Foundation

@main
struct DepotPlayerCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "depot-player",
        abstract: "Plays a game made in Depot."
    )

    @Argument(help: "The game's folder, or its game.xml.", completion: .directory)
    var game: String

    func run() throws {
        try MainActor.assumeIsolated {
            do {
                let game = try Game(contentsOf: URL(fileURLWithPath: game))
                let opening = try Opening(game)
                game.ignored.forEach { Self.note("\(Game.fileName): ignored \($0)") }
                let start = game.start.lastPathComponent
                opening.document.script.ignoredAttributes.forEach {
                    Self.note("\(start): ignored \($0.element).\($0.attribute) (line \($0.line))")
                }
                let player = try Player(opening)
                defer { player.close() }
                player.missingImages.forEach { Self.note("\(start): couldn't load the image \"\($0)\"") }
                player.run()
            } catch {
                Self.note(error.localizedDescription)
                throw ExitCode.failure
            }
        }
    }

    // Something wrong, or left out, on standard error.
    private static func note(_ message: String) {
        FileHandle.standardError.write(Data("depot-player: \(message)\n".utf8))
    }
}
