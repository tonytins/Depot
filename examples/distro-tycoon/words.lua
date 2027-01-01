-- What the rules say, apart from the rules, so it can be reworded or translated by itself. %s is text and %d a whole
-- number, filled in order.

return {
  log_entry = "[Day %d] %s",

  unreleased = "Unreleased",
  rolling = "Rolling",
  version = "Version %d.0",
  version_lts = "Version %d.0 LTS",

  needs_name = "Name your distro first.",
  needs_desktop = "Add a desktop environment first.",
  rolling_ships_as_you_go = "Rolling releases ship changes as you go.",
  release_not_open = "The next release is due on day %d. Its window opens on day %d.",

  started_work = "Started work on %s.",
  released = "%d.0 of %s has been released! Time to sit back and relax.",
  released_lts = "%d.0 LTS of %s has been released! Time to sit back and relax.",
  now_rolling = "%s is rolling.",
  ships_one_fix = "It ships 1 fix.",
  ships_fixes = "It ships %d fixes.",
  dropped_packages = "News: %s broke things by dropping %s.",
  missed_date = "News: %s missed its release date.",
  missed_lts_date = "News: %s missed its LTS release date.",
  unsupported = "News: %s is no longer supported, and users are drifting away.",
  magazine_review = "Your latest version got reviewed favourably in a major magazine!",

  -- Each way to release, when it's chosen before anything has shipped, and after.
  will_use = {
    whenever = "%s will use no schedule releases.",
    rolling = "%s will use rolling releases.",
    predictable = "%s will use predictable releases.",
  },
  switches_to = {
    whenever = "News: %s switches to no schedule releases.",
    rolling = "News: %s switches to rolling releases.",
    predictable = "News: %s switches to predictable releases.",
  },
  lts_planned = "Every %dth release will be an LTS.",
  lts_dropped = "No more LTS releases are planned.",

  finish_fix_first = "Finish the fix in progress first.",
  issue_not_open = "That issue isn't open.",
  fixed = "Fixed #%d. It reaches users with the next release.",
  regressed = "regressed after the fix for #%d",
}
