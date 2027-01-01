import DepotCore
import Foundation
import Hudini
import Nightwing
import Raylib

/// Makes what a game's documents are shown with. ``Assets`` does it in a window.
@MainActor
protocol Artist {
    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme)
    func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme
    func picture(at url: URL) -> Texture2D?
}

extension Assets: Artist {}

/// One of a game's documents, made once and kept, so it's as the player left it when it's opened again.
///
/// Its functions are what a script can do to it. Each names a part of the document, and refuses a name it doesn't have,
/// since Hudini would do nothing and the script's author would be left to wonder.
@MainActor
final class Screen {
    /// Its file, from the game's folder, such as `menus/pause.uix`.
    let file: String
    let kind: DocumentKind
    let view: UIView
    let frame: WindowFrame
    /// What windows over it are kept inside, by name, for a shell that says.
    private(set) var windowArea: String?
    /// Its script, for one that has it.
    var script: GameScript.ID?

    let document: InterfaceDocument
    private let names: Set<String>

    init(file: String, document: InterfaceDocument, title: String, look: Look, artist: any Artist) {
        self.file = file
        self.document = document
        let script = document.script
        kind = DocumentKind(of: script)
        view = artist.view(of: document, over: look.base).view
        frame = WindowFrame(view: view, title: title)
        frame.theme = artist.theme(of: document, in: look)
        names = Set(
            script.controls.map(\.name) + script.visuals.map(\.name) + script.boxes.map(\.name)
                + script.stacks.map(\.name) + script.scrolls.map(\.name) + script.forms.map(\.name)
                + script.tabs.map(\.name) + (script.sidebar?.panes ?? []).map(\.name)
                + script.toolbarItems.map(\.name) + [script.titleField?.name].compactMap(\.self)
        ).filter { !script.isInside($0) }
    }

    /// Shows it in another look. What's typed, picked, and scrolled stays.
    func show(in look: Look, artist: any Artist) {
        frame.theme = artist.theme(of: document, in: look)
    }

    // MARK: What scripts can do

    /// Keeps windows inside something on a shell, such as what its bars leave, or with `nil`, anywhere.
    func setWindowArea(_ name: String?) throws(ScriptMistake) {
        guard kind == .shell else {
            throw ScriptMistake("only a shell has windows over it")
        }
        if let name {
            try check(name)
            guard view.bounds(named: name, at: Vector2(x: 0, y: 0)) != nil else {
                throw ScriptMistake("\"\(name)\" has no place of its own on the screen")
            }
        }
        windowArea = name
    }

    /// Fills a list or popup, where what was picked stays picked if it's still there, or places an instance that repeats once
    /// for each row.
    func setRows(_ name: String, _ rows: LuaValue, picture: PictureLoader) throws(ScriptMistake) {
        try check(name)
        if document.script.repeaters.contains(where: { $0.name == name }) {
            return try setProperty("rows", of: name, rows, picture: picture)
        }
        guard let rows = rows.list else {
            throw ScriptMistake("\"\(name)\" needs a list of rows, not a \(rows.typeName)")
        }
        if let list = view.list(named: name) {
            var items: [String] = []
            for (place, row) in rows.enumerated() {
                guard let text = row.text else {
                    throw ScriptMistake("row \(place + 1) of \"\(name)\" needs to be text, not a \(row.typeName)")
                }
                items.append(text)
            }
            guard items != list.items else {
                return
            }
            let picked = list.selectedIndex
            let was = picked.map { list.items[$0] }
            list.items = items
            // Where it was first, since two rows can say the same.
            list.selectedIndex = picked.flatMap { items.indices.contains($0) && items[$0] == was ? $0 : nil }
                ?? was.flatMap(items.firstIndex)
            return
        }
        guard view.rows(named: name) != nil else {
            throw ScriptMistake("\"\(name)\" isn't a list, a popup, or an instance that repeats, so it has no rows")
        }
        var made: [PopupRow] = []
        for (place, row) in rows.enumerated() {
            let next = try popupRow(row, place: "row \(place + 1) of \"\(name)\"")
            guard !made.contains(where: { $0.name == next.name }) else {
                throw ScriptMistake("\"\(name)\" has two rows named \"\(next.name)\"")
            }
            made.append(next)
        }
        view.setRows(made, named: name)
        if let picked = view.picked(named: name), !made.contains(where: { $0.name == picked }) {
            view.setPicked(nil, named: name)
        }
    }

