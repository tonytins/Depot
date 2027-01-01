# The 0.5 scenes

**Status:** built, all five phases, and documented in [the guide](../../book/src/designing/scenes.md). **For:** 0.5. **Date:** 2027-01-01.

A scene is a part of an interface in a document of its own, which other documents place. Hudini has read them since 1 January. 0.5 draws,
plays, and designs them, and makes both example games from them.

## Why

- **Distro Tycoon wrote the same icon out 24 times,** with 24 captions, and a second desktop that mostly copied the first.
- **Names were doing a scene's job.** Scripts reached things by names such as `icon7` and `studioQde`.

## Goals

- Change a part once, and it changes everywhere.
- A part that repeats, with a row for each thing a game has.
- Scenes designed by hand like any other document.
- Both games look and play as they did.

## Non-goals

- **Scripts of a scene's own.** They're for later, if a game needs them.
- **Making a scene from what's selected.** Later, too.

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Who reads a placed scene | Hudini, each time it draws | Depot's reader as well, which would be two answers to one question |
| Where scenes can be | In the game's folder, or the document's own outside a game | Anywhere. The game would break when it's moved |
| What a script can reach | A scene's properties | Some of what's inside, which Hudini allows. Rearranging a scene could then break what uses it |
| Giving rows | `ui.set_rows`, which lists already had | Another function for the same idea |
| A document opened without its game | Open it, and offer the game | Ask first. Someone may only want the one document |

## How it works

- **A placed scene is selected, moved, and resized as one thing.** It has no size of its own until it's given one, so it follows the
  scene's. In a row it's given one, or it would be stretched.
- **The canvas draws three example rows where one repeats.** Only a game has rows, and without some there's nothing to select.
- **A scene that's open and unsaved is drawn as it was last saved,** as the game would show it.
- **The document that places a scene hears what's pressed in it,** by a name such as `mail/open`.
- **A property is made by naming a part of what it changes,** in the inspector. Someone designing already has the caption selected.
- **The inspector does read a placed scene,** to know whether a property takes words, a picture, or a number.
- **A row's properties are under `set`,** which keeps one called `name` apart from the row's own name.

## Along with it

- **The wheel scrolls a page on the canvas.** A request to `depot-render` says how far down each page is, and then what to bring into view.
- **Pressing something never scrolls its page.** Moving it took what was pressed out from under the pointer.
- **Shrunk pictures are drawn from a smaller copy,** and don't repeat past their edges. Zack at half his size was rough, with a line of his tail
  on the far side of the tile. Nothing changes at a picture's own size or larger.

- **A document's game is offered in a strip over the canvas.** Drawn alone, a document made from scenes often can't be read at all. Going to the
  game comes back to the same document, and Not Now lasts until Depot is closed.

## Phases

1. **Catching up with Hudini.**
2. **Drawing and playing scenes.**
3. **Designing them.**
4. **Distro Tycoon, from scenes.**
5. **Dress Up Zack's wardrobe,** and offering a document's game.

## Once it was built

- **Four of Distro Tycoon's documents went from 360 elements to 136.** 100 pictures of it, before and after, were the same to the pixel.

## Risks

- **Renaming a property stops at the scene's edge,** since a change in Depot is a change to one document's text.
  [DP-17](../known-issues.md#dp-17-renaming-stops-at-a-scenes-edge) has it.
