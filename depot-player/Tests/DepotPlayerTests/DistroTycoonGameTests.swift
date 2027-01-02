import DepotCore
@testable import depot_player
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

private struct WrongKind: Error {
    let name: String
    let value: PropertyValue
}

/// A game being played. It fails the test if anything was reported by the time it goes.
private final class Desk {
    private let saves = FileManager.default.temporaryDirectory.appendingPathComponent("depot-desk-\(UUID())", isDirectory: true)
    private let painter = Painter()
    private var session: Session!
    private(set) var reported: [String] = []

    init() throws { try play() }

    deinit { try? FileManager.default.removeItem(at: saves) }

    /// Plays it again from what was saved, which `edit` can change first.
    func play(editing edit: ((inout [String: Any]) throws -> Void)? = nil) throws {
        session?.save()
        session = nil
        if let edit {
            let file = saves.appendingPathComponent("distro-tycoon/memory.json")
            var saved = try #require(JSONSerialization.jsonObject(with: Data(contentsOf: file)) as? [String: Any])
            try edit(&saved)
            try JSONSerialization.data(withJSONObject: saved).write(to: file)
        }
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
        return try #require(window(name), "\(name) isn't open")
    }

    private func window(_ name: String) -> Screen? {
        session.windows.windows.compactMap(session.screen(showing:)).first { $0.file == name + ".uix" }
    }

