# How Depot looks and behaves

For anyone who designs a window of Depot's, or changes one. The rules for building one are in
[AGENTS.md](../AGENTS.md#interface), and so are [its voice](../AGENTS.md#voice) and
[what to try before it's done](../AGENTS.md#user-experience).

Colours and sizes aren't here. They're in `src/Depot/App.axaml`, by role, with the reason beside each, and `LookTests`
holds them to their contrast.

## Principles

When two disagree, the earlier one wins.

1. **Keep the work safe.** Nothing someone made is lost, and any change can be undone.
2. **Show what the game will show.** The canvas is Hudini's drawing, and nothing of Depot's is mistaken for it.
3. **Leave a way out.** Every state has one, and it works from the keyboard. The text is always there.
4. **Let the canvas lead.** It has the most room and the plainest background. Everything else serves it from the edges.
5. **Use the accent for state.** It marks what's chosen or focused, and the button that answers. It never decorates.
6. **Stay where you are.** Tools and panes keep their places, whatever is selected.

## The window

- The outline is at the left, the canvas in the middle over the text, and the inspector at the right over the elements to
  add.
- In a game, its files are over the outline, since choosing one is what fills the rest. A script is listed under its
  document, and shares a tab with it.
- Each document open has a tab over the canvas, once there's more than one. A dot marks one that isn't saved. Going to
  another tab and back loses nothing: not Undo, the selection, or the place in the text.
- The title bar is the toolbar. It has what's used constantly, and what's in use, which is the appearance.
- The bar under the canvas is about what's shown: what the selection is in, the zoom, the backdrop, the text, the
  script, and the log.
- The pane under the canvas can have the whole middle, for writing something long, and goes back to the height it had.
- The text can be put away, and the canvas gets its room. A mistake in it then has a button that goes to its line.
- Play is a raised button like the others, with a green triangle, and Stop takes its place with a red square. The accent is
  for state, and playing a game changes nothing in Depot.
- Every command is in the menus, with its shortcut beside it. That's where people find one.
- The welcome window has what someone was doing at the left, and what they could start at the right, a game first
  and larger. A game or document that's gone says so and stays on the list until it's taken off.
- Inside the window, it's Depot. Around it, it's the computer's: where menus go, the window's buttons on macOS, and the
  dialogs that open and save files.
- Tools go beside the canvas, not over it.

## Parts

- **Each kind of element has one picture,** the same in the outline, the inspector, and where it's added. Its name is always
  beside it, so nobody has to know the pictures.
- **The colour belongs to the parts.** They're the only colourful things in the window besides the canvas and the accent.
- **A tile is flat, padded, and lightly textured.** Nothing else is textured. While one is dragged out, its place is empty.

## Selecting

- **One thing is selected everywhere.** Choosing something on the canvas or in the outline chooses it in both, and shows it
  in the inspector.
- **The selection's blue is only for the selection.** It isn't the accent, so it reads over any game's colours.
- **The text follows.** The selection's line is marked in it, and putting the caret in an element selects that.
- **What's selected is what's shown.** Selecting something in another tab or pane shows that one,
  and selecting something further down a page scrolls to it.
- **Everything can be reached.** What can't be clicked on the canvas, such as a style, can be chosen in the outline.

## Changing

- **Follow the pointer at once.** The picture can catch up.
- **Undo is about what was worked on last,** the document or its script. The canvas is always about the document.
- **One action is one step of undo:** a whole drag, not each pixel.
- **Move things the way they're placed.** What has a position goes where it's dragged. What's in a grid or a stack goes between two
  others, since the grid or stack decides where it goes. In a stack it can still be given a size.
- **Show where it will go before it goes.** A line marks a place in a stack or a grid, and the stack's name is beside it.
- **Escape stops a drag,** and everything is as it was.
- **Add where someone is working.** Something new goes in what's selected if that can hold it, or else beside it. Something dragged
  onto the canvas goes where it's let go of.
- **Keep the place it was drawn at.** Something leaving a stack, a grid, or a page stays where it was on the canvas.
- **A field counts when it's left, or on Enter.** An empty one takes the attribute away.
- **Start with something that works.** A new control has a size, a name, and words, and a new grid has buttons in it.

## Saying something

- **The status bar** has what just happened, and what's wrong with the document now.
- **The log** keeps what Hudini left out, and what `depot-render` says.
- **The inspector and the canvas** say why they're empty, in the space they'd fill.
- **A dialog** is only for a question that has to be answered before going on, such as unsaved changes, or a file
  that was changed here and by another program.

Put a problem where it happened. Say it once.

## Credits

The principles owe a lot to [Rhodium's guidelines](https://github.com/tonytins/Rhodium), and the roles
the look is drawn with came from the
[Venture Design Language](https://github.com/tonytins/VentureOS/tree/main/docs/design-language).
