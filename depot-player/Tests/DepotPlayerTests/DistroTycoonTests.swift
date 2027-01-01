import DepotCore
@testable import DepotPlayer
import Foundation
import Hudini
import Nightwing
import Raylib
import Testing

// Distro Tycoon's rules, which have no window yet, played by a game that runs the Lua each test gives it.

private let example = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
    .appendingPathComponent("../../../examples/distro-tycoon").standardizedFileURL

private final class NoArtist: Artist {
    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        (UIView(script: document.script, theme: look), look)
    }

    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme { look.base }

    func picture(at url: URL) -> Texture2D? { nil }
}

/// A distro being made, kept in the game's memory as the real one's will be. Lua sees it as `s`, beside `rules`.
private final class Distro {
    private struct Mistake: Error, CustomStringConvertible { let description: String }

    private let folder = FileManager.default.temporaryDirectory
        .appendingPathComponent("depot-distro-\(UUID())", isDirectory: true)
    private var printed: [String] = []
    private var reported: [String] = []
    private var session: Session!

    /// - Parameters:
    ///   - name: What the distro is called, or `nil` to leave it without a name.
    ///   - packages: What's in it, besides what's preinstalled.
    init(_ name: String? = "Tuxedo", packages: [String] = ["qde", "okayoffice", "lunarblackout"], seed: Int = 7) throws {
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        for file in ["rules.lua", "words.lua", "packages.json"] {
            try FileManager.default.copyItem(at: example.appendingPathComponent(file), to: folder.appendingPathComponent(file))
        }
        for (file, text) in [
            "game.xml": #"<Game version="1" name="G" start="start.uix"/>"#,
            "start.uix": #"<UIScript version="1"><Shell width="400" height="300"/></UIScript>"#,
            "start.lua": """
                rules, words = require("rules"), require("words")
                memory = memory or { state = rules.new() }

                function run_days(count)
                  for _ = 1, count do rules.advance_day(memory.state) end
                end

                function on_press(it)
                  local run = assert(load(it.name, "=test", "t", setmetatable({ s = memory.state }, { __index = _ENV })))
                  for _, value in ipairs({ run() }) do print(value) end
                end
                """,
        ] {
            try Data(text.utf8).write(to: folder.appendingPathComponent(file))
        }
        try play()
        try self("math.randomseed(\(seed))")
        if let name {
            try self("rules.name_distro(s, '\(name)')")
        }
        for package in packages {
            try self("rules.set_included(s, '\(package)', true)")
        }
    }

    deinit { try? FileManager.default.removeItem(at: folder) }

    func play() throws {
        session = nil
        session = try Session(
            Opening(Game(contentsOf: folder)), artist: NoArtist(), memoryIn: folder.appendingPathComponent("saves"),
            print: { [unowned self] in printed.append($0) }, report: { [unowned self] in reported.append($0) }
        )
    }

    func quit() { session.save() }

