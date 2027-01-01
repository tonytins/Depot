-- The lawn, and the stand on it. What the stand has is in memory, where every script in the game can see it, and it's
-- still there the next time the game is played. Money is in cents.

memory = memory or { money = 500, cups = 8, price = 100, lines = { "Opened with $5.00" } }

function on_open()
  game.open("stand.uix", "Lemonade Stand")
end

-- The counter has room for nine cups.
function on_tick()
  for cup = 1, 9 do
    ui.set_shown("cup" .. cup, cup <= memory.cups)
  end
end
