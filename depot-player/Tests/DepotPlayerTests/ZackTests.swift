import DepotCore
@testable import depot_player
import Foundation
import Hudini
import Raylib
import Testing

// Dress Up Zack, Depot's example, played without a window.

private let example = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
    .appendingPathComponent("../../../examples/dress-up-zack").standardizedFileURL

/// Gives a picture for each that's there, and remembers the last asked for from each folder.
private final class Wardrobe: Artist {
    private(set) var asked: [String: [String]] = [:]

    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        (UIView(script: document.script, theme: look), look)
    }

    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme { look.base }

    func picture(at url: URL) -> Texture2D? {
        asked[url.deletingLastPathComponent().lastPathComponent, default: []].append(url.lastPathComponent)
        return FileManager.default.fileExists(atPath: url.path) ? Texture2D() : nil
    }
}

private final class Closet {
    let saves = FileManager.default.temporaryDirectory.appendingPathComponent("depot-zack-\(UUID())", isDirectory: true)
    private(set) var wardrobe = Wardrobe()
    private(set) var reported: [String] = []
    private(set) var session: Session!

    /// - Parameter memory: What was saved by an earlier game, if there was one.
    init(memory: String? = nil) throws {
        if let memory {
            let file = saves.appendingPathComponent("dress-up-zack/memory.json")
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try Data(memory.utf8).write(to: file)
        }
        try play()
    }

    deinit { try? FileManager.default.removeItem(at: saves) }

    func play() throws {
        wardrobe = Wardrobe()
        session = try Session(
            Opening(Game(contentsOf: example)), artist: wardrobe, memoryIn: saves,
            print: { _ in }, report: { [unowned self] in
                // The documents' own pictures need a window. A script's don't.
                if !$0.contains("couldn't load the image") { reported.append($0) }
            }
        )
    }

