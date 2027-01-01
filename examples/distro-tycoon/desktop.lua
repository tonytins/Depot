-- The player's computer: the bar, the launcher, and the wallpaper. It's always there, so it's what counts the days.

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

local seen = {}

local function show()
  local system = desk.system()
  local look = desk.look(system)
  game.set_look(look.mode, "looks/" .. look.accent .. ".xml")
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Wall", look.accent == accent)
  end
  ui.set_shown("hills", look.picture and system == "home")
  ui.set_shown("mark", look.picture and system == "distro")
  ui.set_text("system", desk.system_name(system))
  ui.set_text("day", words.day:format(desk.distro().day))
  for _, speed in ipairs(SPEEDS) do
    ui.set_value(speed, memory.speed == speed)
    ui.set_enabled(speed, desk.distro().name ~= "")
  end
  local unseen = desk.unseen()
  ui.set_text("news", unseen > 0 and words.new_news:format(unseen) or words.news)
  ui.set_value("news", unseen > 0)
  for app in pairs(APPS) do
    ui.set_shown(app .. "Open", desk.open[app] == true)
  end
end

function on_open()
  ui.set_window_area("room")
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
  if APPS[it.name] then
    game.open(table.unpack(APPS[it.name]))
  elseif it.name == "news" then
    game.open("news.uix", words.news)
  else
    desk.set_speed(it.name)
  end
end
