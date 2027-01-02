import DepotCore
@testable import depot_player
import Foundation
import Hudini
import Raylib
import Testing

// The game Depot's New Game copies, played without a window.

private let starter = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
    .appendingPathComponent("../../../src/Depot/Starter").standardizedFileURL

private final class PlainArtist: Artist {
    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        (UIView(script: document.script, theme: look), look)
    }

    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme { look.base }

    func picture(at url: URL) -> Texture2D? { nil }
}

/// The starter being played, with what it remembers kept in a folder that goes when it does.
private final class Stand {
    let saves = FileManager.default.temporaryDirectory.appendingPathComponent("depot-starter-\(UUID())", isDirectory: true)
    private(set) var reported: [String] = []
    private(set) var session: Session!

    init() throws { try play() }

    deinit { try? FileManager.default.removeItem(at: saves) }

    func play() throws {
        session = try Session(
            Opening(Game(contentsOf: starter)), artist: PlainArtist(), memoryIn: saves,
            print: { _ in }, report: { [unowned self] in
                // Pictures need a window.
                if !$0.contains("couldn't load the image") { reported.append($0) }
            }
        )
    }

    /// The window that's in front.
    var front: Screen { get throws { try #require(session.windows.frontWindow.flatMap(session.screen(showing:))) } }
    func press(_ name: String) throws { session.handle(.view(.pressed(control: name)), on: try front) }
    func text(_ name: String) throws -> String { try #require(front.view.text(named: name)) }
    func price(_ cents: Float) throws { session.handle(.view(.changed(control: "price", value: cents)), on: try front) }
    func wait(_ seconds: Int) { for _ in 0..<seconds { session.tick(1) } }
}

@Test func customersComeToTheStarterAndALowPriceBringsThemSooner() throws {
    let stand = try Stand()
    #expect(try stand.text("money") == "$5.00")
    // Every 3 seconds at a dollar, and every 1.5 at a quarter once that one has come.
    stand.wait(3)
    #expect(try stand.text("money") == "$6.00")
    #expect(try stand.text("cups") == "Cups left: 7")
    try stand.price(25)
    stand.wait(3)
    stand.wait(4)
    #expect(try stand.text("cups") == "Cups left: 4")

    // Out of cups, nobody pays, until there are more.
    stand.wait(100)
    let money = try stand.text("money")
    stand.wait(100)
    #expect(try stand.text("money") == money)
    try stand.press("squeeze")
    #expect(try stand.text("cups") == "Cups left: 10")
    #expect(stand.reported.isEmpty)
}

@Test func theStarterNeverGoesBroke() throws {
    let stand = try Stand()
    try stand.price(25)
    for _ in 0..<20 {
        while try stand.text("cost").hasPrefix("10 more") { try stand.press("squeeze") }
        stand.wait(200)
        #expect(try stand.text("cost").hasPrefix("10 more"))
    }
    #expect(stand.reported.isEmpty)
}

@Test func theStarterShowsItsCupsAndKeepsItsBook() throws {
    let stand = try Stand()
    // The counter catches up on the frame after a sale.
    stand.wait(4)
    let lawn = try #require(stand.session.shell?.view)
    #expect((1...9).filter { !lawn.isHidden(named: "cup\($0)") } == Array(1...7))
    try stand.press("squeeze")
    try stand.press("book")
    stand.wait(1)
    #expect(try stand.text("lines") == "Bought lemons for $2.00\nSold a cup for $1.00\nOpened with $5.00")
}

@Test func theStarterAsksBeforeClosingAndIsAsItWasNextTime() throws {
    let stand = try Stand()
    stand.wait(3)
    stand.session.handle(.closeRequested, on: try stand.front)
    #expect(try stand.text("made") == "You have $6.00 in the till.")
    try stand.press("keep")
    #expect(try stand.text("cups") == "Cups left: 7")
    // The question's own close button is the safe answer too.
    stand.session.handle(.closeRequested, on: try stand.front)
    stand.session.handle(.closeRequested, on: try stand.front)
    #expect(try stand.text("cups") == "Cups left: 7")
    #expect(!stand.session.isOver)

    stand.session.handle(.closeRequested, on: try stand.front)
    try stand.press("close")
    #expect(stand.session.isOver)
    stand.session.save()
    try stand.play()
    #expect(try stand.text("money") == "$6.00")
    #expect(stand.reported.isEmpty)
}
