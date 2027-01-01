import DepotCore
@testable import DepotPlayer
import Foundation
import Hudini
import Nightwing
import Raylib
import Testing

// These play games without a window: what Hudini would report is told to the session, and what the scripts did is read
// back from the views.

/// Makes views without pictures, which need a window, and remembers which were asked for.
private final class FakeArtist: Artist {
    var asked: [String] = []
    var looks: [Look] = []

    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        (UIView(script: document.script, theme: look), look)
    }

    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme {
        looks.append(look)
        return look.base
    }

    func picture(at url: URL) -> Texture2D? {
        asked.append(url.lastPathComponent)
        return url.pathExtension == "png" ? Texture2D() : nil
    }
}

/// A game in a folder of its own, which goes when it does.
private final class TestGame {
    let folder: URL
    let artist = FakeArtist()
    var printed: [String] = []
    var reported: [String] = []

    var saves: URL { folder.appendingPathComponent("saves") }
    var saveFile: URL { saves.appendingPathComponent("g/memory.json") }

    init(_ script: String, others: [String: String] = [:]) throws {
        folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-player-\(UUID())", isDirectory: true)
        let files = [
            "game.xml": #"<Game version="1" name="G" start="start.uix"/>"#,
            "start.uix": """
                <UIScript version="1"><Shell width="400" height="300"/>
                <ToolbarItem name="firstItem" title="A" tab="first"/><ToolbarItem name="secondItem" title="B" tab="second"/>
                <Tab name="first"/><Tab name="second"/>
                <Visual name="shirt" x="0" y="0" width="10" height="10"/>
                <Text name="label" text="Hello" x="0" y="20" width="100" height="20"/>
                <Button name="next" text="Next" x="0" y="40" width="60" height="20"/>
                <Checkbox name="hat" text="Hat" x="0" y="60" width="60" height="20"/>
                <Slider name="speed" x="0" y="80" width="100" height="20" minValue="0" maxValue="10"/>
                <List name="list" x="0" y="100" width="100" height="50" selectable="true"/>
                <List name="log" x="0" y="160" width="100" height="50"/>
                <Popup name="kind" x="0" y="220" width="100" height="20"/>
                </UIScript>
                """,
            "start.lua": script,
            "window.uix": """
                <UIScript version="1"><Window width="100" height="100"/>
                <Button name="ok" text="OK" x="0" y="0" width="60" height="20"/></UIScript>
                """,
            "shell.uix": #"<UIScript version="1"><Shell width="400" height="300"/></UIScript>"#,
            "drawer.uix": #"<UIScript version="1"><Drawer width="100" height="300" edge="left"/></UIScript>"#,
            "panel.uix": #"<UIScript version="1"><Panel width="100" height="30" edge="top"/></UIScript>"#,
            "broken.uix": "<UIScript",
            "shirt.png": "",
            "shirt.txt": "",
        ].merging(others) { $1 }
        for (name, text) in files {
            let file = folder.appendingPathComponent(name)
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try Data(text.utf8).write(to: file)
        }
    }

    deinit { try? FileManager.default.removeItem(at: folder) }

    func play(saving: Bool = true) throws -> Session {
        try Session(
            Opening(Game(contentsOf: folder)), artist: artist, memoryIn: saving ? saves : nil,
            print: { [unowned self] in printed.append($0) }, report: { [unowned self] in reported.append($0) }
        )
    }
}