    var shell: Screen { get throws { try #require(session.shell) } }
    func press(_ name: String) throws { session.handle(.view(.pressed(control: name)), on: try shell) }
    func text(_ name: String) throws -> String { try #require(shell.view.text(named: name)) }
    func isOn(_ property: String, of instance: String) throws -> Bool { try shell.view.property(property, of: instance) == .flag(true) }
    func isOff(_ name: String) throws -> Bool { try shell.view.isDisabled(named: name) }

    /// The pieces on the tiles, out of all there are pictures of.
    func tiles() throws -> [String] {
        let view = try shell.view
        return try ["tops", "bottoms", "outfits"].flatMap { kind in
            try FileManager.default.contentsOfDirectory(atPath: example.appendingPathComponent("art/\(kind)").path)
                .map { String($0.dropLast(".png".count)) }
        }.filter { view.property("ring", of: "pieces/\($0)") != nil }
    }

    /// The tiles marked as what he has on.
    func worn() throws -> [String] {
        try tiles().filter { piece in
            let marks = try ["ring", "tick"].map { try isOn($0, of: "pieces/\(piece)") }
            #expect(marks[0] == marks[1])
            return marks[0]
        }
    }
}

@Test(arguments: [("tops", 13, [10, 3]), ("bottoms", 9, [9]), ("outfits", 6, [6])])
func everythingZackHasIsOnATile(kind: String, count: Int, pages: [Int]) throws {
    let closet = try Closet()
    try closet.press("\(kind)/open")
    var pieces: [String] = []
    for (page, size) in pages.enumerated() {
        #expect(try closet.text("page") == "\(page + 1) of \(pages.count)")
        #expect(try closet.isOff("pageBack") == (page == 0))
        #expect(try closet.isOff("pageForward") == (page == pages.count - 1))
        let tiles = try closet.tiles()
        #expect(tiles.count == size)
        pieces += tiles
        if page < pages.count - 1 { try closet.press("pageForward") }
    }
    #expect(Set(pieces).count == count)
    // Nothing in the folder is left out, and every picture was there.
    let files = try FileManager.default.contentsOfDirectory(atPath: example.appendingPathComponent("art/\(kind)").path)
    #expect(Set(pieces.map { "\($0).png" }) == Set(files))
    #expect(Set(closet.wardrobe.asked[kind] ?? []) == Set(files))

    // Each goes on him when it's pressed, and is the only one marked.
    if pages.count > 1 { try closet.press("pageBack") }
    for page in pages.indices {
        for piece in try closet.tiles() {
            try closet.press("pieces/\(piece)/wear")
            #expect(try closet.worn() == [piece])
            #expect(try closet.isOn("outfitShown", of: "zack") == (kind == "outfits"))
        }
        if page < pages.count - 1 { try closet.press("pageForward") }
    }
    #expect(closet.reported.isEmpty)
}

@Test func separatesAndOutfitsGoOnInPlaceOfEachOther() throws {
    let closet = try Closet()
    let separates = ["topShown", "bottomShown"]
    #expect(try closet.worn() == ["purple-jumper"])
    #expect(try closet.text("wearing") == "Purple jumper, beat-up jeans")
    #expect(try separates.allSatisfy { try closet.isOn($0, of: "zack") })

    // Looking isn't wearing. The tiles have him in the outfits, and he's still in his separates.
    try closet.press("outfits/open")
    #expect(try closet.text("kindTitle") == "Outfits")
    #expect(try closet.worn().isEmpty)
    #expect(try closet.isOn("outfitShown", of: "pieces/snowsuit"))
    #expect(try !closet.isOn("topShown", of: "pieces/snowsuit"))
    #expect(try !closet.isOn("outfitShown", of: "zack"))

    try closet.press("pieces/snowsuit/wear")
    #expect(try closet.text("wearing") == "Snowsuit")
    #expect(try closet.isOn("outfitShown", of: "zack"))
    #expect(try !separates.contains { try closet.isOn($0, of: "zack") })

    // Nothing in separates is on him now, and the one pressed goes on with the other he had.
    try closet.press("bottoms/open")
    #expect(try closet.worn().isEmpty)
    #expect(try closet.isOn("topShown", of: "pieces/twt"))
    try closet.press("pieces/twt/wear")
    #expect(try closet.worn() == ["twt"])
    #expect(try closet.text("wearing") == "Purple jumper, TwT")
    #expect(try !closet.isOn("outfitShown", of: "zack"))
    #expect(closet.reported.isEmpty)
}

@Test func zackHasOnWhatHeDidNextTime() throws {
    let closet = try Closet()
    try closet.press("pageForward")
    try closet.press("pieces/red-shirt/wear")
    try closet.press("bottoms/open")
    try closet.press("pieces/jeans/wear")
    closet.session.save()

    // It opens at the page with what he has on.
    try closet.play()
    #expect(try closet.text("wearing") == "Red shirt, jeans")
    #expect(try closet.text("page") == "2 of 2")
    #expect(try closet.worn() == ["red-shirt"])

    try closet.press("outfits/open")
    try closet.press("pieces/red-coat/wear")
    closet.session.save()
    try closet.play()
    #expect(try closet.text("kindTitle") == "Outfits")
    #expect(try closet.worn() == ["red-coat"])
    try closet.press("tops/open")
    #expect(try closet.text("page") == "2 of 2")
    #expect(closet.reported.isEmpty)
}

// What the version with arrows kept is still what he has on.
@Test func anEarlierGameIsCarriedOn() throws {
    let closet = try Closet(memory: """
        {"version":1,"memory":{"table":[{"name":"outfits","value":{"string":"red-dress"}},{"name":"tops","value":{"string":"raw-shirt"}},
        {"name":"bottoms","value":{"string":"owo"}},{"name":"in_outfit","value":{"boolean":true}},{"name":"fan","value":{"boolean":false}}]}}
        """)
    #expect(try closet.worn() == ["red-dress"])
    try closet.press("tops/open")
    try closet.press("pieces/raw-shirt/wear")
    #expect(try closet.text("wearing") == "Raw shirt, owo;")
    #expect(closet.reported.isEmpty)
}

// The first version kept only whether he was in an outfit, under the name that's now which one.
@Test func anOlderGameOrClothesThatAreGoneStartHimAsUsual() throws {
    let closet = try Closet(memory: """
        {"version":1,"memory":{"table":[{"name":"outfits","value":{"boolean":true}},{"name":"tops","value":{"string":"cape"}}]}}
        """)
    #expect(try closet.worn() == ["purple-jumper"])
    try closet.press("outfits/open")
    try closet.press("pieces/trench-coat/wear")
    #expect(try closet.worn() == ["trench-coat"])
    #expect(closet.reported.isEmpty)
}

@Test func zackMovesAndTheFanStopsWhenItsPressed() throws {
    let closet = try Closet()
    let second = { for _ in 0..<60 { closet.session.tick(1 / 60) } }
    for _ in 0..<6 { second() }
    for (folder, pictures) in [("fan", 14), ("eyes", 7), ("mouth", 12), ("tail", 3)] {
        #expect(Set(closet.wardrobe.asked[folder] ?? []).count == pictures)
    }

    try closet.press("fan")
    let turns = closet.wardrobe.asked["fan"]?.count, blinks = closet.wardrobe.asked["eyes"]?.count
    for _ in 0..<6 { second() }
    #expect(closet.wardrobe.asked["fan"]?.count == turns)
    #expect(closet.wardrobe.asked["eyes"]?.count != blinks)

    // It's still off next time, until it's pressed.
    closet.session.save()
    try closet.play()
    second()
    #expect(closet.wardrobe.asked["fan"] == nil)
    try closet.press("fan")
    second()
    #expect(closet.wardrobe.asked["fan"] != nil)
    #expect(closet.reported.isEmpty)
}
