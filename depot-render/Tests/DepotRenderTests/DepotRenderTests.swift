// These run without a window: reading requests and working out frame maps need none. Drawing is checked by running
// depot-render on a display.

import DepotCore
@testable import depot_render
import Foundation
import Hudini
import Raylib
import Testing

private let repository = URL(fileURLWithPath: #filePath)
    .deletingLastPathComponent()
    .appendingPathComponent("../../..")
    .standardizedFileURL

/// Hudini's example documents, in tests/Fixtures, which Depot.Interface's tests read too.
private let examples = repository.appendingPathComponent("tests/Fixtures")

/// Depot's own, in examples.
private let depotExamples = repository.appendingPathComponent("examples")

private func documents(in folder: URL) -> [URL] {
    let found = FileManager.default.enumerator(at: folder, includingPropertiesForKeys: nil)?
        .compactMap { $0 as? URL }
        .filter { ["uix", "uis"].contains($0.pathExtension) } ?? []
    return found.sorted { $0.path < $1.path }
}

/// The appearance in the document's own folder, which holds the styles and images it names. A `.uis` file has none.
private func appearance(beside url: URL) -> String? {
    url.pathExtension == "uix" ? url.deletingLastPathComponent().appendingPathComponent("appearance.xml").path : nil
}

private func frames(_ request: RenderRequest) throws -> FrameMap {
    let resolved = try request.resolve()
    let view = UIView(script: resolved.document.script, theme: resolved.look)
    resolved.show(in: view)
    return try FrameMap(Stage(document: resolved.document, view: view, theme: resolved.look))
}

private let button = #"<Button name="ok" x="10" y="20" width="80" height="24"/>"#

@Test func everyHudiniExampleHasAFrameMap() throws {
    let documents = documents(in: examples)
    #expect(documents.count >= 10, "expected Hudini's demo documents at \(examples.path)")
    for url in documents {
        let map = try frames(RenderRequest(path: url.path, appearance: appearance(beside: url), output: "unused.png"))
        #expect(map.width >= 1 && map.height >= 1, "\(url.lastPathComponent)")
        #expect(!map.elements.isEmpty, "\(url.lastPathComponent)")
        for element in map.elements {
            #expect(element.frame.width >= 0 && element.frame.height >= 0, "\(url.lastPathComponent): \(element.name)")
        }
    }
}

@Test func depotsExamplesLeaveNothingOut() throws {
    let documents = documents(in: depotExamples)
    #expect(!documents.isEmpty, "expected Depot's examples at \(depotExamples.path)")
    for url in documents {
        // A scene can be in a folder of the game, and has the game's appearance.
        let name = url.path.dropFirst(depotExamples.path.count + 1).prefix { $0 != "/" }
        let game = depotExamples.appendingPathComponent(String(name)).path
        let map = try frames(RenderRequest(path: url.path, game: game, appearance: game + "/appearance.xml", output: "unused.png"))
        #expect(!map.elements.isEmpty, "\(url.lastPathComponent)")
        #expect(map.ignoredAttributes.isEmpty, "\(url.lastPathComponent)")
    }
}

@Test func aWindowsControlsSitBelowItsTitleBar() throws {
    let document = #"<UIScript version="1"><Window width="200" height="100"/>\#(button)</UIScript>"#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))

    #expect(map.kind == .window)
    #expect(map.width == 200)
    #expect(map.height == 100 + Float(WindowFrame.titleHeight))
    #expect(map.content == FrameMap.Rect(x: 0, y: Float(WindowFrame.titleHeight), width: 200, height: 100))
    #expect(map.elements == [FrameMap.Element(
        name: "ok",
        element: "Button",
        frame: FrameMap.Rect(x: 10, y: 20 + Float(WindowFrame.titleHeight), width: 80, height: 24),
        hidden: false
    )])
}

