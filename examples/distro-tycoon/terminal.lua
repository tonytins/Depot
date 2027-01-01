-- Terminal: everything that has happened, the newest last.

local desk = require("desk")
local rules = require("rules")

-- It's wrapped again each time it changes, so it shows the end of a long log.
local LINES = 200

local seen = {}

local function show()
  local log = desk.distro().log
  ui.set_text("log", table.concat(log, "\n", math.max(1, #log - LINES + 1)))
  ui.set_enabled("clear", #log > 0)
end

function on_open()
  desk.open.terminal = true
  desk.changed()
  show()
end

function on_close()
  desk.open.terminal = nil
  desk.changed()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end

function on_press()
  rules.clear_log(desk.distro())
  desk.changed()
end
