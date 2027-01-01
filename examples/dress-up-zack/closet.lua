-- The closet: what Zack has on, and what moves. What he's wearing is in memory, by name, so clothes can be added
-- anywhere in these lists and he still has on what he did.

-- Each piece's picture, in the folder it's listed under, and what the card calls it.
local closet = {
  tops = {
    { "korm-shirt", "Korm shirt" },
    { "biker-jacket", "Biker jacket" },
    { "amtrak-hoodie", "Amtrak hoodie" },
    { "retro-shirt", "Retro shirt" },
    { "raw-shirt", "Raw shirt" },
    { "green-jacket", "Green jacket" },
    { "green-hoodie", "Green hoodie" },
    { "atomic-shirt", "Atomic shirt" },
    { "olive-cardigan", "Olive cardigan" },
    { "purple-jumper", "Purple jumper" },
    { "old-sweatshirt", "Old sweatshirt" },
    { "red-shirt", "Red shirt" },
    { "train-hoodie", "Train hoodie" },
  },
  bottoms = {
    { "jeans", "Jeans" },
    { "beat-up-jeans", "Beat-up jeans" },
    { "dj-shorts", "DJ shorts" },
    { "sweatpants", "Sweatpants" },
    { "z-briefs", "Z briefs" },
    { "briefs", "Briefs" },
    { "owo", "Owo;" },
    { "twt", "TwT" },
    { "xwx", "XwX;" },
  },
  outfits = {
    { "sailor-uniform", "Sailor uniform" },
    { "orange-shirt-and-vest", "Shirt and vest" },
    { "snowsuit", "Snowsuit" },
    { "trench-coat", "Trench coat" },
    { "red-coat", "Red coat" },
    { "red-dress", "Red dress" },
  },
}

-- Where each list is worn: the picture on Zack, and its line on the card.
local worn = {
  tops = { picture = "top", label = "topName" },
  bottoms = { picture = "bottom", label = "bottomName" },
  outfits = { picture = "outfit", label = "outfitName" },
}

-- What he starts in, which is what the document shows.
local start = { tops = "purple-jumper", bottoms = "beat-up-jeans", outfits = "trench-coat", in_outfit = false, fan = true }

memory = memory or {}
for name, value in pairs(start) do
  if memory[name] == nil then
    memory[name] = value
  end
end

-- Where something is in its list, or nothing if it has been taken out since.
local function find(list, name)
  for place, piece in ipairs(closet[list]) do
    if piece[1] == name then
      return place
    end
  end
end

local function wear(list, place)
  local piece = closet[list][place]
  memory[list] = piece[1]
  ui.set_image(worn[list].picture, "art/" .. list .. "/" .. piece[1] .. ".png")
  ui.set_text(worn[list].label, piece[2])
end

-- Puts on the next or last one, going around at either end.
local function change(list, step)
  wear(list, (find(list, memory[list]) - 1 + step) % #closet[list] + 1)
end

function on_open()
  for list in pairs(closet) do
    wear(list, find(list, memory[list]) or find(list, start[list]))
  end
  ui.set_value("outfitsItem", memory.in_outfit)
end

function on_press(it)
  if it.name == "topBack" then
    change("tops", -1)
  elseif it.name == "topForward" then
    change("tops", 1)
  elseif it.name == "bottomBack" then
    change("bottoms", -1)
  elseif it.name == "bottomForward" then
    change("bottoms", 1)
  elseif it.name == "outfitBack" then
    change("outfits", -1)
  elseif it.name == "outfitForward" then
    change("outfits", 1)
  elseif it.name == "separatesItem" or it.name == "outfitsItem" then
    memory.in_outfit = it.name == "outfitsItem"
  elseif it.name == "fan" then
    memory.fan = not memory.fan
  elseif it.name == "credits" then
    game.open("credits.uix", "Credits")
  elseif it.name == "exit" then
    game.quit()
  end
end

-- What moves: the pictures of each, in the order they're shown, and how many go by in a second. Zack blinks, hums, and
-- flicks his tail, with a rest after each.
local moving = {
  fan = { speed = 30, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
  eyes = { speed = 3, 1, 2, 3, 4, 5, 6, 7, 1, 1, 1, 1, 1 },
  mouth = { speed = 3, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 1, 1, 1, 1 },
  tail = { speed = 2, 1, 2, 3, 1, 1, 1, 1, 1 },
}

function on_tick(it)
  for name, pictures in pairs(moving) do
    if name ~= "fan" or memory.fan then
      pictures.time = (pictures.time or 0) + it.seconds
      local picture = pictures[math.floor(pictures.time * pictures.speed) % #pictures + 1]
      if picture ~= pictures.showing then
        pictures.showing = picture
        ui.set_image(name, "art/" .. name .. "/" .. name .. "-" .. picture .. ".png")
      end
    end
  end
end
