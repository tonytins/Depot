import DepotCore
@testable import depot_render
import Foundation
import Hudini
import Testing

// What the frame map says of scenes: each instance as one thing, and nothing of what's inside it.

private let icon = """
    <UIScript version="1"><Scene width="40" height="30"/>
    <Property name="title" sets="caption.text"/>
    <Box name="back" x="0" y="0" width="40" height="30"/>
    <Visual name="art" x="0" y="0" width="40" height="10"/>
    <Button name="icon" x="0" y="0" width="40" height="20"/><Text name="caption" x="0" y="20" width="40" height="10" sparkle="1"/>
    </UIScript>
    """

private func scene(_ contents: String) -> String {
    #"<UIScript version="1"><Scene width="40" height="30"/>\#(contents)</UIScript>"#
}

/// Maps a document in a folder with these scenes, `icon.uix` among them.
private func map(
    _ document: String, _ scenes: [String: String] = [:], scroll: [String: Float]? = nil, reveal: [String]? = nil,
    change: (UIView) -> Void = { _ in }
) throws -> FrameMap {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-render-\(UUID())", isDirectory: true)
    try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    for (name, text) in scenes.merging(["icon.uix": icon], uniquingKeysWith: { mine, _ in mine }) {
        try Data(text.utf8).write(to: folder.appendingPathComponent(name))
    }
    let request = RenderRequest(document: document, directory: folder.path, scroll: scroll, reveal: reveal, output: "unused.png")
    let resolved = try request.resolve()
    let view = UIView(script: resolved.document.script, theme: resolved.look)
    resolved.show(in: view)
    change(view)
    return try FrameMap(Stage(document: resolved.document, view: view, theme: resolved.look))
}

private func shell(_ contents: String) -> String {
    #"<UIScript version="1"><Shell width="300" height="200"/>\#(contents)</UIScript>"#
}

private extension FrameMap {
    subscript(_ name: String) -> Element? { elements.first { $0.name == name } }
}

private typealias Rect = FrameMap.Rect

@Test func aSceneIsDrawnAtItsSizeWithNothingAroundIt() throws {
    let map = try map(icon)
    #expect(map.kind == .scene)
    #expect((map.width, map.height) == (40, 30))
    #expect(map.content == Rect(x: 0, y: 0, width: 40, height: 30))
    #expect(map.elements.map(\.name) == ["back", "art", "icon", "caption"])
}

