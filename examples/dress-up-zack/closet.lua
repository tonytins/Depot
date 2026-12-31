-- The closet. The arrows don't change anything yet.

memory = memory or { outfits = false }

-- Zack is left in separates or an outfit, whichever he was in last time.
function on_open()
  ui.set_value("outfitsItem", memory.outfits)
end

function on_press(it)
  if it.name == "separatesItem" or it.name == "outfitsItem" then
    memory.outfits = it.name == "outfitsItem"
  elseif it.name == "credits" then
    game.open("credits.uix", "Credits")
  elseif it.name == "exit" then
    game.quit()
  end
end
