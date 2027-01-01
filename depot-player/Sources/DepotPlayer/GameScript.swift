import Nightwing

/// A game's scripts, in one Lua.
///
/// Each document's script has its own functions and values, so two can both have an `on_press`. The global `memory` is the
/// one thing they share, and it's what the game remembers. Code they share is in scripts of its own, which `require` reads.
@MainActor
final class GameScript {
    // A script answers between two frames, so one that never ends is stopped before the game seems to have hung.
    private static let limits = Lua.Limits(steps: 1_000_000, memory: 32 << 20)
    private static let scripts = "depot_scripts"

    // `memory` is always absent from a script's own values, so setting it always comes to __newindex.
    private static let setUp = """
        do
          local globals, load, setmetatable, rawset, error, pcall = _ENV, load, setmetatable, rawset, error, pcall
          local shared = {
            __index = globals,
            __newindex = function(own, name, value)
              if name == "memory" then globals.memory = value else rawset(own, name, value) end
            end,
          }
          depot_scripts = {}
          function depot_add(id) depot_scripts[id] = setmetatable({}, shared) end
          function depot_run(id, source, file)
            local run, problem = load(source, "=" .. file, "t", depot_scripts[id])
            if not run then error(problem, 0) end
            run()
          end

          -- By name and by file, since one file can be named two ways.
          local find, byName, byFile, reading = depot_find, {}, {}, {}
          depot_find = nil
          function depot_stopped() reading = {} end
          function require(name)
            if byName[name] ~= nil then return byName[name] end
            local found = find(name)
            if found.problem then error(found.problem, 2) end
            local file = found.file
            if reading[file] then
              error("\\"" .. file .. "\\" is still being read, so two scripts need each other", 2)
            end
            if byFile[file] == nil then
              local run, problem = load(found.source, "=" .. file, "t", setmetatable({}, shared))
              if not run then error(problem, 0) end
              reading[file] = true
              local ran, result = pcall(run)
              reading[file] = nil
              if not ran then error(result, 0) end
              -- As in Lua, one that returns nothing gives true.
              byFile[file] = result == nil and true or result
            end
            byName[name] = byFile[file]
            return byName[name]
          end
        end
        """

    /// One document's script.
    struct ID: Hashable {
        fileprivate let name: String
    }

    private let lua: Lua
    private var count = 0

    /// A script that others use, as its file and its text.
    struct Shared {
        let file: String
        let source: String
    }

    /// - Parameters:
    ///   - memory: What the game remembered, or `nil` for nothing.
    ///   - onPrint: Takes each line a script prints.
    ///   - find: Finds the script that one asks for by name with `require`. It's read once, and what it returns is shared.
    init(
        memory: LuaValue, onPrint: @escaping (String) -> Void,
        find: @escaping (String) throws(ScriptMistake) -> Shared
    ) throws {
        lua = try Lua(limits: Self.limits)
        lua.onPrint = onPrint
        // A mistake is handed over as a value, for `require` to say on the line that called it.
        try lua.register("depot_find") { (name: String) -> LuaValue in
            do throws(ScriptMistake) {
                let found = try find(name)
                return ["file": .string(found.file), "source": .string(found.source)]
            } catch {
                return ["problem": .string(error.description)]
            }
        }
        try lua.run(Self.setUp, name: "depot")
        try lua.set("memory", to: memory)
    }

    /// Makes room for a script, to give functions to before it runs.
    func add() throws -> ID {
        count += 1
        let id = ID(name: "s\(count)")
        try lua.call("depot_add", id.name)
        return id
    }

    /// Gives one script a function, such as `ui.set_text`.
    func register<each Argument: LuaConvertible>(
        _ name: String, for id: ID, _ function: @escaping (repeat each Argument) throws -> LuaValue
    ) throws {
        try lua.register("\(Self.scripts).\(id.name).\(name)", function)
    }

    /// Gives every script a function, those others use included.
    func registerForAll<each Argument: LuaConvertible>(
        _ name: String, _ function: @escaping (repeat each Argument) throws -> LuaValue
    ) throws {
        try lua.register(name, function)
    }

    /// Runs a script, which sets up its functions.
    func run(_ source: String, file: String, as id: ID) throws {
        try clearingUp { try lua.call("depot_run", id.name, source, file) }
    }

    /// Tells a script of something, when it has a function for it.
    func tell(_ id: ID, _ event: ScriptEvent) throws {
        let function = "\(Self.scripts).\(id.name).\(event.function)"
        guard try lua.hasFunction(function) else {
            return
        }
        try clearingUp { try lua.call(function, event.details) }
    }

    // Lua can't catch a script being stopped for doing too much, so what it was reading would seem to be read forever.
    private func clearingUp(_ work: () throws -> Void) throws {
        do {
            try work()
        } catch {
            _ = try? lua.call("depot_stopped")
            throw error
        }
    }

    /// A copy of what the game remembers.
    ///
    /// - Throws: ``LuaError`` when there's something in it that can't be saved, such as a function.
    var memory: LuaValue {
        get throws { try lua.value(of: "memory") }
    }
}
