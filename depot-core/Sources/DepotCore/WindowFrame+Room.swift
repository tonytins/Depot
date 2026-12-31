import Hudini
import Raylib

extension WindowFrame {
    /// Where a view of `size` sits when the frame is just large enough for it, below any bar and beside any sidebar.
    ///
    /// The whole is as large as the far corner. How much Hudini puts above and beside a view is its own to say, so it's
    /// asked with room to spare. A shell's or a drawer's frame has to be shown by its manager first, since that's what
    /// makes it one.
    public func place(ofViewSized size: Vector2) -> Rectangle {
        let room = Rectangle(x: 0, y: 0, width: size.x + 10_000, height: size.y + 10_000)
        let inside = viewBounds(in: room)
        return Rectangle(x: inside.x, y: inside.y, width: size.x, height: size.y)
    }
}
