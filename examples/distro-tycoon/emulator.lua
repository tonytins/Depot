-- The emulator: the whole screen of the distro's next release, under a strip that goes back. The player's own computer is
-- put away meanwhile, and no days go by.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

-- How many icons the document has.
local ICONS = 24
-- UCDE shares them out, this many to each of its workspaces.
local WORKSPACES, WORKSPACE_ICONS = 4, 6

-- What only one desktop has. UCDE's panel is in two colours, so it's shown apart.
local PARTS = {
  qde = { "qdeBar", "qdeBadge", "qdeQ", "systemQde", "dayQde" },
  start = {
    "startLine", "startShine", "startBar", "startBadge", "startSticker", "startMenu", "startArrowCover", "startQ",
    "startClock", "startClockName", "systemStart", "dayStart",
  },
  ucde = { "ucdeDay", "systemUcde", "dayUcde" },
}

local seen = {}
-- The package each icon opens, by id.
local icons = {}
local workspace = 1

-- What a package goes by: on START, a name anybody would know, when it has one.
local function called(package)
  return desk.layout(desk.distro().included) == "start" and package.familiar or package.name
end

local function status(distro)
  local drive = desk.drive
  local text = words.driving:format(distro.name .. " " .. distro.version + 1 .. ".0")
  if drive.took == 0 then
    return text
  elseif drive.count == 0 then
    return text .. words.drive_found_none
  end
  return text .. (drive.count == 1 and words.drive_found_one or words.drive_found:format(drive.count))
end

-- The packages in the distro, as many as there are icons for.
local function included()
  local found = {}
  for _, package in ipairs(rules.packages) do
    if desk.distro().included[package.id] and #found < ICONS then
      table.insert(found, package)
    end
  end
  return found
end

local function show()
  local distro = desk.distro()
  local now = desk.layout(distro.included)
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Wall", distro.look.accent == accent)
  end
  for desktop, parts in pairs(PARTS) do
    for _, part in ipairs(parts) do
      ui.set_shown(part, desktop == now)
    end
  end
  ui.set_window_area(now .. "Room")
  ui.set_shown("mark", now ~= "start")
  desk.show_logo(ui, now == "start", distro.version + 1)
  ui.set_image("startSticker", desk.sticker(distro.look))
  ui.set_shown("ucdePanelLight", now == "ucde" and distro.look.mode == "light")
  ui.set_shown("ucdePanelDark", now == "ucde" and distro.look.mode == "dark")
  ui.set_text("status", status(distro))
  for _, ending in ipairs({ "Qde", "Start", "Ucde" }) do
    ui.set_text("system" .. ending, distro.name)
  end
  ui.set_text("dayQde", words.day:format(distro.day))
  ui.set_text("dayStart", tostring(distro.day))
  ui.set_text("dayUcde", tostring(distro.day))

  icons = included()
  local rows = {}
  for _, package in ipairs(icons) do
    local name = called(package)
    table.insert(rows, { name = package.id, title = name, detail = name ~= package.name and package.name or nil })
  end
  ui.set_rows("startMenu", rows)
  for index = 1, WORKSPACES do
    local key = "workspace" .. index .. "Ucde"
    ui.set_shown(key, now == "ucde")
    ui.set_value(key, index == workspace)
    ui.set_enabled(key, #icons > (index - 1) * WORKSPACE_ICONS)
  end
  if now == "ucde" then
    local first = (workspace - 1) * WORKSPACE_ICONS + 1
    icons = table.move(icons, first, first + WORKSPACE_ICONS - 1, 1, {})
  end
  for index = 1, ICONS do
    local package = icons[index]
    ui.set_shown("icon" .. index, package ~= nil)
    ui.set_shown("caption" .. index, package ~= nil)
    if package then
      ui.set_text("icon" .. index, package.name:sub(1, 1))
      ui.set_text("caption" .. index, called(package))
    end
  end
end

local function open(package)
  desk.trying = package.id
  desk.changed()
  local name = called(package)
  game.open("app.uix", name == package.name and name or words.familiar_title:format(name, package.name))
end

function on_open()
  workspace = 1
  show()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end

function on_press(it)
  if it.name == "back" then
    -- It's told on_open again, which puts its own look back and Studio in front.
    game.open("desktop.uix")
  elseif it.name == "different" then
    game.open("different.uix", words.different)
  elseif it.name:find("^workspace") then
    workspace = tonumber(it.name:match("%d+"))
    show()
  else
    open(icons[tonumber(it.name:match("%d+"))])
  end
end

-- Something was chosen from START's menu, which forgets it, so it can be chosen again.
function on_change(it)
  ui.set_value("startMenu", nil)
  for _, package in ipairs(icons) do
    if package.id == it.value then
      open(package)
    end
  end
end