    private func popupRow(_ row: LuaValue, place: String) throws(ScriptMistake) -> PopupRow {
        if let text = row.text {
            return PopupRow(name: text, title: text)
        }
        guard case let .table(parts) = row else {
            throw ScriptMistake("\(place) needs to be text or a table, not a \(row.typeName)")
        }
        let known: Set<LuaValue.Key> = ["name", "title", "detail", "figure", "style", "disabled"]
        if let other = parts.keys.filter({ !known.contains($0) }).min() {
            throw ScriptMistake("\(place) has \(other), which a row doesn't take")
        }
        guard let name = row["name"].text else {
            throw ScriptMistake("\(place) needs a name")
        }
        return PopupRow(
            name: name, title: row["title"].text ?? name, detail: row["detail"].text, figure: row["figure"].text,
            figureStyle: row["style"].text, isDisabled: row["disabled"] == true
        )
    }

    func setText(_ name: String, _ text: String) throws(ScriptMistake) {
        try check(name)
        guard hasText(name) else {
            throw ScriptMistake("\"\(name)\" has no text to set")
        }
        view.setText(text, named: name)
    }

    func text(_ name: String) throws(ScriptMistake) -> String {
        try check(name)
        guard let text = view.text(named: name) else {
            throw ScriptMistake("\"\(name)\" has no text")
        }
        return text
    }

    /// Shows a picture in a visual or button, or with `nil`, what the document says.
    func setImage(_ name: String, _ texture: Texture2D?) throws(ScriptMistake) {
        try check(name)
        guard document.script.visual(named: name) != nil || type(of: name) == .button else {
            throw ScriptMistake("\"\(name)\" isn't a visual or a button, so it has no picture")
        }
        view.setImage(texture, named: name)
    }

    func setShown(_ name: String, _ isShown: Bool) throws(ScriptMistake) {
        try check(name)
        guard toolbarItem(name) == nil, name != document.script.titleField?.name else {
            throw ScriptMistake("\"\(name)\" is in the title bar, and can't be hidden")
        }
        view.setHidden(!isShown, named: name)
    }

    func setEnabled(_ name: String, _ isEnabled: Bool) throws(ScriptMistake) {
        try check(name)
        let canBe: [UIScript.ControlType] = [.button, .checkbox, .popup, .slider]
        guard type(of: name).map(canBe.contains) == true || toolbarItem(name) != nil || isInstance(name)
            || name == document.script.titleField?.name else {
            throw ScriptMistake("\"\(name)\" can't be turned off. Hide it instead")
        }
        view.setDisabled(!isEnabled, named: name)
    }

    /// Sets a slider's or progress bar's number, or whether a checkbox, button, toolbar item, or pane is on. A tab is shown
    /// by its toolbar item.
    func setValue(_ name: String, _ value: LuaValue) throws(ScriptMistake) {
        try check(name)
        switch (type(of: name), value) {
        case (.popup, .nil):
            view.setPicked(nil, named: name)
        case (.popup, _):
            guard let row = value.text, view.rows(named: name)?.contains(where: { $0.name == row }) == true else {
                throw ScriptMistake("\"\(name)\" has no row named \(value)")
            }
            view.setPicked(row, named: name)
        case (.list, _):
            try pick(value, in: name)
        case let (.slider, .integer(number)), let (.progressBar, .integer(number)):
            view.setValue(Float(number), named: name)
        case let (.slider, .number(number)), let (.progressBar, .number(number)):
            guard number.isFinite else {
                throw ScriptMistake("\"\(name)\" can't be set to \(number)")
            }
            view.setValue(Float(number), named: name)
        case (.slider, _), (.progressBar, _):
            throw ScriptMistake("\"\(name)\" needs a number, not a \(value.typeName)")
        case _ where canBeOn(name):
            guard case let .boolean(isOn) = value else {
                throw ScriptMistake("\"\(name)\" needs true or false, not a \(value.typeName)")
            }
            view.setSelected(isOn, named: name)
        default:
            throw ScriptMistake("\"\(name)\" has no value to set")
        }
    }

