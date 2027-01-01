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

// MARK: - Bases, test drives, and starting over

@Test func aBaseBringsItsPackagesUntilTheFirstRelease() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    #expect(try desk.isOn("bareBase"))
    try desk.press("qdeDesktop")
    try desk.press("everydayBase")
    #expect(try desk.isOn("everydayBase") && !desk.isOn("bareBase"))
    #expect(try desk.rows("included") == ["FlamingRodent", "Hubbub", "Mailinator", "OkayOffice", "QDE"])
    try desk.press("workshopBase")
    #expect(try !desk.rows("included").contains("Mailinator") && desk.rows("included").contains("QDE"))
    try desk.press("undo")
    #expect(try desk.isOn("everydayBase") && desk.rows("included").contains("Mailinator"))

    try desk.press("release")
    #expect(try desk.isOff("everydayBase") && desk.isOff("workshopBase"))
    #expect(try !desk.isOff("startDesktop"), "the desktop can still change")
    #expect(desk.reported.isEmpty)
}

@Test func aTestDriveSwapsTheScreenAndComesBack() throws {
    let desk = try Desk()
    #expect(try desk.isOff("drive"), "it has no name")
    try desk.name("Tuxedo")
    #expect(try desk.isOff("drive"), "it has no desktop")
    try desk.press("everydayBase")
    try desk.press("qdeDesktop")
    try desk.press("plum")
    try desk.press("dark")
    try desk.press("hubbub", in: "desktop")
    let day = try desk.text("day", in: "desktop")
    try desk.press("drive")
    desk.blink()
    #expect(desk.shell == "emulator.uix")
    #expect(!desk.isShowing("studio") && !desk.isShowing("hubbub"))
    #expect(desk.look == ["dark", "plum.xml"])
    #expect(try desk.isShown("qdeBar") && !desk.isShown("startBar"), "it's laid out as QDE is")
    #expect(try desk.isShown("icon5") && !desk.isShown("icon6"))
    let driven = try desk.text("dayQde", in: "desktop")
    #expect(driven != day)
    desk.wait(days: 5)
    #expect(try desk.text("dayQde", in: "desktop") == driven, "nothing happens in there")

    try desk.press("different", in: "desktop")
    #expect(desk.isShowing("different"))
    try desk.press("icon1", in: "desktop")
    #expect(desk.title(of: "app") == "FlamingRodent")
    let about = try desk.text("about", in: "app")
    try desk.press("icon3", in: "desktop")
    #expect(desk.title(of: "app") == "Mailinator")
    desk.blink()
    #expect(try desk.text("about", in: "app") != about)

    try desk.press("back", in: "desktop")
    #expect(desk.look == ["light", "slate.xml"], "it never shows in the distro's look")
    desk.blink()
    #expect(desk.shell == "desktop.uix")
    #expect(desk.isShowing("studio") && desk.isShowing("hubbub") && !desk.isShowing("app"))
    #expect(desk.look == ["light", "slate.xml"])
    #expect(try desk.text("day", in: "desktop") == driven)
    // A second look at the same thing takes no time.
    try desk.press("drive")
    desk.blink()
    #expect(try desk.text("dayQde", in: "desktop") == driven)
    #expect(desk.reported.isEmpty)
}

@Test func whatATestDriveFindsIsOnHubbubAndInTheApp() throws {
    // Each finds something nine times in ten, by itself.
    for _ in 0..<12 {
        let desk = try Desk()
        try desk.name("Tuxedo")
        try desk.press("everydayBase")
        try desk.press("qdeDesktop")
        try desk.press("hubbub", in: "desktop")
        try desk.press("drive")
        desk.blink()
        try desk.press("icon1", in: "desktop")
        let found = try desk.text("found", in: "app")
        try desk.press("icon2", in: "desktop")
        desk.blink()
        let fine = try desk.text("found", in: "app")
        try desk.press("back", in: "desktop")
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
    try desk.press("everydayBase")
    try desk.press("qdeDesktop")
    try desk.press("drive")
    desk.blink()
    try desk.press("icon1", in: "desktop")
    try desk.press("back", in: "desktop")
    desk.blink()
    try desk.press("bareBase")
    try desk.press("drive")
    desk.blink()
    #expect(!desk.isShowing("app"))
    #expect(desk.reported.isEmpty)
}

@Test func thePlayersBarFollowsTheDesktopOfTheSystemInUse() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
    try desk.press("release")
    try desk.press("settings", in: "desktop")
    desk.blink()
    #expect(try desk.isShown("topBar") && desk.isShown("studio") && !desk.isShown("studioQde"))
    try desk.press("distroUse", in: "settings")
    desk.blink()
    #expect(try desk.isShown("qdeBar") && desk.isShown("studioQde"))
    #expect(try !desk.isShown("topBar") && !desk.isShown("studio") && !desk.isShown("studioName") && !desk.isShown("studioOpen"))
    #expect(try desk.isOn("settingsQde", in: "desktop") && !desk.isOn("hubbubQde", in: "desktop"))
    // Its bar does what the other does.
    try desk.press("hubbubQde", in: "desktop")
    #expect(desk.isOpen("hubbub"))
    try desk.press("pauseQde", in: "desktop")
    desk.blink()
    #expect(try desk.isOn("pauseQde", in: "desktop"))

    // Another desktop takes its bar along once it ships.
    try desk.press("startDesktop")
    desk.blink()
    #expect(try desk.isShown("qdeBar"))
    try desk.press("play", in: "desktop")
    desk.wait(days: 1)
    try desk.press("release")
    desk.blink()
    #expect(try desk.isShown("startBar") && !desk.isShown("qdeBar"))
    #expect(desk.reported.isEmpty)
}

