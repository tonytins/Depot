-- The player's computer: the bar, the launcher, and the wallpaper. It's always there, so it's what counts the days.
--
-- It's laid out as the system's desktop environment is. Each layout is a scene in desktop/, placed under the name it has in
-- LAYOUTS, and only the one in use is shown.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local APPS = {
  studio = { "studio.uix", "Studio" },
  hubbub = { "hubbub.uix", "Hubbub" },
  terminal = { "terminal.uix", "Terminal" },
  settings = { "settings.uix", "System Settings" },
}
-- The order they're in, on every bar and in START's menu.
local ORDER = { "studio", "hubbub", "terminal", "settings" }
local SPEEDS = { "pause", "play", "fast" }

-- What's different about each layout's scene. All of them have apps, speeds, news, hasNews, and day.
--   pictures   its apps have a picture
--   number     its day is a number, without the word
--   system     it says which system it is
--   split      this many of its apps come first, and the rest are in moreApps
local LAYOUTS = {
  home = { pictures = true, system = true },
  qde = { system = true },
  start = { number = true },
  ucde = { pictures = true, number = true, split = 2 },
}

local seen = {}

-- The apps, as rows, with the ones that are open marked.
local function apps(layout)
  local rows = {}
  for _, app in ipairs(ORDER) do
    table.insert(rows, { name = app, set = {
      title = words.apps[app], chosen = desk.open[app] == true, picture = layout.pictures and "art/" .. app .. ".png" or nil,
    } })
  end
  return rows
end

local function speeds()
  local rows = {}
  for _, speed in ipairs(SPEEDS) do
    table.insert(rows, { name = speed, set = {
      title = words.speeds[speed], chosen = memory.speed == speed, usable = desk.distro().name ~= "",
    } })
  end
  return rows
end

-- Fills in a layout's scene, by the name it's placed under.
local function fill(name)
  local layout = LAYOUTS[name]
  local function set(property, value)
    ui.set_property(name, property, value)
  end
  local rows = apps(layout)
  if layout.split then
    set("moreApps", table.move(rows, layout.split + 1, #rows, 1, {}))
    rows = table.move(rows, 1, layout.split, 1, {})
  end
  set("apps", rows)
  set("speeds", speeds())
  local unseen = desk.unseen()
  set("news", unseen > 0 and words.new_news:format(unseen) or words.news)
  set("hasNews", unseen > 0)
  local day = desk.distro().day
  set("day", layout.number and day or words.day:format(day))
  if layout.system then
    set("system", desk.system_name(desk.system()))
  end
end

local function show()
  local distro = desk.distro()
  local system = desk.system()
  local look = desk.look(system)
  local now = desk.system_layout(system)
  game.set_look(desk.appearance(look))
  desk.show_wallpaper(ui, look, now, look.picture and system == "distro",
    distro.cycle ~= "rolling" and distro.latest and distro.latest.version or nil)
  for name in pairs(LAYOUTS) do
    ui.set_shown(name, name == now)
  end
  for _, part in ipairs(desk.start_menu) do
    ui.set_shown(part, now == "start")
  end
  fill(now)
  ui.set_property("home", "hills", look.picture)
  ui.set_property("start", "sticker", desk.sticker(look))
  ui.set_property("ucde", "panel", desk.panel(look, "desktop"))
  ui.set_window_area(now .. "Room")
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

-- A button on a bar is called open, in a row or a place named for what it opens, such as qde/apps/studio/open.
function on_press(it)
  local name = it.name:match("([^/]+)/open$")
  if APPS[name] then
    game.open(table.unpack(APPS[name]))
  elseif name == "news" then
    game.open("news.uix", words.news)
  else
    desk.set_speed(name)
  end
end