    func value(_ name: String) throws(ScriptMistake) -> LuaValue {
        try check(name)
        if let number = view.value(named: name) {
            return LuaValue(number: number)
        }
        if type(of: name) == .popup {
            return view.picked(named: name).map(LuaValue.string) ?? .nil
        }
        if let list = view.list(named: name) {
            return list.selectedIndex.map { .integer($0 + 1) } ?? .nil
        }
        guard canBeOn(name) else {
            throw ScriptMistake("\"\(name)\" has no value")
        }
        return .boolean(view.isSelected(named: name))
    }

    // Lists count from 1 in Lua.
    private func pick(_ row: LuaValue, in name: String) throws(ScriptMistake) {
        guard let list = view.list(named: name), list.isSelectable else {
            throw ScriptMistake("\"\(name)\" isn't selectable, so nothing in it can be picked")
        }
        switch row {
        case .nil:
            list.selectedIndex = nil
        case let .integer(number) where list.items.indices.contains(number - 1):
            list.selectedIndex = number - 1
        default:
            throw ScriptMistake("\"\(name)\" has no row \(row)")
        }
    }

    func check(_ name: String) throws(ScriptMistake) {
        guard !names.contains(name), !isInstance(name) else {
            return
        }
        // Hudini changes some of these anyway. A scene is private so that it can be rearranged without breaking a script.
        if let owner = document.script.owner(of: name), isInstance(owner) {
            throw ScriptMistake("\"\(name)\" is inside \"\(owner)\", or a row it doesn't have. What's in a scene is set with ui.set_property")
        }
        throw ScriptMistake("\(file) has nothing named \"\(name)\"")
    }

    /// Whether it's an instance, one that repeats, or a row of one.
    func isInstance(_ name: String) -> Bool {
        // Hudini gives every one of them this, and nothing else.
        view.property("shown", of: name) != nil
    }

    private func type(of name: String) -> UIScript.ControlType? {
        document.script.control(named: name)?.type
    }

    private func toolbarItem(_ name: String) -> UIScript.ToolbarItem? {
        document.script.toolbarItems.first { $0.name == name }
    }

    private func hasText(_ name: String) -> Bool {
        let types: [UIScript.ControlType] = [.text, .formattedText, .button, .checkbox, .textField, .textArea]
        return type(of: name).map(types.contains) == true || name == document.script.titleField?.name
    }

    private func canBeOn(_ name: String) -> Bool {
        type(of: name) == .checkbox || type(of: name) == .button || toolbarItem(name) != nil
            || document.script.sidebar?.panes.contains { $0.name == name } == true
    }
}

extension LuaValue {
    /// Its values in order, for a list, or `nil` for anything else. An empty table is an empty list.
    var list: [LuaValue]? {
        guard case let .table(entries) = self else {
            return nil
        }
        let values = (0..<entries.count).compactMap { entries[.integer($0 + 1)] }
        return values.count == entries.count ? values : nil
    }

    /// Text, or a number as text, which Lua takes for it too.
    var text: String? {
        switch self {
        case let .string(text): text
        case .integer, .number: description
        default: nil
        }
    }
}

/// Something a script asked for that can't be done, which it's told as an error on the line that asked.
struct ScriptMistake: Error, Equatable, CustomStringConvertible {
    let description: String

    init(_ description: String) {
        self.description = description
    }
}
