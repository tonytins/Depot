-- The book, which has what the stand bought and sold.

function on_tick()
  ui.set_text("lines", table.concat(memory.lines, "\n"))
end
