import DepotCore
import Foundation
import Hudini
import Raylib

/// A game's first document, checked, and how large a window it needs.
///
/// Making one opens no window, so a game that can't start says why before anything shows.
@MainActor
struct Opening {
    let game: Game
    let document: InterfaceDocument
    /// The window's size, with room for the shell's bar and sidebar around the size it was designed at.
    let size: Vector2
    /// The smallest the window can be made.
    let minimumSize: Vector2

    /// - Throws: ``DocumentError``, or ``GameError/startIsntAShell(_:)``.
    init(_ game: Game) throws {
        self.game = game
        document = try game.startDocument()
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
enum PlayerError: Error, LocalizedError, Equatable {
    /// raylib couldn't open its window, usually because there's no display.
    case noDisplay

    var errorDescription: String? {
        switch self {
        case .noDisplay:
            "Couldn't open a window to play in."
        }
    }
}
