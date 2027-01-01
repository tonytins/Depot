-- The player's computer: the bar, the launcher, and the wallpaper. It's always there, so it's what counts the days.
--
-- It has its bar along the top or along the bottom, as the system's desktop environment does. Both are in the document, and
-- what's for the bottom is named the same with "Low" after it.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local APPS = {
  studio = { "studio.uix", "Studio" },
  hubbub = { "hubbub.uix", "Hubbub" },
  terminal = { "terminal.uix", "Terminal" },
  settings = { "settings.uix", "System Settings" },
}
local SPEEDS = { "pause", "play", "fast" }

-- What only one of them has.
local TOP = { "topBar", "launcher" }
local LOW = { "lowBar", "lowBadge", "lowQ" }

local seen = {}

-- Fills in one of the two, or hides it.
local function show_bar(suffix, parts, shown)
  for _, part in ipairs(parts) do
    ui.set_shown(part, shown)
  end
  for _, part in ipairs({ "system", "day", "news", table.unpack(SPEEDS) }) do
    ui.set_shown(part .. suffix, shown)
  end
  for app in pairs(APPS) do
    ui.set_shown(app .. suffix, shown)
  end
  ui.set_text("system" .. suffix, desk.system_name(desk.system()))
  ui.set_text("day" .. suffix, words.day:format(desk.distro().day))
  for _, speed in ipairs(SPEEDS) do
    ui.set_value(speed .. suffix, memory.speed == speed)
    ui.set_enabled(speed .. suffix, desk.distro().name ~= "")
  end
  local unseen = desk.unseen()
  ui.set_text("news" .. suffix, unseen > 0 and words.new_news:format(unseen) or words.news)
  ui.set_value("news" .. suffix, unseen > 0)
end

local function show()
  local system = desk.system()
  local look = desk.look(system)
  local is_low = desk.system_layout(system) == "low"
  game.set_look(desk.appearance(look))
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Wall", look.accent == accent)
  end
  ui.set_shown("hills", look.picture and system == "home")
  ui.set_shown("mark", look.picture and system == "distro")
  show_bar("", TOP, not is_low)
  show_bar("Low", LOW, is_low)
  for app in pairs(APPS) do
    local is_open = desk.open[app] == true
    ui.set_shown(app .. "Open", is_open and not is_low)
    ui.set_shown(app .. "Name", not is_low)
    ui.set_value(app .. "Low", is_open)
  end
  ui.set_window_area(is_low and "lowRoom" or "room")
end

function on_open()
  show()
  game.open(table.unpack(APPS.studio))
end

function on_tick(it)
  desk.pass(it.seconds)
  if desk.is_new(seen) then
    show()
  end
end

function on_press(it)
  local name = it.name:gsub("Low$", "")
  if APPS[name] then
    game.open(table.unpack(APPS[name]))
  elseif name == "news" then
    game.open("news.uix", words.news)
  else
    desk.set_speed(name)
  end
end
