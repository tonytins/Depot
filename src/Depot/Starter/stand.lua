-- Running the stand: what a cup costs, making more, and the customers, who come by on their own.

-- The lowest price still pays for the next batch, so the stand can't go broke.
local BATCH = 10
local BATCH_COST = 200

-- A low price brings the next customer sooner, in seconds.
local function wait()
  return 1 + memory.price / 50
end

local until_customer = wait()

local function dollars(cents)
  return string.format("$%.2f", cents / 100)
end

-- Writes in the book, the newest line first.
local function note(line)
  table.insert(memory.lines, 1, line)
  memory.lines[51] = nil
end

local function show()
  ui.set_text("money", dollars(memory.money))
  ui.set_text("cups", "Cups left: " .. memory.cups)
  ui.set_value("price", memory.price)
  ui.set_text("priceValue", dollars(memory.price))
  local can_squeeze = memory.money >= BATCH_COST
  ui.set_enabled("squeeze", can_squeeze)
  if can_squeeze then
    ui.set_text("cost", BATCH .. " more cups for " .. dollars(BATCH_COST))
  else
    ui.set_text("cost", "You need " .. dollars(BATCH_COST) .. " for lemons")
  end
end

function on_open()
  show()
end

function on_tick(it)
  until_customer = until_customer - it.seconds
  if until_customer > 0 then
    return
  end
  until_customer = wait()
  if memory.cups > 0 then
    memory.cups = memory.cups - 1
    memory.money = memory.money + memory.price
    note("Sold a cup for " .. dollars(memory.price))
    show()
  end
end

function on_change(it)
  if it.name == "price" then
    memory.price = it.value
    show()
  end
end

function on_press(it)
  if it.name == "squeeze" then
    memory.money = memory.money - BATCH_COST
    memory.cups = memory.cups + BATCH
    note("Bought lemons for " .. dollars(BATCH_COST))
    show()
  elseif it.name == "book" then
    game.open("book.uix", "The Book")
  end
end

-- Closing the window closes the stand, so it's asked about first.
function on_close()
  game.open("question.uix", "Closing Time")
end
