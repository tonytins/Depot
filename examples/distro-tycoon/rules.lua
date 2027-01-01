-- The rules: packages, issues, releases, and the days going by. Nothing here knows of a window.
--
-- Everything that changes is in one table, made by rules.new, which every other function is given first. It holds only
-- text, numbers, and tables of them, so it can be kept in memory. Read it freely, but change it only through these.
--
-- What the player can be refused returns nil and why. A name that isn't a package or a cycle is a mistake in a script.

local words = require("words")
local repository = game.data("packages.json")

local rules = {}

-- What can be in a distro, by name.
rules.packages = repository.packages

-- What a distro can start from, each a name for a few of those packages.
rules.bases = repository.bases

-- The numbers behind the rules. They're balanced together, over two years of play, so changing one can upset the rest.
rules.numbers = {
  log_limit = 500,
  news_limit = 10,
  open_issue_limit = 60,
  -- The chance of an issue each day, for each point of a shipped package's bugginess.
  issue_chance = 0.005,
  -- This many users double how often issues arrive.
  users_doubling_issues = 2000,
  -- This many users add one more lost each day for each bug they have.
  users_per_bug_cost = 800,
  -- This many users in a thousand move on each day, whatever it's like.
  users_moving_on = 3,
  -- How much of a bug is left, to users, once it's fixed and waiting for a release.
  waiting_fix_percent = 25,
  users_per_star = 250,
  -- What each point of buzz adds to the users who come each day, or takes away below nothing.
  buzz_percent = 10,
  -- There are only so many nerds. At this many users, nerd cred draws half what it did at first.
  nerds_run_out = 1000,
  -- A release with no schedule earns a point of buzz for each of these days since the last, up to a limit.
  days_per_buzz = 3,
  release_buzz_limit = 20,
  -- One this soon after the last is a nuisance instead, and costs this much.
  hasty_days = 14,
  hasty_buzz = 5,
  -- What a predictable release earns: on time, as an LTS, and late.
  scheduled_buzz = 24,
  lts_buzz = 30,
  late_buzz = 5,
  -- The most that fixes earn in a day on a rolling distro, a point each.
  rolling_buzz_limit = 1,
  regression_chance = 0.3,
  -- A package is new until it has shipped. This is the chance that each point of its bugginess is a bug in it.
  new_bug_chance = 1,
  -- The chance, each day, that users notice one of those once it has shipped.
  notice_chance = 0.05,
  -- A test drive's days, and its chance of finding each bug in what's new.
  drive_days = 3,
  drive_find_chance = 0.7,
  release_interval = 60,
  release_window = 14,
  lts_every = 4,
  standard_support = 120,
  lts_support = 360,
  unsupported_loss_percent = 1,
  cycle_switch_buzz = 10,
  missed_date_buzz = 20,
  breaking_change_buzz = 15,
  -- A magazine may review the distro one day in this many, once it has been this long since the last review.
  days_per_review = 34,
  days_between_reviews = 60,
  review_buzz = 10,
  releases_kept = 20,
}

-- What a distro can look like.
rules.accents = { "teal", "plum", "rust", "blue", "slate" }
rules.modes = { "light", "dark" }
local numbers = rules.numbers

local by_id = {}
for _, package in ipairs(rules.packages) do
  by_id[package.id] = package
end

local bases = {}
for _, base in ipairs(rules.bases) do
  bases[base.id] = base
end

local function copy(from)
  local copied = {}
  for key, value in pairs(from) do
    copied[key] = value
  end
  return copied
end

local function has(list, value)
  for _, each in ipairs(list) do
    if each == value then
      return true
    end
  end
  return false
end

-- Writes in the log, and in the news when it's too big to leave there. A game nobody is watching can't pile either up.
local function record(state, message, is_news)
  table.insert(state.log, words.log_entry:format(state.day, message))
  if #state.log > numbers.log_limit then
    table.remove(state.log, 1)
  end
  if is_news then
    table.insert(state.news, message)
    if #state.news > numbers.news_limit then
      table.remove(state.news, 1)
    end
  end
end

