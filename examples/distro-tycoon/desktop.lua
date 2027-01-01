-- The player's computer: the bar, the launcher, and the wallpaper. It's always there, so it's what counts the days.
--
-- It's laid out as the system's desktop environment is. Every layout is in the document, and what belongs to one ends in its
-- name, such as studioQde. Homestead's has no ending.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local APPS = {
  studio = { "studio.uix", "Studio" },
  hubbub = { "hubbub.uix", "Hubbub" },
  terminal = { "terminal.uix", "Terminal" },
  settings = { "settings.uix", "System Settings" },
}
-- The order they're in, which START's menu follows.
local ORDER = { "studio", "hubbub", "terminal", "settings" }
local SPEEDS = { "pause", "play", "fast" }

-- Each layout's ending, and what it has beyond the buttons they all have. `number` is for a day without the word.
local LAYOUTS = {
  home = { ending = "", room = "room", parts = { "topBar", "launcher", "system" } },
  qde = { ending = "Qde", room = "qdeRoom", parts = { "qdeBar", "qdeBadge", "qdeQ", "systemQde" } },
  start = {
    ending = "Start", room = "startRoom", number = true,
    parts = {
      "startLine", "startShine", "startBar", "startBadge", "startSticker", "startMenu", "startArrowCover", "startQ",
      "startClock", "startClockName",
    },
  },
  ucde = { ending = "Ucde", room = "ucdeRoom", number = true, parts = { "ucdeDay" } },
}

local seen = {}

-- Fills in one of the layouts, or hides it.
local function show_layout(layout, shown)
  local ending = layout.ending
  for _, part in ipairs(layout.parts) do
    ui.set_shown(part, shown)
  end
  for _, part in ipairs({ "day", "news", table.unpack(SPEEDS) }) do
    ui.set_shown(part .. ending, shown)
  end
  for app in pairs(APPS) do
    ui.set_shown(app .. ending, shown)
  end
  local day = desk.distro().day
  ui.set_text("day" .. ending, layout.number and tostring(day) or words.day:format(day))
  for _, speed in ipairs(SPEEDS) do
    ui.set_value(speed .. ending, memory.speed == speed)
    ui.set_enabled(speed .. ending, desk.distro().name ~= "")
  end
  local unseen = desk.unseen()
  ui.set_text("news" .. ending, unseen > 0 and words.new_news:format(unseen) or words.news)
  ui.set_value("news" .. ending, unseen > 0)
end

local function show()
  local distro = desk.distro()
  local system = desk.system()
  local look = desk.look(system)
  local now = desk.system_layout(system)
  game.set_look(desk.appearance(look))
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Wall", look.accent == accent)
  end
  ui.set_shown("hills", look.picture and system == "home")
  ui.set_shown("mark", look.picture and system == "distro" and now ~= "start")
  desk.show_logo(ui, look.picture and now == "start", distro.cycle ~= "rolling" and distro.latest and distro.latest.version or nil)
  for name, layout in pairs(LAYOUTS) do
    show_layout(layout, name == now)
  end
  ui.set_text("system", desk.system_name(system))
  ui.set_text("systemQde", desk.system_name(system))
  ui.set_image("startSticker", desk.sticker(look))
  ui.set_shown("ucdePanelLight", now == "ucde" and look.mode == "light")
  ui.set_shown("ucdePanelDark", now == "ucde" and look.mode == "dark")
  for app in pairs(APPS) do
    local is_open = desk.open[app] == true
    ui.set_shown(app .. "Open", is_open and now == "home")
    ui.set_shown(app .. "Name", now == "home")
    ui.set_value(app .. "Qde", is_open)
    ui.set_value(app .. "Start", is_open)
    ui.set_shown(app .. "OpenUcde", is_open and now == "ucde")
    ui.set_shown(app .. "IconUcde", now == "ucde")
    ui.set_shown(app .. "NameUcde", now == "ucde")
  end
  ui.set_window_area(LAYOUTS[now].room)
end

function on_open()
  local rows = {}
  for _, app in ipairs(ORDER) do
    table.insert(rows, { name = app, title = words.start_menu[app], detail = APPS[app][2] })
  end
  ui.set_rows("startMenu", rows)
  show()
  game.open(table.unpack(APPS.studio))
end

function on_tick(it)
  desk.pass(it.seconds)
  if desk.is_new(seen) then
    show()
  end
end

-- Something was chosen from START's menu, which forgets it, so it can be chosen again.
function on_change(it)
  ui.set_value("startMenu", nil)
  game.open(table.unpack(APPS[it.value]))
end

function on_press(it)
  local name = it.name:gsub("%u%l+$", "")
  if APPS[name] then
    game.open(table.unpack(APPS[name]))
  elseif name == "news" then
    game.open("news.uix", words.news)
  else
    desk.set_speed(name)
  end
end
