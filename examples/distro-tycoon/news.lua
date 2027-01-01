-- The news, newest first. What comes while it's open has been seen.

local desk = require("desk")
local words = require("words")

local seen = {}

local function show()
  desk.saw_news()
  local items = {}
  for _, item in ipairs(desk.news()) do
    table.insert(items, words.news_item:format(item.day, item.text))
  end
  ui.set_text("items", #items > 0 and table.concat(items, "\n\n") or words.no_news)
end

function on_open()
  show()
end

function on_tick()
  if desk.is_new(seen) then
    show()
  end
end
