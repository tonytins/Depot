-- System Settings: the player's own computer, which isn't the distro they're making.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local seen = {}

local function show()
  local distro = desk.distro()
  local system = desk.system()
  local look = desk.look(system)
  for _, accent in ipairs(rules.accents) do
    ui.set_shown(accent .. "Ring", look.accent == accent)
    ui.set_shown(accent .. "Gap", look.accent == accent)
  end
  for _, mode in ipairs(rules.modes) do
    ui.set_value(mode, look.mode == mode)
  end
  ui.set_value("picture", look.picture)
  ui.set_text("reset", words.use_own:format(desk.system_name(system)))
  ui.set_enabled("reset", desk.is_changed())
  local name = distro.name ~= "" and distro.name or words.nameless
  ui.set_text("onlyHere", (system == "home" and words.only_home or words.only_distro):format(name))

  for _, each in ipairs({ "home", "distro" }) do
    ui.set_image(each .. "Picture", desk.preview(desk.look(each)))
    ui.set_text(each .. "Name", desk.system_name(each))
    ui.set_text(each .. "Use", each == system and words.in_use or words.switch)
    ui.set_enabled(each .. "Use", each ~= system and (each == "home" or distro.latest ~= nil))
  end
  ui.set_text("homeNote", words.came_with)
  if not distro.latest then
    ui.set_text("distroNote", words.not_released)
  else
    ui.set_text("distroNote", distro.cycle == "rolling" and words.rolls or words.your_release:format(distro.latest.day))
  end
end

function on_open()
  desk.open.settings = true
  desk.changed()
  show()
end

function on_close()
  desk.open.settings = nil
  desk.changed()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end

function on_press(it)
  if it.name == "light" or it.name == "dark" then
    desk.set_look("mode", it.name)
  elseif words.colours[it.name] then
    desk.set_look("accent", it.name)
  elseif it.name == "reset" then
    desk.reset_look()
  elseif it.name == "homeUse" then
    desk.use_system("home")
  elseif it.name == "distroUse" then
    desk.use_system("distro")
  end
  show()
end

function on_change(it)
  desk.set_picture(it.value)
end
