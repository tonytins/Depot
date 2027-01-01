import DepotCore
import Foundation
import Hudini
import Testing

// Where the scenes a document places are found, and where they're never looked for.

private func placing(_ scene: String, root: String = #"<Shell width="800" height="450"/>"#) -> String {
    #"<UIScript version="1">\#(root)<Instance name="part" scene="\#(scene)" x="0" y="0"/></UIScript>"#
}

private let part = #"<UIScript version="1"><Scene width="92" height="60"/><Region name="r" x="0" y="0" width="9" height="9"/></UIScript>"#

/// A folder with a game in `game`, and a scene beside it that the game has no business with.
private final class Files {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-core-\(UUID())", isDirectory: true)
    var game: URL { folder.appendingPathComponent("game", isDirectory: true) }

    init(_ files: [String: String] = [:]) throws {
        let all = ["outside.uix": part, "gamer/outside.uix": part, "game/parts/icon.uix": part, "game/menus/beside.uix": part]
        for (name, text) in all.merging(files, uniquingKeysWith: { $1 }) {
            let file = folder.appendingPathComponent(name)
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try Data(text.utf8).write(to: file)
        }
    }

    deinit { try? FileManager.default.removeItem(at: folder) }

    func open(_ scene: String, game isInGame: Bool = true) throws -> InterfaceDocument {
        let file = game.appendingPathComponent("menus/main.uix")
        try Data(placing(scene).utf8).write(to: file)
        return try InterfaceDocument(contentsOf: file, game: isInGame ? game : nil)
    }
}

@Test(arguments: ["../parts/icon.uix", "beside.uix", "./../parts/icon.uix", "../menus/../parts/icon.uix"])
func aSceneIsFoundFromTheDocumentThatPlacesIt(path: String) throws {
    let document = try Files().open(path)
    let size = try #require(document.script.instance(named: "part")).size
    #expect((size.width, size.height) == (92, 60))
    #expect(document.written.map(\.name) == ["part"] && document.written.first?.element == "Instance")
}

@Test func aScenesOwnScenesAreFoundFromItsFile() throws {
    let files = try Files([
        "game/parts/row.uix": placing("icons/mail.uix", root: #"<Scene width="100" height="60"/>"#),
        "game/parts/icons/mail.uix": part,
    ])
    #expect(try files.open("../parts/row.uix").script.instances.map(\.name) == ["part", "part/part"])
}

@Test(arguments: [
    ("../../outside.uix", "has to be in the game's folder"),
    // One folder's name starting with another's doesn't put it inside.
    ("../../gamer/outside.uix", "has to be in the game's folder"),
    ("../../../../../../../../../../etc/hosts", "has to be in the game's folder"),
    ("none.uix", "no such file"),
    ("../parts", "no such file"),
])
func aSceneOutsideTheGameOrNotThereIsRefused(path: String, reason: String) throws {
    let files = try Files()
    let error = #expect(throws: DocumentError.self) { try files.open(path) }
    #expect(error?.localizedDescription.contains(reason) == true, "\(error?.localizedDescription ?? "")")
}

@Test func aDocumentOutsideItsGameFindsNoneInIt() throws {
    let files = try Files()
    let elsewhere = files.folder.appendingPathComponent("gamer/main.uix")
    try Data(placing("outside.uix").utf8).write(to: elsewhere)
    let error = #expect(throws: DocumentError.self) { try InterfaceDocument(contentsOf: elsewhere, game: files.game) }
    #expect(error?.localizedDescription.contains("has to be in the game's folder") == true)
}

@Test func aDocumentInNoGameHasItsScenesInItsOwnFolder() throws {
    let files = try Files()
    #expect(try files.open("beside.uix", game: false).script.instances.count == 1)
    #expect(throws: DocumentError.self) { try files.open("../parts/icon.uix", game: false) }
}

@Test func aGamesDocumentsHaveTheWholeGameForScenes() throws {
    let files = try Files(["game/game.xml": #"<Game version="1" name="G" start="menus/main.uix"/>"#])
    _ = try files.open("../parts/icon.uix")
    let game = try Game(contentsOf: files.game)
    #expect(try game.document(at: game.start).script.instances.count == 1)
}

@Test func aSceneTooLargeToReadIsRefused() throws {
    let files = try Files(["game/menus/large.uix": String(repeating: " ", count: InterfaceDocument.maximumSize + 1)])
    let error = #expect(throws: DocumentError.self) { try files.open("large.uix") }
    #expect(error?.localizedDescription.contains("more than the") == true)
}

@Test func textWithNoFolderHasNowhereToFindAScene() throws {
    let error = #expect(throws: DocumentError.self) { try InterfaceDocument(data: Data(placing("beside.uix").utf8)) }
    #expect(error?.localizedDescription.contains("until it's saved") == true)
}

@Test func aSceneIsAKindOfItsOwn() throws {
    #expect(DocumentKind(of: try InterfaceDocument(data: Data(part.utf8)).script) == .scene)
}
