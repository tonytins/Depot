import DepotCore
import Foundation
import Hudini
import Raylib

/// A game's first document, checked, and how large a window it needs.
///
/// Making one opens no window, so a game that can't start says why before anything shows.
@MainActor
public struct Opening {
    public let game: Game
    public let document: InterfaceDocument
    /// The window's size, with room for the shell's bar and sidebar around the size it was designed at.
    public let size: Vector2
    /// The smallest the window can be made.
    public let minimumSize: Vector2

    /// - Throws: ``DocumentError``, or ``PlayerError/startIsntAShell(_:)``.
    public init(_ game: Game) throws {
        self.game = game
        document = try game.document(at: game.start)
        // Anything else needs a screen under it, which is what a shell is.
        guard DocumentKind(of: document.script) == .shell else {
            throw PlayerError.startIsntAShell(game.start.lastPathComponent)
        }
        // Only its place is asked for, so it's made without pictures or fonts, which need a window.
        let view = UIView(script: document.script, theme: game.look)
        let designed = view.windowSize
        let frame = WindowFrame(view: view)
        WindowManager().showShell(frame)
        let place = frame.place(ofViewSized: designed)
        size = Vector2(x: place.x + place.width, y: place.y + place.height)
        let least = document.script.window.minSize
        minimumSize = Vector2(
            x: place.x + (least?.width ?? designed.x),
            y: place.y + (least?.height ?? designed.y)
        )
    }
}

/// Why a game couldn't be played.
public enum PlayerError: Error, LocalizedError, Equatable {
    /// The game starts with a window, panel, or drawer.
    case startIsntAShell(String)
    /// raylib couldn't open its window, usually because there's no display.
    case noDisplay

    public var errorDescription: String? {
        switch self {
        case let .startIsntAShell(file):
            "The game starts with \(file), which isn't a <Shell>. A game's first document has to take the whole screen."
        case .noDisplay:
            "Couldn't open a window to play in."
        }
    }
}