    /// The document that fills the screen. `screen("desktop")` is that one, whichever it is.
    var shell: String? { session.shell?.file }
    func title(of window: String) -> String? { self.window(window)?.frame.title }
    /// Whether a window is open and isn't put away with another shell.
    func isShowing(_ name: String) -> Bool { window(name).map { !session.windows.isMinimized($0.frame) } ?? false }
    func isOpen(_ name: String) -> Bool { window(name) != nil }
    func text(_ name: String, in window: String = "studio") throws -> String { try #require(screen(window).view.text(named: name)) }
    /// What a property of a placed scene is, or of a row of one that repeats, such as `bases/everyday`.
    private func property(_ name: String, of instance: String, in window: String) throws -> PropertyValue {
        try #require(screen(window).view.property(name, of: instance), "\(instance) has no \(name)")
    }

    func text(_ name: String, of instance: String, in window: String = "desktop") throws -> String {
        let value = try property(name, of: instance, in: window)
        guard case let .text(text) = value else { throw WrongKind(name: name, value: value) }
        return text
    }

    func isOn(_ name: String, of instance: String, in window: String = "desktop") throws -> Bool {
        try property(name, of: instance, in: window) == .flag(true)
    }

    func rows(_ name: String, of instance: String, in window: String = "desktop") throws -> [SceneRow] {
        let value = try property(name, of: instance, in: window)
        guard case let .rows(rows) = value else { throw WrongKind(name: name, value: value) }
        return rows
    }

    /// The desktops that are showing, on the player's computer or in the emulator. There's only ever one.
    func layouts() throws -> [String] {
        let screen = try screen("desktop")
        return ["home", "qde", "start", "ucde"].filter { screen.isInstance($0) && !screen.view.isHidden(named: $0) }
    }

    /// Whether a button on one of the desktops' bars is marked, as open or as the speed.
    func isMarked(_ row: String, in name: String, of desktop: String) throws -> Bool {
        try #require(rows(name, of: desktop).first { $0.name == row }).values["chosen"] == .flag(true)
    }

    /// One of the figures in Studio.
    func figure(_ name: String) throws -> String { try text("value", of: name, in: "studio") }

    /// The icons in the emulator, down each column.
    func icons() throws -> [SceneRow] {
        try rows("rows", of: "columns").flatMap { try rows("icons", of: "columns/\($0.name)") }
    }

    /// Presses one of them, counting from 1 in each column.
    func pressIcon(_ place: Int, inColumn column: Int = 1) throws {
        let icon = try rows("icons", of: "columns/\(column)")[place - 1]
        try press("columns/\(column)/icons/\(icon.name)/open", in: "desktop")
    }

    func rows(_ name: String, in window: String = "studio") throws -> [String] { try #require(screen(window).view.list(named: name)).items }
    func bounds(_ name: String, in window: String) throws -> Rectangle? { try screen(window).view.bounds(named: name, at: Vector2()) }
    func isOn(_ name: String, in window: String = "studio") throws -> Bool { try screen(window).view.isSelected(named: name) }
    func isOff(_ name: String, in window: String = "studio") throws -> Bool { try screen(window).view.isDisabled(named: name) }
    func isShown(_ name: String, in window: String = "desktop") throws -> Bool { try !screen(window).view.isHidden(named: name) }

    func tell(_ event: UIView.Event, in window: String) throws { session.handle(.view(event), on: try screen(window)) }
    func press(_ name: String, in window: String = "studio") throws { try tell(.pressed(control: name), in: window) }
    func close(_ window: String) throws { session.handle(.closeRequested, on: try screen(window)) }

    func choices(_ name: String) throws -> [PopupRow] { try #require(screen("desktop").view.rows(named: name)) }

    /// Chooses from a popup on the desktop. As in Hudini, choosing what's already chosen does nothing.
    func choose(_ row: String, from name: String) throws {
        let view = try screen("desktop").view
        let index = try #require(view.rows(named: name)?.firstIndex { $0.name == row }, "\(name) has no \(row)")
        guard view.picked(named: name) != row else { return }
        view.setPicked(row, named: name)
        try tell(.selected(control: name, index: index, item: row), in: "desktop")
    }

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
            if try figure("known") != "0" { return }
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
    try desk.press("desktops/qde/choose")
    #expect(try desk.isOn("chosen", of: "desktops/qde", in: "studio"))
    #expect(try !desk.isOff("release"))

    try desk.press("release")
    #expect(try desk.rows("releases").count == 1)
    #expect(try desk.isOff("release"), "a second click would release it again, the same day")
    #expect(try desk.isOff("undo"), "what's out can't be taken back")
    desk.wait(days: 20)
    #expect(try !desk.isOff("release"))
    #expect(try desk.figure("users") != "0")
    #expect(desk.reported.isEmpty)
}

@Test func theClockWaitsForANameAndForThePlayer() throws {
    let desk = try Desk()
    let first = try desk.text("day", of: "home")
    desk.wait(days: 3)
    #expect(try desk.text("day", of: "home") == first)
    #expect(try desk.rows("speeds", of: "home").allSatisfy { $0.values["usable"] == .flag(false) })
    try desk.name("Tuxedo")
    desk.wait(days: 3)
    #expect(try desk.text("day", of: "home").contains("3"))
    try desk.press("home/speeds/fast/open", in: "desktop")
    desk.wait(days: 3)
    #expect(try desk.text("day", of: "home").contains("15"))
    try desk.press("home/speeds/pause/open", in: "desktop")
    desk.wait(days: 3)
    #expect(try desk.text("day", of: "home").contains("15"))
    #expect(try desk.isMarked("pause", in: "speeds", of: "home"))
}

@Test func aBlankNameIsRefusedWhereItWasTyped() throws {
    let desk = try Desk()
    let note = try desk.text("nameNote")
    try desk.name("   ")
    #expect(try desk.text("nameNote") != note)
    #expect(try desk.rows("speeds", of: "home").allSatisfy { $0.values["usable"] == .flag(false) })
}

@Test func severalPackagesCanBeAddedInARowAndTakenBack() throws {
    let desk = try Desk()
    #expect(try desk.isOff("toggle"), "nothing is picked")
    try desk.pick("Fir", from: "available")
    for _ in 0..<3 { try desk.press("toggle") }
    #expect(try desk.rows("included") == ["Fir", "FlamingRodent", "Hubbub", "JustCards"])
    #expect(try desk.text("packageName") == "JustPascal")
    #expect(try desk.figure("packages") == "4")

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
    try desk.press("desktops/qde/choose")
    try desk.press("desktops/ucde/choose")
    #expect(try desk.rows("included") == ["Hubbub", "UCDE"])
    try desk.press("undo")
    #expect(try desk.rows("included") == ["Hubbub", "QDE"])
}

@Test func anIssueIsFixedFromHubbubAndShipsWithARelease() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("release")
    try desk.press("home/apps/hubbub/open", in: "desktop")
    #expect(try desk.isOff("fix", in: "hubbub"))
    try desk.waitForAnIssue()

    let issue = try #require(desk.rows("issues", in: "hubbub").first)
    try desk.pick(issue, from: "issues", in: "hubbub")
    try desk.press("fix", in: "hubbub")
    #expect(try !desk.rows("issues", in: "hubbub").contains(issue))
    #expect(try desk.isOff("fix", in: "hubbub"))
    desk.wait(days: 5)
    #expect(try desk.figure("fixed") == "1")
    #expect(try desk.text("news", of: "home").contains { $0.isNumber }, "it's news that it's fixed")
    try desk.press("release")
    #expect(try desk.figure("fixed") == "0")
    #expect(desk.reported.isEmpty)
}

@Test func newsIsCountedUntilItsSeen() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    let quiet = try desk.text("news", of: "home")
    try desk.press("rolling")
    desk.wait(days: 1)
    #expect(try desk.text("news", of: "home") != quiet)
    try desk.press("home/news/open", in: "desktop")
    desk.blink()
    #expect(try desk.text("news", of: "home") == quiet)
    #expect(try desk.text("items", in: "news").contains("Tuxedo"))
}

@Test func thePlayersComputerAndTheirDistroLookDifferent() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("accents/plum/choose")
    try desk.press("dark")
    desk.blink()
    #expect(desk.look == ["light", "slate.xml"], "the distro's look is its users'")

