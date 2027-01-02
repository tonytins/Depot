import ArgumentParser
import DepotCore
import Foundation

@main
struct DepotExportCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "depot-export",
        abstract: "Makes a game made in Depot into a program of its own, with the player in it.",
        discussion: """
            With --output, it makes an app on a Mac, or a folder with one program on Linux, and prints where it is. Without it, it \
            makes nothing, and prints the files the game would have in it.

            What's left out, and what's wrong that the game can still start with, is on standard error.
            """
    )

    @Argument(help: "The game's folder, or its game.xml.", completion: .directory)
    var game: String

    @Option(name: .shortAndLong, help: "The folder to make it in. An earlier export of the game there is replaced.", completion: .directory)
    var output: String?

    @Option(help: "The depot-player to put in it, which says what system it's for. The one beside depot-export, unless given.", completion: .file())
    var player: String?

    func validate() throws {
        guard player == nil || output != nil else {
            throw ValidationError("--player is for making a game, so say where with --output.")
        }
    }

    func run() throws {
        try MainActor.assumeIsolated {
            do {
                let original = try Game(contentsOf: URL(fileURLWithPath: game))
                let contents = try GameContents(of: original)
                contents.leftOut.forEach { Self.note("left out \($0)") }
                let files = try contents.read(from: original)
                let check = try GameCheck(of: files, from: original)
                check.problems.forEach(Self.note)
                guard let output else {
                    contents.files.forEach(Self.say)
                    return
                }
                let program = try PlayerProgram(
                    at: player.map { URL(fileURLWithPath: $0) } ?? PlayerProgram.beside(Bundle.main.executableURL)
                )
                if program.needsSwift {
                    Self.note("this depot-player needs Swift's libraries, so the game will only run where Swift is installed")
                }
                let export = Export(of: original, files: files, with: program, icon: try Self.icon(of: original, for: program))
                Self.say(try export.write(in: URL(fileURLWithPath: output, isDirectory: true)).path)
            } catch {
                Self.note(error.localizedDescription)
                throw ExitCode.failure
            }
        }
    }

    // Only a Mac app has one of its own: a program on Linux can't, and gives its window the picture as it starts.
    private static func icon(of game: Game, for program: PlayerProgram) throws -> Data? {
        #if os(macOS)
        guard program.system == .macOS, let icon = game.icon else {
            return nil
        }
        let made = MacIcon.data(from: try game.files.data(at: icon))
        if made == nil {
            note("\(icon.lastPathComponent) isn't a picture that can be read, so the app has no icon")
        }
        return made
        #else
        return nil
        #endif
    }

    private static func say(_ line: String) {
        FileHandle.standardOutput.write(Data("\(line)\n".utf8))
    }

    // Something wrong, or left out, on standard error.
    private static func note(_ message: String) {
        FileHandle.standardError.write(Data("depot-export: \(message)\n".utf8))
    }
}
