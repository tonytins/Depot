-- The emulator: the whole screen of the distro's next release, under a strip that goes back. The player's own computer is
-- put away meanwhile, and no days go by.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

-- How many icons the document has.
local ICONS = 24

local seen = {}
-- The package each icon opens, by id.
local icons = {}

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

local function show()
  local distro = desk.distro()
  local is_low = desk.layout(distro.included) == "low"
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Wall", distro.look.accent == accent)
  end
  for _, part in ipairs({ "topBar", "launcher", "system", "day" }) do
    ui.set_shown(part, not is_low)
  end
  for _, part in ipairs({ "lowBar", "lowBadge", "lowQ", "systemLow", "dayLow" }) do
    ui.set_shown(part, is_low)
  end
  ui.set_window_area(is_low and "lowRoom" or "room")
  ui.set_text("status", status(distro))
  for _, suffix in ipairs({ "", "Low" }) do
    ui.set_text("system" .. suffix, distro.name)
    ui.set_text("day" .. suffix, words.day:format(distro.day))
  end

  icons = {}
  for _, package in ipairs(rules.packages) do
    if distro.included[package.id] and #icons < ICONS then
      table.insert(icons, package)
    end
  end
  for index = 1, ICONS do
    local package = icons[index]
    ui.set_shown("icon" .. index, package ~= nil)
    ui.set_shown("caption" .. index, package ~= nil)
    if package then
      ui.set_text("icon" .. index, package.name:sub(1, 1))
      ui.set_text("caption" .. index, package.name)
    end
  end
end

function on_open()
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
  else
    local package = icons[tonumber(it.name:match("%d+"))]
    desk.trying = package.id
    desk.changed()
    game.open("app.uix", package.name)
  end
end
