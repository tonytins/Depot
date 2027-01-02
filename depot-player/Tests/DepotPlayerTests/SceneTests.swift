@testable import depot_player
import Hudini
import Nightwing
import Testing

// Scripts and the scenes their documents place.

private let card = """
    <UIScript version="1"><Scene width="100" height="40"/>
    <Property name="title" sets="caption.text"/><Property name="picture" sets="art.image"/>
    <Property name="look" sets="back.style"/><Property name="health" sets="bar.value"/>
    <Property name="chosen" sets="tick.selected"/><Property name="usable" sets="go.enabled"/>
    <Style name="private" textColor="accent"/>
    <Box name="back" x="0" y="0" width="100" height="40"/>
    <Visual name="art" x="0" y="0" width="20" height="20"/>
    <Text name="caption" text="Untitled" x="20" y="0" width="80" height="20"/>
    <ProgressBar name="bar" x="0" y="20" width="50" height="10" maxValue="10"/>
    <Checkbox name="tick" x="50" y="20" width="20" height="20"/>
    <Button name="go" x="70" y="20" width="30" height="20"/>
    </UIScript>
    """

private let board = """
    <UIScript version="1"><Scene width="100" height="90"/>
    <Property name="stops" sets="list.rows"/>
    <VStack name="column" x="0" y="0" width="100"><Instance name="list" scene="card.uix" repeats="true"/></VStack>
    </UIScript>
    """

private let start = """
    <UIScript version="1"><Shell width="400" height="300"/>
    <Style name="lead" borderColor="accent"/>
    <Text name="label" text="Hello" x="0" y="0" width="100" height="20"/>
    <Instance name="leader" scene="parts/card.uix" x="0" y="20"/>
    <Instance name="board" scene="parts/board.uix" x="200" y="0"/>
    <VStack name="column" x="0" y="80" width="100"><Instance name="party" scene="parts/card.uix" repeats="true"/></VStack>
    </UIScript>
    """

private func game(_ script: String) throws -> TestGame {
    try TestGame(script, others: ["start.uix": start, "parts/card.uix": card, "parts/board.uix": board])
}

@Test func aScriptSetsWhatASceneSaysCanBe() throws {
    let game = try game("""
        function on_open()
          ui.set_property("leader", "title", "Zack")
          ui.set_property("leader", "title", 7)
          ui.set_property("leader", "picture", "shirt.png")
          ui.set_property("leader", "picture", nil)
          ui.set_property("leader", "look", "lead")
          ui.set_property("leader", "health", 25)
          ui.set_property("leader", "chosen", true)
          ui.set_property("leader", "usable", false)
          ui.set_property("leader", "shown", false)
          print(ui.property("leader", "title"), ui.property("leader", "health"), ui.property("leader", "chosen"),
            ui.property("leader", "usable"), ui.property("leader", "shown"), ui.property("leader", "look"))
          ui.set_shown("leader", true)
          ui.set_enabled("leader", false)
          print(ui.property("leader", "shown"), ui.property("leader", "enabled"))
        end
        """)
    _ = try game.play()

    #expect(game.reported.isEmpty)
    // A bar stops at its end, as it does anywhere.
    #expect(game.printed == ["7\t10\ttrue\tfalse\tfalse\tlead", "true\tfalse"])
    #expect(game.artist.asked == ["shirt.png"])
}

@Test func whatRepeatsIsPlacedOnceForEachRow() throws {
    let game = try game("""
        function on_open()
          ui.set_rows("party", {
            "plain",
            { name = "zack", set = { title = "Zack", health = 3, shown = true } },
          })
          ui.set_property("party/plain", "title", "Plain")
        end
        function on_press(it)
          print(it.name, it.name:match("^party/(.-)/go$"))
          ui.set_rows("party", { { name = "zack", set = { health = 4 } } })
          print(ui.property("party/zack", "title"), ui.property("party/zack", "health"))
        end
        """)
    let session = try game.play()
    let view = try session.view
    #expect(view.property("title", of: "party/plain") == .text("Plain"))
    #expect(view.property("title", of: "party/zack") == .text("Zack"))

    // What a row leaves out stays as it was, and one that's gone can't be reached.
    try session.press("party/zack/go")
    #expect(game.printed == ["party/zack/go\tzack", "Zack\t4"])
    #expect(view.property("title", of: "party/plain") == nil)
    #expect(game.reported.isEmpty)
}

