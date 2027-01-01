# Stacks and Grids

Let the layout place things, rather than placing each by hand.

## Overview

| What | How it places things |
| --- | --- |
| `VStack` | One under another |
| `HStack` | Side by side |
| `Grid` | In rows of cells the same size |

When something in one grows, the rest make room.

Things in a stack or a grid have no position of their own. The inspector says which place each has, and its buttons move it
along.

## Putting things in

- **Drag** something onto a stack or a grid. A line shows where it'll go.
- **Select** the stack or grid, then click a tile under Add.
- **Move In**, under Arrange, puts the selection in the nearest stack, grid, form, page, tab, or pane beside it. **Move Out**
  takes it out again.

To take something out, use Move Out. Dragging it onto the bare window
[leaves it where it was](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-9-dragging-out-of-a-stack-onto-the-window-does-nothing).

## Changing the order

Drag something along its stack, or use Bring Forward and Send Backward, which move it a place later or earlier. The arrow keys
do too, along a stack.

## Sizes

What's in a stack is resized by its right and bottom edges. Without a width, something in a `VStack` is as wide as the stack,
and things in an `HStack` share the room.

A new grid has three buttons in it, to replace with your own.

## A box around a stack

Select the stack, and add a **Box**. It goes around the stack, and keeps to its size.

## See Also

- [The Canvas](canvas.md)
- [Scenes](scenes.md), for a row or a card that repeats
- [Laying Things Out](https://tonytins.github.io/Hudini/documentation/hudini/laying-things-out/), in Hudini's guides
