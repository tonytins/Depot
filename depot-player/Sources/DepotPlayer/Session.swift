import DepotCore
import Foundation
import Hudini
import Nightwing
import Raylib

/// A game being played: what's showing, its scripts, and what it remembers. It needs no window, which ``Player`` has.
@MainActor
final class Session {
    /// What a script asked to happen once it's done.
    private enum Request {
        case open(Screen)
        case close(Screen)
        case quit
    }

    // Two documents that open each other as they open would never stop.
    private static let mostRequests = 100
    // The computer may have been asleep, and a game shouldn't have to catch up on all of it.
    private static let longestTick = 1.0

    let windows = WindowManager()
    /// Whether a script has quit the game.
    private(set) var isOver = false

    private let game: Game
    private let artist: any Artist
    private let script: GameScript
    /// `nil` when nothing's to be saved.
    private let memory: GameMemory?
    private let report: (String) -> Void
    private var screens: [URL: Screen] = [:]
    private var look: Look
    // What was open over each shell when another took its place, by the shell's file, from the back to the front.
    private var putAway: [String: [Screen]] = [:]
    // What the scripts have asked for in the function that's running, or `nil` when none is.
    private var requests: [Request]?
    private var remembered: LuaValue
    private var isUnsaved = false
    // The documents whose clocks have stopped, since a mistake made on every frame would be all anyone hears.
    private var stopped: Set<String> = []

    /// Shows the game's first document.
    ///
    /// - Parameters:
    ///   - folder: Where games' memories are kept, or `nil` to keep nothing.
    ///   - print: Takes each line a script prints.
    ///   - report: Takes each thing that goes wrong. The game goes on.
    init(
        _ opening: Opening, artist: any Artist, memoryIn folder: URL?,
        print: @escaping (String) -> Void, report: @escaping (String) -> Void
    ) throws {
        game = opening.game
        look = try Look(mode: opening.game.mode)
        self.artist = artist
        self.report = report
        var memory = folder.map { GameMemory(of: opening.game, in: $0) }
        var remembered = LuaValue.nil
        do throws(MemoryError) {
            remembered = try memory?.load() ?? .nil
        } catch {
            report(error.localizedDescription)
            memory = error.leavesFile ? nil : memory
        }
        self.memory = memory
        self.remembered = remembered
        let game = opening.game
        script = try GameScript(memory: remembered, onPrint: print) { name throws(ScriptMistake) in
            try Self.sharedScript(name, of: game)
        }
        try script.registerForAll("game.data") { (path: String) in try Self.data(path, of: game) }
        let start = screen(for: opening.document, at: opening.game.start.standardizedFileURL)
        perform([.open(start)])
    }

    /// The shell that's showing.
    var shell: Screen? {
        windows.shell.flatMap(screen(showing:))
    }

    /// The screen a frame belongs to.
    func screen(showing frame: WindowFrame) -> Screen? {
        screens.values.first { $0.frame === frame }
    }

    /// Tells a document's script what happened there, and does what it asks for.
    func handle(_ event: WindowFrame.Event, on screen: Screen) {
        switch event {
        case let .view(event):
            ScriptEvent(event).map { tell(screen, $0) }
        case .closeRequested:
            if close(screen) {
                tell(screen, .closed)
            }
        case .minimizeRequested:
            break
        }
    }

    /// Tells the scripts of what's showing how long it's been since they were last told.
    func tick(_ seconds: Double) {
        keepWindowsClear()
        let event = ScriptEvent.ticked(min(seconds, Self.longestTick))
        // In an order of their own, so a game plays the same way each time.
        // What opens meanwhile wasn't there for the time that's gone by.
        let told = screens.values.filter { isShowing($0) && !stopped.contains($0.file) }.sorted { $0.file < $1.file }
        for screen in told where !isOver && isShowing(screen) {
            guard let asked = asked(of: screen, event) else {
                stopped.insert(screen.file)
                continue
            }
            perform(asked)
        }
    }

    private func isShowing(_ screen: Screen) -> Bool {
        windows.shell === screen.frame || windows.drawer === screen.frame || (windows.isOpen(screen.frame) && !windows.isMinimized(screen.frame))
    }

