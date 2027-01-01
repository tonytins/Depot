import DepotCore
import Hudini
import Nightwing
import Raylib

/// Loads a picture a script names, by its path from the game's folder.
typealias PictureLoader = @MainActor (String) throws(ScriptMistake) -> Texture2D

/// What scripts do to the scenes a document places: set what each scene says can be, and give rows to what repeats.
extension Screen {
    /// Gives a property of an instance, or of a row of one that repeats, a value.
    func setProperty(
        _ name: String, of instance: String, _ value: LuaValue, picture: PictureLoader
    ) throws(ScriptMistake) {
        let property = try property(named: name, of: instance)
        // The rows of what repeats are its own, which ui.set_rows gives by its name alone.
        let isItsOwn = property.kind == .rows && document.script.repeaters.contains { $0.name == instance }
        let place = isItsOwn ? "\"\(instance)\"" : "\"\(name)\" of \"\(instance)\""
        let value = try self.value(value, for: property, place: place, picture: picture)
        guard view.setProperty(name, of: instance, to: value) else {
            // The value suits it, so there wasn't room for its rows.
            throw ScriptMistake("\(file) would have more than \(UIScript.Instance.maximumParts) parts with all of the rows of \"\(instance)\"")
        }
    }

    /// What a property is now, with what the player typed, chose, or moved.
    func property(_ name: String, of instance: String) throws(ScriptMistake) -> LuaValue {
        let property = try property(named: name, of: instance)
        switch view.property(name, of: instance) {
        case let .text(text)?: return .string(text)
        case let .number(number)?: return LuaValue(number: number)
        case let .flag(isOn)?: return .boolean(isOn)
        case nil where property.kind != .image: return .nil
        case .picture?, .rows?, nil:
            throw ScriptMistake("\"\(name)\" of \"\(instance)\" can be set, but not read")
        }
    }

    private func property(named name: String, of instance: String) throws(ScriptMistake) -> Setting {
        try check(instance)
        guard let properties = settings(of: instance) else {
            throw ScriptMistake("\"\(instance)\" isn't an instance, so it has no properties")
        }
        return try Self.find(name, in: properties, of: "\"\(instance)\"")
    }

    /// What can be set of an instance, of one that repeats, or of a row of one, or `nil` for anything else.
    private func settings(of name: String) -> [Setting]? {
        if let repeater = document.script.repeaters.first(where: { $0.name == name }) {
            return [Setting(.rows, rowProperties: repeater.properties.map(Setting.init) + Setting.everyones)] + Setting.everyones
        }
        guard isInstance(name) else {
            return nil
        }
        let own = document.script.instance(named: name)?.properties
            ?? document.script.repeaters.first { $0.name == document.script.owner(of: name) }?.properties ?? []
        return own.map(Setting.init) + Setting.everyones
    }

    private static func find(_ name: String, in properties: [Setting], of owner: String) throws(ScriptMistake) -> Setting {
        guard let property = properties.first(where: { $0.name == name }) else {
            let names = properties.map(\.name)
            throw ScriptMistake("\(owner) has no property \"\(name)\". It has \(names.dropLast().joined(separator: ", ")) and \(names.last ?? "")")
        }
        return property
    }

    /// Checks a value before Hudini has it, which only says whether it took one.
    private func value(
        _ value: LuaValue, for property: Setting, place: String, picture: PictureLoader
    ) throws(ScriptMistake) -> PropertyValue {
        func needs(_ what: String) -> ScriptMistake {
            ScriptMistake("\(place) needs \(what), not a \(value.typeName)")
        }
        switch property.kind {
        case .text:
            guard let text = value.text else { throw needs("text") }
            return .text(text)
        case .style:
            guard let style = value.text else { throw needs("the name of a style") }
            // What's in a scene has its own, which Hudini keeps under names with a /.
            guard document.script.styles[style] != nil, !style.contains("/") else {
                throw ScriptMistake("\(place) is set to \"\(style)\", which isn't a style in \(file) or its appearance")
            }
            return .text(style)
        case .image:
            if value == .nil { return .picture(nil) }
            guard case let .string(path) = value else { throw needs("a picture's file") }
            return .picture(try picture(path))
        case .value:
            switch value {
            case let .integer(number): return .number(Float(number))
            case let .number(number) where number.isFinite: return .number(Float(number))
            case let .number(number): throw ScriptMistake("\(place) can't be set to \(number)")
            default: throw needs("a number")
            }
        case .shown, .enabled, .selected:
            guard case let .boolean(isOn) = value else { throw needs("true or false") }
            return .flag(isOn)
        case .rows:
            return .rows(try rows(value, with: property.rowProperties, place: place, picture: picture))
        }
    }

    private func rows(
        _ value: LuaValue, with properties: [Setting], place: String, picture: PictureLoader
    ) throws(ScriptMistake) -> [SceneRow] {
        guard let rows = value.list else {
            throw ScriptMistake("\(place) needs a list of rows, not a \(value.typeName)")
        }
        var made: [SceneRow] = []
        var names: Set<String> = []
        for (index, row) in rows.enumerated() {
            let next = try self.row(row, with: properties, place: "row \(index + 1) of \(place)", picture: picture)
            guard names.insert(next.name).inserted else {
                throw ScriptMistake("\(place) has two rows named \"\(next.name)\"")
            }
            made.append(next)
        }
        return made
    }

    private func row(
        _ row: LuaValue, with properties: [Setting], place: String, picture: PictureLoader
    ) throws(ScriptMistake) -> SceneRow {
        var name = row.text
        var values: [LuaValue.Key: LuaValue] = [:]
        if case let .table(parts) = row {
            if let other = parts.keys.filter({ $0 != "name" && $0 != "set" }).min() {
                throw ScriptMistake("\(place) has \(other), which a row doesn't take. Its properties go in set = { … }")
            }
            name = parts["name"]?.text
            switch parts["set"] {
            case nil: break
            case let .table(set)?: values = set
            case let other?: throw ScriptMistake("set in \(place) needs to be a table of properties, not a \(other.typeName)")
            }
        } else if name == nil {
            throw ScriptMistake("\(place) needs to be text or a table, not a \(row.typeName)")
        }
        guard let name, !name.isEmpty else {
            throw ScriptMistake("\(place) needs a name")
        }
        guard !name.contains("/") else {
            throw ScriptMistake("\(place) is named \"\(name)\", and a name can't have a /")
        }
        var made: [String: PropertyValue] = [:]
        // In an order of their own, so the same mistake is always the one that's said.
        for key in values.keys.sorted() {
            guard case let .string(property) = key else {
                throw ScriptMistake("set in \(place) needs properties' names, not \(key)")
            }
            let found = try Self.find(property, in: properties, of: place)
            made[property] = try self.value(values[key] ?? .nil, for: found, place: "\"\(property)\" in \(place)", picture: picture)
        }
        return SceneRow(name: name, values: made)
    }
}

extension Screen {
    /// A property that can be set: what a scene declares, or what every instance has.
    struct Setting: Sendable {
        let name: String
        let kind: UIScript.Property.Kind
        var rowProperties: [Setting] = []

        init(_ property: UIScript.Property) {
            name = property.name
            kind = property.kind
            rowProperties = property.rowProperties.map(Setting.init) + (kind == .rows ? Self.everyones : [])
        }

        init(_ kind: UIScript.Property.Kind, rowProperties: [Setting] = []) {
            (name, self.kind, self.rowProperties) = (kind.rawValue, kind, rowProperties)
        }

        /// What every instance and every row has without its scene saying so.
        static let everyones = [Setting(.shown), Setting(.enabled)]
    }
}
