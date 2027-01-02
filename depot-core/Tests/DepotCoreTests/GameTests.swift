import DepotCore
import Foundation
import Hudini
import Testing

private func folder(_ files: [String: String]) throws -> URL {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-core-\(UUID())", isDirectory: true)
    try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    for (name, text) in files {
        try Data(text.utf8).write(to: folder.appendingPathComponent(name))
    }
    return folder
}

private let shell = #"<UIScript version="1"><Shell width="800" height="450"/></UIScript>"#

@Test func aGameSaysWhatItIsAndWhereItStarts() throws {
    let folder = try folder([
        "game.xml": #"<Game version="1" name=" Zack " start="closet.uix" appearance="look.xml" mode="light"/>"#,
        "closet.uix": shell,
        "look.xml": ##"<Appearance version="1"><Theme mode="light" accent="#0072AE"/></Appearance>"##,
    ])
    defer { try? FileManager.default.removeItem(at: folder) }

    let game = try Game(contentsOf: folder)
    #expect(game.name == "Zack")
    #expect(game.id == "zack")
    #expect(game.start.lastPathComponent == "closet.uix")
    #expect(game.mode == .light)
    #expect(!game.look.isDark)
    #expect(game.ignored.isEmpty)
    #expect(try game.document(at: game.start).script.shell != nil)
    #expect(try game.document(at: game.start).appearance != nil)
    // Its file names it as well as its folder does.
    #expect(try Game(contentsOf: folder.appendingPathComponent("game.xml")).name == game.name)
}