    /// Saves what the game remembers, if it has changed since it was last saved.
    func save() {
        guard isUnsaved, let memory else {
            return
        }
        // One that fails is tried again when something changes, rather than on every frame.
        isUnsaved = false
        do {
            try memory.save(remembered)
        } catch {
            report("Couldn't save what the game remembers: \(error.localizedDescription)")
        }
    }

    // MARK: Scripts

    private func tell(_ screen: Screen, _ event: ScriptEvent) {
        perform(asked(of: screen, event) ?? [])
    }

    // What a script asks for when it's told of something, or `nil` from one that fails.
    private func asked(of screen: Screen, _ event: ScriptEvent) -> [Request]? {
        guard let id = screen.script else {
            return []
        }
        requests = []
        defer { requests = nil }
        do {
            try script.tell(id, event)
            try remember()
            return requests ?? []
        } catch {
            report(Self.explain(error, in: screen))
            return nil
        }
    }

    private func remember() throws {
        let memory = try script.memory
        if memory != remembered {
            remembered = memory
            isUnsaved = true
        }
    }

    // Opening something tells its script, which can ask for more.
    private func perform(_ asked: [Request]) {
        var waiting = asked
        var count = 0
        while !waiting.isEmpty, !isOver {
            count += 1
            guard count <= Self.mostRequests else {
                report("The game's scripts opened and closed more than \(Self.mostRequests) things at once, so the rest were left.")
                return
            }
            switch waiting.removeFirst() {
            case let .open(screen):
                if open(screen) {
                    stopped.remove(screen.file)
                    waiting += self.asked(of: screen, .opened) ?? []
                }
            case let .close(screen):
                close(screen)
            case .quit:
                isOver = true
            }
        }
    }

    // MARK: Documents

    /// A document's screen, made the first time it's asked for.
    private func screen(for document: InterfaceDocument, at url: URL) -> Screen {
        if let screen = screens[url] {
            return screen
        }
        let file = Self.path(of: url, in: game)
        let title = DocumentKind(of: document.script) == .shell ? game.name : url.deletingPathExtension().lastPathComponent
        let screen = Screen(file: file, document: document, title: title, look: look, artist: artist)
        screens[url] = screen
        document.script.ignoredAttributes.forEach { report("\(file): ignored \($0.element).\($0.attribute) (line \($0.line))") }
        screen.view.missingImages.forEach { report("\(file): couldn't load the image \"\($0)\"") }
        startScript(of: screen, at: url.deletingPathExtension().appendingPathExtension("lua"))
        return screen
    }

    // Runs the script beside a document, if there's one. A document whose script fails here still shows, with whatever
    // functions the script got as far as making.
    private func startScript(of screen: Screen, at url: URL) {
        guard FileManager.default.fileExists(atPath: url.path) else {
            return
        }
        let file = (screen.file as NSString).deletingPathExtension + ".lua"
        // It can be read while another script is opening it, and what that one can ask for isn't this one's to.
        let asking = requests
        requests = nil
        defer { requests = asking }
        do {
            let data = try InterfaceDocument.data(at: url)
            guard let source = String(data: data, encoding: .utf8) else {
                throw ScriptMistake("\(file) isn't UTF-8 text")
            }
            let id = try script.add()
            screen.script = id
            try giveFunctions(to: id, of: screen)
            try script.run(source, file: file, as: id)
            try remember()
        } catch {
            report(Self.explain(error, in: screen))
        }
    }

