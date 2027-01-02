import Foundation
import Testing

/// Each Swift package pins its own Hudini and raylib-swift. If two differed, the canvas and the game would draw
/// differently, and nothing else would say so.
@Test func everyPackageDrawsWithTheSameHudini() throws {
    struct Resolved: Decodable {
        struct Pin: Decodable {
            struct State: Decodable { let revision: String }
            let identity: String
            let state: State
        }
        let pins: [Pin]
    }
    let repository = URL(fileURLWithPath: #filePath).deletingLastPathComponent().appendingPathComponent("../../..").standardizedFileURL
    let pins = try ["depot-core", "depot-render", "depot-player", "depot-export"].map { package in
        let file = repository.appendingPathComponent(package).appendingPathComponent("Package.resolved")
        let resolved = try JSONDecoder().decode(Resolved.self, from: Data(contentsOf: file))
        return (package, Dictionary(uniqueKeysWithValues: resolved.pins.map { ($0.identity, $0.state.revision) }))
    }
    for name in ["hudini", "raylib-swift"] {
        let core = try #require(pins[0].1[name])
        for (package, revisions) in pins {
            #expect(revisions[name] == core, "\(package) pins another \(name). Update them all together.")
        }
    }
}