private extension Session {
    func press(_ name: String) throws { try tell(.pressed(control: name)) }
    /// Tells it of something on the shell.
    func tell(_ event: UIView.Event) throws { handle(.view(event), on: try #require(shell)) }
    var view: UIView { get throws { try #require(shell).view } }
}

// MARK: Hearing and changing

@Test func aScriptHearsWhatHappensOnItsDocument() throws {
    let game = try TestGame("""
        function on_open() print("open") end
        function on_press(it) print("press", it.name) end
        function on_change(it) print("change", it.name, it.value, math.type(it.value)) end
        function on_submit(it) print("submit", it.name, it.text or it.texts.who) end
        """)
    let session = try game.play()
    try session.press("next")
    try session.tell(.toggled(control: "hat", isOn: true))
    try session.tell(.changed(control: "speed", value: 5))
    try session.tell(.changed(control: "speed", value: 5.5))
    try session.tell(.committed(control: "speed", value: 5.5))
    try session.tell(.selected(control: "list", index: 0, item: nil))
    try session.tell(.selected(control: "side", index: 0, item: "general"))
    try session.tell(.submitted(control: "who", text: "Zack"))
    try session.tell(.submittedForm(form: "sign", texts: ["who": "Zack"]))

    #expect(game.printed == [
        "open", "press\tnext", "change\that\ttrue\tnil", "change\tspeed\t5\tinteger", "change\tspeed\t5.5\tfloat",
        "change\tlist\t1\tinteger", "change\tside\tgeneral\tnil", "submit\twho\tZack", "submit\tsign\tZack",
    ])
    #expect(game.reported.isEmpty)
}

@Test func aScriptChangesWhatsShowing() throws {
    let game = try TestGame("""
        function on_press()
          ui.set_text("label", ui.text("label") .. ", Zack")
          ui.set_image("shirt", "shirt.png")
          ui.set_shown("hat", false)
          ui.set_enabled("next", false)
          ui.set_value("speed", ui.value("speed") + 7)
          ui.set_value("hat", not ui.value("hat"))
          ui.set_value("secondItem", true)
          print(ui.value("firstItem"), ui.value("secondItem"), ui.value("hat"), ui.value("speed"))
        end
        """)
    let session = try game.play()
    try session.press("next")

    let view = try session.view
    #expect(game.reported.isEmpty)
    #expect(view.text(named: "label") == "Hello, Zack")
    #expect(game.artist.asked == ["shirt.png"])
    #expect(view.isHidden(named: "hat"))
    #expect(view.isDisabled(named: "next"))
    #expect(view.value(named: "speed") == 7)
    #expect(view.selectedTab == "second")
    #expect(game.printed == ["false\ttrue\ttrue\t7"])
}

@Test(arguments: [
    #"ui.set_text("nobody", "x")"#, #"ui.set_text("shirt", "x")"#, #"ui.text("shirt")"#, #"ui.set_text("label")"#,
    #"ui.set_image("label", "shirt.png")"#, #"ui.set_image("shirt", "none.png")"#, #"ui.set_image("shirt", "shirt.txt")"#,
    #"ui.set_image("shirt", "../shirt.png")"#, #"ui.set_shown("firstItem", false)"#, #"ui.set_enabled("label", false)"#,
    #"ui.set_value("speed", "fast")"#, #"ui.set_value("speed", 0/0)"#, #"ui.set_value("hat", 1)"#, #"ui.set_value("label", 1)"#,
    #"ui.value("label")"#, #"game.open("none.uix")"#, #"game.open("broken.uix")"#, #"game.open("panel.uix")"#, "game.close()",
    #"ui.set_rows("label", {})"#, #"ui.set_rows("list", "Fir")"#, #"ui.set_rows("list", { a = 1 })"#, #"ui.set_rows("list", { {} })"#,
    #"ui.set_rows("list", { "a", nil, "b" })"#, #"ui.set_rows("kind", { "a", "a" })"#, #"ui.set_rows("kind", { { title = "A" } })"#,
    #"ui.set_rows("kind", { { name = "a", titel = "A" } })"#, #"ui.set_value("list", 1)"#, #"ui.set_value("log", 1)"#,
    #"ui.set_value("kind", "a")"#, #"ui.set_window_area("nobody")"#, #"game.set_look("blue")"#, #"game.set_look("dark", "none.xml")"#,
    #"game.set_look("dark", "broken.uix")"#,
])
func aMistakeIsAnErrorOnItsLineAndTheGameGoesOn(call: String) throws {
    let game = try TestGame("function on_press(it)\n  if it.name == \"next\" then \(call) end\n  print(\"on\")\nend")
    let session = try game.play()
    try session.press("next")
    try session.press("other")

    #expect(game.reported.count == 1)
    #expect(game.reported.first?.hasPrefix("start.lua:2: ") == true, "\(game.reported)")
    #expect(game.printed == ["on"])
}

@Test func whatsShowingHearsTheClock() throws {
    let game = try TestGame(
        "function on_tick(it) print('start', it.seconds) if it.seconds == 0.5 then game.open('window.uix') end end",
        others: ["window.lua": "function on_tick(it) print('window', it.seconds) end function on_press() game.close() end"]
    )
    let session = try game.play()
    session.tick(0.25)
    session.tick(0.5)
    // Asleep for an hour, it's told of a second.
    session.tick(3600)
    #expect(game.printed == ["start\t0.25", "start\t0.5", "start\t1.0", "window\t1.0"])

    let window = try #require(session.windows.frontWindow.flatMap(session.screen(showing:)))
    session.handle(.closeRequested, on: window)
    session.tick(0.25)
    #expect(game.printed.last == "start\t0.25")
    #expect(game.reported.isEmpty)
}

@Test func aMistakeOnTheClockIsSaidOnceAndTheRestGoesOn() throws {
    let game = try TestGame("function on_tick() ui.set_text('nobody', '') end function on_press() print('pressed') end")
    let session = try game.play()
    for _ in 0..<10 { session.tick(0.1) }
    #expect(game.reported.count == 1)
    try session.press("next")
    #expect(game.printed == ["pressed"])
}

@Test func aScriptThatNeverEndsIsStopped() throws {
    let game = try TestGame("function on_press(it)\n  while it.name == \"next\" do end\n  print(\"on\")\nend")
    let session = try game.play()
    try session.press("next")
    try session.press("other")

    #expect(game.reported.count == 1)
    #expect(game.reported.first?.hasPrefix("start.lua:") == true, "\(game.reported)")
    #expect(game.printed == ["on"])
}

@Test func aScriptThatDoesntReadLeavesItsDocumentShowing() throws {
    let game = try TestGame("function on_press(\n")
    let session = try game.play()
    try session.press("next")

    #expect(session.shell != nil)
    #expect(game.reported.count == 1)
    #expect(game.reported.first?.hasPrefix("start.lua:") == true, "\(game.reported)")
}

@Test func aScriptFillsAListAndPicksFromIt() throws {
    let game = try TestGame("""
        function on_press(it)
          if it.name == "next" then
            ui.set_rows("list", { "Fir", 2, "Bark" })
            ui.set_value("list", 3)
            ui.set_rows("list", { "Bark", "Fir" })
            print(ui.value("list"))
            ui.set_rows("list", { "Fir" })
            print(ui.value("list"))
            ui.set_rows("list", {})
          else
            ui.set_rows("list", { "Same", "Same" })
            ui.set_value("list", 2)
            ui.set_rows("list", { "Same", "Same", "New" })
            print(ui.value("list"))
            ui.set_value("list", nil)
            print(ui.value("list"))
          end
        end
        """)
    let session = try game.play()
    try session.press("next")
    #expect(try session.view.list(named: "list")?.items == [])
    try session.press("other")
    #expect(try session.view.list(named: "list")?.items == ["Same", "Same", "New"])
    #expect(game.reported.isEmpty)
    #expect(game.printed == ["1", "nil", "2", "nil"])
}

@Test func aScriptFillsAPopup() throws {
    let game = try TestGame("""
        function on_press()
          ui.set_rows("kind", { "All", { name = "web", title = "Browsers", detail = "For the web", figure = 3, disabled = true } })
          ui.set_value("kind", "web")
          print(ui.value("kind"))
          ui.set_rows("kind", { "All" })
          print(ui.value("kind"))
          ui.set_value("kind", "All")
          ui.set_value("kind", nil)
          print(ui.value("kind"))
          ui.set_rows("kind", { "All", { name = "web", title = "Browsers", detail = "For the web", figure = 3, disabled = true } })
        end
        """)
    let session = try game.play()
    try session.press("next")
    #expect(game.reported.isEmpty)
    #expect(game.printed == ["web", "nil", "nil"])
    #expect(try session.view.rows(named: "kind") == [
        PopupRow(name: "All", title: "All"),
        PopupRow(name: "web", title: "Browsers", detail: "For the web", figure: "3", isDisabled: true),
    ])
}

