-- Hubbub: what users say is wrong, and fixing it, one issue at a time.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local seen = {}
local names = {}
for _, package in ipairs(rules.packages) do
  names[package.id] = package.name
end

local function name(issue)
  return names[issue.package] or words.gone_package
end

local function picked()
  return desk.distro().open_issues[ui.value("issues") or 0]
end

local function show()
  local distro = desk.distro()
  local fixing = distro.fixing
  if fixing then
    ui.set_text("work", words.fixing_now:format(fixing.id, name(fixing), fixing.summary, desk.days(fixing.days_left)))
    ui.set_value("progress", 1 - fixing.days_left / fixing.effort)
  else
    ui.set_text("work", words.not_fixing)
    ui.set_value("progress", 0)
  end

  local rows = {}
  for _, issue in ipairs(distro.open_issues) do
    table.insert(rows, (issue.is_unreleased and words.issue_unreleased or words.issue):format(issue.id, name(issue), issue.summary, desk.days(issue.effort)))
  end
  ui.set_rows("issues", rows)
  ui.set_text("issuesLabel", #rows == 0 and words.no_issues or #rows == 1 and words.one_issue or words.issues:format(#rows))

  ui.set_enabled("fix", not fixing and picked() ~= nil)
  local waiting = #distro.fixed_issues
  if waiting > 0 then
    ui.set_text("note", words.waiting_fixes:format(waiting == 1 and words.one_fix or words.fixes:format(waiting)))
  elseif #rows == 0 then
    ui.set_text("note", "")
  else
    ui.set_text("note", fixing and words.one_at_a_time or words.pick_issue)
  end
end

local function fix()
  local issue = picked()
  if issue and rules.start_fixing(desk.distro(), issue.id) then
    desk.changed()
  end
  show()
end

function on_open()
  desk.open.hubbub = true
  desk.changed()
  show()
end

function on_close()
  desk.open.hubbub = nil
  desk.changed()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end

function on_change()
  show()
end

function on_press()
  fix()
end

function on_submit()
  fix()
end
