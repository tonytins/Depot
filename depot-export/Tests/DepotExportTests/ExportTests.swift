import DepotCore
@testable import DepotExport
import Foundation
import Testing
import ZIPFoundation
#if os(macOS)
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers
#endif

// A program for Linux, as far as anything here looks.
private let linux = Data([0x7F, 0x45, 0x4C, 0x46]) + Data("a player".utf8)

private func inFolder(_ work: (URL) throws -> Void) throws {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-export-\(UUID())", isDirectory: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    try work(folder)
}

/// A game in `folder`, and the files it's packed with.
private func game(in folder: URL, name: String = "Hats", _ more: [String: String] = [:]) throws -> (Game, [String: Data]) {
    let files = [
        "game.xml": #"<Game version="1" name="\#(name)" id="hats_1" start="start.uix"/>"#,
        "start.uix": #"<UIScript version="1"><Shell width="400" height="300"/></UIScript>"#,
    ].merging(more) { $1 }
    for (path, text) in files {
        let file = folder.appendingPathComponent(path)
        try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
        try Data(text.utf8).write(to: file)
    }
    let game = try Game(contentsOf: folder)
    return (game, try GameContents(of: game).read(from: game))
}

private func player(_ data: Data, in folder: URL) throws -> PlayerProgram {
    let file = folder.appendingPathComponent("depot-player")
    try data.write(to: file)
    return try PlayerProgram(at: file)
}

private func names(in folder: URL) throws -> [String] {
    try FileManager.default.contentsOfDirectory(atPath: folder.path).sorted()
}

// MARK: The export

@Test func aLinuxGameIsOneProgramAndItsLicences() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"), ["art/hat.png": "a hat", "empty.txt": ""])
        let out = folder.appendingPathComponent("new/out")
        let made = try Export(of: game, files: files, with: player(linux, in: folder)).write(in: out)

        #expect(made.lastPathComponent == "Hats")
        #expect(try names(in: out) == ["Hats"])
        #expect(try names(in: made) == ["Hats", "Licences.txt"])
        let program = made.appendingPathComponent("Hats")
        #expect(FileManager.default.isExecutableFile(atPath: program.path))

        // What depot-player looks for: a zip after the player, that ends with a record of 22 bytes and no comment.
        let data = try Data(contentsOf: program)
        #expect(data.starts(with: linux))
        let end = [UInt8](data.suffix(22))
        #expect(Array(end.prefix(4)) == [0x50, 0x4B, 0x05, 0x06])
        #expect(Int(end[10]) == files.count)
        #expect(Array(end.suffix(2)) == [0, 0])
        let archive = try Archive(data: Data(data.dropFirst(linux.count)), accessMode: .read)
        var packed: [String: Data] = [:]
        for entry in archive {
            var contents = Data()
            _ = try archive.extract(entry) { contents.append($0) }
            packed[entry.path] = contents
        }
        #expect(packed == files)
    }
}

@Test func anEarlierExportIsReplacedAndNothingElseIs() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"))
        let out = folder.appendingPathComponent("out")
        let player = try player(linux, in: folder)
        let made = try Export(of: game, files: files, with: player).write(in: out)
        let first = try Data(contentsOf: made.appendingPathComponent("Hats"))

        _ = try Export(of: game, files: files.merging(["more.txt": Data()]) { $1 }, with: player).write(in: out)
        let second = try Data(contentsOf: made.appendingPathComponent("Hats"))
        #expect(second.count > first.count)
        #expect(try names(in: out) == ["Hats"])

        // Someone's own, which replacing the folder would lose.
        try Data().write(to: made.appendingPathComponent("save.txt"))
        #expect(throws: ExportError.occupied(made.path)) { try Export(of: game, files: files, with: player).write(in: out) }
        #expect(try names(in: made) == ["Hats", "Licences.txt", "save.txt"])
        #expect(try Data(contentsOf: made.appendingPathComponent("Hats")) == second)
        #expect(try names(in: out) == ["Hats"])
    }
}

