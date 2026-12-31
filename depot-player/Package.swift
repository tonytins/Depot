// swift-tools-version: 6.3

// depot-player plays a game made in Depot: a folder with a game.xml. depot-core opens the game's documents, as it does for
// Depot's canvas.

import PackageDescription

let package = Package(
    name: "depot-player",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/tonytins/Hudini", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
        .package(url: "https://github.com/tonytins/Nightwing", branch: "main"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
    ],
    targets: [
        .target(
            name: "DepotPlayer",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
                .product(name: "Nightwing", package: "Nightwing"),
            ]
        ),
        .executableTarget(
            name: "depot-player",
            dependencies: [
                "DepotPlayer",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "ArgumentParser", package: "swift-argument-parser"),
            ]
        ),
        .testTarget(
            name: "DepotPlayerTests",
            dependencies: [
                "DepotPlayer",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Nightwing", package: "Nightwing"),
            ],
            // Views live on the main actor, so the tests run there too.
            swiftSettings: [.defaultIsolation(MainActor.self)]
        ),
    ],
    swiftLanguageModes: [.v6]
)