    /// Runs some Lua, and gives a line for each thing it returns.
    @discardableResult
    func callAsFunction(_ lua: String) throws -> [String] {
        printed = []
        session.handle(.view(.pressed(control: lua)), on: try #require(session.shell))
        if let mistake = reported.first {
            reported = []
            throw Mistake(description: mistake)
        }
        return printed
    }

    func whole(_ lua: String) throws -> Int { try #require(self("return \(lua)").first.flatMap { Int($0) }) }
    func isTrue(_ lua: String) throws -> Bool { try self("return \(lua)") == ["true"] }
    /// A phrase from `words.lua`, filled.
    func words(_ key: String, _ values: String = "") throws -> String {
        try #require(self(values.isEmpty ? "return words.\(key)" : "return words.\(key):format(\(values))").first)
    }

    /// Days go by a hundred at a time, as a script can only do so much in one go.
    func run(days: Int) throws {
        for start in stride(from: 0, to: days, by: 100) {
            try self("run_days(\(min(100, days - start)))")
        }
    }

    /// Leaves nothing to chance: no reviews, no new issues, and packages that draw nobody.
    func quieten() throws {
        try self("""
            rules.numbers.days_per_review, rules.numbers.issue_chance = 1000000, 0
            for _, package in ipairs(rules.packages) do package.appeal, package.nerdCred = 0, 0 end
            """)
    }

    func runUntilAnIssue() throws {
        for _ in 0..<1000 where try whole("#s.open_issues") == 0 { try run(days: 1) }
        try #require(whole("#s.open_issues") > 0)
    }
}

// MARK: - Packages

@Test func aDistroCanBeMadeFromThePackages() throws {
    struct Package: Decodable {
        let id, name, description, type: String
        let appeal, nerdCred, bugginess: Int
        let hubbub: Upstream
    }
    struct Upstream: Decodable { let stars, activity: Int }
    struct Repository: Decodable {
        let packages: [Package]
        let issueTemplates: [String]
    }
    let repository = try JSONDecoder().decode(
        Repository.self, from: Data(contentsOf: example.appendingPathComponent("packages.json"))
    )
    let packages = repository.packages
    #expect(Set(packages.map(\.id)).count == packages.count)
    // The rules and the lists show them in the file's order.
    let names = packages.map { $0.name.lowercased() }
    #expect(names == names.sorted())
    #expect(packages.contains { $0.type == "desktopEnvironment" })
    for package in packages {
        #expect(![package.id, package.name, package.description].contains(""), "\(package.id)")
        #expect(min(package.appeal, package.nerdCred, package.bugginess, package.hubbub.stars) >= 0, "\(package.id)")
        #expect((1...5).contains(package.hubbub.activity), "\(package.id)")
    }
    #expect(!repository.issueTemplates.isEmpty && !repository.issueTemplates.contains(""))
}

@Test func whatsPreinstalledStays() throws {
    let distro = try Distro(packages: ["qde"])
    try distro("rules.set_included(s, 'hubbub', false) rules.set_included(s, 'qde', false)")
    #expect(try distro.isTrue("s.included.hubbub"))
    #expect(try distro.isTrue("s.included.qde == nil"))
}

@Test(arguments: ["rules.set_included(s, 'windows', true)", "rules.set_cycle(s, 'sometimes')"])
func aNameThatIsntThereIsAMistake(call: String) throws {
    let distro = try Distro()
    #expect(throws: (any Error).self) { try distro(call) }
}

@Test func theNextReleaseSaysWhatItAddsAndDrops() throws {
    let distro = try Distro(packages: ["qde", "okayoffice"])
    #expect(try distro("local a, d = rules.changes(s) return #a, #d") == ["0", "0"], "users have nothing yet")
    try distro("rules.release(s) rules.set_included(s, 'fir', true) rules.set_included(s, 'okayoffice', false)")
    #expect(try distro("local a, d = rules.changes(s) return table.concat(a, ','), table.concat(d, ',')") == ["Fir", "OkayOffice"])
    // Hubbub, Fir, and QDE.
    #expect(try distro("local t = rules.totals(s) return t.packages, t.appeal, t.nerd_cred, t.bugginess") == ["3", "13", "12", "4"])
}

@Test func whatItLooksLikeShipsWithARelease() throws {
    let distro = try Distro()
    try distro("rules.release(s) rules.set_look(s, 'accent', 'rust') rules.set_look(s, 'mode', 'dark')")
    #expect(try distro("return s.latest.look.accent, s.latest.look.mode") == ["teal", "light"])
    try distro("rules.release(s)")
    #expect(try distro("return s.latest.look.accent, s.latest.look.mode") == ["rust", "dark"])
    for call in ["rules.set_look(s, 'accent', 'beige')", "rules.set_look(s, 'font', 'light')"] {
        #expect(throws: (any Error).self) { try distro(call) }
    }
}

@Test func renamingADistroIsLogged() throws {
    let distro = try Distro()
    try distro("rules.name_distro(s, 'Tuxedo ') rules.name_distro(s, 'Bowtie')")
    #expect(try distro("return s.name, #s.log, s.log[2]") == ["Bowtie", "2", "[Day 0] " + distro.words("renamed", "'Tuxedo', 'Bowtie'")])
}

// MARK: - Releases

@Test func onlyTheNewestReleasesAreKept() throws {
    let distro = try Distro()
    try distro("for _ = 1, 25 do s.day = s.day + 1 s.fixed_issues = { { id = 1, package = 'qde' } } rules.release(s) end")
    #expect(try distro("return #s.releases, s.releases[1].version, s.releases[20].version, s.releases[20].day, s.releases[20].fixes")
        == ["20", "6", "25", "25", "1"])
}

@Test func aDistroNeedsANameThenADesktop() throws {
    let distro = try Distro(nil, packages: [])
    #expect(try distro("return select(2, rules.release(s))") == [distro.words("needs_name")])
    #expect(try distro("return select(2, rules.name_distro(s, '  '))") == [distro.words("needs_name")])
    #expect(try distro("return select(2, rules.set_cycle(s, 'rolling'))") == [distro.words("needs_name")])
    try distro("rules.name_distro(s, ' Tuxedo ')")
    #expect(try distro("return s.name, s.log[1]") == ["Tuxedo", "[Day 0] " + distro.words("started_work", "'Tuxedo'")])
    #expect(try distro("return select(2, rules.release(s))") == [distro.words("needs_desktop")])
    #expect(try distro.whole("s.version") == 0)
    try distro("rules.set_included(s, 'start', true)")
    let message = try distro("return rules.release(s)")
    #expect(message == [try distro.words("released", "1, 'Tuxedo'")])
    #expect(try distro("return s.log[#s.log]") == ["[Day 0] " + message[0]])
}

@Test func nothingHappensToUsersOrIssuesBeforeTheFirstRelease() throws {
    let distro = try Distro()
    try distro.run(days: 200)
    #expect(try distro("return s.day, s.users, s.stars, s.last_issue_id") == ["200", "0", "0", "0"])
    #expect(try distro("return rules.version_label(s)") == [distro.words("unreleased")])
}

@Test func aReleaseBringsUsersAndIssues() throws {
    let distro = try Distro()
    try distro("rules.release(s)")
    try distro.run(days: 200)
    #expect(try distro.whole("s.users") > 0)
    #expect(try distro.whole("s.stars") > 0)
    #expect(try distro.whole("#s.open_issues") > 0)
}

@Test func usersKeepThePackagesTheyHaveUntilTheNextRelease() throws {
    let distro = try Distro(packages: ["qde"])
    try distro("rules.release(s) rules.set_included(s, 'okayoffice', true)")
    #expect(try distro.isTrue("s.latest.packages.qde and not s.latest.packages.okayoffice"))
    try distro("rules.release(s)")
    #expect(try distro.isTrue("s.latest.packages.okayoffice"))
}

@Test func releasingAgainSoonEarnsLessBuzz() throws {
    let distro = try Distro()
    try distro("rules.release(s)")
    let first = try distro.whole("s.buzz")
    try distro("rules.release(s)")
    #expect(try distro.whole("s.buzz") - first < first)
}

@Test func rollingShipsChangesTheNextDay() throws {
    let distro = try Distro(packages: ["qde"])
    try distro("rules.set_cycle(s, 'rolling')")
    #expect(try distro("return select(2, rules.release(s))") == [distro.words("rolling_ships_as_you_go")])
    try distro.run(days: 1)
    #expect(try distro("return rules.version_label(s), s.latest.version") == [distro.words("rolling"), "1"])
    #expect(try distro.isTrue("s.latest.packages.qde and not s.latest.packages.okayoffice"))
    try distro("rules.set_included(s, 'okayoffice', true)")
    try distro.run(days: 1)
    #expect(try distro.isTrue("s.latest.packages.okayoffice"))
}

@Test func predictableReleasesWaitForTheirWindow() throws {
    let distro = try Distro()
    try distro("rules.set_cycle(s, 'predictable')")
    let due = try distro.whole("s.due_day"), window = try distro.whole("rules.numbers.release_window")
    try distro.run(days: due - window - 1)
    #expect(try distro("return select(2, rules.release(s))") == [distro.words("release_not_open", "\(due), \(due - window)")])
    try distro.run(days: 1)
    #expect(try distro.isTrue("rules.release(s) ~= nil"))
    #expect(try distro.whole("s.due_day") == due + distro.whole("rules.numbers.release_interval"))
    #expect(try distro.isTrue("rules.support_end_day(s) == s.day + rules.numbers.standard_support"))
}

@Test func aMissedDateIsNewsOnceAndTheNextIsStillAhead() throws {
    let distro = try Distro()
    try distro("rules.numbers.days_per_review = 1000000 rules.set_cycle(s, 'predictable')")
    try distro.run(days: distro.whole("s.due_day"))
    #expect(try distro.whole("s.buzz") == 0)
    try distro.run(days: 1)
    #expect(try distro.whole("s.buzz") == -distro.whole("rules.numbers.missed_date_buzz"))
    try distro.run(days: 70)
    #expect(try distro("return table.unpack(rules.take_news(s))") == [distro.words("missed_date", "'Tuxedo'")])
    try distro("rules.release(s)")
    #expect(try distro.isTrue("s.due_day > s.day"))
}

@Test func droppingAPackageOnAScheduleIsNews() throws {
    let distro = try Distro()
    try distro("rules.set_cycle(s, 'predictable')")
    try distro.run(days: 60)
    try distro("rules.release(s) rules.set_included(s, 'okayoffice', false) rules.set_included(s, 'lunarblackout', false)")
    try distro.run(days: 60)
    try distro("rules.take_news(s) rules.release(s)")
    #expect(try distro("return table.unpack(s.news)")
        == [distro.words("dropped_packages", "'Tuxedo', 'LunarBlackout, OkayOffice'")])
}