    private func giveFunctions(to id: GameScript.ID, of screen: Screen) throws {
        func add<each Argument: LuaConvertible>(
            _ name: String, _ function: @escaping @MainActor (Session, Screen, repeat each Argument) throws -> LuaValue
        ) throws {
            try script.register(name, for: id) { [weak self, weak screen] (argument: repeat each Argument) in
                guard let self, let screen else {
                    return .nil
                }
                return try function(self, screen, repeat each argument)
            }
        }
        try add("ui.set_text") { (_, screen, name: String, text: String) in try screen.setText(name, text); return .nil }
        try add("ui.text") { (_, screen, name: String) in try .string(screen.text(name)) }
        try add("ui.set_value") { (_, screen, name: String, value: LuaValue) in try screen.setValue(name, value); return .nil }
        try add("ui.value") { (_, screen, name: String) in try screen.value(name) }
        try add("ui.set_shown") { (_, screen, name: String, isShown: Bool) in try screen.setShown(name, isShown); return .nil }
        try add("ui.set_enabled") { (_, screen, name: String, isOn: Bool) in try screen.setEnabled(name, isOn); return .nil }
        try add("ui.set_image") { (session, screen, name: String, path: String?) in
            try screen.setImage(name, path.map(session.picture))
            return .nil
        }
        try add("ui.set_rows") { (_, screen, name: String, rows: LuaValue) in try screen.setRows(name, rows); return .nil }
        try add("ui.set_window_area") { (session, screen, name: String?) in
            try screen.setWindowArea(name)
            session.keepWindowsClear()
            return .nil
        }
        try add("game.set_look") { (session, _, mode: String, appearance: String?) in
            try session.setLook(mode, appearance)
            return .nil
        }
        try add("game.open") { (session, _, path: String, title: String?) in
            let opened = try session.document(path)
            try session.ask(.open(opened))
            title.map { opened.frame.title = $0 }
            return .nil
        }
        // A document's script has a `game` of its own, which hides the one every script has.
        try add("game.data") { (session, _, path: String) in try Self.data(path, of: session.game) }
        try add("game.close") { (session, screen) in
            guard screen.kind != .shell else {
                throw ScriptMistake("a shell can't be closed. Open another in its place, or quit")
            }
            try session.ask(.close(screen))
            return .nil
        }
        try add("game.quit") { (session, _) in try session.ask(.quit); return .nil }
    }

    private func ask(_ request: Request) throws {
        guard requests != nil else {
            throw ScriptMistake("a script can only do this in a function the game calls, such as on_open")
        }
        requests?.append(request)
    }

    private func picture(_ path: String) throws -> Texture2D {
        guard let picture = try artist.picture(at: file(path)) else {
            throw ScriptMistake("couldn't load the picture \"\(path)\"")
        }
        return picture
    }

    private func document(_ path: String) throws -> Screen {
        let url = try file(path)
        if let screen = screens[url] {
            return screen
        }
        let document: InterfaceDocument
        do {
            document = try game.document(at: url)
        } catch {
            throw ScriptMistake("\"\(path)\" can't be opened. \(error.localizedDescription)")
        }
        guard DocumentKind(of: document.script) != .panel else {
            throw ScriptMistake("\"\(path)\" is a <Panel>, which a game can't open")
        }
        return screen(for: document, at: url)
    }

    private func file(_ path: String) throws(ScriptMistake) -> URL {
        try Self.file(path, of: game)
    }

    private static func file(_ path: String, of game: Game) throws(ScriptMistake) -> URL {
        do {
            return try game.file(path).standardizedFileURL
        } catch {
            throw ScriptMistake(error.localizedDescription)
        }
    }

    // What's named is a script, so it's found with or without ".lua".
    private static func sharedScript(_ name: String, of game: Game) throws(ScriptMistake) -> GameScript.Shared {
        let url = try file(name.hasSuffix(".lua") ? name : name + ".lua", of: game)
        guard let source = String(data: try read(url), encoding: .utf8) else {
            throw ScriptMistake("\"\(name)\" isn't UTF-8 text")
        }
        return GameScript.Shared(file: path(of: url, in: game), source: source)
    }

    private static func data(_ path: String, of game: Game) throws(ScriptMistake) -> LuaValue {
        do {
            return try GameData.value(of: read(file(path, of: game)))
        } catch let problem as GameData.Problem {
            throw ScriptMistake("\"\(path)\" can't be used. \(problem.reason)")
        } catch {
            throw error as? ScriptMistake ?? ScriptMistake(error.localizedDescription)
        }
    }

    private static func read(_ url: URL) throws(ScriptMistake) -> Data {
        do {
            return try InterfaceDocument.data(at: url)
        } catch {
            throw ScriptMistake(error.localizedDescription)
        }
    }

    private static func path(of url: URL, in game: Game) -> String {
        String(url.path.dropFirst(game.folder.standardizedFileURL.path.count)).trimmingCharacters(in: ["/"])
    }

