import Hudini
import Raylib

/// A document set up the way a game shows it, in a picture just large enough for it: a window in its frame, a panel on
/// its own, a drawer against its edge with its handle, or a shell over the whole picture.
///
/// The frame map and the renderer share one, so what's reported can't drift from what's drawn. Making one needs no
/// window; drawing it does.
@MainActor
struct Stage {
    let script: UIScript
    let view: UIView
    let kind: FrameMap.Kind
    /// The picture's size.
    let size: Vector2
    /// The area the view is drawn in, which leaves out any title bar, top bar, sidebar, and handle.
    let content: Rectangle

    private let theme: InterfaceTheme
    private let frame: WindowFrame
    // Only a manager can show a frame as a drawer or a shell.
    private let manager = WindowManager()

    /// Sets the stage for `view`, made from `script` and drawn in `theme`, at the size it has now.
    init(script: UIScript, view: UIView, theme: InterfaceTheme, title: String = "") {
        self.script = script
        self.view = view
        self.theme = theme
        kind = FrameMap.Kind(of: script)
        frame = WindowFrame(view: view, title: title)
        manager.drawerSlideTime = 0
        let designed = view.windowSize
        switch kind {
        case .window:
            break
        case .panel:
            size = designed
            content = Rectangle(x: 0, y: 0, width: designed.x, height: designed.y)
            return
        case .drawer:
            manager.openDrawer(frame)
        case .shell:
            manager.showShell(frame)
        }
        // Being shown lays a view out for the screen, and this is about the size it's designed at.
        view.setWindowSize(designed)

        // How much Hudini puts above and beside a view is its own to say, so it's asked with room to spare.
        let room = Rectangle(x: 0, y: 0, width: designed.x + 10_000, height: designed.y + 10_000)
        let inside = frame.viewBounds(in: room)
        let width = inside.x + designed.x
        let height = inside.y + designed.y
        var corner = Vector2(x: inside.x, y: inside.y)
        var handleWidth: Float = 0
        if kind == .drawer {
            let bounds = Rectangle(x: 0, y: 0, width: width, height: height)
            handleWidth = frame.snapshot(in: bounds).controls.first { $0.kind == .closeButton }?.bounds.width ?? 0
            corner.x += script.drawer?.edge == .right ? handleWidth : 0
        }
        size = Vector2(x: width + handleWidth, y: height)
        content = Rectangle(x: corner.x, y: corner.y, width: designed.x, height: designed.y)
    }

    /// Draws it into the render texture being drawn to, which is `size`.
    func draw() throws {
        let bounds = Rectangle(x: 0, y: 0, width: size.x, height: size.y)
        switch kind {
        case .window:
            frame.draw(in: bounds)
        case .panel:
            // Without a style, the game draws a panel's background; this is the plain one Hudini's demos use.
            if script.panelStyle == nil {
                DrawRectangleRec(bounds, theme.panel)
            }
            view.draw(at: Vector2(x: 0, y: 0))
        case .drawer:
            manager.workArea = bounds
            manager.openDrawer(frame)
            manager.drawDrawer()
        case .shell:
            // A shell is as large as the screen, which is the hidden window.
            SetWindowSize(Int(size.x), Int(size.y))
            guard GetScreenWidth() == Int(size.x), GetScreenHeight() == Int(size.y) else {
                throw RenderError.drawingFailed("the hidden window couldn't be made \(Int(size.x)) by \(Int(size.y))")
            }
            manager.showShell(frame)
            manager.drawShell()
        }
    }
}

extension FrameMap.Kind {
    /// What a document describes, by its root element.
    init(of script: UIScript) {
        self = if script.drawer != nil {
            .drawer
        } else if script.shell != nil {
            .shell
        } else if script.panelEdge != nil {
            .panel
        } else {
            .window
        }
    }
}
