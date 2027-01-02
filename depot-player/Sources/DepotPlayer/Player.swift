import DepotCore
import Foundation
import Hudini
import Raylib

/// Plays a game in a window.
///
/// raylib has one window per process, so make one player, on the main thread, and `close()` it when done.
@MainActor
final class Player {
    // How often what the game remembers is saved while it's changing, in seconds. A slider changes it on every frame.
    private static let saveInterval = 1.0

    private let assets: Assets
    private let session: Session
    private var isOpen = true

    /// Opens the game's window and shows its first document.
    ///
    /// - Parameters:
    ///   - folder: Where what games remember is kept, or `nil` to keep nothing.
    ///   - print: Takes each line a script prints.
    ///   - report: Takes each thing that goes wrong as it's played, such as a script that fails. The game goes on.
    /// - Throws: ``PlayerError/noDisplay``.
    init(
        _ opening: Opening, memoryIn folder: URL?,
        print: @escaping (String) -> Void, report: @escaping (String) -> Void
    ) throws {
        // raylib's log goes to standard output unless it's quiet.
        SetTraceLogLevel(.warning)
        SetConfigFlags([.vsyncHint, .windowResizable, .msaa4xHint])
        InitWindow(Int(opening.size.x), Int(opening.size.y), opening.game.name)
        guard IsWindowReady() else {
            throw PlayerError.noDisplay
        }
        SetWindowMinSize(Int(opening.minimumSize.x), Int(opening.minimumSize.y))
        #if !os(macOS)
        // A Mac's windows have none: the app does.
        if let icon = opening.game.icon, !Self.setWindowIcon(icon, from: opening.game.files) {
            report("\(icon.lastPathComponent) isn't a picture that can be read, so the window has no icon")
        }
        #endif
        SetTargetFPS(60)
        // Escape is the game's, such as to close a drawer.
        SetExitKey(.null)

        assets = Assets(from: opening.game.files)
        do {
            session = try Session(opening, artist: assets, memoryIn: folder, print: print, report: report)
        } catch {
            assets.unload()
            CloseWindow()
            throw error
        }
    }

    #if !os(macOS)
    // As large as desktops show one. X11 takes it whole, so a larger one is only slower.
    private static let iconSize = 256

    private static func setWindowIcon(_ url: URL, from files: GameFiles) -> Bool {
        guard let data = try? files.data(at: url) else {
            return false
        }
        var image = LoadImageFromMemory(".png", [UInt8](data), data.count)
        guard IsImageValid(image) else {
            return false
        }
        defer { UnloadImage(image) }
        // The only kind GLFW takes.
        ImageFormat(&image, .uncompressedR8g8b8a8)
        let (width, height) = (Int(image.width), Int(image.height))
        let largest = max(width, height)
        if largest > iconSize {
            ImageResize(&image, max(1, width * iconSize / largest), max(1, height * iconSize / largest))
        }
        SetWindowIcon(image)
        return true
    }
    #endif

    /// Plays until the window is closed, or the game quits.
    ///
    /// - Parameter shouldStop: Asked on every frame, for ending the game from outside. What it remembers is saved.
    func run(until shouldStop: () -> Bool = { false }) {
        var lastSave = GetTime()
        while isOpen, !session.isOver, !WindowShouldClose(), !shouldStop() {
            session.windows.update()
            session.tick(Double(GetFrameTime()))
            if GetTime() - lastSave >= Self.saveInterval {
                session.save()
                lastSave = GetTime()
            }
            BeginDrawing()
            ClearBackground(session.shell?.frame.theme.page ?? .black)
            session.windows.draw()
            session.windows.drawTooltip()
            EndDrawing()
        }
        session.save()
    }

    /// Closes the window. The player plays nothing after.
    func close() {
        guard isOpen else {
            return
        }
        assets.unload()
        CloseWindow()
        isOpen = false
    }
}
