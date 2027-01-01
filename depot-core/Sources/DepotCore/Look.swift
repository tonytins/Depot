import Foundation
import Hudini

/// How a game looks, apart from what its documents say: light or dark, and maybe an appearance over the game's own.
///
/// A second appearance can set as little as an accent, since the game's own is still under it.
public struct Look: Sendable {
    public let mode: Appearance.Theme.Mode
    /// The appearance over the game's own.
    public let appearance: URL?
    let themes: Appearance?

    /// - Throws: ``DocumentError/unreadableAppearance(_:reason:)``.
    public init(mode: Appearance.Theme.Mode, appearance: URL? = nil) throws(DocumentError) {
        (self.mode, self.appearance) = (mode, appearance)
        do {
            themes = try appearance.map { try Appearance(contentsOf: $0) }
        } catch {
            throw .unreadableAppearance(appearance?.path ?? "", reason: error.localizedDescription)
        }
    }

    /// Hudini's standard look, which everything goes over.
    public var base: InterfaceTheme {
        mode == .dark ? .standard : .standardLight
    }
}
