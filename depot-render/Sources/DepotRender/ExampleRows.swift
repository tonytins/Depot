import DepotCore
import Hudini

/// Rows for the instances that repeat. Only a game gives them real ones, so without these nothing would show where they go.
@MainActor
enum ExampleRows {
    /// The names of the rows each has.
    static let names = ["1", "2", "3"]
    // Rows can have rows of their own. Hudini refuses more parts than it can hold, but the rows are made before it's asked.
    private static let deepest = 3

    /// Gives every instance in `view` that repeats, and every one that can be given rows through a property, its rows, with
    /// what the scene says in each. One with no room for them has none.
    static func fill(_ view: UIView, of script: UIScript) {
        for repeater in script.repeaters where !script.isInside(repeater.name) {
            view.setRows(rows(with: repeater.properties, depth: 1), of: repeater.name)
        }
        for instance in script.instances where !script.isInside(instance.name) {
            for property in instance.properties where property.kind == .rows {
                view.setProperty(property.name, of: instance.name, to: .rows(rows(with: property.rowProperties, depth: 1)))
            }
        }
    }

    /// The names of the rows an instance that repeats has in `view`, as Hudini knows them, in order.
    static func names(of repeater: String, in view: UIView) -> [String] {
        guard case let .rows(rows) = view.property("rows", of: repeater) else {
            return []
        }
        return rows.map { "\(repeater)/\($0.name)" }
    }

    private static func rows(with properties: [UIScript.Property], depth: Int) -> [SceneRow] {
        let inner = depth < deepest ? properties.filter { $0.kind == .rows } : []
        return names.map { name in
            SceneRow(name: name, values: Dictionary(uniqueKeysWithValues: inner.map { property in
                (property.name, .rows(rows(with: property.rowProperties, depth: depth + 1)))
            }))
        }
    }
}