@Test func aGridsControlsAreElementsInTheirCells() throws {
    let document = #"""
        <UIScript version="1"><Window width="200" height="100"/>
        <Grid name="tools" x="10" y="20" width="88" height="64" cellWidth="42" cellHeight="30" spacing="4">
        <Button name="road" text="Road"/><Button name="park" text="Park"/><Button name="doze" text="Doze"/>
        </Grid></UIScript>
        """#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))

    // Two columns of 42 with 4 between, from the grid's corner, so the third control starts the second row. The grid
    // comes before its controls, which are drawn over it.
    let top = 20 + Float(WindowFrame.titleHeight)
    #expect(map.elements == [
        FrameMap.Element(name: "tools", element: "Grid", frame: FrameMap.Rect(x: 10, y: top, width: 88, height: 64), hidden: false),
        FrameMap.Element(name: "road", element: "Button", frame: FrameMap.Rect(x: 10, y: top, width: 42, height: 30), hidden: false),
        FrameMap.Element(name: "park", element: "Button", frame: FrameMap.Rect(x: 56, y: top, width: 42, height: 30), hidden: false),
        FrameMap.Element(name: "doze", element: "Button", frame: FrameMap.Rect(x: 10, y: top + 34, width: 42, height: 30), hidden: false),
    ])
}

@Test func aGridsControlsHideWithItsTab() throws {
    let document = #"""
        <UIScript version="1"><Window width="200" height="100"/>
        <ToolbarItem name="aTab" title="A" tab="a"/><ToolbarItem name="bTab" title="B" tab="b"/>
        <Tab name="a"><Text name="inA" x="10" y="10" width="50" height="14"/></Tab>
        <Tab name="b"><Grid name="tools" x="10" y="10" width="88" height="30" cellWidth="42" cellHeight="30">
        <Button name="road" text="Road"/></Grid></Tab>
        </UIScript>
        """#
    let first = try frames(RenderRequest(document: document, output: "unused.png"))
    let second = try frames(RenderRequest(document: document, tab: "b", output: "unused.png"))

    #expect(first.elements.filter(\.hidden).map(\.name).sorted() == ["road", "tools"])
    #expect(second.elements.filter(\.hidden).map(\.name) == ["inA"])
}

@Test func aFrameMapNamesNoItems() throws {
    let document = #"<UIScript version="1"><Window width="200" height="100"/>\#(button)</UIScript>"#
    let json = try String(decoding: JSONEncoder().encode(frames(RenderRequest(document: document, output: "unused.png"))), as: UTF8.self)
    #expect(!json.contains("items"))
}

@Test func aPanelHasNoTitleBar() throws {
    let document = #"<UIScript version="1"><Panel width="300" height="40" edge="bottom"/>\#(button)</UIScript>"#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))

    #expect(map.kind == .panel)
    #expect(map.height == 40)
    #expect(map.elements.first?.frame == FrameMap.Rect(x: 10, y: 20, width: 80, height: 24))
}

@Test func elementsThatStartHiddenAreMarked() throws {
    // UIScript has no way to start hidden; a .uis file's alternate art does.
    let path = examples.appendingPathComponent("lemonadestand.uis").path
    let map = try frames(RenderRequest(path: path, output: "unused.png"))
    #expect(map.elements.contains { $0.name == "StandOpenArt" && $0.hidden })
    #expect(map.elements.contains { !$0.hidden })
}

@Test func attributesHudiniIgnoresAreListed() throws {
    let document = #"<UIScript version="1"><Window width="200" height="100"/><Button name="b" x="0" y="0" width="10" height="10" sparkle="yes"/></UIScript>"#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))
    #expect(map.ignoredAttributes == ["Button.sparkle (line 1)"])
}

@Test func aRequestNamesExactlyOneDocument() {
    #expect(throws: RenderError.invalidRequest("it names no document (document or path)")) {
        try RenderRequest(output: "out.png").resolve()
    }
    #expect(throws: RenderError.invalidRequest("it gives both a document and a path; give one")) {
        try RenderRequest(document: "<UIScript/>", path: "a.uix", output: "out.png").resolve()
    }
    #expect(throws: RenderError.invalidRequest("it doesn't say where to write the picture (output)")) {
        try RenderRequest(document: "<UIScript/>", output: "").resolve()
    }
}

@Test func anOversizedDocumentIsRefusedUnread() {
    let huge = String(repeating: " ", count: InterfaceDocument.maximumSize + 1)
    #expect(throws: DocumentError.self) {
        try RenderRequest(document: huge, output: "out.png").resolve()
    }
}

@Test func aDocumentHudiniRefusesSaysWhy() {
    #expect(throws: DocumentError.self) {
        try RenderRequest(document: "<NotUIScript/>", output: "out.png").resolve()
    }
}

@Test func sizesOutsideWhatCanBeDrawnAreRefused() throws {
    func draw(_ size: String) throws -> FrameMap {
        try frames(RenderRequest(document: #"<UIScript version="1"><Window \#(size)/></UIScript>"#, output: "unused.png"))
    }
    // Hudini refuses the first itself.
    #expect(throws: DocumentError.self) { try draw(#"width="0" height="100""#) }
    #expect(throws: RenderError.self) { try draw(#"width="9000" height="100""#) }
}

@Test func theFormatFollowsTheExtensionUnlessGiven() throws {
    let uis = examples.appendingPathComponent("debugbar.uis").path
    let read = try RenderRequest(path: uis, output: "out.png").resolve()
    #expect(!read.document.script.conversionNotes.isEmpty || !read.document.script.settings.isEmpty || !read.document.script.controls.isEmpty)

    // Read as UIScript, a .uis file isn't XML.
    #expect(throws: DocumentError.self) {
        try RenderRequest(path: uis, format: .uix, output: "out.png").resolve()
    }
}

@Test func titlesAndImagesDefaultToTheDocumentsFile() throws {
    let url = examples.appendingPathComponent("city/budget.uix")
    let path = url.path
    let look = appearance(beside: url)
    let read = try RenderRequest(path: path, appearance: look, output: "out.png").resolve()
    #expect(read.title == "budget")
    #expect(read.document.imageDirectory?.lastPathComponent == "city")

    let titled = try RenderRequest(path: path, title: "Budget", directory: "/tmp", appearance: look, output: "out.png").resolve()
    #expect(titled.title == "Budget")
    #expect(titled.document.imageDirectory?.path == "/tmp")
}

@Test func themesAreNamedAsOnTheCommandLine() throws {
    #expect(ThemeName(rawValue: "depot-light") == .depotLight)
    #expect(ThemeName.depotLight.theme.panel == InterfaceTheme.depotLight.panel)
    #expect(ThemeName(rawValue: "standard-light")?.theme.isDark == false)
    let read = try RenderRequest(document: #"<UIScript version="1"><Window width="10" height="10"/></UIScript>"#, output: "o.png").resolve()
    #expect(read.look.panel == DepotLooks.theme(.dark).panel)
}

@Test func badRequestLinesAreExplainedInWords() throws {
    func explain(_ json: String) -> String? {
        do {
            _ = try JSONDecoder().decode(RenderRequest.self, from: Data(json.utf8))
            return nil
        } catch let error as DecodingError {
            return RenderRequest.explain(error)
        } catch {
            return "\(error)"
        }
    }
    #expect(explain("not json") == "The request isn't a JSON object on one line.")
    #expect(explain(#"{"path":"a.uix"}"#) == "The request has no output.")
    #expect(explain(#"{"path":"a.uix","output":"o.png","theme":"pink"}"#)
        == "The request's theme isn't one depot-render knows; it takes standard, standard-light, depot, depot-light.")
}

// MARK: Appearances

private func temporaryFolder() throws -> URL {
    let folder = FileManager.default.temporaryDirectory.appendingPathComponent("depot-render-\(UUID())", isDirectory: true)
    try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    return folder
}

@Test func aDocumentReadsWithAnAppearanceAsAGameReadsIt() throws {
    let folder = try temporaryFolder()
    defer { try? FileManager.default.removeItem(at: folder) }
    let appearance = folder.appendingPathComponent("appearance.xml")
    try Data("""
        <Appearance version="1">
          <Image name="thumb" path="scroll/thumb.png"/>
          <ScrollBar width="12" thumb="thumb"/>
          <Style name="chatText" textColor="#FFF99D"/>
        </Appearance>
        """.utf8).write(to: appearance)
    let document = """
        <UIScript version="1"><Window width="200" height="100"/>
          <List name="history" x="0" y="0" width="200" height="100" style="chatText"/>
        </UIScript>
        """

    // Without the appearance, the shared style is a name Hudini can't find.
    #expect(throws: DocumentError.self) {
        try RenderRequest(document: document, output: "out.png").resolve()
    }
    let read = try RenderRequest(document: document, directory: "/tmp", appearance: appearance.path, output: "out.png").resolve()
    #expect(read.document.script.styles["chatText"] != nil)
    #expect(read.document.script.scrollBar?.width == 12)
    #expect(read.document.appearanceDirectory?.standardizedFileURL == folder.standardizedFileURL)
    #expect(read.document.imageDirectory?.path == "/tmp")
}

@Test func anAppearanceHudiniRefusesSaysWhy() throws {
    let folder = try temporaryFolder()
    defer { try? FileManager.default.removeItem(at: folder) }
    let appearance = folder.appendingPathComponent("appearance.xml")
    try Data("<Appearance version='1'><Button name='b'/></Appearance>".utf8).write(to: appearance)
    let request = RenderRequest(document: #"<UIScript version="1"><Window width="10" height="10"/></UIScript>"#,
                                appearance: appearance.path, output: "o.png")

    #expect(throws: DocumentError.unreadableAppearance(appearance.path, reason: UIScriptError.unexpectedAppearanceElement("Button", line: 1).localizedDescription)) {
        try request.resolve()
    }
    let missing = RenderRequest(document: #"<UIScript version="1"><Window width="10" height="10"/></UIScript>"#,
                                appearance: folder.appendingPathComponent("none.xml").path, output: "o.png")
    #expect(throws: DocumentError.self) {
        try missing.resolve()
    }
}

@Test func theAppearanceFieldDecodesFromARequestLine() throws {
    let line = #"{"document": "<UIScript/>", "appearance": "/games/x/appearance.xml", "output": "/tmp/o.png"}"#
    let request = try JSONDecoder().decode(RenderRequest.self, from: Data(line.utf8))
    #expect(request.appearance == "/games/x/appearance.xml")
}

// MARK: Tabs and a sidebar of panes

private let tabbedWindow = #"""
<UIScript version="1"><Window width="200" height="100"/>
<ToolbarItem name="aTab" title="A" tab="a"/><ToolbarItem name="bTab" title="B" tab="b"/>
<Sidebar name="side" width="120"/><Pane name="p" title="P"/><Pane name="q" title="Q"/>
<Tab name="a"><Text name="inA" x="10" y="10" width="50" height="14"/></Tab>
<Tab name="b"><Text name="inB" x="10" y="10" width="50" height="14"/></Tab>
<Button name="inQ" x="10" y="40" width="50" height="20" pane="q"/>
<Button name="always" x="10" y="70" width="50" height="20"/>
</UIScript>
"""#

@Test func aSidebarWidensTheWindowAndTheContentSitsBesideIt() throws {
    let map = try frames(RenderRequest(document: tabbedWindow, output: "unused.png"))
    let title = Float(WindowFrame.titleHeight)

    #expect(map.width == 320)
    #expect(map.sidebar == FrameMap.Rect(x: 0, y: title, width: 120, height: 100))
    #expect(map.content == FrameMap.Rect(x: 120, y: title, width: 200, height: 100))
    #expect(map.elements.first { $0.name == "always" }?.frame == FrameMap.Rect(x: 130, y: 70 + title, width: 50, height: 20))
}

@Test func theFirstTabAndPaneShowUnlessTheRequestSaysOtherwise() throws {
    func hidden(_ map: FrameMap) -> [String] {
        map.elements.filter(\.hidden).map(\.name).sorted()
    }

    let first = try frames(RenderRequest(document: tabbedWindow, output: "unused.png"))
    #expect(first.tab == "a")
    #expect(first.pane == "p")
    #expect(hidden(first) == ["inB", "inQ"])

    let chosen = try frames(RenderRequest(document: tabbedWindow, tab: "b", pane: "q", output: "unused.png"))
    #expect(chosen.tab == "b")
    #expect(chosen.pane == "q")
    #expect(hidden(chosen) == ["inA"])
}

@Test func aTabOrPaneTheDocumentHasntIsRefused() {
    #expect(throws: RenderError.invalidRequest("it shows the tab \"c\", which the document doesn't have")) {
        try RenderRequest(document: tabbedWindow, tab: "c", output: "unused.png").resolve()
    }
    #expect(throws: RenderError.invalidRequest("it shows the pane \"r\", which the document doesn't have")) {
        try RenderRequest(document: tabbedWindow, pane: "r", output: "unused.png").resolve()
    }
}

@Test func aWindowWithoutTabsOrASidebarMapsAsBefore() throws {
    let document = #"<UIScript version="1"><Window width="200" height="100"/>\#(button)</UIScript>"#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))

    #expect(map.sidebar == nil && map.tab == nil && map.pane == nil)
    // Absent fields stay out of the JSON, so a reader from before them sees the map it always did.
    let json = String(decoding: try JSONEncoder().encode(map), as: UTF8.self)
    #expect(!json.contains("sidebar") && !json.contains("\"tab\"") && !json.contains("\"pane\""))
}

@Test func theTabAndPaneFieldsDecodeFromARequestLine() throws {
    let line = #"{"document":"<UIScript/>","tab":"b","pane":"q","output":"o.png"}"#
    let request = try JSONDecoder().decode(RenderRequest.self, from: Data(line.utf8))
    #expect(request.tab == "b" && request.pane == "q")
}

// MARK: Pictures

@Test func aPictureKeepsWhatShowsThroughIt() throws {
    // White at 40%, as it looks on black and on white; then something solid, and nothing at all.
    for (black, white, expected) in [
        (Color(r: 102, g: 102, b: 102, a: 255), Color(r: 255, g: 255, b: 255, a: 255), Color(r: 255, g: 255, b: 255, a: 102)),
        (Color(r: 10, g: 20, b: 30, a: 255), Color(r: 10, g: 20, b: 30, a: 255), Color(r: 10, g: 20, b: 30, a: 255)),
        (Color(r: 0, g: 0, b: 0, a: 255), Color(r: 255, g: 255, b: 255, a: 255), Color(r: 0, g: 0, b: 0, a: 0)),
    ] {
        let onBlack = GenImageColor(2, 2, black), onWhite = GenImageColor(2, 2, white)
        defer {
            UnloadImage(onBlack)
            UnloadImage(onWhite)
        }
        try Renderer.clearBackground(of: onBlack, drawnOnWhite: onWhite)
        let pixel = GetImageColor(onBlack, 1, 1)
        #expect([pixel.r, pixel.g, pixel.b, pixel.a] == [expected.r, expected.g, expected.b, expected.a])
    }
}

// MARK: Drawers and shells

private let titleHeight = Float(WindowFrame.titleHeight)

@Test func aDrawersPictureHasRoomForItsHandleOnTheSideThatFacesTheGame() throws {
    func map(_ edge: String) throws -> FrameMap {
        let document = #"<UIScript version="1"><Drawer width="200" height="100" edge="\#(edge)"/>\#(button)</UIScript>"#
        return try frames(RenderRequest(document: document, output: "unused.png"))
    }
    let left = try map("left"), right = try map("right")
    let handle = left.width - 200

    #expect(left.kind == .drawer && right.kind == .drawer)
    #expect(handle > 0 && right.width == left.width)
    // A drawer without toolbar items has no bar.
    #expect(left.content == FrameMap.Rect(x: 0, y: 0, width: 200, height: 100))
    #expect(right.content == FrameMap.Rect(x: handle, y: 0, width: 200, height: 100))
    #expect(right.elements.first?.frame == FrameMap.Rect(x: handle + 10, y: 20, width: 80, height: 24))
}

@Test func aShellHasABarOnlyWithSomethingInItAndKeepsItsDesignedSize() throws {
    let bare = #"<UIScript version="1"><Shell width="300" height="200" modal="true"/>\#(button)</UIScript>"#
    let map = try frames(RenderRequest(document: bare, output: "unused.png"))
    #expect(map.kind == .shell)
    #expect(map.width == 300 && map.height == 200)
    #expect(map.elements.first?.frame == FrameMap.Rect(x: 10, y: 20, width: 80, height: 24))

    let full = tabbedWindow.replacingOccurrences(of: "<Window ", with: "<Shell ")
    let framed = try frames(RenderRequest(document: full, output: "unused.png"))
    #expect(framed.width == 320 && framed.height == 100 + titleHeight)
    #expect(framed.sidebar == FrameMap.Rect(x: 0, y: titleHeight, width: 120, height: 100))
    #expect(framed.content == FrameMap.Rect(x: 120, y: titleHeight, width: 200, height: 100))
}

// MARK: Stacks, boxes, forms, and scrolling pages

@Test func aStacksContentsAndItsBoxAreWhereHudiniLaysThemOut() throws {
    let document = #"""
        <UIScript version="1"><Window width="200" height="200"/>
        <Style name="card" backgroundColor="#202020"/>
        <Button name="over" x="0" y="0" width="10" height="10"/>
        <VStack name="column" x="20" y="10" width="100" spacing="6">
          <Checkbox name="first" height="20" text="A"/>
          <HStack name="row" spacing="4"><Button name="left" width="30" height="20"/><Popup name="right" height="20"/></HStack>
        </VStack>
        <Box name="card1" around="column" padding="5" style="card"/>
        </UIScript>
        """#
    let map = try frames(RenderRequest(document: document, output: "unused.png"))
    func frame(_ name: String) -> FrameMap.Rect? {
        map.elements.first { $0.name == name }?.frame
    }

    // Boxes are behind stacks, which are behind the controls, whatever the document's order.
    #expect(map.elements.map(\.element) == ["Box", "VStack", "HStack", "Button", "Checkbox", "Button", "Popup"])
    #expect(frame("column") == FrameMap.Rect(x: 20, y: titleHeight + 10, width: 100, height: 46))
    #expect(frame("card1") == FrameMap.Rect(x: 15, y: titleHeight + 5, width: 110, height: 56))
    #expect(frame("row") == FrameMap.Rect(x: 20, y: titleHeight + 36, width: 100, height: 20))
    #expect(frame("right") == FrameMap.Rect(x: 54, y: titleHeight + 36, width: 66, height: 20))
    #expect(map.elements.allSatisfy { !$0.hidden && $0.clip == nil })
}

@Test func whatsDeepInATabThatIsntShownIsHidden() throws {
    let document = #"""
        <UIScript version="1"><Window width="200" height="200"/>
        <ToolbarItem name="aTab" title="A" tab="a"/><ToolbarItem name="bTab" title="B" tab="b"/>
        <Tab name="a"><Text name="inA" x="10" y="10" width="50" height="14"/></Tab>
        <Tab name="b"><Form name="form"><Scroll name="page" x="0" y="0" width="100" height="100">
          <VStack name="column" x="0" y="0" width="80"><Visual name="art" height="10" image="i"/><Button name="ok" height="20"/></VStack>
          <Box name="card" around="column"/>
        </Scroll></Form></Tab>
        <VStack name="empty" x="0" y="0" width="80"/><Box name="aroundNothing" around="empty"/>
        <Image name="i" path="i.png"/>
        </UIScript>
        """#
    func hidden(_ tab: String) throws -> [String] {
        try frames(RenderRequest(document: document, tab: tab, output: "unused.png")).elements.filter(\.hidden).map(\.name).sorted()
    }
    #expect(try hidden("a") == ["aroundNothing", "art", "card", "column", "ok", "page"])
    #expect(try hidden("b") == ["aroundNothing", "inA"])
}

private let longPage = #"""
<UIScript version="1"><Window width="200" height="100"/>
<Scroll name="page" x="0" y="0" width="200" height="100">
<Button name="top" x="0" y="0" width="50" height="20"/>
<Button name="cut" x="0" y="90" width="50" height="20"/>
<Button name="end" x="0" y="300" width="50" height="20"/>
</Scroll>
<Button name="over" x="0" y="0" width="10" height="10"/>
</UIScript>
"""#

@Test func aPageCutsOffWhatRunsPastItAndIsInFrontOfWhatIsntOnIt() throws {
    let map = try frames(RenderRequest(document: longPage, output: "unused.png"))

    #expect(map.elements.map(\.name) == ["over", "page", "top", "cut", "end"])
    #expect(map.elements.first { $0.name == "top" }?.clip == nil)
    let cut = map.elements.first { $0.name == "cut" }
    #expect(cut?.frame.height == 20 && cut?.clip?.height == 10 && cut?.hidden == false)
    #expect(map.elements.first { $0.name == "end" }?.hidden == true)
    #expect(map.elements.first { $0.name == "page" }?.hidden == false)
}

@Test func revealingScrollsAPageAsFarAsItMustAndNoFurther() throws {
    func top(of name: String, revealing reveal: [String]) throws -> Float? {
        let map = try frames(RenderRequest(document: longPage, reveal: reveal, output: "unused.png"))
        return map.elements.first { $0.name == name }.flatMap { $0.hidden ? nil : $0.frame.y - titleHeight }
    }
    // The page ends where its content does.
    #expect(try top(of: "end", revealing: ["end"]) == 80)
    // What's in view already leaves the page where the last one put it.
    #expect(try top(of: "end", revealing: ["end", "end"]) == 80)
    #expect(try top(of: "end", revealing: ["end", "top"]) == nil)
    #expect(try top(of: "top", revealing: ["over"]) == 0)
    #expect(throws: RenderError.invalidRequest("it reveals \"none\", which the document doesn't have")) {
        try RenderRequest(document: longPage, reveal: ["none"], output: "unused.png").resolve()
    }
}

@Test func aPageGoesWhereItsAskedAndSaysWhereThatIs() throws {
    func page(_ scroll: [String: Float]?, revealing reveal: [String]? = nil) throws -> FrameMap.Element? {
        let map = try frames(RenderRequest(document: longPage, scroll: scroll, reveal: reveal, output: "unused.png"))
        let top = map.elements.first { $0.name == "top" }
        #expect(top?.scrolled == nil)
        // Finding how far it goes leaves it where it was.
        let page = map.elements.first { $0.name == "page" }
        #expect(top.map { titleHeight - $0.frame.y } == page?.scrolled)
        return page
    }
    // The page is 320 tall, in 100 of room.
    let atTop = try page(nil)
    #expect(atTop?.scrolled == 0 && atTop?.scrollable == 220)
    let along = try page(["page": 45])
    #expect(along?.scrolled == 45 && along?.scrollable == 220)
    #expect(try page(["page": 9000])?.scrolled == 220)
    #expect(try page(["page": -5])?.scrolled == 0)
    // What's revealed is scrolled to from there: "cut" runs from 90 to 110, which 45 already shows.
    #expect(try page(["page": 45], revealing: ["cut"])?.scrolled == 45)
    #expect(throws: RenderError.invalidRequest("it scrolls \"top\", which isn't a page in the document")) {
        try RenderRequest(document: longPage, scroll: ["top": 5], output: "unused.png").resolve()
    }
}

// MARK: Looks

// A theme's values, to compare two themes as Hudini's own tests do, since InterfaceTheme isn't Equatable.
private func values(_ theme: InterfaceTheme) -> [String] {
    let colors: [Color?] = [
        theme.accent, theme.inputBackground, theme.closeButton, theme.closeMark, theme.minimizeButton,
        theme.minimizeMark, theme.overlay, theme.error, theme.panel, theme.border, theme.text,
        theme.secondaryText, theme.titleBar, theme.titleBarBottom, theme.selectedItem, theme.menuHighlight,
        theme.menuHighlightedText, theme.menuShadow,
    ]
    return colors.map { color in color.map { "\($0.r),\($0.g),\($0.b),\($0.a)" } ?? "none" }
        + ["\(theme.textSizes)", "\(theme.cornerRadius)", "\(theme.fontSpacing)", "\(theme.isDark)"]
}

private extension RenderRequest.Resolved {
    /// The theme it's drawn in, without fonts, which need a window.
    var shownTheme: InterfaceTheme {
        document.theme(over: look, loadFont: { _ in nil })
    }
}

@Test func depotsLooksAreTheOnesHudiniCarried() {
    // Hudini carried these looks as .depot and .depotLight, and can drop them now Depot draws its own. Until then
    // they must agree; this test goes with them.
    #expect(values(ThemeName.depot.theme) == values(.depot))
    #expect(values(ThemeName.depotLight.theme) == values(.depotLight))
    #expect(values(ThemeName.standard.theme) == values(.standard))
}

@Test func anAppearancesThemesApplyOverTheLookForItsMode() throws {
    let folder = try temporaryFolder()
    defer { try? FileManager.default.removeItem(at: folder) }
    let appearance = folder.appendingPathComponent("appearance.xml")
    try Data("""
        <Appearance version="1">
          <Theme accent="#3584E4"/>
          <Theme mode="dark" panel="#200000"/>
          <Theme mode="light" panel="#F0FFF0"/>
        </Appearance>
        """.utf8).write(to: appearance)
    let document = #"<UIScript version="1"><Window width="200" height="100"/></UIScript>"#
    func drawn(_ look: ThemeName) throws -> InterfaceTheme {
        try RenderRequest(document: document, theme: look, appearance: appearance.path, output: "out.png")
            .resolve().shownTheme
    }

    // The theme for any look applies to each; each look takes the appearance's theme for its own mode.
    let dark = try drawn(.depot), light = try drawn(.depotLight), standard = try drawn(.standard)
    #expect([dark.accent, light.accent, standard.accent].allSatisfy { $0 == Color(r: 0x35, g: 0x84, b: 0xE4, a: 255) })
    #expect(dark.panel == Color(r: 0x20, g: 0, b: 0, a: 255))
    #expect(standard.panel == Color(r: 0x20, g: 0, b: 0, a: 255))
    #expect(light.panel == Color(r: 0xF0, g: 0xFF, b: 0xF0, a: 255))
    // Without an appearance, the look is drawn as it is.
    let plain = try RenderRequest(document: document, theme: .depotLight, output: "out.png").resolve()
    #expect(values(plain.shownTheme) == values(ThemeName.depotLight.theme))
}
