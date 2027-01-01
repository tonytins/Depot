import Foundation
#if canImport(FoundationXML)
import FoundationXML
#endif

/// A named element as a document writes it: what it is, and what it's written in.
///
/// Hudini says where everything in a document is, but not which stack or grid an instance that repeats is in, nor where an
/// instance comes among the controls. Both are plain from the text.
public struct WrittenElement: Sendable, Equatable {
    public let name: String
    /// Its element, such as `Instance`.
    public let element: String
    /// The name of the element around it, or `nil` for one directly in the document.
    public let container: String?

    /// A document's named elements, each before those in it. `data` is one Hudini has read, so it's well-formed.
    static func all(in data: Data) -> [WrittenElement] {
        let reader = Reader()
        let parser = XMLParser(data: data)
        parser.shouldResolveExternalEntities = false
        parser.delegate = reader
        parser.parse()
        return reader.found
    }

    private final class Reader: NSObject, XMLParserDelegate {
        var found: [WrittenElement] = []
        private var around: [String?] = []

        func parser(
            _ parser: XMLParser, didStartElement element: String, namespaceURI: String?, qualifiedName: String?,
            attributes: [String: String] = [:]
        ) {
            let name = attributes["name"]
            if let name {
                found.append(WrittenElement(name: name, element: element, container: around.last ?? nil))
            }
            around.append(name)
        }

        func parser(_ parser: XMLParser, didEndElement name: String, namespaceURI: String?, qualifiedName: String?) {
            around.removeLast()
        }
    }
}
