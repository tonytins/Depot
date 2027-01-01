-- Asks before the stand closes. Staying open is the safe answer, so Enter, Escape, and the close button all mean it.

function on_open()
  ui.set_text("made", string.format("You have $%.2f in the till.", memory.money / 100))
end

local function stay_open()
  game.open("stand.uix")
end

function on_press(it)
  if it.name == "close" then
    game.quit()
  else
    game.close()
    stay_open()
  end
end

function on_close()
  stay_open()
end
