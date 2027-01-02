import Foundation
import Nightwing

/// Reads a game's data files, which are JSON, as values for its scripts.
enum GameData {
    /// Why a data file can't be read.
    struct Problem: Error, Equatable {
        let reason: String
    }

    static func value(of data: Data) throws(Problem) -> LuaValue {
        do {
            return try JSONDecoder().decode(Value.self, from: data).lua
        } catch let DecodingError.dataCorrupted(context) {
            // Where the mistake is comes from underneath, when Foundation says.
            let under = (context.underlyingError as NSError?)?.userInfo[NSDebugDescriptionErrorKey] as? String
            throw Problem(reason: under ?? context.debugDescription)
        } catch {
            throw Problem(reason: error.localizedDescription)
        }
    }

    /// Any JSON value, as Lua has it: a list counts from 1, and what's `null` in an object isn't there.
    private struct Value: Decodable {
        let lua: LuaValue

        init(from decoder: any Decoder) throws {
            guard decoder.codingPath.count <= LuaValue.maxDepth else {
                throw Self.problem("It's more than \(LuaValue.maxDepth) deep.", decoder)
            }
            if let object = try? decoder.container(keyedBy: Name.self) {
                var entries: [LuaValue.Key: LuaValue] = [:]
                for name in object.allKeys where try !object.decodeNil(forKey: name) {
                    entries[.string(name.stringValue)] = try object.decode(Value.self, forKey: name).lua
                }
                lua = .table(entries)
            } else if var list = try? decoder.unkeyedContainer() {
                var values: [LuaValue] = []
                while !list.isAtEnd {
                    // Lua ends a list at a gap, so the rest would seem to be missing.
                    guard try !list.decodeNil() else {
                        throw Self.problem("It has a null in a list.", decoder)
                    }
                    values.append(try list.decode(Value.self).lua)
                }
                lua = .list(values)
            } else {
                lua = try Self.plain(decoder.singleValueContainer())
            }
        }

        private static func plain(_ value: any SingleValueDecodingContainer) throws -> LuaValue {
            if value.decodeNil() {
                return .nil
            }
            if let isTrue = try? value.decode(Bool.self) {
                return .boolean(isTrue)
            }
            if let whole = try? value.decode(Int.self) {
                return .integer(whole)
            }
            if let number = try? value.decode(Double.self) {
                return .number(number)
            }
            return .string(try value.decode(String.self))
        }

        private static func problem(_ reason: String, _ decoder: any Decoder) -> DecodingError {
            .dataCorrupted(.init(codingPath: decoder.codingPath, debugDescription: reason))
        }
    }

    private struct Name: CodingKey {
        let stringValue: String
        var intValue: Int? { nil }

        init(stringValue: String) { self.stringValue = stringValue }
        init?(intValue _: Int) { nil }
    }
}
