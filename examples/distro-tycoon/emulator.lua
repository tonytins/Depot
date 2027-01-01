-- The emulator: the whole screen of the distro's next release, under a strip that goes back. The player's own computer is
-- put away meanwhile, and no days go by.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

-- The screen has room for this many columns of icons, each this long.
local COLUMNS, COLUMN_ICONS = 4, 6
-- UCDE shares them out, this many to each of its workspaces.
local WORKSPACES, WORKSPACE_ICONS = 4, 6

-- Each layout is a scene in emulator/, placed under its name.
local LAYOUTS = { "qde", "start", "ucde" }

local seen = {}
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

-- The packages in the distro, as many as there's room for.
local function included()
  local found = {}
  for _, package in ipairs(rules.packages) do
    if desk.distro().included[package.id] and #found < COLUMNS * COLUMN_ICONS then
      table.insert(found, package)
    end
  end
  return found
end

-- Packages as rows for emulator/column.uix, each with rows of its own for emulator/icon.uix.
local function columns(packages)
  local made = {}
  for index, package in ipairs(packages) do
    local column = (index - 1) // COLUMN_ICONS + 1
    made[column] = made[column] or { name = tostring(column), set = { icons = {} } }
    table.insert(made[column].set.icons, { name = package.id, set = { title = called(package), letter = package.name:sub(1, 1) } })
  end
  return made
end

local function show_start_menu(packages)
  local rows = {}
  for _, package in ipairs(packages) do
    local name = called(package)
    table.insert(rows, { name = package.id, title = name, detail = name ~= package.name and package.name or nil })
  end
  ui.set_rows("startMenu", rows)
end

local function show_workspaces(packages)
  local rows = {}
  for index = 1, WORKSPACES do
    table.insert(rows, { name = tostring(index), set = {
      title = words.workspaces[index], chosen = index == workspace, usable = #packages > (index - 1) * WORKSPACE_ICONS,
    } })
  end
  ui.set_property("ucde", "workspaces", rows)
end

local function show()
  local distro = desk.distro()
  local now = desk.layout(distro.included)
  desk.show_wallpaper(ui, distro.look, now, true, distro.version + 1)
  for _, layout in ipairs(LAYOUTS) do
    ui.set_shown(layout, layout == now)
    ui.set_property(layout, "system", distro.name)
    ui.set_property(layout, "day", layout == "qde" and words.day:format(distro.day) or distro.day)
  end
  for _, part in ipairs(desk.start_menu) do
    ui.set_shown(part, now == "start")
  end
  ui.set_property("start", "sticker", desk.sticker(distro.look))
  ui.set_property("ucde", "panel", desk.panel(distro.look, "emulator"))
  ui.set_property("strip", "status", status(distro))
  ui.set_window_area(now .. "Room")

  local packages = included()
  show_start_menu(packages)
  show_workspaces(packages)
  if now == "ucde" then
    local first = (workspace - 1) * WORKSPACE_ICONS + 1
    packages = table.move(packages, first, first + WORKSPACE_ICONS - 1, 1, {})
  end
  ui.set_rows("columns", columns(packages))
end

-- Opens a package, by its id.
local function open(id)
  for _, package in ipairs(rules.packages) do
    if package.id == id then
      desk.trying = id
      desk.changed()
      local name = called(package)
      game.open("app.uix", name == package.name and name or words.familiar_title:format(name, package.name))
    end
  end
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

-- An icon is columns/1/icons/fir/open, and a workspace ucde/workspaces/2/open.
function on_press(it)
  if it.name == "strip/back" then
    -- It's told on_open again, which puts its own look back and Studio in front.
    game.open("desktop.uix")
  elseif it.name == "strip/different" then
    game.open("different.uix", words.different)
  elseif it.name:find("^ucde/") then
    workspace = tonumber(it.name:match("(%d+)/open$"))
    show()
  else
    open(it.name:match("([^/]+)/open$"))
  end
end

-- Something was chosen from START's menu, which forgets it, so it can be chosen again.
function on_change(it)
  ui.set_value("startMenu", nil)
  open(it.value)
end