@Test func rowsCanHaveRowsThroughAProperty() throws {
    let game = try game("""
        function on_open()
          ui.set_property("board", "stops", { { name = "town", set = { title = "Town", picture = "shirt.png", enabled = false } } })
        end
        """)
    let session = try game.play()

    #expect(game.reported.isEmpty)
    guard case let .rows(rows) = try session.view.property("stops", of: "board") else {
        Issue.record("the board has no rows")
        return
    }
    #expect(rows.map(\.name) == ["town"])
    #expect(rows.first?.values["title"] == .text("Town"))
    #expect(rows.first?.values["enabled"] == .flag(false))
}

@Test(arguments: [
    (#"ui.set_property("leader", "titel", "x")"#, #"has no property "titel". It has title, picture, look, health, chosen, usable, shown and enabled"#),
    (#"ui.set_property("label", "title", "x")"#, "isn't an instance"),
    (#"ui.set_property("none", "title", "x")"#, "nothing named"),
    (#"ui.set_property("party", "title", "x")"#, "has no property"),
    (#"ui.set_property("leader", "title", true)"#, "needs text, not a boolean"),
    (#"ui.set_property("leader", "health", "x")"#, "needs a number"),
    (#"ui.set_property("leader", "health", 0/0)"#, "can't be set to"),
    (#"ui.set_property("leader", "shown", 1)"#, "needs true or false"),
    (#"ui.set_property("leader", "look", "none")"#, "isn't a style"),
    (#"ui.set_property("leader", "look", "parts/card.uix/private")"#, "isn't a style"),
    (#"ui.set_property("leader", "picture", "shirt.txt")"#, "couldn't load the picture"),
    (#"ui.set_property("leader", "picture", "../shirt.png")"#, "has to be a file in the game's folder"),
    (#"ui.property("leader", "picture")"#, "can be set, but not read"),
    (#"ui.set_text("leader/caption", "x")"#, #"is inside "leader""#),
    (#"ui.set_shown("leader/caption", false)"#, #"is inside "leader""#),
    (#"ui.set_property("board/list", "rows", {})"#, #"is inside "board""#),
    (#"ui.set_text("leader", "x")"#, "has no text"),
    (#"ui.set_rows("leader", {})"#, "isn't a list, a popup, or an instance that repeats"),
    (#"ui.set_rows("party", "x")"#, "needs a list of rows"),
    (#"ui.set_rows("party", { "a", "a" })"#, #"two rows named "a""#),
    (#"ui.set_rows("party", { "a/b" })"#, "can't have a /"),
    (#"ui.set_rows("party", { "" })"#, "needs a name"),
    (#"ui.set_rows("party", { { set = {} } })"#, "needs a name"),
    (#"ui.set_rows("party", { true })"#, "needs to be text or a table"),
    (#"ui.set_rows("party", { { name = "a", title = "x" } })"#, "go in set"),
    (#"ui.set_rows("party", { { name = "a", set = "x" } })"#, "needs to be a table of properties"),
    (#"ui.set_rows("party", { { name = "a", set = { "x" } } })"#, "needs properties' names"),
    (#"ui.set_rows("party", { { name = "a", set = { titel = "x" } } })"#, #"row 1 of "party" has no property "titel""#),
    (#"ui.set_window_area("party")"#, "has no place of its own"),
    (#"local all = {} for i = 1, 2000 do all[i] = "r" .. i end ui.set_rows("party", all)"#, "more than 10000 parts"),
])
func whatASceneCantTakeIsAMistakeThatSaysWhy(call: String, reason: String) throws {
    let game = try game("""
        ui.set_rows("party", { "kept" })
        function on_open() \(call) end
        """)
    let session = try game.play()

    #expect(game.reported.count == 1)
    #expect(game.reported.first?.contains(reason) == true, "\(game.reported)")
    // Nothing changes.
    guard case let .rows(rows) = try session.view.property("rows", of: "party") else {
        Issue.record("the party has no rows")
        return
    }
    #expect(rows.map(\.name) == ["kept"])
}

@Test func aSceneCantBeOpenedByItself() throws {
    let game = try game(#"function on_open() game.open("parts/card.uix") end"#)
    _ = try game.play()
    #expect(game.reported.count == 1)
    #expect(game.reported.first?.contains("is a <Scene>") == true)
}

@Test func whatASceneHasThatIsntKnownSaysWhichSceneItsIn() throws {
    let game = try TestGame("", others: [
        "start.uix": #"<UIScript version="1"><Shell width="400" height="300"/><Instance name="a" scene="a.uix" x="0" y="0"/></UIScript>"#,
        "a.uix": #"<UIScript version="1"><Scene width="10" height="10"/><Region name="r" x="0" y="0" width="1" height="1" sparkle="1"/></UIScript>"#,
    ])
    _ = try game.play()
    #expect(game.reported == ["start.uix: ignored a.uix: Region.sparkle (line 1)"])
}
