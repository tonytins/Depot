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

    @Option(help: "The folder to keep what games remember in, instead of the usual one.", completion: .directory)
    var memory: String?

    func run() throws {
        try MainActor.assumeIsolated {
            do {
                let game = try Game(contentsOf: URL(fileURLWithPath: game))
                let opening = try Opening(game)
                game.ignored.forEach { Self.note("\(Game.fileName): ignored \($0)") }
                let folder = try memory.map { URL(fileURLWithPath: $0, isDirectory: true) } ?? Player.defaultMemoryFolder()
                let player = try Player(
                    opening,
                    memoryIn: folder,
                    print: { FileHandle.standardOutput.write(Data("\($0)\n".utf8)) },
                    report: Self.note
                )
                defer { player.close() }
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