    try desk.press("home/apps/settings/open", in: "desktop")
    #expect(try !desk.isOn("usable", of: "distro", in: "settings"), "it hasn't been released")
    try desk.press("accents/rust/choose", in: "settings")
    desk.blink()
    #expect(desk.look == ["light", "rust.xml"])
    #expect(try desk.isOn("dark"), "Studio's is as it was")
    #expect(try desk.isOn("chosen", of: "accents/rust", in: "settings") && !desk.isOn("chosen", of: "accents/slate", in: "settings"))
    #expect(try desk.isOn("chosen", of: "accents/plum", in: "studio") && !desk.isOn("chosen", of: "accents/rust", in: "studio"))

    try desk.press("release")
    desk.blink()
    try desk.press("distro/use", in: "settings")
    desk.blink()
    #expect(desk.look == ["dark", "plum.xml"])
    #expect(try desk.text("colour", of: "wallpaper") == "plumWall" && desk.isOn("bird", of: "wallpaper") && desk.layouts() == ["qde"])

    // It follows each release, apart from what the player has changed.
    try desk.press("light", in: "settings")
    try desk.press("accents/teal/choose")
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
    try desk.press("home/use", in: "settings")
    desk.blink()
    #expect(desk.look == ["light", "rust.xml"])
    try desk.check("picture", false, in: "settings")
    desk.blink()
    #expect(try !desk.isOn("hills", of: "home"))
    #expect(desk.reported.isEmpty)
}

@Test func terminalShowsTheLogAndClearsIt() throws {
    let desk = try Desk()
    try desk.press("home/apps/terminal/open", in: "desktop")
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
    #expect(try desk.isMarked("studio", in: "apps", of: "home") && !desk.isMarked("hubbub", in: "apps", of: "home"))
    try desk.press("home/apps/hubbub/open", in: "desktop")
    try desk.close("studio")
    desk.blink()
    #expect(try !desk.isMarked("studio", in: "apps", of: "home") && desk.isMarked("hubbub", in: "apps", of: "home"))
    try desk.press("home/apps/studio/open", in: "desktop")
    #expect(desk.isOpen("studio"))
}

@Test func changingTheScheduleTurnsOnWhatItHas() throws {
    let desk = try Desk()
    #expect(try desk.isOff("predictable"), "it has no name")
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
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
    try desk.press("desktops/qde/choose")
    try desk.press("release")
    try desk.press("accents/plum/choose")
    desk.wait(days: 30)
    let (day, users) = try (desk.text("day", of: "home"), desk.figure("users"))
    try desk.play()
    #expect(try desk.text("day", of: "home") == day)
    #expect(try desk.figure("users") == users)
    #expect(try desk.text("distroName") == "Tuxedo")
    #expect(try !desk.isOff("undo"))
    try desk.press("undo")
    #expect(try desk.isOn("chosen", of: "accents/teal", in: "studio") || desk.isOff("undo"))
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
    let first = try desk.text("day", of: "home")
    for _ in 0..<7 { desk.stall() }
    #expect(try desk.text("day", of: "home") == first)
    desk.stall()
    #expect(try desk.text("day", of: "home") != first)
}

