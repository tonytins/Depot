// swift-tools-version: 6.3

// depot-render draws a UIScript document with Hudini, for Depot's canvas. depot-core opens the document, as it does for
// depot-player.

import PackageDescription

let package = Package(
    name: "depot-render",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/tonytins/Hudini", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
    ],
    targets: [
        // What can be tested without a window (requests, themes, and frame maps), and the renderer, which needs one.
        .target(
            name: "DepotRender",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
            ]
        ),
        .executableTarget(
            name: "depot-render",
            dependencies: [
                "DepotRender",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "ArgumentParser", package: "swift-argument-parser"),
            ]
        ),
        .testTarget(
            name: "DepotRenderTests",
            dependencies: [
                "DepotRender",
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
            ],
            // Frame maps are made from Hudini's views, which live on the main actor, so the tests run there too.
            swiftSettings: [.defaultIsolation(MainActor.self)]
        ),
    ],
    swiftLanguageModes: [.v6]
)
