-- A package, open in the emulator, and what's wrong with it. The window is the same one whichever is open.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

-- How many issues there's room for.
local SHOWN = 3

local seen = {}

local function show()
  local id = desk.trying
  for _, package in ipairs(rules.packages) do
    if package.id == id then
      ui.set_text("about", package.description)
    end
  end
  local lines, new = {}, 0
  for _, issue in ipairs(desk.distro().open_issues) do
    if issue.package == id then
      -- What has just turned up goes first.
      local is_new = desk.drive.found[issue.id]
      local line = (is_new and words.app_is_new or words.app_is_known):format(issue.summary, issue.id)
      new = new + (is_new and 1 or 0)
      table.insert(lines, is_new and new or #lines + 1, line)
    end
  end
  if #lines > SHOWN then
    local more = words.app_has_more:format(#lines - SHOWN + 1)
    lines = table.move(lines, 1, SHOWN - 1, 1, {})
    table.insert(lines, more)
  end
  ui.set_text("found", #lines > 0 and table.concat(lines, "\n") or words.app_is_fine)
end

function on_open()
  show()
end

function on_tick()
  -- It was left open in an earlier test drive, and has been taken out since.
  if not desk.distro().included[desk.trying] then
    game.close()
  elseif desk.is_new(seen) then
    show()
  end
end