@Test func everyFourthScheduledReleaseIsAnLTSWhenChosen() throws {
    let distro = try Distro()
    try distro("rules.set_includes_lts(s, true)")
    #expect(try distro.isTrue("not s.includes_lts"), "there's no schedule yet")
    try distro("rules.set_cycle(s, 'predictable') rules.set_includes_lts(s, true)")
    let every = try distro.whole("rules.numbers.lts_every")
    for version in 1...every {
        try distro.run(days: distro.whole("s.due_day - s.day"))
        try distro("rules.release(s)")
        let label = try distro.words(version == every ? "version_lts" : "version", "\(version)")
        #expect(try distro("return rules.version_label(s)") == [label])
    }
    #expect(try distro.isTrue("rules.support_end_day(s) == s.day + rules.numbers.lts_support"))
}

@Test func endOfSupportIsNewsOnceAndCostsUsers() throws {
    let distro = try Distro(packages: ["start"])
    try distro("rules.set_cycle(s, 'predictable')")
    try distro.run(days: 60)
    try distro.quieten()
    try distro("rules.release(s)")
    try distro.run(days: distro.whole("rules.numbers.standard_support"))
    try distro("s.users, s.buzz = 1000, 0 rules.take_news(s)")
    try distro.run(days: 1)
    #expect(try distro.whole("s.users") == 990)
    try distro.run(days: 5)
    #expect(try distro("return table.unpack(s.news)") == [distro.words("unsupported", "'\(distro.words("version", "1"))'")])

    // The next release is supported until its own day.
    try distro("rules.release(s) rules.take_news(s) s.due_day = 1000000")
    try distro.run(days: distro.whole("rules.numbers.standard_support") + 1)
    #expect(try distro("return table.unpack(s.news)") == [distro.words("unsupported", "'\(distro.words("version", "2"))'")])
}

