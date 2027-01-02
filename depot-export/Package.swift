// swift-tools-version: 6.3

// depot-export makes a game into a program of its own. depot-core reads the game, as it does for depot-player.

import PackageDescription

let package = Package(
    name: "depot-export",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    products: [
        // The program's name, which a module can't have.
        .executable(name: "depot-export", targets: ["DepotExport"]),
    ],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
        // Before 1.0, a minor version can change what it does.
        .package(url: "https://github.com/weichsel/ZIPFoundation", .upToNextMinor(from: "0.9.21")),
    ],
    targets: [
        .executableTarget(
            name: "DepotExport",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "ArgumentParser", package: "swift-argument-parser"),
                .product(name: "ZIPFoundation", package: "ZIPFoundation"),
            ],
            // In the program itself, so there's no file to lose.
            resources: [.embedInCode("Licences.txt")]
        ),
        .testTarget(
            name: "DepotExportTests",
            dependencies: [
                "DepotExport",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "ZIPFoundation", package: "ZIPFoundation"),
            ]
        ),
    ],
    swiftLanguageModes: [.v6]
)
