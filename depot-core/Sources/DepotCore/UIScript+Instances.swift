import Hudini

extension UIScript {
    /// Whether a name is of something inside an instance, such as `mail/icon`, or of a row of one that repeats, such as
    /// `saves/tuesday`. Hudini lists both among the document's own, and keeps any other name from having a `/`.
    public func isInside(_ name: String) -> Bool {
        owner(of: name) != nil
    }

    /// The instance in the document itself that something is inside or a row of, or `nil` for what's the document's own.
    public func owner(of name: String) -> String? {
        // A .uis file places nothing, and can name things as it likes.
        guard !instances.isEmpty || !repeaters.isEmpty, let slash = name.firstIndex(of: "/") else {
            return nil
        }
        return String(name[..<slash])
    }
}

extension UIScript.IgnoredAttribute {
    /// Where it is, as `Button.sparkle (line 3)`, after the scene's path when it's in one.
    public var place: String {
        "\(scene.map { "\($0): " } ?? "")\(element).\(attribute) (line \(line))"
    }
}
