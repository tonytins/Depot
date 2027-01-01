import Hudini
import Nightwing

/// Something a script is told of, by a function of its own.
struct ScriptEvent: Equatable {
    /// The function's name.
    let function: String
    /// The one table it's given.
    let details: LuaValue

    /// The document is showing.
    static let opened = ScriptEvent(function: "on_open", details: .table([:]))
    /// The player closed it.
    static let closed = ScriptEvent(function: "on_close", details: .table([:]))

    /// Some time has gone by, in seconds.
    static func ticked(_ seconds: Double) -> ScriptEvent {
        ScriptEvent(function: "on_tick", details: ["seconds": .number(seconds)])
    }

    private init(function: String, details: LuaValue) {
        self.function = function
        self.details = details
    }

    /// What a view reported, or `nil` for what scripts aren't told of.
    init?(_ event: UIView.Event) {
        switch event {
        case let .pressed(control):
            self.init(function: "on_press", details: ["name": .string(control)])
        case let .toggled(control, isOn):
            self.init(function: "on_change", details: ["name": .string(control), "value": .boolean(isOn)])
        case let .changed(control, value):
            self.init(function: "on_change", details: ["name": .string(control), "value": LuaValue(number: value)])
        case let .selected(control, index, item):
            // Lists count from 1 in Lua.
            let value = item.map(LuaValue.string) ?? .integer(index + 1)
            self.init(function: "on_change", details: ["name": .string(control), "value": value])
        case let .submitted(control, text):
            self.init(function: "on_submit", details: ["name": .string(control), "text": .string(text)])
        case let .submittedForm(form, texts):
            let fields = Dictionary(uniqueKeysWithValues: texts.map { (LuaValue.Key.string($0), LuaValue.string($1)) })
            self.init(function: "on_submit", details: ["name": .string(form), "texts": .table(fields)])
        case .committed:
            // The slider has already said what it changed to.
            return nil
        }
    }
}

extension LuaValue {
    /// A control's number, as a whole one when it is, so a script prints `5` rather than `5.0`.
    init(number value: Float) {
        self = Int(exactly: value).map(LuaValue.integer) ?? .number(Double(value))
    }
}
