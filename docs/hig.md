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

- The outline is at the left, the canvas in the middle over the Text and Log tabs, and the inspector at the right.
- The title bar is the toolbar. It has what's used constantly, and what's in use: the look and the appearance.
- Every command is in the menus, with its shortcut beside it. That's where people find one.
- Inside the window, it's Depot. Around it, it's the computer's: where menus go, the window's buttons on macOS, and the
  dialogs that open and save files.
- Tools go beside the canvas, not over it.

## Selecting

- **One thing is selected everywhere.** Choosing something on the canvas or in the outline chooses it in both, and shows it
  in the inspector.
- **The selection's blue is only for the selection.** It isn't the accent, so it reads over any game's colours.
- **What's selected is what's shown.** Selecting something in another tab or pane shows that one,
  and selecting something further down a page scrolls to it.
- **Everything can be reached.** What can't be clicked on the canvas, such as a style, can be chosen in the outline.

## Changing

- **Follow the pointer at once.** The picture can catch up.
- **One action is one step of undo:** a whole drag, not each pixel.
- **Move things the way they're placed.** What has a position is dragged. What's in a grid or a stack is moved a place
  earlier or later, since the grid or stack decides where it goes. In a stack it can still be given a size.
- **Add where someone is working.** Something new goes in what's selected if that can hold it, or else beside it.
- **Keep the place it was drawn at.** Something leaving a stack, a grid, or a page stays where it was on the canvas.
- **A field counts when it's left, or on Enter.** An empty one takes the attribute away.
- **Start with something that works.** A new control has a size, a name, and words, and a new grid has buttons in it.

## Saying something

- **The status bar** has what just happened, and what's wrong with the document now.
- **The Log tab** keeps what Hudini left out, and what `depot-render` says.
- **The inspector and the canvas** say why they're empty, in the space they'd fill.
- **A dialog** is only for a question that has to be answered before going on, such as unsaved changes.

Put a problem where it happened. Say it once.

## Credits

The principles owe a lot to [Rhodium's guidelines](https://github.com/tonytins/Rhodium), and the roles
the look is drawn with came from the
[Venture Design Language](https://github.com/tonytins/VentureOS/tree/main/docs/design-language).