@Test func buzzFades() throws {
    let distro = try Distro()
    try distro.quieten()
    for (buzz, next) in [(3, 2), (1, 0), (0, 0), (-1, 0), (-3, -2)] {
        try distro("s.buzz = \(buzz)")
        try distro.run(days: 1)
        #expect(try distro.whole("s.buzz") == next)
    }
}

@Test func magazinesReviewOnlyWhatHasShippedSinceTheLastReview() throws {
    let distro = try Distro()
    try distro.quieten()
    try distro("rules.numbers.days_per_review = 1")
    let apart = try distro.whole("rules.numbers.days_between_reviews")
    try distro.run(days: 100)
    #expect(try distro.whole("#s.news") == 0, "nothing has shipped")

    try distro("rules.release(s) s.buzz = 0")
    try distro.run(days: 1)
    #expect(try distro.whole("s.buzz") == distro.whole("rules.numbers.review_buzz"))
    #expect(try distro("return table.unpack(rules.take_news(s))") == [distro.words("magazine_review")])
    try distro.run(days: apart + 10)
    #expect(try distro.whole("#s.news") == 0, "it's the same version")

    try distro("rules.release(s)")
    try distro.run(days: 1)
    #expect(try distro.whole("#rules.take_news(s)") == 1)
    try distro("rules.release(s)")
    try distro.run(days: apart - 1)
    #expect(try distro.whole("#s.news") == 0, "the last review was too recent")
    try distro.run(days: 1)
    #expect(try distro.whole("#s.news") == 1)
}

