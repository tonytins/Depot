import DepotCore
@testable import depot_player
import Foundation
import Hudini
import Testing

// These run without a window. Playing is checked by running depot-player on a display.

private let examples = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
    .appendingPathComponent("../../../examples").standardizedFileURL

private func opening(of document: String) throws -> Opening {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-player-\(UUID())", isDirectory: true)
    try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    try Data(#"<UIScript version="1">\#(document)</UIScript>"#.utf8).write(to: folder.appendingPathComponent("start.uix"))
    let game = try Game(data: Data(#"<Game version="1" name="G" start="start.uix"/>"#.utf8), folder: folder)
    return try Opening(game)
}

@Test func everyExampleGameOpens() throws {
    let games = FileManager.default.enumerator(at: examples, includingPropertiesForKeys: nil)?
        .compactMap { $0 as? URL }.filter { $0.lastPathComponent == Game.fileName } ?? []
    #expect(!games.isEmpty, "expected a game at \(examples.path)")
    for url in games {
        let opening = try Opening(Game(contentsOf: url))
        #expect(opening.game.ignored.isEmpty, "\(url.path)")
        #expect(opening.document.script.ignoredAttributes.isEmpty, "\(url.path)")
    }
}

@Test func aShellsBarIsAddedToTheSizeItWasDesignedAt() throws {
    let bare = try opening(of: #"<Shell width="800" height="450" minWidth="640" minHeight="360"/>"#)
    #expect((bare.size.x, bare.size.y) == (800, 450))
    #expect((bare.minimumSize.x, bare.minimumSize.y) == (640, 360))

    let barred = try opening(of: #"<Shell width="800" height="450"/><ToolbarItem name="save" title="Save"/>"#)
    #expect(barred.size.x == 800)
    #expect(barred.size.y > 450)
    // One that names no smallest size can't be made smaller than it was designed.
    #expect((barred.minimumSize.x, barred.minimumSize.y) == (barred.size.x, barred.size.y))
}

@Test(arguments: [
    #"<Window width="200" height="100"/>"#,
    #"<Panel width="200" height="100" edge="bottom"/>"#,
    #"<Drawer width="200" height="300" edge="left"/>"#,
])
func aGameStartsWithAShell(document: String) {
    #expect(throws: PlayerError.startIsntAShell("start.uix")) {
        try opening(of: document)
    }
}