@Test func whatAGameLeavesOutHasDefaults() throws {
    let folder = try folder(["game.xml": #"<Game version="1" name="Z" start="a.uix"/>"#, "a.uix": shell])
    defer { try? FileManager.default.removeItem(at: folder) }

    let game = try Game(contentsOf: folder)
    #expect(game.appearance == nil)
    #expect(game.mode == .dark)
    #expect(game.look.isDark)
}

@Test func aGamePlaysWithoutAnIconThatCantBeUsed() throws {
    let folder = try folder(["a.uix": shell, "icon.png": "", "icon.svg": ""])
    defer { try? FileManager.default.removeItem(at: folder) }
    func game(_ icon: String) throws -> Game {
        try Game(data: Data(#"<Game version="1" name="Z" start="a.uix" icon="\#(icon)"/>"#.utf8), folder: folder)
    }

    #expect(try game("icon.png").icon?.lastPathComponent == "icon.png")
    #expect(try game("icon.png").ignored.isEmpty)
    for (icon, reason) in [
        ("gone.png", "isn't in the game's folder"), ("../icon.png", "has to be a file in the game's folder"), ("icon.svg", "has to be a PNG picture"),
    ] {
        let game = try game(icon)
        #expect(game.icon == nil)
        #expect(game.ignored == ["Game.icon (line 1), since \"\(icon)\" \(reason)"])
    }
}

@Test func whatANewerDepotAddedIsSkippedAndSaid() throws {
    let folder = try folder(["a.uix": shell])
    defer { try? FileManager.default.removeItem(at: folder) }
    let text = """
        <Game version="1" name="Z" start="a.uix" sparkle="1">
          <Extra start="nowhere.uix"><Deeper/></Extra>
        </Game>
        """

    let game = try Game(data: Data(text.utf8), folder: folder)
    #expect(game.name == "Z")
    #expect(game.start.lastPathComponent == "a.uix")
    #expect(game.ignored == ["Game.sparkle (line 1)", "Extra (line 2)"])
}

@Test(arguments: [
    #"<Game name="Z" start="a.uix"/>"#,
    #"<Game version="0" name="Z" start="a.uix"/>"#,
    #"<Game version="1" name="  " start="a.uix"/>"#,
    #"<Game version="1" name="Z"/>"#,
    #"<Game version="1" name="Z" id="../z" start="a.uix"/>"#,
    #"<Game version="1" name="Z" id="" start="a.uix"/>"#,
    #"<Game version="1" name="ザック" start="a.uix"/>"#,
    #"<Game version="1" name="Z" start="."/>"#,
    #"<Game version="1" name="Z" start="a.uix" mode="dusk"/>"#,
    #"<Game version="1" name="Z" start="missing.uix"/>"#,
    #"<Game version="1" name="Z" start="a.uix" appearance="../look.xml"/>"#,
    #"<Game version="1" name="Z" start="/etc/hosts"/>"#,
    #"<Game version="1" name="Z" start=""/>"#,
    #"<Window version="1" name="Z" start="a.uix"/>"#,
    #"<Game version="1" name="Z" start="a.uix">"#,
    "",
    #"<!DOCTYPE Game [<!ENTITY z "Z">]><Game version="1" name="&z;" start="a.uix"/>"#,
])
func aGameFileThatCantBeRightIsRefused(text: String) throws {
    let folder = try folder(["a.uix": shell])
    defer { try? FileManager.default.removeItem(at: folder) }

    #expect(throws: GameError.self) {
        try Game(data: Data(text.utf8), folder: folder)
    }
}

@Test(arguments: [
    (#"name="Dress Up Zack!""#, "dress-up-zack"),
    (#"name="Dress Up Zack 2" id="zack""#, "zack"),
    (#"name="ザック" id="Zack_1.0""#, "Zack_1.0"),
])
func aGamesIDIsItsOwnOrComesFromItsName(attributes: String, id: String) throws {
    let folder = try folder(["a.uix": shell])
    defer { try? FileManager.default.removeItem(at: folder) }

    #expect(try Game(data: Data(#"<Game version="1" \#(attributes) start="a.uix"/>"#.utf8), folder: folder).id == id)
}

@Test func aGameForANewerDepotSaysSo() throws {
    #expect(throws: GameError.tooNew(version: 2)) {
        try Game(data: Data(#"<Game version="2"/>"#.utf8), folder: URL(fileURLWithPath: "/"))
    }
}

@Test func aFolderWithoutAGameFileSaysSo() throws {
    let folder = try folder([:])
    defer { try? FileManager.default.removeItem(at: folder) }

    #expect(throws: GameError.notAGame(folder.path)) { try Game(contentsOf: folder) }
    #expect(throws: DocumentError.self) { try Game(contentsOf: folder.appendingPathComponent("none")) }
}

@Test func aFileIsReadAndAFolderIsnt() throws {
    let folder = try folder(["a.txt": "four", "empty.txt": ""])
    defer { try? FileManager.default.removeItem(at: folder) }
    let files = GameFiles.onDisk
    let file = folder.appendingPathComponent("a.txt")

    #expect(files.contains(file))
    #expect(!files.contains(folder))
    #expect(!files.contains(folder.appendingPathComponent("b.txt")))
    #expect(try files.data(at: file, limit: 4) == Data("four".utf8))
    #expect(try files.data(at: folder.appendingPathComponent("empty.txt")).isEmpty)
    #expect(throws: DocumentError.tooLarge(bytes: 4)) { try files.data(at: file, limit: 3) }
    let missing = folder.appendingPathComponent("b.txt")
    let error = #expect(throws: DocumentError.self) { try files.data(at: missing) }
    guard case .unreadable(missing.path, _) = error else {
        Issue.record("expected the missing file to be named, not \(String(describing: error))")
        return
    }
}

// MARK: Packed games

private func packed(_ path: String) -> URL { GameFiles.packedFolder.appendingPathComponent(path) }

@Test func aPackedGameIsReadByItsPaths() throws {
    let files = GameFiles(packed: [
        "game.xml": Data(#"<Game version="1" name="Zack" start="menus/start.uix" appearance="look.xml"/>"#.utf8),
        "menus/start.uix": Data(
            #"<UIScript version="1"><Shell width="800" height="450"/><Instance name="a" scene="../parts/b.uix" x="0" y="0"/></UIScript>"#.utf8
        ),
        "parts/b.uix": Data(#"<UIScript version="1"><Scene width="10" height="10"/></UIScript>"#.utf8),
        "look.xml": Data(#"<Appearance version="1"/>"#.utf8),
        "art/été.png": Data([1]),
    ])
    let game = try Game(packed: files)
    let document = try game.document(at: game.start)
    #expect(document.script.instances.count == 1)
    #expect(document.appearance != nil)
    #expect(files.contains(packed("menus/../art/été.png")))
    #expect(!files.contains(packed("art")))
    #expect(throws: DocumentError.tooLarge(bytes: 1)) { try files.data(at: packed("art/été.png"), limit: 0) }
}

// This file is on disk, and a document could name it.
@Test func aPackedGameReadsNothingOnDisk() throws {
    let files = GameFiles(packed: ["a.txt": Data()])
    let here = URL(fileURLWithPath: #filePath)
    #expect(GameFiles.onDisk.contains(here))
    #expect(!files.contains(here))
    #expect(!files.contains(packed("../\(here.path)")))
    // As far down as the packed one, in another folder.
    #expect(!files.contains(URL(fileURLWithPath: "/other/a.txt")))
    #expect(throws: DocumentError.self) { try files.data(at: here) }
    #expect(throws: GameError.notAGame("The packed game")) { try Game(packed: files) }
}