-- A game that's just begun, with nothing made yet.
function rules.new()
  local included = {}
  for _, package in ipairs(rules.packages) do
    if package.preinstalled then
      included[package.id] = true
    end
  end
  return {
    day = 0,
    name = "",
    version = 0,
    users = 0,
    stars = 0,
    -- Excitement, which fades a little each day, and can be below nothing.
    buzz = 0,
    -- What has happened, oldest first.
    log = {},
    -- What's too big to leave in the log, oldest first, until rules.take_news takes it.
    news = {},
    -- The packages chosen for the next release, by id.
    included = included,
    -- What it started from, by id, or nil when that isn't known.
    base = rules.bases[1].id,
    -- What the next release looks like. It changes nothing but that.
    look = { accent = "teal", mode = "light" },
    -- How it releases: "whenever" the player likes, "rolling" a day after each change, or "predictable", on a schedule.
    cycle = "whenever",
    -- Whether every fourth predictable release is an LTS.
    includes_lts = false,
    scheduled_releases = 0,
    -- The day the next predictable release is due.
    due_day = nil,
    missed_due_day = false,
    -- What users have: its version, the day it shipped, whether it's an LTS, and its look, and its packages, by id.
    latest = nil,
    -- Every release but a rolling one, oldest first, with its version, day, and how many fixes it had.
    releases = {},
    told_of_end_of_support = false,
    -- The day a magazine last reviewed it, or nil when none has.
    reviewed_day = nil,
    -- Issues waiting for a fix, oldest first, each with its id, package, summary, and days of effort.
    open_issues = {},
    -- The one being fixed, with the days_left on it.
    fixing = nil,
    -- Fixes users won't have until the next release.
    fixed_issues = {},
    last_issue_id = 0,
    -- The new packages that have been test driven, by id, and the bugs in them it didn't find.
    tested = {},
    missed = {},
    -- The bugs users have and haven't noticed yet, each with its package and summary.
    unnoticed = {},
  }
end

-- Gives a game saved before there were test drives what it's missing.
function rules.update(state)
  state.tested = state.tested or {}
  state.missed = state.missed or {}
  state.unnoticed = state.unnoticed or {}
end

-- The distro

-- Names the distro, which starts its project, or renames it.
function rules.name_distro(state, name)
  name = name:match("^%s*(.-)%s*$")
  if name == "" then
    return nil, words.needs_name
  end
  if name == state.name then
    return true
  end
  record(state, state.name == "" and words.started_work:format(name) or words.renamed:format(state.name, name))
  state.name = name
  return true
end

-- Puts a package in the next release, or takes it out. One that's preinstalled always stays.
function rules.set_included(state, id, included)
  local package = by_id[id] or error("there's no package '" .. tostring(id) .. "'", 2)
  if not package.preinstalled then
    state.included[id] = included or nil
  end
end

-- Starts the next release over from a base, with its packages and whatever desktop it has. It's settled once it has shipped.
function rules.set_base(state, id)
  local base = bases[id] or error("there's no base '" .. tostring(id) .. "'", 2)
  if state.latest then
    return nil, words.base_is_settled
  end
  for _, package in ipairs(rules.packages) do
    if package.type ~= "desktopEnvironment" then
      rules.set_included(state, package.id, has(base.packages, package.id))
    end
  end
  state.base = id
  return true
end

-- The desktop that `ids`, packages by id, come up with, or nil without one. With several it's the first.
function rules.desktop(ids)
  for _, package in ipairs(rules.packages) do
    if package.type == "desktopEnvironment" and ids[package.id] then
      return package.id
    end
  end
  return nil
end

-- Changes the "accent" or "mode" the next release has.
function rules.set_look(state, part, value)
  if not has(part == "accent" and rules.accents or part == "mode" and rules.modes or {}, value) then
    error("a distro's " .. tostring(part) .. " can't be '" .. tostring(value) .. "'", 2)
  end
  state.look[part] = value
end

-- What the next release's packages come to.
function rules.totals(state)
  local totals = { packages = 0, appeal = 0, nerd_cred = 0, bugginess = 0 }
  for _, package in ipairs(rules.packages) do
    if state.included[package.id] then
      totals.packages = totals.packages + 1
      totals.appeal = totals.appeal + package.appeal
      totals.nerd_cred = totals.nerd_cred + package.nerdCred
      totals.bugginess = totals.bugginess + package.bugginess
    end
  end
  return totals
end

-- Gives the news since the last time, oldest first, and forgets it.
function rules.take_news(state)
  local news = state.news
  state.news = {}
  return news
end

-- Empties the log.
function rules.clear_log(state)
  state.log = {}
end

-- Releases

-- Whether the next release will be an LTS.
function rules.next_is_lts(state)
  return state.cycle == "predictable" and state.includes_lts
    and (state.scheduled_releases + 1) % numbers.lts_every == 0
end

-- The version as the player reads it.
function rules.version_label(state)
  if not state.latest then
    return words.unreleased
  elseif state.cycle == "rolling" then
    return words.rolling
  end
  return (state.latest.is_lts and words.version_lts or words.version):format(state.latest.version)
end

