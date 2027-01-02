// swift-tools-version: 6.3

// depot-render draws a UIScript document with Hudini, for Depot's canvas. depot-core opens the document, as it does for
// depot-player.

import PackageDescription

let package = Package(
    name: "depot-render",
    // macOS 15 is raylib-swift's floor, and so Hudini's: a Mutex guards SetTraceLogCallback's handler.
    platforms: [.macOS(.v15)],
    products: [
        // The program's name, which a module can't have.
        .executable(name: "depot-render", targets: ["DepotRender"]),
    ],
    dependencies: [
        .package(path: "../depot-core"),
        .package(url: "https://github.com/tonytins/Hudini", branch: "main"),
        .package(url: "https://github.com/tonytins/raylib-swift", branch: "main"),
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
    ],
    targets: [
        .executableTarget(
            name: "DepotRender",
            dependencies: [
                .product(name: "DepotCore", package: "depot-core"),
                .product(name: "Hudini", package: "Hudini"),
                .product(name: "Raylib", package: "raylib-swift"),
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
