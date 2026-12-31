import DepotCore
import Foundation
import Hudini
import Nightwing
import Raylib

/// Makes what a game's documents are shown with. ``Assets`` does it in a window.
@MainActor
protocol Artist {
    func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme)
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
    let theme: InterfaceTheme
    /// Its script, for one that has it.
    var script: GameScript.ID?

    private let document: InterfaceDocument
    private let names: Set<String>

    init(file: String, document: InterfaceDocument, title: String, look: InterfaceTheme, artist: any Artist) {
        self.file = file
        self.document = document
        let script = document.script
        kind = DocumentKind(of: script)
        (view, theme) = artist.view(of: document, over: look)
        frame = WindowFrame(view: view, title: title)
        names = Set(
            script.controls.map(\.name) + script.visuals.map(\.name) + script.boxes.map(\.name)
                + script.stacks.map(\.name) + script.scrolls.map(\.name) + script.forms.map(\.name)
                + script.tabs.map(\.name) + (script.sidebar?.panes ?? []).map(\.name)
                + script.toolbarItems.map(\.name) + [script.titleField?.name].compactMap(\.self)
        )
    }

    // MARK: What scripts can do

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
        guard type(of: name).map(canBe.contains) == true || toolbarItem(name) != nil || name == document.script.titleField?.name else {
            throw ScriptMistake("\"\(name)\" can't be turned off. Hide it instead")
        }
        view.setDisabled(!isEnabled, named: name)
    }

    /// Sets a slider's or progress bar's number, or whether a checkbox, button, toolbar item, or pane is on. A tab is shown
    /// by its toolbar item.
    func setValue(_ name: String, _ value: LuaValue) throws(ScriptMistake) {
        try check(name)
        switch (type(of: name), value) {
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
        guard canBeOn(name) else {
            throw ScriptMistake("\"\(name)\" has no value")
        }
        return .boolean(view.isSelected(named: name))
    }

    private func check(_ name: String) throws(ScriptMistake) {
        guard names.contains(name) else {
            throw ScriptMistake("\(file) has nothing named \"\(name)\"")
        }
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

/// Something a script asked for that can't be done, which it's told as an error on the line that asked.
struct ScriptMistake: Error, Equatable, CustomStringConvertible {
    let description: String

    init(_ description: String) {
        self.description = description
    }
}