@Test func onlyASystemThatIsOutAndNotInUseCanBeSwitchedTo() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("home/apps/settings/open", in: "desktop")
    #expect(try !desk.isOn("usable", of: "home", in: "settings"))
    #expect(try !desk.isOn("usable", of: "distro", in: "settings"))
    // A press that was on its way as the button went off does nothing.
    try desk.press("distro/use", in: "settings")
    #expect(try !desk.isOn("usable", of: "home", in: "settings"))
    #expect(try desk.layouts() == ["home"] && desk.isOn("hills", of: "home") && !desk.isOn("bird", of: "wallpaper"))

    try desk.press("release")
    desk.blink()
    try desk.press("distro/use", in: "settings")
    desk.blink()
    #expect(try !desk.isOn("usable", of: "distro", in: "settings"))
    #expect(try desk.isOn("usable", of: "home", in: "settings"))
    #expect(try desk.isOn("bird", of: "wallpaper") && desk.layouts() == ["qde"])
    #expect(desk.reported.isEmpty)
}

// MARK: - Bases, test drives, and starting over

@Test func aBaseBringsItsPackagesUntilTheFirstRelease() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    #expect(try desk.isOn("chosen", of: "bases/bare", in: "studio"))
    try desk.press("desktops/qde/choose")
    try desk.press("bases/everyday/choose")
    #expect(try desk.isOn("chosen", of: "bases/everyday", in: "studio") && !desk.isOn("chosen", of: "bases/bare", in: "studio"))
    #expect(try desk.rows("included") == ["FlamingRodent", "Hubbub", "Mailinator", "OkayOffice", "QDE"])
    try desk.press("bases/workshop/choose")
    #expect(try !desk.rows("included").contains("Mailinator") && desk.rows("included").contains("QDE"))
    try desk.press("undo")
    #expect(try desk.isOn("chosen", of: "bases/everyday", in: "studio") && desk.rows("included").contains("Mailinator"))

    try desk.press("release")
    #expect(try !desk.isOn("usable", of: "bases/everyday", in: "studio") && !desk.isOn("usable", of: "bases/workshop", in: "studio"))
    #expect(try desk.isOn("enabled", of: "desktops/start", in: "studio"), "the desktop can still change")
    #expect(desk.reported.isEmpty)
}

@Test func aTestDriveSwapsTheScreenAndComesBack() throws {
    let desk = try Desk()
    #expect(try desk.isOff("drive"), "it has no name")
    try desk.name("Tuxedo")
    #expect(try desk.isOff("drive"), "it has no desktop")
    try desk.press("bases/everyday/choose")
    try desk.press("desktops/qde/choose")
    try desk.press("accents/plum/choose")
    try desk.press("dark")
    try desk.press("home/apps/hubbub/open", in: "desktop")
    let day = try desk.text("day", of: "home")
    try desk.press("drive")
    desk.blink()
    #expect(desk.shell == "emulator.uix")
    #expect(!desk.isShowing("studio") && !desk.isShowing("hubbub"))
    #expect(desk.look == ["dark", "plum.xml"])
    #expect(try desk.layouts() == ["qde"], "it's laid out as QDE is")
    #expect(try desk.icons().count == 5)
    let driven = try desk.text("day", of: "qde")
    #expect(driven != day)
    desk.wait(days: 5)
    #expect(try desk.text("day", of: "qde") == driven, "nothing happens in there")

    try desk.press("strip/different", in: "desktop")
    #expect(desk.isShowing("different"))
    try desk.pressIcon(1)
    #expect(desk.title(of: "app") == "FlamingRodent")
    let about = try desk.text("about", in: "app")
    try desk.pressIcon(3)
    #expect(desk.title(of: "app") == "Mailinator")
    desk.blink()
    #expect(try desk.text("about", in: "app") != about)

    try desk.press("strip/back", in: "desktop")
    #expect(desk.look == ["light", "slate.xml"], "it never shows in the distro's look")
    desk.blink()
    #expect(desk.shell == "desktop.uix")
    #expect(desk.isShowing("studio") && desk.isShowing("hubbub") && !desk.isShowing("app"))
    #expect(desk.look == ["light", "slate.xml"])
    #expect(try desk.text("day", of: "home") == driven)
    // A second look at the same thing takes no time.
    try desk.press("drive")
    desk.blink()
    #expect(try desk.text("day", of: "qde") == driven)
    #expect(desk.reported.isEmpty)
}

