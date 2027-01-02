import ArgumentParser
import DepotCore
import Foundation

@main
struct DepotPlayerCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "depot-player",
        abstract: "Plays a game made in Depot."
    )

    @Argument(help: "The game's folder, or its game.xml. A program with a game packed in plays that, and takes none.", completion: .directory)
    var game: String?

    @Option(help: "The folder to keep what games remember in, instead of the usual one.", completion: .directory)
    var memory: String?

    @Flag(help: "End the game when standard input ends, for a program that plays it.")
    var untilInputEnds = false

    func run() throws {
        try MainActor.assumeIsolated {
            do {
                let game = try openGame()
                let opening = try Opening(game)
                game.ignored.forEach { Self.note("\(Game.fileName): ignored \($0)") }
                let folder = try memory.map { URL(fileURLWithPath: $0, isDirectory: true) } ?? GameMemory.defaultFolder()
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
            } catch let error as ValidationError {
                throw error
            } catch {
                Self.note(error.localizedDescription)
                throw ExitCode.failure
            }
        }
    }

    // The game that's packed in, or the one that's named.
    private func openGame() throws -> Game {
        let packed = try Bundle.main.executableURL.flatMap { try PackedGame.files(in: $0.resolvingSymlinksInPath()) }
        switch (packed, game) {
        case let (packed?, nil): return try Game(packed: packed)
        case let (nil, game?): return try Game(contentsOf: URL(fileURLWithPath: game))
        case (_?, _?): throw ValidationError("This program has its own game, so it can't play another.")
        case (nil, nil): throw ValidationError("Name a game to play.")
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
