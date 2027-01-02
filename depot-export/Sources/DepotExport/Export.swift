import DepotCore
import Foundation

/// A game made into a program of its own: an app on a Mac, or a folder with the program and its licences on Linux.
struct Export {
    private static let licences = "Licences.txt"

    /// What it's called: the game's name, as a file can have it.
    let name: String
    private let game: Game
    private let files: [String: Data]
    private let player: PlayerProgram
    private let icon: Data?

    /// - Parameters:
    ///   - files: The game's, by their paths from its folder.
    ///   - icon: What a Mac app has for an icon, from ``MacIcon``.
    init(of game: Game, files: [String: Data], with player: PlayerProgram, icon: Data? = nil) {
        (self.game, self.files, self.player, self.icon) = (game, files, player, icon)
        name = Self.fileName(for: game)
    }

    /// Makes it in `folder`, in place of an earlier one.
    ///
    /// It's made under a hidden name and moved into place whole, so one that fails leaves the last one as it was.
    ///
    /// - Returns: The app or folder that was made.
    /// - Throws: ``ExportError``.
    func write(in folder: URL) throws(ExportError) -> URL {
        #if !os(macOS)
        guard player.system != .macOS else {
            throw .needsAMac
        }
        #endif
        let destination = folder.appendingPathComponent(player.system == .macOS ? "\(name).app" : name, isDirectory: true)
        guard !Self.isSame(folder, orIn: game.folder) else {
            throw .insideTheGame(destination.path)
        }
        do {
            try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            guard !Self.exists(destination) || isEarlierExport(destination) else {
                throw ExportError.occupied(destination.path)
            }
            let work = folder.appendingPathComponent(".depot-export-\(UUID())", isDirectory: true)
            try FileManager.default.createDirectory(at: work, withIntermediateDirectories: false)
            var clearsUp = true
            defer {
                if clearsUp {
                    try? FileManager.default.removeItem(at: work)
                }
            }
            let made = work.appendingPathComponent(destination.lastPathComponent, isDirectory: true)
            switch player.system {
            case .macOS: try writeApp(at: made)
            case .linux: try writeFolder(at: made)
            }

            let earlier = work.appendingPathComponent("earlier", isDirectory: true)
            let replaces = Self.exists(destination)
            if replaces {
                try FileManager.default.moveItem(at: destination, to: earlier)
            }
            do {
                try FileManager.default.moveItem(at: made, to: destination)
            } catch {
                if replaces {
                    // If it can't go back, it's kept where it is.
                    clearsUp = (try? FileManager.default.moveItem(at: earlier, to: destination)) != nil
                }
                throw error
            }
            return destination
        } catch let error as ExportError {
            throw error
        } catch {
            throw .cantWrite(reason: error.localizedDescription)
        }
    }

    // MARK: What's made

    private func writeFolder(at url: URL) throws {
        try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true)
        try writeLicences(in: url)
        let zip = url.deletingLastPathComponent().appendingPathComponent("game.zip")
        try PackedFiles.write(files, to: zip)
        try writeProgram(player.data + Data(contentsOf: zip), to: url.appendingPathComponent(name))
    }

    private func writeApp(at url: URL) throws {
        let contents = url.appendingPathComponent("Contents", isDirectory: true)
        let resources = contents.appendingPathComponent("Resources", isDirectory: true)
        let programs = contents.appendingPathComponent("MacOS", isDirectory: true)
        try FileManager.default.createDirectory(at: resources, withIntermediateDirectories: true)
        try FileManager.default.createDirectory(at: programs, withIntermediateDirectories: true)
        try writeLicences(in: resources)
        try PackedFiles.write(files, to: resources.appendingPathComponent("game.zip"))
        try writeProgram(player.data, to: programs.appendingPathComponent(name))
        var about: [String: Any] = [
            "CFBundleName": game.name,
            "CFBundleDisplayName": game.name,
            // A bundle's identifier has no underscores.
            "CFBundleIdentifier": "depot.game.\(game.id.replacingOccurrences(of: "_", with: "-"))",
            "CFBundleExecutable": name,
            "CFBundlePackageType": "APPL",
            "CFBundleInfoDictionaryVersion": "6.0",
            // A game.xml doesn't say which version a game is.
            "CFBundleShortVersionString": "1.0",
            "CFBundleVersion": "1",
            // depot-player's own floor.
            "LSMinimumSystemVersion": "15.0",
            "LSApplicationCategoryType": "public.app-category.games",
            "NSHighResolutionCapable": true,
            "NSPrincipalClass": "NSApplication",
        ]
        if let icon {
            try icon.write(to: resources.appendingPathComponent("icon.icns"))
            about["CFBundleIconFile"] = "icon"
        }
        try PropertyListSerialization.data(fromPropertyList: about, format: .xml, options: 0)
            .write(to: contents.appendingPathComponent("Info.plist"))
        try Self.sign(url)
    }

    private func writeLicences(in folder: URL) throws {
        try Data(PackageResources.Licences_txt).write(to: folder.appendingPathComponent(Self.licences))
    }

    private func writeProgram(_ data: Data, to url: URL) throws {
        // A game can't be called what's beside it.
        try data.write(to: url, options: .withoutOverwriting)
        try FileManager.default.setAttributes([.posixPermissions: 0o755], ofItemAtPath: url.path)
    }

    // An ad hoc signature, with no name on it, which a Mac needs to run anything.
    private static func sign(_ app: URL) throws {
        let codesign = Process()
        codesign.executableURL = URL(fileURLWithPath: "/usr/bin/codesign")
        codesign.arguments = ["--force", "--sign", "-", app.path]
        let said = Pipe()
        codesign.standardError = said
        codesign.standardOutput = FileHandle.nullDevice
        try codesign.run()
        let words = String(decoding: said.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
        codesign.waitUntilExit()
        guard codesign.terminationStatus == 0 else {
            throw ExportError.cantSign(reason: words.trimmingCharacters(in: .whitespacesAndNewlines))
        }
    }

    // MARK: Where it goes

    // Anything else in it is someone's own, which replacing it would lose.
    private func isEarlierExport(_ url: URL) -> Bool {
        switch player.system {
        case .macOS:
            return GameFiles.onDisk.contains(url.appendingPathComponent("Contents/Resources/game.zip"))
        case .linux:
            let names = try? FileManager.default.contentsOfDirectory(atPath: url.path)
            // File managers leave these wherever someone looks.
            return names.map { Set($0).subtracting([".DS_Store", ".directory"]) } == [name, Self.licences]
        }
    }

    // A link to nothing is there too.
    private static func exists(_ url: URL) -> Bool {
        (try? FileManager.default.attributesOfItem(atPath: url.path)) != nil
    }

    private static func isSame(_ url: URL, orIn folder: URL) -> Bool {
        func parts(_ url: URL) -> [String] { url.standardizedFileURL.resolvingSymlinksInPath().pathComponents }
        return parts(url).starts(with: parts(folder))
    }

    /// The game's name without what a file's can't have on some system, or its id when that leaves too little or too much.
    static func fileName(for game: Game) -> String {
        let kept = game.name.unicodeScalars.map { scalar in
            "/\\:*?\"<>|".unicodeScalars.contains(scalar) || scalar.properties.generalCategory == .control ? "-" : Character(scalar)
        }
        let name = String(kept).trimmingCharacters(in: CharacterSet(charactersIn: " .-"))
        return name.isEmpty || name.utf8.count > 200 ? game.id : name
    }
}