@Test func oneThatFailsLeavesTheLastOne() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"))
        let out = folder.appendingPathComponent("out")
        let player = try player(linux, in: folder)
        let made = try Export(of: game, files: files, with: player).write(in: out)
        let first = try Data(contentsOf: made.appendingPathComponent("Hats"))

        let many = Dictionary(uniqueKeysWithValues: (0 ... PackedFiles.mostFiles).map { ("\($0)", Data()) })
        #expect(throws: ExportError.tooLarge) { try Export(of: game, files: many, with: player).write(in: out) }
        #expect(try names(in: out) == ["Hats"])
        #expect(try Data(contentsOf: made.appendingPathComponent("Hats")) == first)
    }
}

@Test func aGameIsntExportedIntoItself() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"))
        let export = Export(of: game, files: files, with: try player(linux, in: folder))
        for path in ["game", "game/out", "game/../game"] {
            #expect(throws: ExportError.self, "\(path)") { try export.write(in: folder.appendingPathComponent(path)) }
        }
        #expect(try names(in: game.folder) == ["game.xml", "start.uix"])
        // Beside it, with a name that starts the same.
        _ = try export.write(in: folder.appendingPathComponent("game-out"))
    }
}

@Test(arguments: [
    ("Dress Up: Zack/2", "Dress Up- Zack-2"), ("..hidden.", "hidden"), ("Été 🎩", "Été 🎩"), ("???", "hats_1"),
    (String(repeating: "long ", count: 60), "hats_1"),
])
func aGamesNameIsOneAFileCanHave(name: String, expected: String) throws {
    try inFolder { folder in
        let (game, _) = try game(in: folder, name: name)
        #expect(Export.fileName(for: game) == expected)
    }
}

#if os(macOS)
@Test func aMacIconHasEverySizeUpToThePictures() throws {
    func png(_ width: Int, _ height: Int) throws -> Data {
        let context = try #require(CGContext(
            data: nil, width: width, height: height, bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        ))
        context.setFillColor(CGColor(red: 1, green: 0, blue: 0, alpha: 1))
        context.fill(CGRect(x: 0, y: 0, width: width, height: height))
        let data = NSMutableData()
        let file = try #require(CGImageDestinationCreateWithData(data, UTType.png.identifier as CFString, 1, nil))
        CGImageDestinationAddImage(file, try #require(context.makeImage()), nil)
        #expect(CGImageDestinationFinalize(file))
        return data as Data
    }
    func sizes(_ icon: Data) throws -> [Int] {
        let file = try #require(CGImageSourceCreateWithData(icon as CFData, nil))
        return (0 ..< CGImageSourceGetCount(file)).compactMap { CGImageSourceCreateImageAtIndex(file, $0, nil) }.map(\.width).sorted()
    }

    #expect(try sizes(#require(MacIcon.data(from: png(1024, 1024)))) == [16, 32, 32, 64, 128, 256, 256, 512, 512, 1024])
    #expect(try sizes(#require(MacIcon.data(from: png(500, 500)))) == [16, 32, 32, 64, 128, 256, 256, 512, 512])
    // A wide one is in the middle of a square.
    let wide = try #require(MacIcon.data(from: png(200, 100)))
    let file = try #require(CGImageSourceCreateWithData(wide as CFData, nil))
    #expect(CGImageSourceCreateImageAtIndex(file, 0, nil).map { $0.width == $0.height } == true)

    #expect(MacIcon.data(from: Data("no".utf8)) == nil)
    #expect(try MacIcon.data(from: png(500, 500).prefix(60)) == nil)
}

@Test func aMacGameIsASignedApp() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"), name: "Hats &amp; Coats")
        // Any program will do to be signed.
        let player = try PlayerProgram(at: URL(fileURLWithPath: "/usr/bin/true"))
        let app = try Export(of: game, files: files, with: player, icon: Data("an icon".utf8)).write(in: folder.appendingPathComponent("out"))
        #expect(app.lastPathComponent == "Hats & Coats.app")
        #expect(try names(in: app.appendingPathComponent("Contents/Resources")) == ["Licences.txt", "game.zip", "icon.icns"])
        let about = try #require(Bundle(url: app))
        #expect(about.object(forInfoDictionaryKey: "CFBundleIconFile") as? String == "icon")
        #expect(about.bundleIdentifier == "depot.game.hats-1")
        #expect(about.executableURL?.lastPathComponent == "Hats & Coats")

        let check = Process()
        check.executableURL = URL(fileURLWithPath: "/usr/bin/codesign")
        check.arguments = ["--verify", "--strict", app.path]
        try check.run()
        check.waitUntilExit()
        #expect(check.terminationStatus == 0)
    }
}
#else
@Test func aMacGameNeedsAMac() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder.appendingPathComponent("game"))
        let export = Export(of: game, files: files, with: try player(Data([0xCF, 0xFA, 0xED, 0xFE]), in: folder))
        #expect(throws: ExportError.needsAMac) { try export.write(in: folder.appendingPathComponent("out")) }
    }
}
#endif

