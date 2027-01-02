// swift-tools-version: 6.3

// depot-player plays a game made in Depot: a folder with a game.xml. depot-core opens the game's documents, as it does for
// Depot's canvas.

import PackageDescription

let package = Package(
    name: "depot-player",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    products: [
        // The program's name, which a module can't have.
        .executable(name: "depot-player", targets: ["DepotPlayer"]),
    ],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/tonytins/Hudini", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
        .package(url: "https://github.com/tonytins/Nightwing", branch: "main"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
        // Before 1.0, a minor version can change what it does.
        .package(url: "https://github.com/weichsel/ZIPFoundation", .upToNextMinor(from: "0.9.21")),
    ],
    targets: [
        .executableTarget(
            name: "DepotPlayer",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
                .product(name: "Nightwing", package: "Nightwing"),
                .product(name: "ArgumentParser", package: "swift-argument-parser"),
                .product(name: "ZIPFoundation", package: "ZIPFoundation"),
            ]
        ),
        .testTarget(
            name: "DepotPlayerTests",
            dependencies: [
                "DepotPlayer",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Nightwing", package: "Nightwing"),
                .product(name: "ZIPFoundation", package: "ZIPFoundation"),
            ],
            // Views live on the main actor, so the tests run there too.
            swiftSettings: [.defaultIsolation(MainActor.self)]
        ),
    ],
    swiftLanguageModes: [.v6]
)
