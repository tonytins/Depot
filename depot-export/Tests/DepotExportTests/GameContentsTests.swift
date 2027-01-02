import DepotCore
@testable import depot_export
import Foundation
import Testing

/// A game in a folder of its own, with more files in it.
private func withGame(_ files: [String], _ work: (Game) throws -> Void) throws {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-export-\(UUID())", isDirectory: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    for path in files + ["game.xml", "start.uix"] {
        let file = folder.appendingPathComponent(path)
        try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
        let text = path == "game.xml" ? #"<Game version="1" name="G" start="start.uix"/>"# : ""
        try Data(text.utf8).write(to: file)
    }
    try work(Game(contentsOf: folder))
}

@Test func everythingInTheFolderIsExported() throws {
    try withGame(["README.md", "art/hats/red hat.png", "art/été.png", "parts/tile.uix", "local.lua"]) { game in
        let contents = try GameContents(of: game)
        #expect(contents.files == [
            "README.md", "art/hats/red hat.png", "art/été.png", "game.xml", "local.lua", "parts/tile.uix", "start.uix",
        ].sorted())
        #expect(contents.leftOut.isEmpty)
    }
}

@Test func hiddenAndPersonalFilesAreLeftOut() throws {
    try withGame([".git/HEAD", "art/.DS_Store", "stash.local/plan.md", "notes.local.md", "art/Old.LOCAL/a.png"]) { game in
        let contents = try GameContents(of: game)
        #expect(contents.files == ["game.xml", "start.uix"])
        #expect(contents.leftOut == [".git", "art/.DS_Store", "art/Old.LOCAL", "notes.local.md", "stash.local"].sorted())
    }
}

// What a link is to isn't in the game's folder, or is there twice.
@Test func aLinkIsRefused() throws {
    try withGame(["art/hat.png"]) { game in
        let link = game.folder.appendingPathComponent("art/link.png")
        try FileManager.default.createSymbolicLink(at: link, withDestinationURL: game.folder.appendingPathComponent("art/hat.png"))
        #expect(throws: ExportError.notAFile("art/link.png")) { try GameContents(of: game) }
    }
}
