# Hudini's example documents

Depot's tests read these: `Depot.Interface.Tests` reads every `.uix` and `appearance.xml` here, and `depot-render`'s
tests draw every `.uix` and `.uis` file. They're covered by Hudini's BSD 3-Clause license, in [LICENSE](./LICENSE),
not by Depot's GPL.

The `.uix` files are Hudini's examples (`Demo/Sources/hudini-demo/Resources/` and its `city/` folder, Hudini
commit `b4378f6`, and `city/tools.uix` from `4287c86`), which follow the
[UIScript spec](https://github.com/tonytins/VentureOS/blob/main/docs/uiscript/README.md)'s Hudini subset. Their lists
and text areas show their own scroll bars, with no slider or buttons beside them to scroll them, and their sliders
choose values. `city/tools.uix` holds a `<Grid>` of buttons, as grids are since 2026-12-10.

`pearos/appearance.xml` and `opal/appearance.xml` are the appearances of Hudini's PearOS and Opal demos, from the same
commit, with `<Theme>` elements. The demos' own documents have menus, so they come here once Depot admits menus.

The two `.uis` files, `debugbar.uis` and `lemonadestand.uis`, are Maxis interface scripts from Hudini's demo at
`37aa4d3`, which Depot only shows.

Refresh them by copying the files again when Hudini's examples change. If Hudini ever lags the spec again, take
VentureOS's copies (`tests/Venture.OS.Common.Tests/Interface/Fixtures/Hudini/`) until it catches up. A new file
here is tested without a code change.