@Test func whatATestDriveFindsIsOnHubbubAndInTheApp() throws {
    // Each finds something nine times in ten, by itself.
    for _ in 0..<12 {
        let desk = try Desk()
        try desk.name("Tuxedo")
        try desk.press("bases/everyday/choose")
        try desk.press("desktops/qde/choose")
        try desk.press("home/apps/hubbub/open", in: "desktop")
        try desk.press("drive")
        desk.blink()
        try desk.pressIcon(1)
        let found = try desk.text("found", in: "app")
        try desk.pressIcon(2)
        desk.blink()
        let fine = try desk.text("found", in: "app")
        try desk.press("strip/back", in: "desktop")
        desk.blink()
        let issues = try desk.rows("issues", in: "hubbub").filter { $0.contains("FlamingRodent") }
        #expect(desk.reported.isEmpty)
        guard let issue = issues.first, found != fine else { continue }
        let id = try #require(issue.firstMatch(of: /#\d+/)).output
        #expect(found.contains(id))
        return
    }
    Issue.record("nothing turned up in any of them")
}

@Test func anAppLeftOpenGoesWithItsPackage() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("bases/everyday/choose")
    try desk.press("desktops/qde/choose")
    try desk.press("drive")
    desk.blink()
    try desk.pressIcon(1)
    try desk.press("strip/back", in: "desktop")
    desk.blink()
    try desk.press("bases/bare/choose")
    try desk.press("drive")
    desk.blink()
    #expect(!desk.isShowing("app"))
    #expect(desk.reported.isEmpty)
}

@Test func thePlayersBarFollowsTheDesktopOfTheSystemInUse() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("release")
    try desk.press("home/apps/settings/open", in: "desktop")
    desk.blink()
    #expect(try desk.layouts() == ["home"])
    try desk.press("distro/use", in: "settings")
    desk.blink()
    #expect(try desk.layouts() == ["qde"])
    #expect(try desk.isMarked("settings", in: "apps", of: "qde") && !desk.isMarked("hubbub", in: "apps", of: "qde"))
    // Its bar does what the other does.
    try desk.press("qde/apps/hubbub/open", in: "desktop")
    #expect(desk.isOpen("hubbub"))
    try desk.press("qde/speeds/pause/open", in: "desktop")
    desk.blink()
    #expect(try desk.isMarked("pause", in: "speeds", of: "qde"))

    // Another desktop takes its bar along once it ships.
    try desk.press("desktops/start/choose")
    desk.blink()
    #expect(try desk.layouts() == ["qde"])
    try desk.press("qde/speeds/play/open", in: "desktop")
    desk.wait(days: 1)
    try desk.press("release")
    desk.blink()
    #expect(try desk.layouts() == ["start"])
    #expect(desk.reported.isEmpty)
}

/// A game with a distro that has been given a desktop and the everyday base.
private func desk(named name: String = "Tuxedo", with desktop: String) throws -> Desk {
    let desk = try Desk()
    try desk.name(name)
    try desk.press("bases/everyday/choose")
    try desk.press("desktops/\(desktop)/choose")
    return desk
}

@Test func startIsQdeUnderFriendlierNames() throws {
    let desk = try desk(with: "start")
    try desk.press("drive")
    desk.blink()
    #expect(try desk.layouts() == ["start"] && desk.isShown("startMenu"))
    #expect(try desk.isShown("startWallpaper") && desk.text("name", of: "startWallpaper") == "Tuxedo" && desk.text("longName", of: "startWallpaper").isEmpty)
    #expect(try desk.text("version", of: "startWallpaper") == "1.0")
    // The real name is under the familiar one in the menu, and in the window's title.
    let rodent = try #require(desk.choices("startMenu").first { $0.name == "flamingrodent" })
    #expect(rodent.detail == "FlamingRodent" && rodent.title != rodent.detail)
    #expect(try desk.icons().first?.values["title"] == .text(rodent.title))
    let hubbub = try #require(desk.choices("startMenu").first { $0.name == "hubbub" })
    #expect(hubbub.title == "Hubbub" && hubbub.detail == nil, "it has no other name")
    for _ in 1...2 {
        try desk.choose("flamingrodent", from: "startMenu")
        let title = try #require(desk.title(of: "app"))
        #expect(title.contains(rodent.title) && title.contains("FlamingRodent"))
        try desk.close("app")
    }
    try desk.pressIcon(2)
    #expect(desk.title(of: "app") == "Hubbub")
    #expect(desk.reported.isEmpty)
}

