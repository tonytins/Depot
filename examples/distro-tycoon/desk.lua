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
}

-- Seconds in a day, at each speed.
local DAY = { play = 2, fast = 0.5 }
-- A long stall, such as the window being dragged, doesn't bring a pile of days.
local LONGEST_STEP = 0.25
local NEWS_KEPT = 30
local UNDOS_KEPT = 50

memory = memory or {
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
  local was = { included = {}, accent = distro.look.accent, mode = distro.look.mode }
  for id in pairs(distro.included) do
    was.included[id] = true
  end
  change(distro)
  local same = was.accent == distro.look.accent and was.mode == distro.look.mode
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

-- A small picture of a system in a look.
function desk.preview(look)
  return "art/looks/" .. look.accent .. "-" .. look.mode .. ".png"
end

return desk
