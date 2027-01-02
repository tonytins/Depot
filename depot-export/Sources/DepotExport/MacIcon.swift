#if os(macOS)
import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

/// Makes a Mac app's icon, which has every size in one file, from one picture.
enum MacIcon {
    // The pictures an icon file has: how large each is shown, and how many pixels it has for each point.
    private static let entries = [16, 32, 128, 256, 512].flatMap { [(points: $0, scale: 1), (points: $0, scale: 2)] }

    /// The icon file, or `nil` when `picture` can't be read.
    ///
    /// A picture that isn't square is put in the middle of one that is.
    static func data(from picture: Data) -> Data? {
        guard let source = CGImageSourceCreateWithData(picture as CFData, nil),
              CGImageSourceGetStatus(source) == .statusComplete,
              let image = CGImageSourceCreateImageAtIndex(source, 0, nil) else {
            return nil
        }
        let largest = max(image.width, image.height)
        // One step up from the picture's own size at most, since anything larger would only be blurred.
        let side = entries.map { $0.points * $0.scale }.first { $0 >= largest } ?? .max
        let sizes = entries.filter { $0.points * $0.scale <= side }
        let icon = NSMutableData()
        guard let destination = CGImageDestinationCreateWithData(icon, UTType.icns.identifier as CFString, sizes.count, nil) else {
            return nil
        }
        for size in sizes {
            guard let drawn = draw(image, side: size.points * size.scale) else {
                return nil
            }
            // Without it, the sizes only a sharper display uses are dropped, and nothing says so.
            let density = Double(72 * size.scale)
            CGImageDestinationAddImage(
                destination, drawn, [kCGImagePropertyDPIWidth: density, kCGImagePropertyDPIHeight: density] as CFDictionary
            )
        }
        return CGImageDestinationFinalize(destination) ? icon as Data : nil
    }

    private static func draw(_ image: CGImage, side: Int) -> CGImage? {
        guard let space = CGColorSpace(name: CGColorSpace.sRGB),
              let context = CGContext(
                  data: nil, width: side, height: side, bitsPerComponent: 8, bytesPerRow: 0, space: space,
                  bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
              ) else {
            return nil
        }
        context.interpolationQuality = .high
        let scale = Double(side) / Double(max(image.width, image.height))
        let (width, height) = (Double(image.width) * scale, Double(image.height) * scale)
        context.draw(image, in: CGRect(x: (Double(side) - width) / 2, y: (Double(side) - height) / 2, width: width, height: height))
        return context.makeImage()
    }
}
#endif