/// A game with a distro that has been given a desktop and the everyday base.
private func desk(named name: String = "Tuxedo", with desktop: String) throws -> Desk {
    let desk = try Desk()
    try desk.name(name)
    try desk.press("everydayBase")
    try desk.press(desktop + "Desktop")
    return desk
}

@Test func startIsQdeUnderFriendlierNames() throws {
    let desk = try desk(with: "start")
    try desk.press("drive")
    desk.blink()
    #expect(try desk.isShown("startBar") && desk.isShown("startMenu") && !desk.isShown("qdeBar") && !desk.isShown("ucdeDay"))
    #expect(try desk.isShown("logo") && desk.text("logo", in: "desktop") == "Tuxedo" && !desk.isShown("longLogo"))
    #expect(try desk.text("logoVersion", in: "desktop") == "1.0")
    // The real name is under the familiar one in the menu, and in the window's title.
    let rodent = try #require(desk.choices("startMenu").first { $0.name == "flamingrodent" })
    #expect(rodent.detail == "FlamingRodent" && rodent.title != rodent.detail)
    #expect(try desk.text("caption1", in: "desktop") == rodent.title)
    let hubbub = try #require(desk.choices("startMenu").first { $0.name == "hubbub" })
    #expect(hubbub.title == "Hubbub" && hubbub.detail == nil, "it has no other name")
    for _ in 1...2 {
        try desk.choose("flamingrodent", from: "startMenu")
        let title = try #require(desk.title(of: "app"))
        #expect(title.contains(rodent.title) && title.contains("FlamingRodent"))
        try desk.close("app")
    }
    try desk.press("icon2", in: "desktop")
    #expect(desk.title(of: "app") == "Hubbub")
    #expect(desk.reported.isEmpty)
}

@Test func aLongNameIsSmallerOnStartsWallpaper() throws {
    let desk = try desk(named: "A Name With Many Letters", with: "start")
    try desk.press("drive")
    desk.blink()
    #expect(try desk.isShown("longLogo") && desk.isShown("longLogoShadow") && !desk.isShown("logo") && !desk.isShown("logoShadow"))
    #expect(desk.reported.isEmpty)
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
    #expect(try desk.isShown("ucdePanelLight") && desk.isShown("dayUcde") && !desk.isShown("startBar") && !desk.isShown("qdeBar"))
    #expect(try desk.isOn("workspace1Ucde", in: "desktop") && desk.isShown("icon6") && !desk.isShown("icon7"))
    #expect(try !desk.isOff("workspace2Ucde", in: "desktop") && desk.isOff("workspace3Ucde", in: "desktop"))
    try desk.press("workspace2Ucde", in: "desktop")
    #expect(try desk.isOn("workspace2Ucde", in: "desktop") && !desk.isOn("workspace1Ucde", in: "desktop"))
    #expect(try desk.isShown("icon1") && !desk.isShown("icon2"))
    try desk.press("icon1", in: "desktop")
    #expect(desk.title(of: "app") == "UCDE")

    // Another test drive starts on the first again.
    try desk.press("back", in: "desktop")
    desk.blink()
    try desk.press("drive")
    desk.blink()
    #expect(try desk.isOn("workspace1Ucde", in: "desktop") && desk.isShown("icon6"))
    #expect(desk.reported.isEmpty)
}

@Test(arguments: ["Start", "Ucde"]) func eachDesktopRunsThePlayersComputer(ending: String) throws {
    let desk = try desk(with: ending.lowercased())
    try desk.press("release")
    try desk.press("settings", in: "desktop")
    try desk.press("distroUse", in: "settings")
    desk.blink()
    #expect(try desk.isShown("studio" + ending) && !desk.isShown("topBar") && !desk.isShown("studio") && !desk.isShown("qdeBar"))
    #expect(try desk.isShown("startBar") == (ending == "Start") && desk.isShown("ucdePanelLight") == (ending == "Ucde"))
    #expect(try desk.isShown("logo") == (ending == "Start") && desk.isShown("mark") == (ending == "Ucde"))
    for app in ["hubbub", "terminal"] {
        try desk.press(app + ending, in: "desktop")
        #expect(desk.isOpen(app))
    }
    try desk.press("news" + ending, in: "desktop")
    #expect(desk.isOpen("news"))
    try desk.press("pause" + ending, in: "desktop")
    desk.blink()
    #expect(try desk.isOn("pause" + ending, in: "desktop"))
    #expect(try desk.text("day", in: "desktop").hasSuffix(" " + desk.text("day" + ending, in: "desktop")))

    // The wallpaper's picture is the player's to turn off.
    try desk.check("picture", false, in: "settings")
    desk.blink()
    #expect(try !desk.isShown("logo") && !desk.isShown("logoVersion") && !desk.isShown("waves") && !desk.isShown("mark"))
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
    try desk.press("settings", in: "desktop")
    #expect(try desk.isOff("startOver", in: "settings"), "there's nothing to lose")
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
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
    try desk.press("qdeDesktop")
    desk.wait(days: 1)
    #expect(try desk.text("newName") == "Tux")
}

@Test func choosingABaseCanBeTakenBackEvenIfItAddsNothing() throws {
    let desk = try Desk()
    for package in ["FlamingRodent", "Mailinator", "OkayOffice"] {
        try desk.pick(package, from: "available")
        try desk.press("toggle")
    }
    try desk.press("everydayBase")
    try desk.press("undo")
    #expect(try desk.isOn("bareBase") && desk.rows("included").contains("OkayOffice"))
}

@Test func aGameSavedBeforeTestDrivesCanBePlayed() throws {
    let desk = try Desk()
    try desk.name("Tuxedo")
    try desk.press("qdeDesktop")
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