@Test func aRollingDistroIsReviewedNoMoreOftenThanOthers() throws {
    let distro = try Distro()
    try distro.quieten()
    try distro("rules.numbers.days_per_review = 1 rules.set_cycle(s, 'rolling')")
    try distro.run(days: 1)
    try distro("rules.take_news(s)")
    try distro.run(days: 3 * distro.whole("rules.numbers.days_between_reviews"))
    #expect(try distro.whole("#s.news") == 3)
}

/// What a release on a schedule does to buzz: whether it's an LTS, whether its day was missed, whether the last was an
/// LTS, and whether it drops a package.
@Test(arguments: [
    (false, false, false, false, 8), (true, false, false, false, 12), (false, true, false, false, 3), (true, true, false, false, 3),
    (false, false, false, true, 0), (true, false, false, true, -4), (false, false, true, true, -8),
])
func aScheduledReleaseIsExcitingUnlessItBreaksAPromise(
    isLTS: Bool, missed: Bool, wasLTS: Bool, drops: Bool, buzz: Int
) throws {
    let distro = try Distro()
    try distro("rules.release(s) rules.set_cycle(s, 'predictable') rules.set_includes_lts(s, true)")
    try distro("""
        s.day, s.buzz, s.missed_due_day, s.latest.is_lts = s.due_day, 0, \(missed), \(wasLTS)
        s.scheduled_releases = \(isLTS ? "rules.numbers.lts_every - 1" : "0")
        if \(drops) then rules.set_included(s, 'okayoffice', false) end
        rules.release(s)
        """)
    #expect(try distro.whole("s.buzz") == buzz)
}

@Test func missingAnLTSCostsTwiceAsMuch() throws {
    let distro = try Distro()
    try distro.quieten()
    try distro("""
        rules.set_cycle(s, 'predictable') rules.set_includes_lts(s, true)
        s.scheduled_releases, s.day = rules.numbers.lts_every - 1, s.due_day
        """)
    try distro.run(days: 1)
    #expect(try distro.whole("s.buzz") == -2 * distro.whole("rules.numbers.missed_date_buzz"))
    #expect(try distro("return table.unpack(s.news)") == [distro.words("missed_lts_date", "'Tuxedo'")])
}

