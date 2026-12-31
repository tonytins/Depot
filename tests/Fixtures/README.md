# Hudini's example documents

Depot's tests read these: `Depot.Interface.Tests` reads every `.uix` and `appearance.xml` here, and `depot-render`'s
tests draw every `.uix` and `.uis` file. They're covered by Hudini's BSD 3-Clause license, in [LICENSE](./LICENSE),
not by Depot's MPL 2.0.

The `.uix` files are Hudini's examples, from `Demo/Sources/hudini-demo/Resources/` at Hudini commit `a16839a`. They
follow the [UIScript spec](https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md), which Hudini keeps.
Each folder is one of the demo's games, and its `appearance.xml` is the one its documents are read with, since they
name styles and images from it:

- this folder, a social game;
- `city/`, a city builder, whose main menu, milestones, and petition are shells, drawers, and stacks;
- `stand/`, a lemonade stand, with a form;
- `opal/` and `pearos/`, two desktops.

The desktops' other documents have menus, so they come here once Depot designs menus.

The two `.uis` files, `debugbar.uis` and `lemonadestand.uis`, are Maxis interface scripts from the same demo, which
Depot only shows.

Refresh them by copying the files again when Hudini's examples change. A new file here is tested without a code
change.
