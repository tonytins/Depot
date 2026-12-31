// swift-tools-version: 6.3

// What drawing a document for Depot's canvas and playing it in a game share, so the two can't differ. It opens no window
// of its own, and knows nothing of scripts.

import PackageDescription

let package = Package(
    name: "depot-core",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    products: [
        .library(name: "DepotCore", targets: ["DepotCore"]),
    ],
    dependencies: [
        .package(url: "https://github.com/tonytins/Hudini", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
    ],
    targets: [
        .target(
            name: "DepotCore",
            dependencies: [
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
            ]
        ),
        .testTarget(
            name: "DepotCoreTests",
            dependencies: [
                "DepotCore",
                .product(name: "Hudini", package: "Hudini"),
            ],
            // Views live on the main actor, so the tests run there too.
            swiftSettings: [.defaultIsolation(MainActor.self)]
        ),
    ],
    swiftLanguageModes: [.v6]
)
