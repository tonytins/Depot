import DepotCore
import Hudini
import Raylib

/// Plays a game in a window.
///
/// raylib has one window per process, so make one player, on the main thread, and `close()` it when done.
@MainActor
public final class Player {
    private let windows = WindowManager()
    private let assets: Assets
    private let background: Color
    private var isOpen = true

    /// The pictures the first document names that couldn't be loaded. Hudini outlines where they go in red.
    public let missingImages: [String]

    /// Opens the game's window and shows its first document.
    ///
    /// - Throws: ``PlayerError/noDisplay``.
    public init(_ opening: Opening) throws {
        // raylib's log goes to standard output unless it's quiet.
        SetTraceLogLevel(.warning)
        SetConfigFlags([.vsyncHint, .windowResizable, .msaa4xHint])
        InitWindow(Int(opening.size.x), Int(opening.size.y), opening.game.name)
        guard IsWindowReady() else {
            throw PlayerError.noDisplay
        }
        SetWindowMinSize(Int(opening.minimumSize.x), Int(opening.minimumSize.y))
        SetTargetFPS(60)
        // Escape is the game's, such as to close a drawer.
        SetExitKey(.null)

        assets = Assets()
        let (view, theme) = assets.view(of: opening.document, over: opening.game.look)
        background = theme.page
        missingImages = view.missingImages
        windows.showShell(WindowFrame(view: view, title: opening.game.name))
    }

    /// Plays until the window is closed.
    public func run() {
        while isOpen, !WindowShouldClose() {
            windows.update()
            BeginDrawing()
            ClearBackground(background)
            windows.draw()
            windows.drawTooltip()
            EndDrawing()
        }
    }

    /// Closes the window. The player plays nothing after.
    public func close() {
        guard isOpen else {
            return
        }
        assets.unload()
        CloseWindow()
        isOpen = false
    }
}
