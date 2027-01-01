-- The closet: what Zack has on, and what moves. What he's wearing is in memory, by name, so clothes can be added
-- anywhere in these lists and he still has on what he did.

-- Each piece's picture, in the folder it's listed under, and what it's called.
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

-- What each list is called, and how many of its pieces the tiles have room for at once.
local titles = { tops = "Tops", bottoms = "Bottoms", outfits = "Outfits" }
local page_size = 10

-- What he starts in, which is what the document shows.
local start = { tops = "purple-jumper", bottoms = "beat-up-jeans", outfits = "trench-coat", in_outfit = false, fan = true }

memory = memory or {}
for name, value in pairs(start) do
  if memory[name] == nil then
    memory[name] = value
  end
end

-- Which list the tiles are showing, and how far through it they are.
local kind, page = "tops", 1

-- Where something is in its list, or nothing if it has been taken out since.
local function find(list, name)
  for place, piece in ipairs(closet[list]) do
    if piece[1] == name then
      return place
    end
  end
end

local function label(list)
  return closet[list][find(list, memory[list])][2]
end

local function picture(list, name)
  return "art/" .. list .. "/" .. name .. ".png"
end

-- The properties that dress a Zack, full size or on a tile, in what he has on but for one piece.
local function dressed(in_outfit, list, name)
  local function piece(of)
    return picture(of, of == list and name or memory[of])
  end
  return {
    top = piece("tops"), bottom = piece("bottoms"), outfit = piece("outfits"),
    topShown = not in_outfit, bottomShown = not in_outfit, outfitShown = in_outfit,
  }
end

local function pages()
  return math.ceil(#closet[kind] / page_size)
end

-- A tile for each piece on the page: Zack as he'd be with it on.
local function show_tiles()
  local tiles = {}
  local first = (page - 1) * page_size + 1
  for place = first, math.min(first + page_size - 1, #closet[kind]) do
    local name = closet[kind][place][1]
    local is_on = memory[kind] == name and memory.in_outfit == (kind == "outfits")
    local set = dressed(kind == "outfits", kind, name)
    set.face = is_on and "tileChosen" or "tile"
    set.ring = is_on
    set.tick = is_on
    tiles[#tiles + 1] = { name = name, set = set }
  end
  ui.set_rows("pieces", tiles)
  ui.set_text("page", page .. " of " .. pages())
  ui.set_enabled("pageBack", page > 1)
  ui.set_enabled("pageForward", page < pages())
end

-- A label as it's written partway through a sentence. Ones that aren't ordinary words, such as TwT, stay as they are.
local function continued(words)
  return words:match("^%u%l[%l%s%p]*$") and words:lower() or words
end

local function show_zack()
  for property, value in pairs(dressed(memory.in_outfit)) do
    ui.set_property("zack", property, value)
  end
  for list in pairs(closet) do
    ui.set_property(list, "picture", picture(list, memory[list]))
  end
  ui.set_text("wearing", memory.in_outfit and label("outfits") or label("tops") .. ", " .. continued(label("bottoms")))
end

-- Turns to a list, at the page with what he has of it.
local function open_kind(list)
  kind = list
  page = math.ceil(find(list, memory[list]) / page_size)
  for each in pairs(closet) do
    ui.set_property(each, "face", each == list and "screen" or "kind")
    ui.set_property(each, "lettering", each == list and "kindChosen" or "kindTitle")
  end
  ui.set_text("kindTitle", titles[list])
  show_tiles()
end

-- Separates and an outfit go on in place of each other. What he had of the other is kept for when he's back in it.
local function wear(name)
  memory[kind] = name
  memory.in_outfit = kind == "outfits"
  show_zack()
  show_tiles()
end

function on_open()
  for list in pairs(closet) do
    if not find(list, memory[list]) then
      memory[list] = start[list]
    end
  end
  memory.in_outfit = memory.in_outfit == true
  -- A picture given by a script is faded while its button is off, and the document's own isn't.
  ui.set_image("pageBack", "art/back.png")
  ui.set_image("pageForward", "art/forward.png")
  show_zack()
  open_kind(memory.in_outfit and "outfits" or "tops")
end

function on_press(it)
  local piece = it.name:match("^pieces/(.-)/wear$")
  local list = it.name:match("^(.-)/open$")
  if piece then
    wear(piece)
  elseif list then
    open_kind(list)
  elseif it.name == "pageBack" or it.name == "pageForward" then
    page = page + (it.name == "pageBack" and -1 or 1)
    show_tiles()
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
      local frame = pictures[math.floor(pictures.time * pictures.speed) % #pictures + 1]
      if frame ~= pictures.showing then
        pictures.showing = frame
        local file = "art/" .. name .. "/" .. name .. "-" .. frame .. ".png"
        if name == "fan" then
          ui.set_image(name, file)
        else
          ui.set_property("zack", name, file)
        end
      end
    end
  end
end
