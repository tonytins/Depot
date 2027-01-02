import DepotCore
@testable import DepotPlayer
import Foundation
import Testing
import ZIPFoundation

// Games packed in with a program, played without a window.

private let program = Data("a program, as far as this goes".utf8)

/// A zip of these files.
private func zip(_ files: [(String, Data)], compressed: Bool = false) throws -> Data {
    let archive = try Archive(accessMode: .create)
    for (path, data) in files {
        try archive.addEntry(
            with: path, type: .file, uncompressedSize: Int64(data.count), compressionMethod: compressed ? .deflate : .none
        ) { position, size in data.subdata(in: Int(position) ..< Int(position) + size) }
    }
    return try #require(archive.data)
}

private func zip(_ files: [String: String]) throws -> Data {
    try zip(files.sorted { $0.key < $1.key }.map { ($0.key, Data($0.value.utf8)) })
}

/// Finds the game in a program with these contents, as it would be on disk, or in a Mac app with this for its `game.zip`.
private func find(in contents: Data, resource: Data? = nil) throws -> GameFiles? {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-packed-\(UUID())", isDirectory: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    let file = folder.appendingPathComponent("Contents/MacOS/Game")
    try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
    try contents.write(to: file)
    if let resource {
        let resources = folder.appendingPathComponent("Contents/Resources", isDirectory: true)
        try FileManager.default.createDirectory(at: resources, withIntermediateDirectories: true)
        try resource.write(to: resources.appendingPathComponent("game.zip"))
    }
    return try PackedGame.files(in: file)
}

private let small = [
    "game.xml": #"<Game version="1" name="G" start="start.uix"/>"#,
    "start.uix": """
        <UIScript version="1"><Shell width="400" height="300"/>
        <Visual name="shirt" x="0" y="0" width="10" height="10"/></UIScript>
        """,
    "start.lua": """
        local rules = require("code/rules")
        ui.set_image("shirt", "art/shirt.png")
        memory = memory or { total = 0 }
        memory.total = memory.total + rules.add(game.data("numbers.json"))
        print(memory.total)
        """,
    "code/rules.lua": "return { add = function(list) return list[1] + list[2] end }",
    "numbers.json": "[2, 3]",
    "art/shirt.png": "",
]

@Test func aPackedGamePlaysWithItsScriptsAndData() throws {
    let files = try #require(try find(in: program + zip(small)))
    let saves = FileManager.default.temporaryDirectory.appendingPathComponent("depot-packed-\(UUID())", isDirectory: true)
    defer { try? FileManager.default.removeItem(at: saves) }
    var printed: [String] = [], reported: [String] = []
    let artist = FakeArtist()
    // The second time, it remembers the first.
    for _ in 1 ... 2 {
        let session = try Session(
            Opening(Game(packed: files)), artist: artist, memoryIn: saves, print: { printed.append($0) }, report: { reported.append($0) }
        )
        session.save()
    }
    #expect(printed == ["5", "10"])
    #expect(reported.isEmpty)
    #expect(artist.asked == ["shirt.png", "shirt.png"])
}

@Test func aProgramWithNoGameHasNone() throws {
    #expect(try find(in: program) == nil)
    #expect(try find(in: Data()) == nil)
    // Only the end counts.
    #expect(try find(in: zip(small) + program) == nil)
}

@Test func aMacAppHasItsGameInItsResources() throws {
    let files = try #require(try find(in: program, resource: zip(small)))
    #expect(try Game(packed: files).name == "G")
    #expect(throws: PackedGameError.damaged("it isn't a zip")) { try find(in: program, resource: program) }
}

@Test func aCompressedZipIsReadToo() throws {
    let text = Data(String(repeating: "hats ", count: 1000).utf8)
    let packed = try zip([("a.txt", text)], compressed: true)
    #expect(packed.count < text.count)
    #expect(try find(in: program + packed)?.data(at: GameFiles.packedFolder.appendingPathComponent("a.txt")) == text)
}

@Test func aDamagedGameIsRefused() throws {
    let whole = try zip(small)
    func refused(_ zip: Data, _ comment: Comment) {
        #expect(throws: PackedGameError.self, comment) { try find(in: program + zip) }
    }
    // A byte of a file's contents, which its sum gives away.
    var changed = whole
    let contents = try #require(whole.range(of: Data("[2, 3]".utf8)))
    changed[contents.lowerBound] = UInt8(ascii: "{")
    refused(changed, "changed")
    // The list's second entry isn't one.
    var unlisted = whole
    let mark = Data([0x50, 0x4B, 0x01, 0x02])
    let first = try #require(whole.range(of: mark))
    let second = try #require(whole.range(of: mark, in: first.upperBound ..< whole.endIndex))
    unlisted[second.lowerBound] = 0
    refused(unlisted, "unlisted")
    refused(try zip([("a.txt", Data()), ("a.txt", Data())]), "twice")
    // Its start is gone, and so is the program.
    #expect(throws: PackedGameError.damaged("some of it is missing")) { try find(in: whole.dropFirst(100)) }
}

@Test func everyExampleGameOpensPacked() throws {
    let examples = URL(fileURLWithPath: #filePath).deletingLastPathComponent().appendingPathComponent("../../../examples").standardizedFileURL
    for name in ["dress-up-zack", "distro-tycoon"] {
        let folder = examples.appendingPathComponent(name)
        let paths = try FileManager.default.subpathsOfDirectory(atPath: folder.path).sorted()
            .filter { GameFiles.onDisk.contains(folder.appendingPathComponent($0)) }
        let files = try #require(try find(in: program + zip(paths.map { ($0, try Data(contentsOf: folder.appendingPathComponent($0))) })))
        var reported: [String] = []
        let artist = FakeArtist()
        _ = try Session(Opening(Game(packed: files)), artist: artist, memoryIn: nil, print: { _ in }, report: { reported.append($0) })
        // It has no window to load pictures in.
        #expect(reported.filter { !$0.contains("couldn't load the image") } == [], "\(name)")
    }
}