// MARK: The screen

@Test func aScriptChangesTheLookOfEverything() throws {
    let game = try TestGame("""
        function on_open() game.open("window.uix") end
        function on_press(it) if it.name == "next" then game.set_look("light", "accent.xml") else game.set_look("dark") game.open("shell.uix") end end
        """, others: ["accent.xml": #"<Appearance version="1"/>"#])
    let session = try game.play()
    let window = try #require(session.windows.frontWindow)
    #expect(window.theme.isDark)
    try session.press("next")
    #expect(!window.theme.isDark)
    #expect(try !session.view.theme.isDark)
    #expect(game.artist.looks.last?.appearance?.lastPathComponent == "accent.xml")
    // The same again does nothing, since it may be asked for on every tick.
    let count = game.artist.looks.count
    try session.press("next")
    #expect(game.artist.looks.count == count)
    // What's opened after has it too.
    try session.press("other")
    #expect(try session.view.theme.isDark)
    #expect(game.reported.isEmpty)
}

@Test func windowsStayInsideWhatAShellSays() throws {
    let game = try TestGame("""
        function on_press(it)
          if it.name == "next" then ui.set_window_area("list") elseif it.name == "swap" then game.open("shell.uix") else ui.set_window_area(nil) end
        end
        """, others: ["shell.lua": "function on_press() game.open('start.uix') end"])
    let session = try game.play()
    #expect(session.windows.workArea == nil)
    try session.press("next")
    let bar = try #require(session.shell).frame.place(ofViewSized: Vector2(x: 400, y: 300)).y
    #expect(bar > 0)
    #expect(session.windows.workArea == Rectangle(x: 0, y: 100 + bar, width: 100, height: 50))
    // It's the shell's own.
    try session.press("swap")
    #expect(session.windows.workArea == nil)
    try session.press("back")
    #expect(session.windows.workArea != nil)
    try session.press("other")
    #expect(session.windows.workArea == nil)
    #expect(game.reported.isEmpty)
}

@Test func noPartOfAWindowCoversWhatsBesideItsRoom() throws {
    let game = try TestGame("""
        function on_open() ui.set_window_area("room") game.open("window.uix") end
        function on_press() ui.set_window_area(nil) end
        """, others: ["start.uix": """
        <UIScript version="1"><Shell width="400" height="300"/>
        <Region name="room" x="60" y="0" width="300" height="250"/>
        <Button name="next" text="Next" x="0" y="40" width="50" height="20"/></UIScript>
        """])
    let session = try game.play()
    let window = try #require(session.windows.windows.first)
    let room = try #require(session.windows.workArea)
    // Takes the window by the middle of its bar.
    func drag(to x: Float, _ y: Float) throws -> Rectangle {
        let bounds = try #require(session.windows.bounds(of: window))
        #expect(window.beginDragging(at: Vector2(x: bounds.x + bounds.width / 2, y: bounds.y + 10), within: bounds))
        for isHeld in [true, false] {
            window.drag(to: Vector2(x: x, y: y), isHeld: isHeld, windowSize: Vector2(x: bounds.width, y: bounds.height))
        }
        return try #require(session.windows.bounds(of: window))
    }

    #expect(try drag(to: -500, 20).x == room.x)
    // A script that gives windows the whole screen lets them hang off it again.
    try session.press("next")
    #expect(try drag(to: -10, 50).x < 0)
    #expect(game.reported.isEmpty)
}

@Test func whatsOpenOverAShellIsPutAwayWithIt() throws {
    let game = try TestGame("""
        function on_press(it)
          if it.name == "next" then game.open("window.uix") game.open("other.uix") game.open("drawer.uix") else game.open("shell.uix") end
        end
        """, others: [
            "other.uix": #"<UIScript version="1"><Window width="50" height="50"/></UIScript>"#,
            "window.lua": "function on_open() print('open') end function on_tick() print('tick') end",
            "shell.lua": "function on_press(it) game.open(it.name) end",
        ])
    let session = try game.play()
    let windows = session.windows
    try session.press("next")
    let order = windows.windows.map(ObjectIdentifier.init)
    #expect(order.count == 2)
    let drawer = try #require(windows.drawer)

    try session.press("swap")
    #expect(windows.windows.allSatisfy(windows.isMinimized))
    #expect(windows.drawer == nil)
    session.tick(0.1)
    #expect(game.printed == ["open"])

    try session.press("start.uix")
    #expect(windows.windows.map(ObjectIdentifier.init) == order)
    #expect(windows.minimizedWindows.isEmpty)
    #expect(windows.drawer === drawer)
    session.tick(0.1)
    // It was never closed, so it isn't told it's open.
    #expect(game.printed == ["open", "tick"])

    // One that's asked for over the other shell is opened there, and stays there.
    try session.press("swap")
    try session.press("window.uix")
    #expect(game.printed == ["open", "tick", "open"])
    try session.press("start.uix")
    #expect(windows.minimizedWindows.count == 1)
    #expect(windows.frontWindow?.view?.windowSize.x == 50)
    #expect(game.reported.isEmpty)
}

// MARK: Several documents

@Test func eachScriptHasItsOwnFunctionsAndSharesMemory() throws {
    let game = try TestGame("""
        memory = memory or { from = "start" }
        mine = 1
        function on_press() game.open("window.uix", "A Window") end
        """, others: ["window.lua": """
        function on_open() print(memory.from, mine) memory.from = "window" end
        function on_press() ui.set_text("ok", "Done") game.close() end
        function on_close() print("closed") end
        """])
    let session = try game.play()
    try session.press("next")
    let window = try #require(session.windows.frontWindow)
    #expect(game.printed == ["start\tnil"])
    #expect(window.title == "A Window")

    // Opening what's open brings it to the front, and doesn't say so again.
    try session.press("next")
    #expect(session.windows.windows.count == 1)
    #expect(game.printed.count == 1)

    let screen = try #require(session.screen(showing: window))
    session.handle(.view(.pressed(control: "ok")), on: screen)
    #expect(session.windows.windows.isEmpty)
    #expect(screen.view.text(named: "ok") == "Done")

    // It's kept as it was, and a script only hears of being closed when the player does it.
    try session.press("next")
    #expect(session.windows.frontWindow === window)
    #expect(game.printed == ["start\tnil", "window\tnil"])
    session.handle(.closeRequested, on: screen)
    #expect(session.windows.windows.isEmpty)
    #expect(game.printed.last == "closed")
    #expect(game.reported.isEmpty)
}

@Test func openingAShellTakesThePlaceOfTheLast() throws {
    let game = try TestGame(#"function on_press() game.open("./shell.uix") end"#, others: [
        "shell.lua": #"function on_press() game.open("start.uix") end"#,
    ])
    let session = try game.play()
    #expect(session.shell?.file == "start.uix")
    try session.press("next")
    #expect(session.shell?.file == "shell.uix")
    try session.press("back")
    #expect(session.shell?.file == "start.uix")
    #expect(game.reported.isEmpty)
}

@Test func aDrawerOpensAndCloses() throws {
    let game = try TestGame(#"function on_press() game.open("drawer.uix") end"#)
    let session = try game.play()
    try session.press("next")
    let drawer = try #require(session.windows.drawer)
    session.handle(.closeRequested, on: try #require(session.screen(showing: drawer)))
    #expect(session.windows.drawer == nil)
}

@Test func documentsThatOpenEachOtherForeverAreStopped() throws {
    let game = try TestGame(#"function on_open() print("start") game.open("shell.uix") end"#, others: [
        "shell.lua": #"function on_open() print("shell") game.open("start.uix") end"#,
    ])
    _ = try game.play()
    #expect(game.reported.count == 1)
    // Soon enough that the game doesn't seem to have hung, and late enough that no real one is stopped.
    #expect((20...200).contains(game.printed.count), "\(game.printed.count)")
}

@Test func aScriptHasTimeForOrdinaryWork() throws {
    let game = try TestGame("""
        function on_press()
          local total = 0
          for i = 1, 50000 do total = total + i end
          print(total)
        end
        """)
    let session = try game.play()
    try session.press("next")
    #expect(game.reported.isEmpty)
    #expect(game.printed == ["1250025000"])
}

@Test func aScriptQuitsButNotWhileItsOnlyBeingRead() throws {
    let game = try TestGame("function on_press() game.quit() end")
    let session = try game.play()
    #expect(!session.isOver)
    try session.press("next")
    #expect(session.isOver)

    // Nor when it's read because another script opens its document.
    let other = try TestGame(#"function on_press() game.open("window.uix") end"#, others: ["window.lua": "game.quit()"])
    let second = try other.play()
    try second.press("next")
    #expect(!second.isOver)
    #expect(second.windows.windows.count == 1)
    #expect(other.reported.count == 1)
}

@Test func whatAFailingFunctionAskedForIsntDone() throws {
    let game = try TestGame(#"function on_press() game.open("window.uix") error("no") end"#)
    let session = try game.play()
    try session.press("next")
    #expect(session.windows.windows.isEmpty)
    #expect(game.reported.count == 1)
}

// MARK: Sharing code, and data

@Test func scriptsShareWhatAnotherReturns() throws {
    let game = try TestGame("""
        local rules = require("rules")
        function on_press() rules.add() print(rules.total, require("./rules.lua") == rules, add) game.open("window.uix") end
        """, others: [
            "rules.lua": """
                print("read")
                memory = { from = "rules" }
                local text = require("words/text")
                local rules = { total = 0 }
                function add() end
                function rules.add() rules.total = rules.total + text.step end
                return rules
                """,
            "words/text.lua": "return { step = 2 }",
            "window.lua": #"function on_open() require("rules").add() print(require("rules").total, memory.from) end"#,
        ])
    let session = try game.play()
    try session.press("next")
    #expect(game.reported.isEmpty)
    // Read once, and what it doesn't return is its own.
    #expect(game.printed == ["read", "2\ttrue\tnil", "4\trules"])
}

@Test(arguments: [
    ("none", "start.lua:1: "), ("../rules", "start.lua:1: "), ("bad", "bad.lua:1: "), ("fails", "fails.lua:2: "),
    ("circle", "other.lua:1: "), ("loops", "loops.lua:1: "),
])
func aSharedScriptsMistakeSaysWhereItIs(name: String, place: String) throws {
    let game = try TestGame("function on_press() local it = require(\"\(name)\") print('on') end", others: [
        "bad.lua": "return (", "fails.lua": "\nerror('no')", "circle.lua": "return { require('other') }",
        "other.lua": "return { require('circle') }", "loops.lua": "while true do end",
    ])
    let session = try game.play()
    try session.press("next")
    // The same again: one that failed isn't taken as read.
    try session.press("next")
    #expect(game.reported.count == 2)
    #expect(game.reported.allSatisfy { $0.hasPrefix(place) }, "\(game.reported)")
    #expect(Set(game.reported).count == 1, "\(game.reported)")
    #expect(game.printed.isEmpty)
}

@Test func dataIsReadAsTables() throws {
    let game = try TestGame("""
        local data = game.data("data/packages.json")
        print(#data.packages, data.packages[2].name, data.packages[1].stars, data.packages[1].weight, data.packages[1].free, data.none)
        data.packages = nil
        print(#game.data("data/packages.json").packages, require("shared"))
        """, others: [
            "data/packages.json": """
                {"packages": [{"name": "Fir", "stars": 410, "weight": 1.5, "free": true}, {"name": "Café"}], "none": null}
                """,
            "shared.lua": "return game.data('data/packages.json').packages[1].name",
        ])
    _ = try game.play()
    #expect(game.reported.isEmpty)
    #expect(game.printed == ["2\tCafé\t410\t1.5\ttrue\tnil", "2\tFir"])
}

@Test(arguments: [
    "{\n  \"a\": \n}", "[1, null]", String(repeating: "[", count: 60) + String(repeating: "]", count: 60), "", nil,
])
func dataThatCantBeReadIsAnErrorOnTheLineThatAsked(text: String?) throws {
    let game = try TestGame("\nlocal data = game.data('data.json')", others: text.map { ["data.json": $0] } ?? [:])
    _ = try game.play()
    #expect(game.reported.count == 1)
    #expect(game.reported.first?.hasPrefix("start.lua:2: ") == true, "\(game.reported)")
    #expect(game.reported.first?.contains("data.json") == true, "\(game.reported)")
}

// MARK: Memory

private let counting = """
    memory = memory or { plays = 0 }
    function on_open() memory.plays = memory.plays + 1 print(memory.plays) end
    """

@Test func whatAGameRemembersComesBack() throws {
    let game = try TestGame(counting)
    try game.play().save()
    try game.play().save()
    #expect(game.printed == ["1", "2"])
    #expect(game.reported.isEmpty)

    // Played without saving, it neither reads nor writes.
    let before = try Data(contentsOf: game.saveFile)
    try game.play(saving: false).save()
    #expect(game.printed.last == "1")
    #expect(try Data(contentsOf: game.saveFile) == before)
}

@Test func aGameThatRemembersNothingSavesNothing() throws {
    let game = try TestGame("function on_press() end")
    let session = try game.play()
    try session.press("next")
    session.save()
    #expect(!FileManager.default.fileExists(atPath: game.saves.path))
}

@Test func memoryThatCantBeUnderstoodIsSetAside() throws {
    let game = try TestGame(counting)
    try FileManager.default.createDirectory(at: game.saveFile.deletingLastPathComponent(), withIntermediateDirectories: true)
    try Data("not json".utf8).write(to: game.saveFile)
    try game.play().save()

    #expect(game.reported.count == 1)
    #expect(game.printed == ["1"])
    let kept = try FileManager.default.contentsOfDirectory(at: game.saveFile.deletingLastPathComponent(), includingPropertiesForKeys: nil)
        .filter { $0.lastPathComponent != "memory.json" }
    #expect(try kept.map { try String(contentsOf: $0, encoding: .utf8) } == ["not json"])
    try game.play().save()
    #expect(game.printed == ["1", "2"])
}

@Test func memoryFromANewerDepotIsLeftAlone() throws {
    let game = try TestGame(counting)
    try FileManager.default.createDirectory(at: game.saveFile.deletingLastPathComponent(), withIntermediateDirectories: true)
    let newer = Data(#"{"version":2,"something":"else"}"#.utf8)
    try newer.write(to: game.saveFile)
    try game.play().save()

    #expect(game.reported.count == 1)
    #expect(try Data(contentsOf: game.saveFile) == newer)
}

@Test func whatCantBeSavedIsSaidAndTheLastSaveStays() throws {
    let game = try TestGame("""
        memory = memory or { n = 1 }
        function on_press(it)
          if it.name == "next" then memory.f = print else memory.f = string.rep("x", 2000000) end
        end
        """)
    let session = try game.play()
    session.save()
    let before = try Data(contentsOf: game.saveFile)

    try session.press("next")
    #expect(game.reported.count == 1)
    session.save()
    try session.press("other")
    session.save()
    #expect(game.reported.count == 2)
    #expect(try Data(contentsOf: game.saveFile) == before)
}
