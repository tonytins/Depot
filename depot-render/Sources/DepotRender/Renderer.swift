import Foundation
import Hudini
import Raylib

/// Draws documents with Hudini into PNGs, in a hidden raylib window that stays open between documents, so fonts
/// and the GL context are made once.
///
/// raylib has one window per process, so make one renderer, on the main thread, and `close()` it when done.
@MainActor
public final class Renderer {
    private var isOpen = false

    /// Opens the hidden window, which needs a display even though nothing shows.
    public init() throws {
        SetTraceLogLevel(.error)
        SetConfigFlags([.windowHidden])
        InitWindow(1, 1, "depot-render")
        guard IsWindowReady() else {
            throw RenderError.noDisplay
        }
        isOpen = true
        // Out of the way, so no title-bar button or control is drawn hovered.
        SetMousePosition(-10_000, -10_000)
    }

    /// Closes the window. The renderer draws nothing after.
    public func close() {
        guard isOpen else {
            return
        }
        CloseWindow()
        isOpen = false
    }

    /// Draws the document `request` names into its output, and returns where everything went.
    public func render(_ request: RenderRequest) throws -> FrameMap {
        guard isOpen else {
            throw RenderError.drawingFailed("the renderer is closed")
        }
        let resolved = try request.resolve()

        var textures: [Texture2D] = []
        defer { textures.forEach(UnloadTexture) }
        // The appearance's fonts, loaded once for the theme and the view and unloaded after drawing. They're read
        // again for every document, so a font file changed on disk shows on the next draw.
        var fonts: [UIScript.FontResource: Font] = [:]
        defer { fonts.values.forEach(UnloadFont) }
        let loadFont = { (resource: UIScript.FontResource) -> Font? in
            if let font = fonts[resource] {
                return font
            }
            guard let font = Self.loadFont(resource, in: resolved.appearanceDirectory) else {
                return nil
            }
            fonts[resource] = font
            return font
        }
        let theme = resolved.drawingTheme(loadFont: loadFont)
        let view = UIView(
            script: resolved.script,
            theme: theme,
            loadImage: { resource in
                // An inherited image is relative to the appearance's folder, a window's own to the document's.
                guard let texture = Self.loadTexture(resource, in: resolved.imageDirectory)
                    ?? Self.loadTexture(resource, in: resolved.appearanceDirectory) else {
                    return nil
                }
                textures.append(texture)
                return texture
            },
            loadFont: loadFont
        )
        resolved.show(in: view)
        let stage = Stage(script: resolved.script, view: view, theme: theme, title: resolved.title)
        let map = try FrameMap(stage)

        let target = LoadRenderTexture(Int(map.width), Int(map.height))
        guard IsRenderTextureValid(target) else {
            throw RenderError.drawingFailed("raylib couldn't make a \(Int(map.width)) by \(Int(map.height)) picture")
        }
        defer { UnloadRenderTexture(target) }

        // raylib blends into a clear picture as though it were a screen, which leaves words thinner than they are and
        // lets what's behind the picture through them. Drawn on black and on white, the two differ by exactly how
        // much shows through.
        var image = try Self.picture(of: stage, on: .black, in: target)
        defer { UnloadImage(image) }
        let onWhite = try Self.picture(of: stage, on: .white, in: target)
        defer { UnloadImage(onWhite) }
        try Self.clearBackground(of: image, drawnOnWhite: onWhite)
        // A render texture is stored bottom row first.
        ImageFlipVertical(&image)
        guard ExportImage(image, resolved.output.path) else {
            throw RenderError.drawingFailed("raylib couldn't write \(resolved.output.path)")
        }
        return map
    }

    private static func picture(of stage: Stage, on background: Color, in target: RenderTexture2D) throws -> Image {
        do {
            BeginTextureMode(target)
            defer { EndTextureMode() }
            ClearBackground(background)
            try stage.draw()
        }
        return LoadImageFromTexture(target.texture)
    }

    // Takes the black out of a picture drawn on it, given the same one drawn on white.
    static func clearBackground(of onBlack: Image, drawnOnWhite onWhite: Image) throws {
        let count = Int(onBlack.width) * Int(onBlack.height)
        let format = PixelFormat.uncompressedR8g8b8a8
        guard let black = onBlack.data, let white = onWhite.data, onBlack.format == format, onWhite.format == format,
              onBlack.width == onWhite.width, onBlack.height == onWhite.height else {
            throw RenderError.drawingFailed("raylib couldn't read the picture back")
        }
        let result = black.bindMemory(to: Color.self, capacity: count)
        let other = white.bindMemory(to: Color.self, capacity: count)
        // Nearly every pixel is solid or clear, and whole pixels compare much faster than their channels, which counts
        // in a debug build, as Depot is run from its source with.
        let resultWords = UnsafeRawPointer(black), otherWords = UnsafeRawPointer(white)
        var index = 0
        while index < count {
            defer { index += 1 }
            let onBlack = resultWords.load(fromByteOffset: index * 4, as: UInt32.self)
            let onWhite = otherWords.load(fromByteOffset: index * 4, as: UInt32.self)
            if onBlack == onWhite {
                result[index].a = 255
            } else {
                result[index] = color(onBlack: result[index], onWhite: other[index])
            }
        }
    }

    // White shows through every channel alike, so any one would do. The least is the safest from rounding.
    private static func color(onBlack: Color, onWhite: Color) -> Color {
        let through = min(Int(onWhite.r) - Int(onBlack.r), Int(onWhite.g) - Int(onBlack.g), Int(onWhite.b) - Int(onBlack.b))
        let alpha = 255 - max(0, through)
        guard alpha > 0 else {
            return Color(r: 0, g: 0, b: 0, a: 0)
        }
        func whole(_ channel: UInt8) -> UInt8 {
            UInt8(min(255, ((Int(channel) * 255) + (alpha / 2)) / alpha))
        }
        return Color(r: whole(onBlack.r), g: whole(onBlack.g), b: whole(onBlack.b), a: UInt8(alpha))
    }

    // A font path is the host's to interpret; depot-render reads it as a file, relative to the appearance's folder.
    // Mipmaps keep thin strokes when text is drawn smaller than the font is loaded, as Hudini's demo does.
    private static func loadFont(_ resource: UIScript.FontResource, in directory: URL?) -> Font? {
        let url = resource.path.hasPrefix("/") ? URL(fileURLWithPath: resource.path)
            : directory?.appendingPathComponent(resource.path)
        guard let url, FileManager.default.isReadableFile(atPath: url.path) else {
            return nil
        }
        var font = LoadFontEx(url.path, Int(resource.size), nil, 0)
        guard IsFontValid(font) else {
            return nil
        }
        GenTextureMipmaps(&font.texture)
        SetTextureFilter(font.texture, .trilinear)
        return font
    }

    // An image path is the host's to interpret; depot-render reads it as a file, relative to a folder.
    private static func loadTexture(_ resource: UIScript.ImageResource, in directory: URL?) -> Texture2D? {
        guard let path = resource.path, !path.isEmpty else {
            return nil
        }
        let url = path.hasPrefix("/") ? URL(fileURLWithPath: path) : directory?.appendingPathComponent(path)
        guard let url, FileManager.default.isReadableFile(atPath: url.path) else {
            return nil
        }
        let texture = LoadTexture(url.path)
        guard IsTextureValid(texture) else {
            return nil
        }
        return texture
    }
}
