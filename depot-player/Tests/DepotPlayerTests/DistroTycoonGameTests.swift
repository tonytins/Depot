import DepotCore
@testable import DepotPlayer
import Foundation
import Hudini
import Raylib
import Testing

// Distro Tycoon played through its windows, without one on the screen. What the rules do is in DistroTycoonTests.

private let example = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
    .appendingPathComponent("../../../examples/distro-tycoon").standardizedFileURL

/// Remembers the look that was asked for last, and the last picture asked for.
private final class Painter: Artist {
    private(set) var look: Look?

    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        (UIView(script: document.script, theme: look), look)
    }

    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme {
        self.look = look
        return look.base
    }

    func picture(at url: URL) -> Texture2D? {
        FileManager.default.fileExists(atPath: url.path) ? Texture2D() : nil
    }
}

/// A game being played. It fails the test if anything was reported by the time it goes.
private final class Desk {
    private let saves = FileManager.default.temporaryDirectory.appendingPathComponent("depot-desk-\(UUID())", isDirectory: true)
    private let painter = Painter()
    private var session: Session!
    private(set) var reported: [String] = []

    init() throws { try play() }

    deinit { try? FileManager.default.removeItem(at: saves) }

    func play() throws {
        session?.save()
        session = nil
        session = try Session(
            Opening(Game(contentsOf: example)), artist: painter, memoryIn: saves,
            print: { _ in }, report: { [unowned self] in
                // The documents' own pictures need a window. A script's don't.
                if !$0.contains("couldn't load the image") { reported.append($0) }
            }
        )
    }

    var look: [String] { [painter.look?.mode.rawValue, painter.look?.appearance?.lastPathComponent].compactMap(\.self) }

    func screen(_ name: String) throws -> Screen {
        if name == "desktop" {
            return try #require(session.shell)
        }
        let open = session.windows.windows.compactMap(session.screen(showing:))
        return try #require(open.first { $0.file == name + ".uix" }, "\(name) isn't open")
    }

