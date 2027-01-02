# Designs

Each design records what was decided before something was built, and why. Once it's built, [the architecture](../architecture.md)
and [the guide](../../book/src/index.md) say how it works, and win where they differ.

| Design | For | Status |
| --- | --- | --- |
| [Depot](2026-11-25-depot-design.md) | Depot as a whole: what it's for, how the canvas is drawn, and how work is kept | Built |
| [The 0.2 window](2026-12-31-window-design.md) | Catching up with Hudini, and a window designed again | Built |
| [The 0.3 games](2026-12-31-games-design.md) | Making and playing whole games, with scripts | Built |
| [The 0.4 Distro Tycoon](2026-12-31-distro-tycoon-design.md) | What a larger game needs: shared rules, data, and a screen that fills | Built |
| [The 0.5 scenes](2027-01-01-scenes-design.md) | A part made once, and placed in other documents | Built |
| [The 0.6 export](2027-01-01-export-design.md) | A game as a program of its own, with the player inside | Agreed |
| [The docs](2027-01-01-docs-design.md) | A guide on the web, and what stays in the repository | Built |

The ones up to 0.5 were written on 1 January 2027, from the commits and
[the log of decisions](../archive/decisions-0.5.md), and are dated by when the decisions were made.

## Writing one

- Write one before a larger change, such as a release or a new part, and have it agreed before building.
- Name it `YYYY-MM-DD-<topic>-design.md`, by the day it was decided, and add it to the table.
- Start with its status: proposed, agreed, or built, and for which release.
- Cover why, the goals and non-goals, what was considered and chosen, how it works, the risks, and what's still open.
- Keep it to decisions. How the code works belongs in the code and the architecture.
- When it's built, update its status, and say what was built differently.

A smaller decision goes in the design it belongs to, with its date. When a decision is reversed, change it where it is, and say
what it was. What's decided about an example game goes in the game's own README.

The way these are kept comes from [Rhodium's](https://github.com/tonytins/Rhodium/tree/main/docs/design).