@Test func anInstanceIsOneThingInItsPlaceAmongTheControls() throws {
    let map = try map(shell(#"""
        <Button name="under" x="0" y="0" width="10" height="10"/>
        <Instance name="mail" scene="icon.uix" x="5" y="6"/>
        <Image name="pic" path="p.png"/><Instance name="pic" scene="art.uix" x="60" y="0" width="50"/>
        <Text name="over" x="0" y="0" width="10" height="10"/><Style name="over"/>
        <Visual name="behind" x="0" y="0" width="9" height="9"/>
        """#), ["art.uix": scene(#"<Visual name="art" x="0" y="0" width="9" height="9"/>"#)])

    // One with no controls in it is in its place too.
    #expect(map.elements.map(\.name) == ["behind", "under", "mail", "pic", "over"])
    #expect(map["mail"] == FrameMap.Element(name: "mail", element: "Instance", frame: Rect(x: 5, y: 6, width: 40, height: 30), hidden: false))
    #expect(map["pic"]?.frame == Rect(x: 60, y: 0, width: 50, height: 30))
    #expect(map.ignoredAttributes == ["icon.uix: Text.sparkle (line 5)"])
}

@Test func anInstancesPageIsItsOwnBusiness() throws {
    let map = try map(shell(#"<Instance name="a" scene="page.uix" x="0" y="0"/>"#), [
        "page.uix": scene(#"<Scroll name="page" x="0" y="0" width="40" height="30"><Button name="b" x="0" y="0" width="9" height="9"/></Scroll>"#),
    ])
    #expect(map.elements.map(\.name) == ["a"])
    for (scroll, reveal) in [(["a/page": Float(3)], nil), (nil, ["a/b"])] as [([String: Float]?, [String]?)] {
        #expect(throws: RenderError.self) {
            try DepotRenderTests.map(shell(#"<Instance name="a" scene="page.uix" x="0" y="0"/>"#), [
                "page.uix": scene(#"<Scroll name="page" x="0" y="0" width="40" height="30"><Button name="b" x="0" y="0" width="9" height="9"/></Scroll>"#),
            ], scroll: scroll, reveal: reveal)
        }
    }
}

@Test func whatRepeatsShowsThreeRowsAsOneThing() throws {
    let map = try map(shell(#"""
        <VStack name="list" x="10" y="0" width="100" spacing="5">
        <Instance name="saves" scene="icon.uix" repeats="true"/><Button name="new" height="20"/></VStack>
        """#))

    #expect(map.elements.map(\.name) == ["list", "saves", "new"])
    let saves = try #require(map["saves"])
    #expect(saves.frame == Rect(x: 10, y: 0, width: 100, height: 100))
    #expect(saves.rows == [0, 35, 70].map { Rect(x: 10, y: $0, width: 100, height: 30) })
    #expect(!saves.hidden)
    #expect(map["new"]?.frame.y == 105)
}

@Test func aGridShowsTheRowsItHasCellsFor() throws {
    func saves(height: Int) throws -> FrameMap.Element? {
        try map(shell(#"""
            <Grid name="grid" x="0" y="0" width="90" height="\#(height)" cellWidth="40" cellHeight="30" spacing="10">
            <Button name="first"/><Instance name="saves" scene="icon.uix" repeats="true"/></Grid>
            """#))["saves"]
    }
    // Two across: the button, then the rows.
    #expect(try saves(height: 70)?.rows == [Rect(x: 50, y: 0, width: 40, height: 30), Rect(x: 0, y: 40, width: 40, height: 30), Rect(x: 50, y: 40, width: 40, height: 30)])
    #expect(try saves(height: 70)?.frame == Rect(x: 0, y: 0, width: 90, height: 70))
    #expect(try saves(height: 30)?.rows == [Rect(x: 50, y: 0, width: 40, height: 30)])
}

@Test func whatRepeatsIsCutOffAndScrolledToWithItsPage() throws {
    let page = shell(#"""
        <Scroll name="page" x="0" y="0" width="100" height="50"><Region name="top" x="0" y="0" width="5" height="60"/>
        <VStack name="list" x="0" y="60" width="90" spacing="0"><Instance name="saves" scene="icon.uix" repeats="true"/></VStack>
        <Instance name="last" scene="icon.uix" x="0" y="200"/></Scroll>
        """#)
    let atTop = try map(page)
    #expect(atTop.elements.map(\.name) == ["page", "list", "top", "saves", "last"])
    #expect(atTop["saves"]?.hidden == true && atTop["saves"]?.rows == [])
    #expect(atTop["last"]?.hidden == true)

    let along = try map(page, scroll: ["page": 30])
    #expect(along["saves"]?.rows == [Rect(x: 0, y: 30, width: 90, height: 20)])
    #expect(along["saves"]?.hidden == false)
    #expect(try map(page, reveal: ["saves"])["saves"]?.hidden == false)
    #expect(try map(page, reveal: ["last"])["last"]?.hidden == false)
}

@Test func whatsInSomethingHiddenIsHiddenWithIt() throws {
    let document = shell(#"""
        <ToolbarItem name="aTab" title="A" tab="a"/><ToolbarItem name="bTab" title="B" tab="b"/>
        <Tab name="a"/><Tab name="b"><Instance name="inB" scene="icon.uix" x="0" y="0"/>
        <VStack name="list" x="0" y="0" width="90"><Instance name="rows" scene="icon.uix" repeats="true"/></VStack></Tab>
        <Instance name="set" scene="icon.uix" x="0" y="0"><Set property="shown" value="false"/></Instance>
        <HStack name="row" x="0" y="0" width="90"><Instance name="setRows" scene="icon.uix" repeats="true"><Set property="shown" value="false"/></Instance></HStack>
        """#)
    let hidden = try map(document).elements.filter(\.hidden).map(\.name).sorted()
    #expect(hidden == ["inB", "list", "rows", "set", "setRows"])
}

@Test func rowsWithinRowsShowTooAsFarAsIsWorthwhile() throws {
    let nesting = { (inner: String) in
        scene(#"<Property name="inner" sets="list.rows"/><VStack name="column" x="0" y="0" width="40"><Instance name="list" scene="\#(inner)" repeats="true"/></VStack>"#)
    }
    var scenes = ["s0.uix": nesting("icon.uix")]
    for depth in 1...10 {
        scenes["s\(depth).uix"] = nesting("s\(depth - 1).uix")
    }
    var found: PropertyValue?
    _ = try map(shell(#"<Instance name="board" scene="s10.uix" x="0" y="0"/>"#), scenes) { found = $0.property("inner", of: "board") }
    guard case let .rows(rows) = found, case let .rows(inner) = rows.first?.values["inner"] else {
        Issue.record("the board has no rows within rows")
        return
    }
    #expect(rows.map(\.name) == ["1", "2", "3"] && inner.map(\.name) == ["1", "2", "3"])
}

@Test func aScenesFolderIsTheDocumentsUnlessItsInAGame() throws {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-render-\(UUID())", isDirectory: true)
    let menus = folder.appendingPathComponent("menus")
    try FileManager.default.createDirectory(at: menus, withIntermediateDirectories: true)
    defer { try? FileManager.default.removeItem(at: folder) }
    try Data(icon.utf8).write(to: folder.appendingPathComponent("icon.uix"))
    let document = shell(#"<Instance name="a" scene="../icon.uix" x="0" y="0"/>"#)
    let saved = menus.appendingPathComponent("main.uix")
    try Data(document.utf8).write(to: saved)

    #expect(throws: DocumentError.self) { try RenderRequest(document: document, directory: menus.path, output: "o.png").resolve() }
    #expect(throws: DocumentError.self) { try RenderRequest(document: document, output: "o.png").resolve() }
    #expect(throws: DocumentError.self) { try RenderRequest(path: saved.path, output: "o.png").resolve() }
    for request in [
        RenderRequest(document: document, directory: menus.path, game: folder.path, output: "o.png"),
        RenderRequest(path: saved.path, game: folder.path, output: "o.png"),
        // The scenes are from the document, wherever its pictures are.
        RenderRequest(path: saved.path, directory: "/", game: folder.path, output: "o.png"),
    ] {
        #expect(try request.resolve().document.script.instances.count == 1)
    }
}
