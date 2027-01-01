-- Studio: where the distro is made. Every change is to the next release, and can be undone until that's out.

local desk = require("desk")
local rules = require("rules")
local words = require("words")

local CYCLES = { "whenever", "predictable", "rolling" }
-- How many changes the side has room for.
local CHANGES_SHOWN = 6

local seen = {}
-- What the two lists of software show, in order, and the package that's picked.
local lists = { available = {}, included = {} }
local picked
-- The distro that's showing, which is another one once the player starts over.
local shown

local by_id, desktops = {}, {}
for _, package in ipairs(rules.packages) do
  by_id[package.id] = package
  if package.type == "desktopEnvironment" then
    table.insert(desktops, package)
  end
end

-- The side

local function show_changes(distro)
  local latest = distro.latest
  if not latest then
    ui.set_text("changesTitle", words.nothing_shipped)
    ui.set_text("changes", words.nothing_to_compare)
    return
  end
  ui.set_text("changesTitle", distro.cycle == "rolling" and words.not_shipped or words.since:format(latest.version))
  local lines = desk.changes()
  if #lines > CHANGES_SHOWN then
    local more = words.more_changes:format(#lines - CHANGES_SHOWN + 1)
    lines = table.move(lines, 1, CHANGES_SHOWN - 1, 1, {})
    table.insert(lines, more)
  end
  ui.set_text("changes", #lines > 0 and table.concat(lines, "\n") or words.nothing_changed)
end

local function show_side(distro)
  ui.set_text("distroName", distro.name ~= "" and distro.name or words.no_name)
  if distro.cycle == "rolling" then
    ui.set_text("distroVersion", distro.latest and words.rolling or words.next_rolling)
  else
    ui.set_text("distroVersion", words.next_version:format(distro.version + 1))
  end
  local totals = rules.totals(distro)
  ui.set_property("users", "value", desk.figure(distro.users))
  ui.set_property("stars", "value", desk.figure(distro.stars))
  ui.set_property("packages", "value", tostring(totals.packages))
  ui.set_property("appeal", "value", tostring(totals.appeal))
  ui.set_property("nerdCred", "value", tostring(totals.nerd_cred))
  ui.set_property("bugginess", "value", tostring(totals.bugginess))
  show_changes(distro)
  ui.set_enabled("undo", desk.can_undo())
end

-- Start

local function figures(package)
  return words.figures:format(package.appeal, package.nerdCred, package.bugginess)
end

-- The bases and desktops to choose from, as rows for parts/choice.uix.
local function bases(distro)
  local rows = {}
  for _, base in ipairs(rules.bases) do
    table.insert(rows, { name = base.id, set = {
      title = base.name, about = base.description, chosen = distro.base == base.id, usable = not distro.latest,
    } })
  end
  return rows
end

local function desktop_rows(distro)
  local rows = {}
  for _, package in ipairs(desktops) do
    table.insert(rows, { name = package.id, set = {
      title = package.name, about = package.description, figures = figures(package), chosen = distro.included[package.id] == true,
    } })
  end
  return rows
end

local function show_start(distro)
  ui.set_text("setName", distro.name == "" and words.name_it or words.rename)
  ui.set_text("nameNote", distro.name == "" and words.name_starts or "")
  ui.set_rows("bases", bases(distro))
  ui.set_rows("desktops", desktop_rows(distro))
  ui.set_text("desktopNote", distro.latest and words.desktop_note or words.base_note)
end

-- Makes one desktop the only one.
local function choose_desktop(id)
  desk.change(function(distro)
    for _, package in ipairs(desktops) do
      rules.set_included(distro, package.id, package.id == id)
    end
  end)
end

-- Software

local function show_picked(distro)
  local package = by_id[picked]
  if not package then
    ui.set_text("packageName", words.pick_package)
    ui.set_text("packageAbout", "")
    ui.set_text("packageFigures", "")
    ui.set_text("toggle", words.add)
    ui.set_enabled("toggle", false)
    return
  end
  ui.set_text("packageName", package.name)
  ui.set_text("packageAbout", package.description .. (package.preinstalled and words.preinstalled or ""))
  ui.set_text("packageFigures", words.package_figures:format(
    words.types[package.type], package.appeal, package.nerdCred, package.bugginess, desk.figure(package.hubbub.stars)
  ))
  ui.set_text("toggle", distro.included[picked] and words.remove or words.add)
  ui.set_enabled("toggle", not package.preinstalled)
end

local function show_software(distro)
  lists = { available = {}, included = {} }
  local rows = { available = {}, included = {} }
  local at
  for _, package in ipairs(rules.packages) do
    local name = distro.included[package.id] and "included" or "available"
    table.insert(lists[name], package.id)
    table.insert(rows[name], package.name)
    if package.id == picked then
      at = { list = name, row = #rows[name] }
    end
  end
  for name, list in pairs(rows) do
    ui.set_rows(name, list)
    ui.set_value(name, at and at.list == name and at.row or nil)
  end
  ui.set_text("includedLabel", distro.name == "" and words.included_unnamed or words.included:format(distro.name))
  show_picked(distro)
end

-- Moves the picked package to the other list, and picks the one after it, so several can be moved in a row.
local function toggle()
  local package = by_id[picked]
  if not package or package.preinstalled then
    return
  end
  local was = desk.distro().included[picked] == true
  local list = lists[was and "included" or "available"]
  local next_up
  for row, id in ipairs(list) do
    if id == picked then
      next_up = list[row + 1] or list[row - 1]
    end
  end
  local moved = picked
  picked = next_up or picked
  desk.change(function(distro)
    rules.set_included(distro, moved, not was)
  end)
end

-- Configuration

local function show_configuration(distro)
  ui.set_rows("accents", desk.accents(distro.look.accent))
  for _, mode in ipairs(rules.modes) do
    ui.set_value(mode, distro.look.mode == mode)
  end
  ui.set_text("previewLabel", distro.name ~= "" and distro.name or words.no_name)
  ui.set_image("preview", desk.preview(distro.look, desk.layout(distro.included)))
  for _, cycle in ipairs(CYCLES) do
    ui.set_value(cycle, distro.cycle == cycle)
    ui.set_enabled(cycle, distro.name ~= "")
  end
  ui.set_text("cycleNote", distro.name == "" and words.needs_name
    or words.cycle_notes[distro.cycle]:format(rules.numbers.release_interval))
  ui.set_value("lts", distro.includes_lts)
  ui.set_enabled("lts", distro.cycle == "predictable")
  ui.set_text("cycleCost", distro.latest and words.switch_cost:format(rules.numbers.cycle_switch_buzz) or "")
end

-- Build

local function when_due(distro)
  local left = distro.due_day - distro.day
  if left > 0 then
    return words.due_in:format(distro.due_day, desk.days(left))
  end
  return left == 0 and words.due_today or words.overdue:format(distro.due_day)
end

local function was_released_today(distro)
  return distro.cycle ~= "rolling" and distro.latest ~= nil and distro.latest.day == distro.day
end

local function build_note(distro)
  local latest = distro.latest
  if distro.cycle == "rolling" then
    return words.cycle_notes.rolling
  elseif distro.cycle == "predictable" then
    return when_due(distro)
  elseif latest and distro.day - latest.day < rules.numbers.release_interval and not was_released_today(distro) then
    local since = distro.day - latest.day
    return (since < rules.numbers.hasty_days and words.release_hasty or words.release_soon):format(desk.days(since))
  end
  return ""
end

local function fixes(count)
  return count == 0 and words.no_fixes or count == 1 and words.one_fix or words.fixes:format(count)
end

local function drive_note(distro)
  local days = rules.drive_days(distro)
  if days == 0 then
    return words.drive_is_free
  elseif distro.cycle == "predictable" and distro.day <= distro.due_day and distro.day + days > distro.due_day then
    return words.drive_is_late:format(desk.days(days))
  end
  return words.drive_takes:format(desk.days(days))
end

local function show_build(distro)
  local name = distro.name ~= "" and distro.name or words.your_distro
  if distro.cycle == "rolling" then
    ui.set_text("buildTitle", words.rolling_title:format(name))
    ui.set_text("release", words.rolls_by_itself)
  else
    ui.set_text("buildTitle", (rules.next_is_lts(distro) and words.next_title_lts or words.next_title):format(name, distro.version + 1))
    ui.set_text("release", words.release:format(distro.version + 1))
  end
  ui.set_text("buildNote", build_note(distro))

  local problem = rules.release_problem(distro)
  local today = was_released_today(distro)
  -- A second click would put out another with nothing in it.
  ui.set_enabled("release", not problem and not today)
  if today then
    ui.set_text("releaseNote", desk.message or words.released_today)
  else
    ui.set_text("releaseNote", problem or words.release_ready)
  end

  problem = rules.drive_problem(distro)
  ui.set_enabled("drive", not problem)
  ui.set_text("driveNote", problem or drive_note(distro))

  local added, dropped = rules.changes(distro)
  ui.set_property("fixed", "value", tostring(#distro.fixed_issues))
  ui.set_property("known", "value", tostring(#distro.open_issues + (distro.fixing and 1 or 0)))
  ui.set_property("added", "value", tostring(distro.latest and #added or rules.totals(distro).packages))
  ui.set_property("dropped", "value", tostring(#dropped))

  local rows = {}
  for _, release in ipairs(distro.releases) do
    local version = (release.is_lts and words.version_lts or words.version):format(release.version)
    table.insert(rows, words.past_release:format(version, release.day, fixes(release.fixes)))
  end
  ui.set_rows("releases", rows)
end

-- What happens

local function show()
  local distro = desk.distro()
  if distro ~= shown then
    shown, picked = distro, nil
    ui.set_text("newName", distro.name)
  end
  show_side(distro)
  show_start(distro)
  show_software(distro)
  show_configuration(distro)
  show_build(distro)
end

function on_open()
  desk.open.studio = true
  desk.changed()
  show()
end

function on_close()
  desk.open.studio = nil
  desk.changed()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end

function on_press(it)
  -- What's pressed in a row is such as bases/everyday/choose.
  local kind, chosen = it.name:match("^(%l+)/(%l+)/choose$")
  if it.name == "undo" then
    desk.undo()
  elseif kind == "desktops" then
    choose_desktop(chosen)
  elseif kind == "bases" then
    desk.change(function(distro) rules.set_base(distro, chosen) end)
  elseif kind == "accents" then
    desk.change(function(distro) rules.set_look(distro, "accent", chosen) end)
  elseif it.name == "toggle" then
    toggle()
  elseif it.name == "release" then
    desk.release()
  elseif it.name == "drive" then
    if desk.test_drive() then
      game.set_look(desk.appearance(desk.distro().look))
      game.open("emulator.uix")
    end
  elseif it.name == "light" or it.name == "dark" then
    desk.change(function(distro) rules.set_look(distro, "mode", it.name) end)
  elseif words.cycle_notes[it.name] then
    rules.set_cycle(desk.distro(), it.name)
    desk.changed()
  end
  show()
end

function on_change(it)
  if it.name == "lts" then
    rules.set_includes_lts(desk.distro(), it.value)
    desk.changed()
  elseif lists[it.name] then
    picked = lists[it.name][it.value]
    local other = it.name == "included" and "available" or "included"
    ui.set_value(other, nil)
    show_picked(desk.distro())
  end
end

function on_submit(it)
  if it.name == "naming" then
    local named, problem = rules.name_distro(desk.distro(), it.texts.newName)
    desk.changed()
    show()
    if named then
      ui.set_text("newName", desk.distro().name)
    else
      ui.set_text("nameNote", problem)
    end
  elseif lists[it.name] then
    toggle()
    show()
  end
end
