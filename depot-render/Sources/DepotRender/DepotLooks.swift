import Foundation
import Hudini

/// Depot's two looks, `depot` and `depot-light`, as a Hudini appearance applied to Hudini's standard look: what both
/// share, then the dark look's own and the light look's own.
///
/// The look is Depot's, so it's kept here rather than in Hudini, which used to carry it as `InterfaceTheme.depot`
/// and `.depotLight`. Depot's window paints itself to match (`App.axaml`), so change the two together.
enum DepotLooks {
    /// The appearance's text, as a game would keep its own look in a file.
    static let text = """
        <Appearance version="1">
          <Theme minimizeButton="#F5B232" cornerRadius="6"/>
          <Theme mode="dark" inputBackground="#12151B" panel="#1A1E26" border="#42464E"
                 secondaryText="#8F939A" titleBar="#262B34"/>
          <Theme mode="light" accent="#B07A0E" inputBackground="#FFFFFF" overlay="#0000005A" error="#C01C28"
                 panel="#FAFAFB" border="#D2D2D4" text="#333338" secondaryText="#737376" titleBar="#FFFFFF"
                 selectedItem="#DADADC"/>
        </Appearance>
        """

    /// The appearance, read once. The text is fixed, and the tests read it, so a failure is a mistake in it.
    static let appearance: Appearance = {
        do {
            return try Appearance(data: Data(text.utf8))
        } catch {
            preconditionFailure("Depot's looks don't read as an appearance: \(error.localizedDescription)")
        }
    }()

    /// The look for `mode`: Hudini's standard look with the shared settings and the mode's own.
    static func theme(_ mode: Appearance.Theme.Mode) -> InterfaceTheme {
        // The looks name no fonts, so none are loaded.
        InterfaceTheme.standard.withAppearance(appearance, mode: mode, loadFont: { _ in nil })
    }
}