@Test func droppingAPackageWithoutAScheduleIsntNews() throws {
    let distro = try Distro()
    try distro("rules.release(s) s.buzz = 0 rules.set_included(s, 'okayoffice', false) rules.release(s)")
    #expect(try distro("return s.buzz, #s.news") == ["2", "0"])
}

@Test func switchingCyclesIsNewsOnlyOnceItHasShipped() throws {
    let distro = try Distro()
    try distro("rules.set_cycle(s, 'rolling')")
    #expect(try distro("return s.log[#s.log]") == ["[Day 0] " + distro.words("will_use.rolling", "'Tuxedo'")])
    #expect(try distro.whole("#s.news") == 0)
    try distro.run(days: 1)
    let buzz = try distro.whole("s.buzz")
    try distro("rules.take_news(s) rules.set_cycle(s, 'whenever') rules.set_cycle(s, 'whenever')")
    #expect(try distro("return table.unpack(s.news)") == [distro.words("switches_to.whenever", "'Tuxedo'")])
    #expect(try distro.whole("s.buzz") == buzz - distro.whole("rules.numbers.cycle_switch_buzz"))
}

// MARK: - Issues

@Test func aFixTakesItsEffortAndShipsOnlyWithARelease() throws {
    let distro = try Distro()
    try distro("rules.release(s)")
    #expect(try distro("return select(2, rules.start_fixing(s, 999))") == [distro.words("issue_not_open")])
    try distro.runUntilAnIssue()
    let id = try distro.whole("s.open_issues[1].id"), effort = 3
    try distro("s.open_issues[1].effort = \(effort)")
    try distro("rules.start_fixing(s, \(id))")
    #expect(try distro("return select(2, rules.start_fixing(s, \(id)))") == [distro.words("finish_fix_first")])
    for left in (1...effort).reversed() {
        #expect(try distro("return s.fixing.id, s.fixing.days_left, #s.fixed_issues") == ["\(id)", "\(left)", "0"])
        try distro.run(days: 1)
    }
    #expect(try distro("return s.fixing == nil, s.fixed_issues[1].id") == ["true", "\(id)"])
    #expect(try distro("return rules.release(s)")
        == [distro.words("released", "2, 'Tuxedo'") + " " + distro.words("ships_one_fix")])
    #expect(try distro.whole("#s.fixed_issues") == 0)
}

@Test(arguments: [0, 1])
func rollingFixesShipTheNextDayAndCanComeBack(chance: Int) throws {
    let distro = try Distro()
    try distro("rules.set_cycle(s, 'rolling')")
    try distro.runUntilAnIssue()
    try distro("""
        rules.numbers.regression_chance, rules.numbers.issue_chance = \(chance), 0
        s.open_issues = { s.open_issues[1] }
        rules.start_fixing(s, s.open_issues[1].id)
        """)
    let id = try distro.whole("s.fixing.id")
    try distro.run(days: distro.whole("s.fixing.days_left"))
    #expect(try distro("return #s.fixed_issues, #s.open_issues") == ["0", "\(chance)"])
    if chance == 1 {
        #expect(try distro("return s.open_issues[1].summary") == [distro.words("regressed", "\(id)")])
    }
}

@Test func rollingFixesAreALittleExciting() throws {
    let distro = try Distro()
    try distro.quieten()
    try distro("rules.numbers.regression_chance = 0 rules.set_cycle(s, 'rolling')")
    for (fixes, buzz) in [(1, 1), (3, 3), (5, 3)] {
        try distro("s.buzz = 0 for id = 1, \(fixes) do s.fixed_issues[id] = { id = id, package = 'qde' } end")
        try distro.run(days: 1)
        #expect(try distro.whole("s.buzz") == buzz)
    }
}

