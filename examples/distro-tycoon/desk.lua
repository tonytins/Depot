-- The desk: what every window shares. It keeps the distro and the player's computer in memory, and counts the days.
--
-- A window can't change another, so each asks desk.is_new on every tick, and shows itself again when something has changed.

local rules = require("rules")
local words = require("words")

local desk = {
  -- The windows that are open, by name, for the launcher to mark.
  open = {},
  -- What the last release said, for Studio to show that day.
  message = nil,
  -- The test drive that's on: the issues it found, by id, and how many. Only the emulator looks at it.
  drive = { found = {}, count = 0, took = 0 },
  -- The package that's open in the emulator, by id.
  trying = nil,
}

-- Seconds in a day, at each speed.
local DAY = { play = 2, fast = 0.5 }
-- A long stall, such as the window being dragged, doesn't bring a pile of days.
local LONGEST_STEP = 0.25
local NEWS_KEPT = 30
local UNDOS_KEPT = 50
-- The desktops that have a layout of their own, by id. Any other looks like QDE.
local LAYOUTS = { qde = true, start = true, ucde = true }
-- A name longer than this is smaller on START's wallpaper.
local LOGO_LETTERS = 9

-- A game that's just begun.
local function begin()
  return {
    distro = rules.new(),
    speed = "play",
    -- The system the player's computer runs, "home" or "distro", and what they've changed about each.
    system = "home",
    systems = { home = {}, distro = {} },
    -- The news there's been, newest first, and how much of it hasn't been seen.
    news = {},
    unseen = 0,
    -- What the next release was before each change to it, oldest first.
    undo = {},
  }
end

memory = memory or begin()
rules.update(memory.distro)

local home = { accent = "slate", mode = "light" }
local changes = 0
local carried = 0

-- The distro, for rules.lua's functions.
function desk.distro()
  return memory.distro
end

-- Says something has changed, and puts aside any news it made.
function desk.changed()
  for _, text in ipairs(rules.take_news(memory.distro)) do
    table.insert(memory.news, 1, { day = memory.distro.day, text = text })
    memory.news[NEWS_KEPT + 1] = nil
    memory.unseen = math.min(NEWS_KEPT, memory.unseen + 1)
  end
  changes = changes + 1
end

-- Whether anything has changed since `seen`, a table that's the window's own.
function desk.is_new(seen)
  if seen.changes == changes then
    return false
  end
  seen.changes = changes
  return true
end

-- Time

function desk.set_speed(speed)
  memory.speed = speed
  desk.changed()
end

-- Lets time go by. Nothing happens until the distro has a name.
function desk.pass(seconds)
  local day = DAY[memory.speed]
  if not day or memory.distro.name == "" then
    carried = 0
    return
  end
  carried = carried + math.min(seconds, LONGEST_STEP)
  while carried >= day do
    carried = carried - day
    rules.advance_day(memory.distro)
    desk.changed()
  end
end

-- "1 day", or "4 days".
function desk.days(count)
  return count == 1 and words.one_day or words.days:format(count)
end

-- A whole number with a comma at each thousand.
function desk.figure(number)
  local text, count = tostring(number), 1
  while count > 0 do
    text, count = text:gsub("^(%-?%d+)(%d%d%d)", "%1,%2")
  end
  return text
end

-- The next release

-- Does `change`, which changes the next release, and remembers how it was.
function desk.change(change)
  local distro = memory.distro
  local was = { included = {}, base = distro.base, accent = distro.look.accent, mode = distro.look.mode }
  for id in pairs(distro.included) do
    was.included[id] = true
  end
  change(distro)
  local same = was.base == distro.base and was.accent == distro.look.accent and was.mode == distro.look.mode
  for _, package in ipairs(rules.packages) do
    same = same and was.included[package.id] == distro.included[package.id]
  end
  if same then
    return
  end
  table.insert(memory.undo, was)
  if #memory.undo > UNDOS_KEPT then
    table.remove(memory.undo, 1)
  end
  desk.changed()
end

function desk.can_undo()
  return #memory.undo > 0
end

function desk.undo()
  local was = table.remove(memory.undo)
  if was then
    for _, package in ipairs(rules.packages) do
      rules.set_included(memory.distro, package.id, was.included[package.id])
    end
    memory.distro.base = was.base
    rules.set_look(memory.distro, "accent", was.accent)
    rules.set_look(memory.distro, "mode", was.mode)
    desk.changed()
  end
end

-- Releases it. What's out can't be taken back, so there's nothing left to undo.
function desk.release()
  local message = rules.release(memory.distro)
  if message then
    desk.message = message
    memory.undo = {}
    desk.changed()
  end
end

-- What the next release changes from the latest, a line for each.
function desk.changes()
  local distro = memory.distro
  local latest = distro.latest
  local lines = {}
  local added, dropped = rules.changes(distro)
  for _, name in ipairs(added) do
    table.insert(lines, words.added:format(name))
  end
  for _, name in ipairs(dropped) do
    table.insert(lines, words.dropped:format(name))
  end
  if latest and latest.look.accent ~= distro.look.accent then
    table.insert(lines, words.accent_changed:format(words.colours[distro.look.accent]))
  end
  if latest and latest.look.mode ~= distro.look.mode then
    table.insert(lines, words.mode_changed:format(words.modes[distro.look.mode]))
  end
  return lines