    /// Shows a document, and says whether it wasn't showing.
    private func open(_ screen: Screen) -> Bool {
        let handler: WindowManager.Handler = { [weak self, weak screen] event in
            if let self, let screen {
                handle(event, on: screen)
            }
        }
        switch screen.kind {
        case .shell:
            guard windows.shell !== screen.frame else {
                return false
            }
            return show(screen, handler: handler)
        case .drawer:
            guard windows.drawer !== screen.frame else {
                return false
            }
            return windows.openDrawer(screen.frame, handler: handler)
        case .window:
            let wasShowing = isShowing(screen)
            // One put away with another shell is over this one from now on.
            putAway = putAway.mapValues { $0.filter { $0 !== screen } }
            windows.open(screen.frame, handler: handler)
            windows.bringToFront(screen.frame)
            return !wasShowing
        case .panel:
            return false
        }
    }

    // A shell is a place of its own, such as another computer's screen, so what was open over the last one is put away
    // with it, and is as it was when that one is back.
    private func show(_ shell: Screen, handler: @escaping WindowManager.Handler) -> Bool {
        if let last = self.shell {
            var away = windows.windows.compactMap(screen(showing:)).filter(isShowing)
            away.forEach { windows.minimize($0.frame) }
            if let drawer = windows.drawer, let open = screen(showing: drawer) {
                windows.closeDrawer()
                away.append(open)
            }
            putAway[last.file] = away
        }
        guard windows.showShell(shell.frame, handler: handler) else {
            return false
        }
        keepWindowsClear()
        putAway.removeValue(forKey: shell.file)?.forEach { _ = open($0) }
        return true
    }

    // Keeps windows off a shell's own bars, which can move as the game's window changes size.
    private func keepWindowsClear() {
        var area: Rectangle?
        if let shell, let name = shell.windowArea {
            // Its corner is the same however large the screen is.
            let inside = shell.frame.place(ofViewSized: shell.view.windowSize)
            area = shell.view.bounds(named: name, at: Vector2(x: inside.x, y: inside.y))
        }
        guard windows.workArea != area else {
            return
        }
        // Hudini keeps only enough of a title bar in reach to drag a window back by, so one that was in view
        // would be left hanging when the game's window shrinks.
        let old = windows.workArea
        let lost = windows.windows.filter { window in
            windows.bounds(of: window).map { Self.isLost($0, from: old, to: area) } ?? false
        }
        windows.workArea = area
        lost.forEach { windows.center($0) }
    }

    /// Whether a window that was wholly inside one area isn't inside the next. One that already hung past an edge
    /// isn't lost, since someone may have left it there.
    static func isLost(_ window: Rectangle, from old: Rectangle?, to new: Rectangle?) -> Bool {
        func isInside(_ area: Rectangle?) -> Bool {
            guard let area else {
                return true
            }
            return window.x >= area.x && window.y >= area.y
                && window.x + window.width <= area.x + area.width && window.y + window.height <= area.y + area.height
        }
        return isInside(old) && !isInside(new)
    }

    private func setLook(_ mode: String, _ path: String?) throws {
        guard let mode = Appearance.Theme.Mode(rawValue: mode) else {
            throw ScriptMistake("a look is \"light\" or \"dark\", not \"\(mode)\"")
        }
        let appearance = try path.map(file)
        guard mode != look.mode || appearance != look.appearance else {
            return
        }
        do {
            look = try Look(mode: mode, appearance: appearance)
        } catch {
            throw ScriptMistake(error.localizedDescription)
        }
        screens.values.forEach { $0.show(in: look, artist: artist) }
    }

    @discardableResult
    private func close(_ screen: Screen) -> Bool {
        if screen.kind == .drawer {
            return windows.drawer === screen.frame && windows.closeDrawer()
        }
        return windows.close(screen.frame)
    }

    // Lua's own messages start with the file and line. The rest are said of the document whose script it was.
    private static func explain(_ error: any Error, in screen: Screen) -> String {
        let file = (screen.file as NSString).deletingPathExtension + ".lua"
        let reason = error is LocalizedError ? error.localizedDescription : "\(error)"
        if reason.isEmpty {
            return "\(file): it took too long, and was stopped"
        }
        return reason.contains(".lua:") ? reason : "\(file): \(reason)"
    }
}
