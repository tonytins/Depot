-- What's Different: what the next release changes, and the issues the test drive found.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local seen = {}
local names = {}
for _, package in ipairs(rules.packages) do
  names[package.id] = package.name
end

local function show()
  local distro = desk.distro()
  local changes = desk.changes()
  local lines = {}
  if distro.latest then
    table.insert(lines, words.since:format(distro.latest.version))
    table.insert(lines, #changes > 0 and table.concat(changes, "\n") or words.nothing_changed)
  else
    table.insert(lines, words.nothing_shipped .. ".")
  end
  if desk.drive.count > 0 then
    table.insert(lines, "\n" .. words.turned_up)
    for _, issue in ipairs(distro.open_issues) do
      if desk.drive.found[issue.id] then
        table.insert(lines, words.issue:format(issue.id, names[issue.package], issue.summary, desk.days(issue.effort)))
      end
    end
  end
  ui.set_text("items", table.concat(lines, "\n"))
end

function on_open()
  show()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end