// MARK: The player

@Test func aPlayerSaysWhichSystemItsFor() throws {
    try inFolder { folder in
        let plain = try player(linux, in: folder)
        #expect(plain.system == .linux)
        #expect(!plain.needsSwift)
        let ordinary = try player(linux + Data("\0libswiftCore.so\0".utf8), in: folder)
        #expect(ordinary.needsSwift)
        let mac = try player(Data([0xCA, 0xFE, 0xBA, 0xBE]), in: folder)
        #expect(mac.system == .macOS)
        #expect(throws: ExportError.windowsPlayer) { try player(Data("MZ".utf8), in: folder) }
        #expect(throws: ExportError.self) { try player(Data("#!/bin/sh".utf8), in: folder) }
        #expect(throws: ExportError.noPlayer) { try PlayerProgram.beside(folder.appendingPathComponent("nowhere/depot-export")) }
    }
}

// Everything depot-player is made with is pinned, so something new in it shows up here.
@Test func theLicencesNameEverythingInThePlayer() throws {
    struct Resolved: Decodable {
        struct Pin: Decodable { let location: String }
        let pins: [Pin]
    }
    let file = URL(fileURLWithPath: #filePath).deletingLastPathComponent().appendingPathComponent("../../../depot-player/Package.resolved")
    let resolved = try JSONDecoder().decode(Resolved.self, from: Data(contentsOf: file))
    let licences = String(decoding: PackageResources.Licences_txt, as: UTF8.self)
    #expect(!resolved.pins.isEmpty)
    // Hudini's documentation is made with this one, and the player isn't.
    for pin in resolved.pins where !pin.location.contains("swift-docc") {
        let name = pin.location.split(separator: "/").last!.replacingOccurrences(of: ".git", with: "")
        #expect(
            licences.localizedCaseInsensitiveContains(name) || licences.localizedCaseInsensitiveContains(name.replacingOccurrences(of: "-", with: " ")),
            "Licences.txt has nothing about \(name)"
        )
    }
}

// MARK: The check

@MainActor
@Test func whatsWrongIsSaidBeforeItsPacked() throws {
    try inFolder { folder in
        let (game, files) = try game(in: folder, [
            "start.uix": """
                <UIScript version="1"><Shell width="400" height="300"/>
                <Image name="hat" path="art/Hat.png"/><Image name="coat" path="art/coat.png"/><Image name="sock" path="art/sock.png"/>
                </UIScript>
                """,
            "art/hat.png": "", "art/coat.png": "", "broken.uix": "<UIScript",
        ])
        let problems = try GameCheck(of: files, from: game).problems
        #expect(problems.count == 3)
        #expect(problems.first?.hasPrefix("broken.uix: ") == true)
        #expect(problems.contains("start.uix: art/Hat.png isn't in the game, though art/hat.png is"))
        #expect(problems.contains("start.uix: art/sock.png isn't in the game"))
    }
}

@MainActor
@Test func aGameThatCantStartIsntExported() throws {
    try inFolder { folder in
        let window = #"<UIScript version="1"><Window width="40" height="30"/></UIScript>"#
        let (inFolder, files) = try game(in: folder.appendingPathComponent("a"), ["start.uix": window])
        #expect(throws: GameError.startIsntAShell("start.uix")) { try GameCheck(of: files, from: inFolder) }
        // Left out, as a personal file is.
        let (whole, all) = try game(in: folder.appendingPathComponent("b"))
        #expect(throws: ExportError.self) { try GameCheck(of: all.filter { $0.key != "start.uix" }, from: whole) }
    }
}