-- Why the distro can't be released now, or nil when it can.
function rules.release_problem(state)
  if state.name == "" then
    return words.needs_name
  elseif not rules.desktop(state.included) then
    return words.needs_desktop
  elseif state.cycle == "rolling" then
    return words.rolling_ships_as_you_go
  elseif state.cycle == "predictable" then
    local opens = state.due_day - numbers.release_window
    if state.day < opens then
      return words.release_not_open:format(state.due_day, opens)
    end
  end
  return nil
end

-- The day the latest release stops being supported, or nil when nothing promises it.
function rules.support_end_day(state)
  if state.cycle ~= "predictable" or not state.latest then
    return nil
  end
  return state.latest.day + (state.latest.is_lts and numbers.lts_support or numbers.standard_support)
end

-- The names of the packages the next release adds to what users have, and of those it drops, in order.
function rules.changes(state)
  local added, dropped = {}, {}
  if state.latest then
    for _, package in ipairs(rules.packages) do
      local was, is = state.latest.packages[package.id], state.included[package.id]
      if is and not was then
        table.insert(added, package.name)
      elseif was and not is then
        table.insert(dropped, package.name)
      end
    end
  end
  return added, dropped
end

-- The bugs a new package comes with, no two the same.
local function new_bugs(package)
  local bugs = {}
  local summaries = copy(repository.issueTemplates)
  for _ = 1, math.min(package.bugginess, #summaries) do
    if math.random() < numbers.new_bug_chance then
      local summary = table.remove(summaries, math.random(#summaries))
      table.insert(bugs, { package = package.id, summary = summary })
    end
  end
  return bugs
end

-- The packages in the next release that users haven't had.
local function new_packages(state)
  local new = {}
  for _, package in ipairs(rules.packages) do
    if state.included[package.id] and not (state.latest and state.latest.packages[package.id]) then
      table.insert(new, package)
    end
  end
  return new
end

-- Gives users the bugs in what's new: what a test drive found, what it missed, and all there is in what had none.
local function ship_bugs(state)
  for _, package in ipairs(new_packages(state)) do
    if not state.tested[package.id] then
      table.move(new_bugs(package), 1, package.bugginess, #state.unnoticed + 1, state.unnoticed)
    end
  end
  table.move(state.missed, 1, #state.missed, #state.unnoticed + 1, state.unnoticed)
  -- What was found in a package that isn't in it after all is nobody's problem.
  local open = {}
  for _, issue in ipairs(state.open_issues) do
    if not issue.is_unreleased or state.included[issue.package] then
      issue.is_unreleased = nil
      table.insert(open, issue)
    end
  end
  state.open_issues = open
  if state.fixing and state.fixing.is_unreleased then
    if state.included[state.fixing.package] then
      state.fixing.is_unreleased = nil
    else
      state.fixing = nil
    end
  end
  state.tested, state.missed = {}, {}
end

local function ship(state, is_lts)
  ship_bugs(state)
  state.latest = {
    version = state.version, day = state.day, is_lts = is_lts, packages = copy(state.included), look = copy(state.look),
  }
end

-- Releases the next version, with the chosen packages and the fixes so far, and gives what to tell the player.
function rules.release(state)
  local problem = rules.release_problem(state)
  if problem then
    return nil, problem
  end
  local last = state.latest
  local is_lts = rules.next_is_lts(state)
  local _, dropped = rules.changes(state)

  if state.cycle == "whenever" then
    -- Releasing again soon is less exciting.
    local days_since = last and state.day - last.day or numbers.release_interval
    state.buzz = state.buzz + (days_since < numbers.hasty_days and -numbers.hasty_buzz
      or math.min(numbers.release_buzz_limit, days_since // numbers.days_per_buzz))
  else
    state.buzz = state.buzz + (state.missed_due_day and numbers.late_buzz or is_lts and numbers.lts_buzz or numbers.scheduled_buzz)
    state.scheduled_releases = state.scheduled_releases + 1
    state.missed_due_day = false
    repeat
      state.due_day = state.due_day + numbers.release_interval
    until state.due_day > state.day
  end

  state.version = state.version + 1
  ship(state, is_lts)
  state.told_of_end_of_support = false

  local message = (is_lts and words.released_lts or words.released):format(state.version, state.name)
  local fixes = #state.fixed_issues
  state.fixed_issues = {}
  table.insert(state.releases, { version = state.version, day = state.day, is_lts = is_lts, fixes = fixes })
  if #state.releases > numbers.releases_kept then
    table.remove(state.releases, 1)
  end
  if fixes == 1 then
    message = message .. " " .. words.ships_one_fix
  elseif fixes > 1 then
    message = message .. " " .. words.ships_fixes:format(fixes)
  end
  record(state, message)

  -- Nobody was promised anything without a schedule.
  if state.cycle == "predictable" and #dropped > 0 then
    local times = (is_lts or last.is_lts) and 2 or 1
    state.buzz = state.buzz - numbers.breaking_change_buzz * times
    record(state, words.dropped_packages:format(state.name, table.concat(dropped, ", ")), true)
  end
  return message
end

-- Changes how the distro releases. Once it has shipped, that's news, and costs buzz.
function rules.set_cycle(state, cycle)
  if not words.will_use[cycle] then
    error("there's no cycle '" .. tostring(cycle) .. "'", 2)
  elseif state.name == "" then
    return nil, words.needs_name
  elseif cycle == state.cycle then
    return true
  end
  state.cycle = cycle
  state.due_day = cycle == "predictable" and state.day + numbers.release_interval or nil
  state.missed_due_day = false
  if state.latest then
    state.buzz = state.buzz - numbers.cycle_switch_buzz
    record(state, words.switches_to[cycle]:format(state.name), true)
  else
    record(state, words.will_use[cycle]:format(state.name))
  end
  return true
end

-- Chooses whether a schedule has LTS releases. Without a schedule there's nothing to choose.
function rules.set_includes_lts(state, includes)
  if state.cycle ~= "predictable" or includes == state.includes_lts then
    return
  end
  state.includes_lts = includes
  record(state, includes and words.lts_planned:format(numbers.lts_every) or words.lts_dropped)
end

-- Issues

-- Starts fixing an open issue.
function rules.start_fixing(state, issue_id)
  if state.fixing then
    return nil, words.finish_fix_first
  end
  for index, issue in ipairs(state.open_issues) do
    if issue.id == issue_id then
      table.remove(state.open_issues, index)
      issue.days_left = issue.effort
      state.fixing = issue
      return true
    end
  end
  return nil, words.issue_not_open
end

-- Opens an issue. `is_unreleased` is for one that users don't have yet.
local function open_issue(state, package_id, summary, is_unreleased)
  -- A saved game can have a package that's gone from the list since.
  local package = by_id[package_id]
  state.last_issue_id = state.last_issue_id + 1
  table.insert(state.open_issues, {
    id = state.last_issue_id,
    package = package_id,
    summary = summary,
    effort = 1 + math.random(0, math.min(4, package and package.bugginess or 1)),
    is_unreleased = is_unreleased or nil,
  })
  return state.last_issue_id
end

-- Days

local function progress_fix(state)
  local issue = state.fixing
  if not issue then
    return
  end
  issue.days_left = issue.days_left - 1
  if issue.days_left <= 0 then
    issue.days_left = nil
    state.fixing = nil
    table.insert(state.fixed_issues, issue)
    record(state, words.fixed:format(issue.id), true)
  end
end

local function ship_rolling(state)
  if not rules.desktop(state.included) then
    return
  end
  if not state.latest then
    state.version = math.max(state.version, 1)
    record(state, words.now_rolling:format(state.name), true)
  end
  ship(state, false)

  local shipped = state.fixed_issues
  state.fixed_issues = {}
  state.buzz = state.buzz + math.min(numbers.rolling_buzz_limit, #shipped)
  for _, issue in ipairs(shipped) do
    if math.random() < numbers.regression_chance then
      open_issue(state, issue.package, words.regressed:format(issue.id))
    end
  end
end

-- Lets users come across the bugs that shipped.
local function notice_bugs(state)
  for index = #state.unnoticed, 1, -1 do
    local bug = state.unnoticed[index]
    if not state.latest.packages[bug.package] then
      table.remove(state.unnoticed, index)
    elseif #state.open_issues < numbers.open_issue_limit and math.random() < numbers.notice_chance then
      table.remove(state.unnoticed, index)
      open_issue(state, bug.package, bug.summary)
    end
  end
end

local function report_issues(state)
  local boost = 1 + state.users / numbers.users_doubling_issues
  for _, package in ipairs(rules.packages) do
    if state.latest.packages[package.id] and package.bugginess > 0 then
      if #state.open_issues >= numbers.open_issue_limit then
        return
      end
      if math.random() < math.min(0.5, package.bugginess * numbers.issue_chance * boost) then
        local summaries = repository.issueTemplates
        open_issue(state, package.id, summaries[math.random(#summaries)])
      end
    end
  end
end

-- What the bugs users have count for. One counts whether or not it has been noticed, less once it's fixed and on its way,
-- and not at all when a test drive found it and it hasn't shipped.
local function users_bugs(state)
  local function count(issues)
    local bugs = 0
    for _, issue in ipairs(issues) do
      bugs = bugs + (issue.is_unreleased and 0 or 1)
    end
    return bugs
  end
  return #state.unnoticed + count(state.open_issues) + count({ state.fixing })
    + count(state.fixed_issues) * numbers.waiting_fix_percent / 100
end

local function update_users(state)
  local appeal, nerd_cred = 0, 0
  for _, package in ipairs(rules.packages) do
    if state.latest.packages[package.id] then
      appeal = appeal + package.appeal
      nerd_cred = nerd_cred + package.nerdCred
    end
  end
  local potential = appeal + nerd_cred * numbers.nerds_run_out / (numbers.nerds_run_out + state.users)
  local gain = math.floor(math.random() * potential / 2 * (1 + state.buzz * numbers.buzz_percent / 100))

  local bugs = users_bugs(state)
  local loss = math.ceil(bugs * (1 + state.users // numbers.users_per_bug_cost))
  if state.cycle == "predictable" and state.latest.is_lts then
    loss = loss // 2
  end
  loss = loss + state.users * numbers.users_moving_on // 1000
  local support_ends = rules.support_end_day(state)
  if support_ends and state.day > support_ends then
    loss = loss + state.users * numbers.unsupported_loss_percent // 100
  end
  state.users = math.max(0, state.users + gain - loss)
end

local function check_schedule(state)
  if state.cycle ~= "predictable" then
    return
  end
  if state.day > state.due_day and not state.missed_due_day then
    state.missed_due_day = true
    local is_lts = rules.next_is_lts(state)
    state.buzz = state.buzz - numbers.missed_date_buzz * (is_lts and 2 or 1)
    record(state, (is_lts and words.missed_lts_date or words.missed_date):format(state.name), true)
  end
  local support_ends = rules.support_end_day(state)
  if support_ends and state.day > support_ends and not state.told_of_end_of_support then
    state.told_of_end_of_support = true
    record(state, words.unsupported:format(rules.version_label(state)), true)
  end
end

-- Whether a magazine has something to review: what users have is newer than the last review, which was a while ago.
local function can_be_reviewed(state)
  if not state.latest then
    return false
  end
  local last = state.reviewed_day
  return not last or state.latest.day >= last and state.day - last >= numbers.days_between_reviews
end

-- Moves the game on by a day. Nothing is fixed while `is_driving`.
function rules.advance_day(state, is_driving)
  state.day = state.day + 1
  if state.buzz > 0 then
    state.buzz = state.buzz - 1
  elseif state.buzz < 0 then
    state.buzz = state.buzz + 1
  end
  if not is_driving then
    progress_fix(state)
  end
  if state.cycle == "rolling" then
    ship_rolling(state)
  end
  if state.latest then
    notice_bugs(state)
    report_issues(state)
    update_users(state)
    state.stars = state.stars + math.random(0, state.users // numbers.users_per_star)
  end
  check_schedule(state)
  if can_be_reviewed(state) and math.random(numbers.days_per_review) == 1 then
    state.reviewed_day = state.day
    state.buzz = state.buzz + numbers.review_buzz
    record(state, words.magazine_review, true)
  end
end

-- Test drives

-- Why the next release can't be test driven, or nil when it can.
function rules.drive_problem(state)
  if state.name == "" then
    return words.needs_name
  elseif not rules.desktop(state.included) then
    return words.needs_desktop
  elseif state.cycle == "rolling" then
    return words.rolling_cant_wait
  end
  return nil
end

-- How many days a test drive would take. It takes none when everything in it has shipped or been driven already.
function rules.drive_days(state)
  for _, package in ipairs(new_packages(state)) do
    if not state.tested[package.id] then
      return numbers.drive_days
    end
  end
  return 0
end

-- Tries the next release before users do, and gives the ids of the issues that turned up.
function rules.test_drive(state)
  local problem = rules.drive_problem(state)
  if problem then
    return nil, problem
  end
  local found = {}
  local days = rules.drive_days(state)
  if days == 0 then
    return found
  end
  for _ = 1, days do
    rules.advance_day(state, true)
  end
  for _, package in ipairs(new_packages(state)) do
    if not state.tested[package.id] then
      state.tested[package.id] = true
      for _, bug in ipairs(new_bugs(package)) do
        if #state.open_issues < numbers.open_issue_limit and math.random() < numbers.drive_find_chance then
          table.insert(found, open_issue(state, bug.package, bug.summary, true))
        else
          table.insert(state.missed, bug)
        end
      end
    end
  end
  record(state, (#found == 1 and words.drove_one or words.drove):format(state.name, #found))
  return found
end

return rules