end

-- Test drives

-- Test drives the next release, and says whether it could. The window that asks opens the emulator, which a shared script
-- can't do.
function desk.test_drive()
  local distro = memory.distro
  local took = rules.drive_days(distro)
  local found = rules.test_drive(distro)
  if not found then
    return false
  end
  desk.drive = { found = {}, count = #found, took = took }
  for _, id in ipairs(found) do
    desk.drive.found[id] = true
  end
  desk.changed()
  return true
end

-- Starting over

function desk.start_over()
  for key, value in pairs(begin()) do
    memory[key] = value
  end
  desk.changed()
end

-- The player's computer

-- The system in use. There's only the one it came with until the distro has shipped.
function desk.system()
  return memory.system
end

function desk.use_system(system)
  if system == "home" or memory.distro.latest then
    memory.system = system
    desk.changed()
  end
end

-- What a system looks like before the player changes anything.
local function own(system)
  local distro = memory.distro
  return system == "home" and home or (distro.latest or distro).look
end

-- What a system looks like: its accent, its mode, and whether its wallpaper has a picture.
function desk.look(system)
  local mine = memory.systems[system]
  return {
    accent = mine.accent or own(system).accent,
    mode = mine.mode or own(system).mode,
    picture = not mine.no_picture,
  }
end

-- A look as game.set_look takes it.
function desk.appearance(look)
  return look.mode, "looks/" .. look.accent .. ".xml"
end

-- How a distro's desktop is laid out, given its packages by id: the id of its desktop, or "home" when it has none.
function desk.layout(ids)
  local desktop = rules.desktop(ids)
  return desktop and (LAYOUTS[desktop] and desktop or "qde") or "home"
end

-- The same, for a system.
function desk.system_layout(system)
  local distro = memory.distro
  return system == "home" and "home" or desk.layout((distro.latest and distro.latest.packages) or distro.included)
end

-- Shows a system's wallpaper. `ui` is the window's own, which a shared script doesn't have. START's has the distro's name
-- across it, and its version, unless that's nil.
function desk.show_wallpaper(ui, look, layout, has_picture, version)
  ui.set_property("wallpaper", "colour", look.accent .. "Wall")
  ui.set_property("wallpaper", "bird", has_picture and layout ~= "start")
  ui.set_shown("startWallpaper", has_picture and layout == "start")
  local name = memory.distro.name
  local is_long = utf8.len(name) > LOGO_LETTERS
  for property, text in pairs({ name = is_long and "" or name, longName = is_long and name or "" }) do
    ui.set_property("startWallpaper", property, text)
    ui.set_property("startWallpaper", property .. "Shadow", text)
  end
  ui.set_property("startWallpaper", "version", version and version .. ".0" or "")
end

-- What START's menu is made of, which shows over its bar.
desk.start_menu = { "startMenu", "startArrowCover", "startQ" }

-- Changes a part of how the system in use looks. Choosing what it has anyway follows it as it changes.
function desk.set_look(part, value)
  memory.systems[memory.system][part] = value ~= own(memory.system)[part] and value or nil
  desk.changed()
end

function desk.set_picture(shown)
  memory.systems[memory.system].no_picture = not shown or nil
  desk.changed()
end

-- Whether the accent or mode of the system in use is the player's.
function desk.is_changed()
  local mine = memory.systems[memory.system]
  return mine.accent ~= nil or mine.mode ~= nil
end

function desk.reset_look()
  local mine = memory.systems[memory.system]
  mine.accent, mine.mode = nil, nil
  desk.changed()
end

-- What a system is called, such as "Homestead 12" or "Tsuru 3.0".
function desk.system_name(system)
  if system == "home" then
    return words.home
  end
  local distro = memory.distro
  if distro.name == "" then
    return words.your_distro
  elseif not distro.latest or distro.cycle == "rolling" then
    return distro.name
  end
  return distro.name .. " " .. distro.latest.version .. ".0"
end

-- News

function desk.news()
  return memory.news
end

function desk.unseen()
  return memory.unseen
end

function desk.saw_news()
  if memory.unseen > 0 then
    memory.unseen = 0
    desk.changed()
  end
end

-- Pictures

-- A small picture of a system in a look, laid out as its desktop is.
function desk.preview(look, layout)
  return "art/looks/" .. look.accent .. "-" .. look.mode .. (layout == "home" and "" or "-" .. layout) .. ".png"
end

-- UCDE's panel, in a look's mode, for the "desktop" or the "emulator".
function desk.panel(look, shell)
  return "art/panel/" .. shell .. "-" .. look.mode .. ".png"
end

-- The accents to pick from, as rows for parts/accent.uix.
function desk.accents(chosen)
  local rows = {}
  for _, accent in ipairs(rules.accents) do
    table.insert(rows, { name = accent, set = { title = words.accents[accent], look = accent, chosen = accent == chosen } })
  end
  return rows
end

-- START's sticker, in a look's accent.
function desk.sticker(look)
  return "art/start/" .. look.accent .. ".png"
end

return desk
