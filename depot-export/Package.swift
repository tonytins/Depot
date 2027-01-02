// swift-tools-version: 6.3

// depot-export makes a game into a program of its own. depot-core reads the game, as it does for depot-player.

import PackageDescription

let package = Package(
    name: "depot-export",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
    ],
    targets: [
        .executableTarget(
            name: "depot-export",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "ArgumentParser", package: "swift-argument-parser"),
            ]
        ),
        .testTarget(
            name: "DepotExportTests",
            dependencies: [
                "depot-export",
                .product(name: "DepotCore", package: "depot-core"),
            ]
        ),
    ],
    swiftLanguageModes: [.v6]
)
