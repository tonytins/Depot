import DepotCore
@testable import DepotPlayer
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
}

@Test(arguments: [
    ("top", "tops", "Purple jumper", 13), ("bottom", "bottoms", "Beat-up jeans", 9), ("outfit", "outfits", "Trench coat", 6),
])
func theArrowsGoAroundEverythingZackHas(row: String, folder: String, first: String, count: Int) throws {
    let closet = try Closet()
    #expect(try closet.text("\(row)Name") == first)
    for (arrow, back) in [("Forward", "Back"), ("Back", "Forward")] {
        var names: Set<String> = []
        for _ in 0..<count {
            try closet.press(row + arrow)
            names.insert(try closet.text("\(row)Name"))
        }
        #expect(names.count == count)
        #expect(try closet.text("\(row)Name") == first)
        try closet.press(row + arrow)
        try closet.press(row + back)
        #expect(try closet.text("\(row)Name") == first)
    }
    // Nothing in the folder is left out, and every picture was there.
    let files = try FileManager.default.contentsOfDirectory(atPath: example.appendingPathComponent("art/\(folder)").path)
    #expect(Set(closet.wardrobe.asked[folder] ?? []) == Set(files))
    #expect(closet.reported.isEmpty)
}

@Test func zackHasOnWhatHeDidNextTime() throws {
    let closet = try Closet()
    try closet.press("topForward")
    try closet.press("bottomBack")
    try closet.press("outfitForward")
    try closet.press("outfitsItem")
    closet.session.save()

    try closet.play()
    #expect(try closet.text("topName") == "Old sweatshirt")
    #expect(try closet.text("bottomName") == "Jeans")
    #expect(try closet.text("outfitName") == "Red coat")
    #expect(try closet.shell.value("outfitsItem") == .boolean(true))
    #expect(closet.reported.isEmpty)
}

// The first version kept only whether he was in an outfit, under the name that's now which one.
@Test func anOlderGameOrClothesThatAreGoneStartHimAsUsual() throws {
    let closet = try Closet(memory: """
        {"version":1,"memory":{"table":[{"name":"outfits","value":{"boolean":true}},{"name":"tops","value":{"string":"cape"}}]}}
        """)
    #expect(try closet.text("outfitName") == "Trench coat")
    #expect(try closet.text("topName") == "Purple jumper")
    try closet.press("outfitForward")
    #expect(try closet.text("outfitName") == "Red coat")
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