@Test func usersLeaveOverEveryBugTheyHaveAndHalfAsFastFromAnLTS() throws {
    let distro = try Distro()
    try distro.quieten()
    try distro("rules.set_cycle(s, 'predictable') s.day = s.due_day rules.release(s)")
    for (isLTS, users) in [(false, 988), (true, 994)] {
        // Two open, one being fixed, and one whose fix hasn't shipped, for a thousand users.
        try distro("""
            local function issue() return { id = 1, package = 'qde', effort = 5, days_left = 5 } end
            s.open_issues, s.fixing, s.fixed_issues = { issue(), issue() }, issue(), { issue() }
            s.users, s.buzz, s.latest.is_lts = 1000, 0, \(isLTS)
            """)
        try distro.run(days: 1)
        #expect(try distro.whole("s.users") == users)
    }
}

@Test func issuesStopComingWhenThereAreTooMany() throws {
    let distro = try Distro()
    try distro("rules.release(s) rules.numbers.issue_chance = 1")
    try distro.run(days: 200)
    #expect(try distro.whole("#s.open_issues") == distro.whole("rules.numbers.open_issue_limit"))
    #expect(try distro.whole("s.users") == 0)
}

// MARK: - The whole game

@Test(arguments: 1...4)
func lookingAfterADistroDoesBetterThanNeglectingIt(seed: Int) throws {
    let neglected = try Distro(seed: seed)
    try neglected("rules.release(s)")
    try neglected.run(days: 365)

    let tended = try Distro(seed: seed)
    try tended("""
        rules.release(s)
        function rules.tend(s, days)
          for _ = 1, days do
            rules.advance_day(s)
            local easiest = s.open_issues[1]
            for _, issue in ipairs(s.open_issues) do
              if issue.effort < easiest.effort then easiest = issue end
            end
            if easiest then rules.start_fixing(s, easiest.id) end
            if s.day % 30 == 0 then rules.release(s) end
          end
        end
        """)
    for _ in 0..<5 { try tended("rules.tend(s, 73)") }
    #expect(try tended.whole("s.day") == 365)
    #expect(try tended.whole("s.users") > neglected.whole("s.users"))
}

@Test func theLogAndTheNewsKeepOnlyTheNewest() throws {
    let distro = try Distro()
    try distro("""
        rules.set_cycle(s, 'rolling')
        run_days(1)
        for _ = 1, 300 do rules.set_cycle(s, 'whenever') rules.set_cycle(s, 'rolling') end
        """)
    #expect(try distro.whole("#s.log") == distro.whole("rules.numbers.log_limit"))
    #expect(try distro.whole("#s.news") == distro.whole("rules.numbers.news_limit"))
    let newest = try distro.words("switches_to.rolling", "'Tuxedo'")
    #expect(try distro("return s.log[#s.log], s.news[#s.news]") == ["[Day 1] " + newest, newest])
    #expect(try distro("return #rules.take_news(s), #s.news") == ["10", "0"])
    try distro("rules.clear_log(s)")
    #expect(try distro.whole("#s.log") == 0)
}

@Test func aGameGoesOnWhereItWasLeft() throws {
    let distro = try Distro()
    try distro("rules.set_cycle(s, 'predictable') rules.set_includes_lts(s, true)")
    try distro.run(days: 60)
    try distro("rules.release(s)")
    try distro.runUntilAnIssue()
    try distro("rules.start_fixing(s, s.open_issues[1].id)")
    let all = """
        local lines = {}
        local function tell(value, path)
          if type(value) ~= "table" then table.insert(lines, path .. "=" .. tostring(value)) return end
          for key, inner in pairs(value) do tell(inner, path .. "." .. key) end
        end
        tell(s, "")
        table.sort(lines)
        return table.unpack(lines)
        """
    let before = try distro(all)
    distro.quit()
    try distro.play()
    // Whole numbers have to come back whole, since the words are filled with them.
    #expect(try distro(all) == before)
    try distro.run(days: 200)
}