    func isOpen(_ name: String) -> Bool { (try? screen(name)) != nil }
    func text(_ name: String, in window: String = "studio") throws -> String { try #require(screen(window).view.text(named: name)) }
    func rows(_ name: String, in window: String = "studio") throws -> [String] { try #require(screen(window).view.list(named: name)).items }
    func isOn(_ name: String, in window: String = "studio") throws -> Bool { try screen(window).view.isSelected(named: name) }
    func isOff(_ name: String, in window: String = "studio") throws -> Bool { try screen(window).view.isDisabled(named: name) }
    func isShown(_ name: String, in window: String = "desktop") throws -> Bool { try !screen(window).view.isHidden(named: name) }

    func tell(_ event: UIView.Event, in window: String) throws { session.handle(.view(event), on: try screen(window)) }
    func press(_ name: String, in window: String = "studio") throws { try tell(.pressed(control: name), in: window) }
    func close(_ window: String) throws { session.handle(.closeRequested, on: try screen(window)) }

    func pick(_ row: String, from name: String, in window: String = "studio") throws {
        let list = try #require(screen(window).view.list(named: name))
        let index = try #require(list.items.firstIndex(of: row), "\(name) has no \(row)")
        list.selectedIndex = index
        try tell(.selected(control: name, index: index, item: nil), in: window)
    }

    func check(_ name: String, _ isOn: Bool, in window: String) throws {
        try screen(window).view.setSelected(isOn, named: name)
        try tell(.toggled(control: name, isOn: isOn), in: window)
    }

    func name(_ name: String) throws {
        try tell(.submittedForm(form: "naming", texts: ["newName": name]), in: "studio")
    }

    /// Lets days go by at the ordinary speed of two seconds each, as frames would.
    func wait(days: Int) { for _ in 0..<(days * 8) { session.tick(0.25) } }
    /// A frame or so, for the other windows to catch up.
    func blink() { session.tick(0.001) }
    /// A frame that took far too long, as when the window is being dragged.
    func stall() { session.tick(60) }

    /// Waits for users to report something, for as long as a few years.
    func waitForAnIssue() throws {
        for _ in 0..<1000 {
            wait(days: 1)
            if try text("known") != "0" { return }
        }
        Issue.record("nothing was reported")
    }
}

@Test func aDistroGoesFromANameToARelease() throws {
    let desk = try Desk()
    #expect(try desk.isOff("release"))
    try desk.name(" Tuxedo ")
    #expect(try desk.text("distroName") == "Tuxedo")
    #expect(try desk.isOff("release"), "it has no desktop")
    try desk.press("qdeDesktop")
    #expect(try desk.isOn("qdeDesktop"))
    #expect(try !desk.isOff("release"))

    try desk.press("release")
    #expect(try desk.rows("releases").count == 1)
    #expect(try desk.isOff("release"), "a second click would release it again, the same day")
    #expect(try desk.isOff("undo"), "what's out can't be taken back")
    desk.wait(days: 20)
    #expect(try !desk.isOff("release"))
    #expect(try desk.text("users") != "0")
    #expect(desk.reported.isEmpty)
}

@Test func theClockWaitsForANameAndForThePlayer() throws {
    let desk = try Desk()
    let first = try desk.text("day", in: "desktop")
    desk.wait(days: 3)
    #expect(try desk.text("day", in: "desktop") == first)
    #expect(try desk.isOff("fast", in: "desktop"))
    try desk.name("Tuxedo")
    desk.wait(days: 3)
    #expect(try desk.text("day", in: "desktop").contains("3"))
    try desk.press("fast", in: "desktop")
    desk.wait(days: 3)
    #expect(try desk.text("day", in: "desktop").contains("15"))
    try desk.press("pause", in: "desktop")
    desk.wait(days: 3)
    #expect(try desk.text("day", in: "desktop").contains("15"))
    #expect(try desk.isOn("pause", in: "desktop"))
}

@Test func aBlankNameIsRefusedWhereItWasTyped() throws {
    let desk = try Desk()
    let note = try desk.text("nameNote")
    try desk.name("   ")
    #expect(try desk.text("nameNote") != note)
    #expect(try desk.isOff("play", in: "desktop"))
}

@Test func severalPackagesCanBeAddedInARowAndTakenBack() throws {
    let desk = try Desk()
    #expect(try desk.isOff("toggle"), "nothing is picked")
    try desk.pick("Fir", from: "available")
    for _ in 0..<3 { try desk.press("toggle") }
    #expect(try desk.rows("included") == ["Fir", "FlamingRodent", "Hubbub", "JustCards"])
    #expect(try desk.text("packageName") == "JustPascal")
    #expect(try desk.text("packages") == "4")

    try desk.press("undo")
    #expect(try desk.rows("included") == ["Fir", "FlamingRodent", "Hubbub"])
    try desk.press("undo")
    try desk.press("undo")
    #expect(try desk.rows("included") == ["Hubbub"])
    #expect(try desk.isOff("undo"))

    try desk.pick("Fir", from: "available")
    #expect(try !desk.isOff("toggle"))
    try desk.pick("Hubbub", from: "included")
    #expect(try desk.isOff("toggle"), "every distro has it")
    // A double-click picks, then submits.
    try desk.pick("UCDE", from: "available")
    try desk.tell(.submitted(control: "available", text: "UCDE"), in: "studio")
    #expect(try desk.rows("included") == ["Hubbub", "UCDE"])
    #expect(desk.reported.isEmpty)
}

@Test func choosingADesktopPutsItInPlaceOfAnother() throws {
    let desk = try Desk()
    try desk.press("qdeDesktop")
    try desk.press("ucdeDesktop")
    #expect(try desk.rows("included") == ["Hubbub", "UCDE"])
    try desk.press("undo")
    #expect(try desk.rows("included") == ["Hubbub", "QDE"])
}

@Test func anIssueIsFixedFromHubbubAndShipsWithARelease() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    try desk.press("release")
    try desk.press("hubbub", in: "desktop")
    #expect(try desk.isOff("fix", in: "hubbub"))
    try desk.waitForAnIssue()

    let issue = try #require(desk.rows("issues", in: "hubbub").first)
    try desk.pick(issue, from: "issues", in: "hubbub")
    try desk.press("fix", in: "hubbub")
    #expect(try !desk.rows("issues", in: "hubbub").contains(issue))
    #expect(try desk.isOff("fix", in: "hubbub"))
    desk.wait(days: 5)
    #expect(try desk.text("fixed") == "1")
    #expect(try desk.text("news", in: "desktop").contains { $0.isNumber }, "it's news that it's fixed")
    try desk.press("release")
    #expect(try desk.text("fixed") == "0")
    #expect(desk.reported.isEmpty)
}

@Test func newsIsCountedUntilItsSeen() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    let quiet = try desk.text("news", in: "desktop")
    try desk.press("rolling")
    desk.wait(days: 1)
    #expect(try desk.text("news", in: "desktop") != quiet)
    try desk.press("news", in: "desktop")
    desk.blink()
    #expect(try desk.text("news", in: "desktop") == quiet)
    #expect(try desk.text("items", in: "news").contains("Tuxedo"))
}

