import ArgumentParser
import DepotCore
import Foundation

@main
struct DepotExportCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "depot-export",
        abstract: "Lists what a game made in Depot would be exported with."
    )

    @Argument(help: "The game's folder, or its game.xml.", completion: .directory)
    var game: String

    func run() throws {
        do {
            let contents = try GameContents(of: Game(contentsOf: URL(fileURLWithPath: game)))
            contents.leftOut.forEach { Self.note("left out \($0)") }
            FileHandle.standardOutput.write(Data(contents.files.map { "\($0)\n" }.joined().utf8))
        } catch {
            Self.note(error.localizedDescription)
            throw ExitCode.failure
        }
    }

    // Something wrong, or left out, on standard error.
    private static func note(_ message: String) {
        FileHandle.standardError.write(Data("depot-export: \(message)\n".utf8))
    }
}