@Test func aLongNameIsSmallerOnStartsWallpaper() throws {
    let desk = try desk(named: "A Name With Many Letters", with: "start")
    try desk.press("drive")
    desk.blink()
    for shadow in ["", "Shadow"] {
        #expect(try desk.text("longName" + shadow, of: "startWallpaper") == "A Name With Many Letters")
        #expect(try desk.text("name" + shadow, of: "startWallpaper").isEmpty)
    }
    #expect(desk.reported.isEmpty)
}

@Test func iconsGoDownAndThenAcross() throws {
    let desk = try desk(with: "qde")
    for package in ["Fir", "JustCards"] {
        try desk.pick(package, from: "available")
        try desk.press("toggle")
    }
    try desk.press("drive")
    desk.blink()
    #expect(try desk.rows("rows", of: "columns").map(\.name) == ["1", "2"])
    #expect(try desk.rows("icons", of: "columns/1").count == 6 && desk.rows("icons", of: "columns/2").count == 1)
    try desk.pressIcon(1, inColumn: 2)
    #expect(desk.title(of: "app") == "QDE")
    #expect(desk.reported.isEmpty)
}

@Test func aFullWorkspaceLeavesTheNextOneOff() throws {
    let desk = try desk(with: "ucde")
    try desk.pick("Fir", from: "available")
    try desk.press("toggle")
    try desk.press("drive")
    desk.blink()
    #expect(try desk.icons().count == 6)
    #expect(try desk.rows("workspaces", of: "ucde").map { $0.values["usable"] == .flag(true) } == [true, false, false, false])
}

@Test func ucdeSharesThePackagesAmongItsWorkspaces() throws {
    let desk = try desk(with: "ucde")
    // Seven, and there are six to each.
    for package in ["Fir", "JustCards"] {
        try desk.pick(package, from: "available")
        try desk.tell(.submitted(control: "available", text: package), in: "studio")
    }
    try desk.press("drive")
    desk.blink()
    #expect(try desk.layouts() == ["ucde"] && !desk.isShown("startMenu") && desk.text("day", of: "ucde") != "0")
    #expect(try desk.isMarked("1", in: "workspaces", of: "ucde") && desk.icons().count == 6)
    #expect(try desk.rows("workspaces", of: "ucde").map { $0.values["usable"] == .flag(true) } == [true, true, false, false])
    try desk.press("ucde/workspaces/2/open", in: "desktop")
    #expect(try desk.isMarked("2", in: "workspaces", of: "ucde") && !desk.isMarked("1", in: "workspaces", of: "ucde"))
    #expect(try desk.icons().count == 1)
    try desk.pressIcon(1)
    #expect(desk.title(of: "app") == "UCDE")

    // Another test drive starts on the first again.
    try desk.press("strip/back", in: "desktop")
    desk.blink()
    try desk.press("drive")
    desk.blink()
    #expect(try desk.isMarked("1", in: "workspaces", of: "ucde") && desk.icons().count == 6)
    #expect(desk.reported.isEmpty)
}

@Test(arguments: ["start", "ucde"]) func eachDesktopRunsThePlayersComputer(desktop: String) throws {
    let desk = try desk(with: desktop)
    try desk.press("release")
    try desk.press("home/apps/settings/open", in: "desktop")
    try desk.press("distro/use", in: "settings")
    desk.blink()
    #expect(try desk.layouts() == [desktop])
    #expect(try desk.isShown("startWallpaper") == (desktop == "start") && desk.isShown("startMenu") == (desktop == "start"))
    #expect(try desk.isOn("bird", of: "wallpaper") == (desktop == "ucde"))
    // UCDE has the rest of them past its keys.
    let apps = try desk.rows("apps", of: desktop).map { "apps/" + $0.name }
        + (desktop == "ucde" ? desk.rows("moreApps", of: desktop).map { "moreApps/" + $0.name } : [])
    #expect(apps.map { $0.split(separator: "/")[1] } == ["studio", "hubbub", "terminal", "settings"])
    for app in apps[1...2] {
        try desk.press("\(desktop)/\(app)/open", in: "desktop")
        #expect(desk.isOpen(String(app.split(separator: "/")[1])))
    }
    try desk.press("\(desktop)/news/open", in: "desktop")
    #expect(desk.isOpen("news"))
    desk.wait(days: 1)
    #expect(try desk.text("day", of: desktop) == "1")
    try desk.press("\(desktop)/speeds/pause/open", in: "desktop")
    desk.blink()
    #expect(try desk.isMarked("pause", in: "speeds", of: desktop))

    // The wallpaper's picture is the player's to turn off.
    try desk.check("picture", false, in: "settings")
    desk.blink()
    #expect(try !desk.isShown("startWallpaper") && !desk.isOn("bird", of: "wallpaper"))
    #expect(desk.reported.isEmpty)
}