@Test func thePlayersComputerAndTheirDistroLookDifferent() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    try desk.press("plum")
    try desk.press("dark")
    desk.blink()
    #expect(desk.look == ["light", "slate.xml"], "the distro's look is its users'")

    try desk.press("settings", in: "desktop")
    #expect(try desk.isOff("distroUse", in: "settings"), "it hasn't been released")
    try desk.press("rust", in: "settings")
    desk.blink()
    #expect(desk.look == ["light", "rust.xml"])
    #expect(try desk.isOn("dark"), "Studio's is as it was")

    try desk.press("release")
    desk.blink()
    try desk.press("distroUse", in: "settings")
    desk.blink()
    #expect(desk.look == ["dark", "plum.xml"])
    #expect(try desk.isShown("plumWall") && desk.isShown("mark") && !desk.isShown("hills") && !desk.isShown("rustWall"))

    // It follows each release, apart from what the player has changed.
    try desk.press("light", in: "settings")
    try desk.press("teal")
    desk.blink()
    #expect(desk.look == ["light", "plum.xml"])
    desk.wait(days: 1)
    try desk.press("release")
    desk.blink()
    #expect(desk.look == ["light", "teal.xml"])
    try desk.press("reset", in: "settings")
    desk.blink()
    #expect(desk.look == ["dark", "teal.xml"])

    // The one it came with is as it was left.
    try desk.press("homeUse", in: "settings")
    desk.blink()
    #expect(desk.look == ["light", "rust.xml"])
    try desk.check("picture", false, in: "settings")
    desk.blink()
    #expect(try !desk.isShown("hills"))
    #expect(desk.reported.isEmpty)
}

@Test func terminalShowsTheLogAndClearsIt() throws {
    let desk = try Desk()
    try desk.press("terminal", in: "desktop")
    #expect(try desk.isOff("clear", in: "terminal"))
    try desk.name("Tuxedo")
    desk.blink()
    #expect(try desk.text("log", in: "terminal").contains("Tuxedo"))
    try desk.press("clear", in: "terminal")
    desk.blink()
    #expect(try desk.text("log", in: "terminal").isEmpty)
}

@Test func theLauncherMarksWhatsOpen() throws {
    let desk = try Desk()
    desk.blink()
    #expect(try desk.isShown("studioOpen") && !desk.isShown("hubbubOpen"))
    try desk.press("hubbub", in: "desktop")
    try desk.close("studio")
    desk.blink()
    #expect(try !desk.isShown("studioOpen") && desk.isShown("hubbubOpen"))
    try desk.press("studio", in: "desktop")
    #expect(desk.isOpen("studio"))
}

@Test func changingTheScheduleTurnsOnWhatItHas() throws {
    let desk = try Desk()
    #expect(try desk.isOff("predictable"), "it has no name")
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    #expect(try desk.isOff("lts"))
    try desk.press("predictable")
    #expect(try desk.isOn("predictable") && !desk.isOff("lts"))
    #expect(try desk.isOff("release"), "its window isn't open")
    try desk.check("lts", true, in: "studio")
    #expect(try desk.isOn("lts"))
    desk.wait(days: 46)
    #expect(try !desk.isOff("release"))
}

@Test func aGameIsThereTheNextTimeItsPlayed() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    try desk.press("release")
    try desk.press("plum")
    desk.wait(days: 30)
    let (day, users) = try (desk.text("day", in: "desktop"), desk.text("users"))
    try desk.play()
    #expect(try desk.text("day", in: "desktop") == day)
    #expect(try desk.text("users") == users)
    #expect(try desk.text("distroName") == "Tuxedo")
    #expect(try !desk.isOff("undo"))
    try desk.press("undo")
    #expect(try desk.isOn("teal") || desk.isOff("undo"))
    desk.wait(days: 100)
    #expect(desk.reported.isEmpty)
}

@Test func choosingWhatItHasIsNothingToUndo() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("light")
    #expect(try desk.isOff("undo"))
    try desk.press("dark")
    #expect(try !desk.isOff("undo"))
}

@Test func aStallIsNoLongerThanAMoment() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    let first = try desk.text("day", in: "desktop")
    for _ in 0..<7 { desk.stall() }
    #expect(try desk.text("day", in: "desktop") == first)
    desk.stall()
    #expect(try desk.text("day", in: "desktop") != first)
}

@Test func onlyASystemThatIsOutAndNotInUseCanBeSwitchedTo() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    try desk.press("settings", in: "desktop")
    #expect(try desk.isOff("homeUse", in: "settings"))
    #expect(try desk.isOff("distroUse", in: "settings"))
    // A press that was on its way as the button went off does nothing.
    try desk.press("distroUse", in: "settings")
    #expect(try desk.isOff("homeUse", in: "settings"))
    #expect(try desk.isShown("hills") && !desk.isShown("mark"))

    try desk.press("release")
    desk.blink()
    try desk.press("distroUse", in: "settings")
    desk.blink()
    #expect(try desk.isOff("distroUse", in: "settings"))
    #expect(try !desk.isOff("homeUse", in: "settings"))
    #expect(try desk.isShown("mark") && !desk.isShown("hills"))
    #expect(desk.reported.isEmpty)
}
