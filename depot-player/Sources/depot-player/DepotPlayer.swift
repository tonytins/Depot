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

    @Flag(help: "End the game when standard input ends, for a program that plays it.")
    var untilInputEnds = false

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
                if untilInputEnds {
                    let ended = Self.inputEnd()
                    player.run { ended.wait(timeout: .now()) == .success }
                } else {
                    player.run()
                }
            } catch {
                Self.note(error.localizedDescription)
                throw ExitCode.failure
            }
        }
    }

    // Signalled once standard input ends. Reading waits, so it's done away from the game.
    private static func inputEnd() -> DispatchSemaphore {
        let ended = DispatchSemaphore(value: 0)
        DispatchQueue.global().async {
            while !FileHandle.standardInput.availableData.isEmpty {}
            ended.signal()
        }
        return ended
    }

    // Something wrong, or left out, on standard error.
    private static func note(_ message: String) {
        FileHandle.standardError.write(Data("depot-player: \(message)\n".utf8))
    }
}