@Test func startsMenuOpensWhatTheBarDoes() throws {
    let desk = try desk(with: "start")
    let choices = try desk.choices("startMenu")
    #expect(choices.map(\.name) == ["studio", "hubbub", "terminal", "settings"])
    for choice in choices {
        try desk.choose(choice.name, from: "startMenu")
        #expect(desk.isOpen(choice.name))
        try desk.close(choice.name)
        try desk.choose(choice.name, from: "startMenu")
        #expect(desk.isOpen(choice.name), "it can be chosen again")
    }
    #expect(desk.reported.isEmpty)
}

@Test func startingOverIsAskedAboutAndForgetsEverything() throws {
    let desk = try Desk()
    try desk.press("home/apps/settings/open", in: "desktop")
    #expect(try desk.isOff("startOver", in: "settings"), "there's nothing to lose")
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("release")
    desk.wait(days: 10)
    desk.blink()
    let asked = try desk.bounds("startOver", in: "settings")
    try desk.press("startOver", in: "settings")
    #expect(try desk.bounds("overNo", in: "settings") == asked, "a second click keeps the game")
    #expect(try desk.isShown("overYes", in: "settings") && !desk.isShown("startOver", in: "settings"))
    try desk.press("overNo", in: "settings")
    #expect(try !desk.isShown("overYes", in: "settings"))
    #expect(try desk.text("distroName") == "Tuxedo")

    try desk.press("startOver", in: "settings")
    try desk.press("overYes", in: "settings")
    desk.blink()
    #expect(try desk.text("distroName") != "Tuxedo")
    #expect(try desk.text("newName").isEmpty)
    #expect(try desk.rows("included") == ["Hubbub"] && desk.rows("releases").isEmpty)
    #expect(try !desk.isShown("overYes", in: "settings"))
    try desk.play()
    #expect(try desk.rows("releases").isEmpty)
    #expect(desk.reported.isEmpty)
}

@Test func aNameBeingTypedIsLeftAlone() throws {
    let desk = try Desk()
    try desk.screen("studio").setText("newName", "Tux")
    try desk.press("desktops/qde/choose")
    desk.wait(days: 1)
    #expect(try desk.text("newName") == "Tux")
}

@Test func choosingABaseCanBeTakenBackEvenIfItAddsNothing() throws {
    let desk = try Desk()
    for package in ["FlamingRodent", "Mailinator", "OkayOffice"] {
        try desk.pick(package, from: "available")
        try desk.press("toggle")
    }
    try desk.press("bases/everyday/choose")
    try desk.press("undo")
    #expect(try desk.isOn("chosen", of: "bases/bare", in: "studio") && desk.rows("included").contains("OkayOffice"))
}

@Test func aGameSavedBeforeTestDrivesCanBePlayed() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("desktops/qde/choose")
    try desk.press("release")
    try desk.play { saved in
        // A table is a list of its names and values.
        typealias Entry = [String: Any]
        var memory = try #require((saved["memory"] as? Entry)?["table"] as? [Entry])
        let index = try #require(memory.firstIndex { $0["name"] as? String == "distro" })
        var distro = try #require((memory[index]["value"] as? Entry)?["table"] as? [Entry])
        let count = distro.count
        distro.removeAll { ["tested", "missed", "unnoticed", "base"].contains($0["name"] as? String) }
        #expect(distro.count == count - 4)
        memory[index]["value"] = ["table": distro]
        saved["memory"] = ["table": memory]
    }
    desk.wait(days: 20)
    try desk.pick("Fir", from: "available")
    try desk.press("toggle")
    try desk.press("drive")
    desk.blink()
    #expect(desk.shell == "emulator.uix")
    #expect(desk.reported.isEmpty)
}
