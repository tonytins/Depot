import Foundation
import Hudini
import Raylib

/// The pictures and fonts documents use, loaded once each and kept until ``unload()``.
///
/// raylib loads them into its window, so make one after `InitWindow`, and unload it before `CloseWindow`.
@MainActor
public final class Assets {
    // By the file each came from, so two documents that name the same picture share it. What couldn't be loaded isn't
    // kept, and is tried again when it's next asked for.
    private var textures: [URL: Texture2D] = [:]
    private var fonts: [FontFile: Font] = [:]

    private struct FontFile: Hashable {
        let url: URL
        let size: Int
    }

    private let files: GameFiles

    /// - Parameter files: What reads them, which is what read the documents they're for.
    public init(from files: GameFiles = .onDisk) {
        self.files = files
    }

    /// Frees everything loaded. Views made with these assets can't be drawn after.
    public func unload() {
        textures.values.forEach(UnloadTexture)
        fonts.values.forEach(UnloadFont)
        textures = [:]
        fonts = [:]
    }

    /// Makes the view a game shows `document` in, with its pictures and fonts, over `look`.
    ///
    /// A picture that can't be loaded is in the view's `missingImages`, and Hudini outlines where it goes in red.
    public func view(of document: InterfaceDocument, over look: InterfaceTheme) -> (view: UIView, theme: InterfaceTheme) {
        let loadFont = { [self] (resource: UIScript.FontResource) in font(resource, in: document.appearanceDirectory) }
        let theme = document.theme(over: look, loadFont: loadFont)
        let view = UIView(
            script: document.script,
            theme: theme,
            loadImage: { [self] resource in
                // An inherited image is relative to the appearance's folder, a window's own to the document's.
                texture(resource, in: document.imageDirectory) ?? texture(resource, in: document.appearanceDirectory)
            },
            loadFont: loadFont
        )
        return (view, theme)
    }

    /// The theme a document is shown in with another look than it was made with, for its frame's `theme`.
    ///
    /// Only themes and fonts change. The document keeps the styles it was read with.
    public func theme(of document: InterfaceDocument, in look: Look) -> InterfaceTheme {
        let theme = document.theme(over: look.base) { font($0, in: document.appearanceDirectory) }
        guard let more = look.themes else {
            return theme
        }
        return theme.withAppearance(more, mode: look.mode) { font($0, in: look.appearance?.deletingLastPathComponent()) }
    }

    // A path is the host's to interpret. Depot reads it as a file, relative to a folder.
    private func file(_ path: String, in directory: URL?) -> URL? {
        Self.file(path, in: directory, of: files)
    }

    private static func file(_ path: String, in directory: URL?, of files: GameFiles) -> URL? {
        let url = path.hasPrefix("/") ? URL(fileURLWithPath: path) : directory?.appendingPathComponent(path)
        guard let url, files.contains(url) else {
            return nil
        }
        return url.standardizedFileURL
    }

    // A file's bytes, and the kind raylib takes them for, which it goes by the name for. An empty file has no first byte to
    // point it to, and it counts in 32 bits.
    private func contents(of url: URL) -> (kind: String, bytes: [UInt8])? {
        guard !url.pathExtension.isEmpty, let data = try? files.data(at: url, limit: Int(Int32.max)), !data.isEmpty else {
            return nil
        }
        return (".\(url.pathExtension)", [UInt8](data))
    }

    // Mipmaps keep thin strokes when text is drawn smaller than the font is loaded, as Hudini's demo does.
    private func font(_ resource: UIScript.FontResource, in directory: URL?) -> Font? {
        guard let url = file(resource.path, in: directory) else {
            return nil
        }
        let key = FontFile(url: url, size: resource.size)
        if let font = fonts[key] {
            return font
        }
        guard let (kind, bytes) = contents(of: url) else {
            return nil
        }
        var font = LoadFontFromMemory(kind, bytes, bytes.count, Int(resource.size), nil, 0)
        guard IsFontValid(font) else {
            return nil
        }
        GenTextureMipmaps(&font.texture)
        SetTextureFilter(font.texture, .trilinear)
        fonts[key] = font
        return font
    }

    /// The pictures and fonts `document` names that aren't in `files`, by the paths it names them by. It needs no window.
    public static func missing(from document: InterfaceDocument, over look: InterfaceTheme, in files: GameFiles) -> [String] {
        var missing: Set<String> = []
        func find(_ path: String, in folders: [URL?]) {
            if !folders.contains(where: { file(path, in: $0, of: files) != nil }) {
                missing.insert(path)
            }
        }
        let theme = document.theme(over: look) { resource in
            find(resource.path, in: [document.appearanceDirectory])
            return nil
        }
        _ = UIView(
            script: document.script,
            theme: theme,
            loadImage: { resource in
                if let path = resource.path, !path.isEmpty {
                    find(path, in: [document.imageDirectory, document.appearanceDirectory])
                }
                return nil
            },
            loadFont: { resource in
                find(resource.path, in: [document.appearanceDirectory])
                return nil
            }
        )
        return missing.sorted()
    }

    private func texture(_ resource: UIScript.ImageResource, in directory: URL?) -> Texture2D? {
        guard let path = resource.path, !path.isEmpty, let url = file(path, in: directory) else {
            return nil
        }
        return picture(at: url)
    }

    /// A picture from a file, or `nil` when it can't be loaded.
    public func picture(at url: URL) -> Texture2D? {
        let url = url.standardizedFileURL
        if let texture = textures[url] {
            return texture
        }
        guard let (kind, bytes) = contents(of: url) else {
            return nil
        }
        let image = LoadImageFromMemory(kind, bytes, bytes.count)
        guard IsImageValid(image) else {
            return nil
        }
        defer { UnloadImage(image) }
        var texture = LoadTextureFromImage(image)
        guard IsTextureValid(texture) else {
            return nil
        }
        // A smaller copy for each halving, so a picture that's drawn small isn't rough. One at its own size or larger is as
        // it was. Repeating, which is raylib's default, can show one edge along the other when it's drawn between pixels.
        GenTextureMipmaps(&texture)
        SetTextureFilter(texture, .point)
        SetTextureWrap(texture, .clamp)
        textures[url] = texture
        return texture
    }
}
