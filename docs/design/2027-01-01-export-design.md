# The 0.6 export

**Status:** agreed, and being built. **For:** 0.6. **Date:** 2027-01-01.

A game made in Depot can only be played by someone with Depot, or with `depot-player` and a terminal. 0.6 exports one as a program of its
own, with the player inside.

## Goals

- Someone without Depot opens one thing, and the game plays.
- Exporting needs nothing that isn't in Depot's package: no Swift, and no libraries to install.
- An exported game plays as it does from Play.
- It works from a command line too, without Depot open.

## Non-goals

- **Hiding a game's scripts and art.** Anyone can take them out again. Encrypting them would only slow someone down, since the key would be in
  the game.
- **Signing with a developer's certificate.** It takes a paid account, as [Depot's own packages](../known-issues.md#dp-13-the-packages-arent-signed)
  would.
- **Installers, stores, phones, and the web.**
- **Exporting for another system from Depot's window.** Depot comes with the player for the system it's on.

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| How a game becomes a program | A copy of the player with the game packed in, as [Godot](https://github.com/godotengine/godot) does with its export templates | Building a Swift program for each game, which needs Swift and the native libraries, and would still only carry the Lua as it is. The player beside the game's folder, which is loose files to lose |
| What it's packed as | A zip, which other programs can open | A format of Depot's own, as Godot has |
| Compressed | No. Most of a game is PNG, which is already | Yes, for a little less room |
| What reads and writes it | [ZIPFoundation](https://github.com/weichsel/ZIPFoundation), under the MIT License | A reader and writer of Depot's own |
| How the player reads it | From memory | Unpacking it to a folder on each start, which leaves files behind and can be changed halfway |
| What goes in | Everything but hidden files and personal ones, `*.local` and `*.local.*` | Only what documents name. Scripts name files as they run, so what's unused can't be known |
| Where it's done | `depot-export`, a Swift program | Depot itself. A game could only be exported with a window open, and C# would have rules for packing that the player has to match |

## What's made

| System | What | Where the game is |
| --- | --- | --- |
| macOS | `Dress Up Zack.app` | A zip in `Contents/Resources`, and the bundle is signed ad hoc |
| Linux | A folder with one program and `Licences.txt` | On the end of the program |
| Windows | The same as Linux, once [the player is built there](../known-issues.md#dp-12-depot-is-untried-on-windows) | On the end of the program |

A Mac can't have it on the end. The player still ran that way, but `codesign` refused it with "main executable failed strict validation",
and wouldn't sign it again.

Every export has the licences of what's in the player: Hudini and its font, raylib, GLFW, Lua, Swift, and the rest.

## How it works

- **`depot-export` is a program with no library inside it,** and so are `depot-render` and `depot-player` now. They each had one that only
  their own program and tests used, and tests can read a program's code. What programs share is in `depot-core`.
- **`depot-export` writes a packed game, and `depot-player` reads it.** They have no code for it in common, since it's an ordinary zip. A game
  exported by one and played by the other is how they're held together.
- **`depot-core` reads a game's files in one place,** from a folder or from a packed game. Documents, scenes, pictures, fonts, scripts, and data
  all go through it. It doesn't know of zips, so `depot-render` doesn't take on ZIPFoundation.
- **The player looks for a game in itself first.** With none, it's `depot-player` as it is now.
- **Only the zip's own bytes are handed to ZIPFoundation.** Given a whole program with a zip on the end, version 0.9.21 opens it, reports
  nothing wrong, and finds no files. Given the zip's bytes, it read all of Zack back, on macOS and on Linux. A packed game with no `game.xml`
  is always an error, and so is one with fewer files than it lists, or a file that isn't as it was packed. ZIPFoundation leaves both for
  others to notice.
- **A game is checked before it's packed,** by the rules it's played by. What's wrong is said then, since a game that's double-clicked has no
  terminal to say it in.
- **An export is made under a hidden name,** and moved into place once it's whole. One that fails leaves the last one alone.
- **A link in a game's folder is refused.** What it's to is somewhere else, or there twice.
- **`depot-export` without `--output` lists what would be packed,** so a file that shouldn't be shared is noticed, and making one says what
  was left out.
- **Only an earlier export is replaced,** and only if nothing was added to it. A game can't be exported into its own folder, where the next
  export would have it inside.
- **Another document that can't be read doesn't stop an export.** It may be one that's half made and never opened. It's reported instead.
- **A Mac app is called `depot.game.` and its `id`,** since a game has no identifier of its own. `game.xml` has no version either, so it's 1.0.
- **`--player` names another system's player,** for exporting to it from a command line. A Mac app still has to be made on a Mac, which signs it.
- **What a game remembers stays under its `id`,** so an exported game and Play share it on one computer.
- **`game.xml` can name an `icon`.** It's optional, and an older player says it was ignored and goes on. One that can't be used is ignored
  the same way, since a game plays as well without it.
- **An icon is a PNG,** which a game already has the art tools for. An export turns it into what the system wants: on a Mac, an `.icns` with
  every size up to the picture's, made by ImageIO, which comes with macOS. Linux programs have no icon in the file, so the player gives it to
  the window.

## In Depot

- **A game's settings are a tab, not a dialog.** They're `game.xml` with a form where the canvas goes and the text under it, as documents are.
  Each change is a change to the text, so undo, the unsaved mark, and saving work as they do everywhere else, and a mistake in the file can
  be fixed where it's shown. The dialog saved straight to the file, and couldn't open one with a mistake in it.
- **Exporting is a dialog,** since it's a question with an answer: where to, and is this right?
- **Changing a game's `id` is allowed,** and the form says it starts players over. Renaming a game writes down the `id` it had.

## Phases

1. **Scaffolding:** the `depot-export` package, and one place that reads a game's files. Nothing changes for anyone using Depot.
2. **Playing a packed game,** from memory.
3. **Exporting** to a Mac app or a Linux program, from a command line.
4. **Settings and the icon:** a game's settings in a tab, its icon, and the icon in what's exported.
5. **Exporting from Depot:** Export Game in the menus, `depot-export` in Depot's own package, and the guide.

## Risks

- **A game for Linux is about 78 MB,** nearly all of it Swift's Foundation and its language data. A Mac has those already, and a game there is
  about 7 MB.
- **The Linux programs carry a libxml2 of their own,** since newer systems have replaced the one Swift's Foundation needs
  ([DP-19](../known-issues.md#dp-19-the-linux-programs-need-an-older-libxml2)). A fix to libxml2 reaches a game only when its player is built
  again, and 2.13 is no longer its newest release.
- **A Mac and Windows don't mind `Hat.png` for `hat.png`, and a zip does.** A game could play in Depot and not once it's exported, so the
  check before packing has to read what's packed.
- **The canvas reads files the same way,** so phase 1 could change what's drawn. Pictures and frame maps are compared before and after, as they
  were when `depot-core` was split out.
- **macOS blocks a downloaded game** until it's allowed in System Settings, as it does Depot.
- **ZIPFoundation uses the system's zlib on Linux.** Building the player there needs `zlib1g-dev`, and playing needs `libz.so.1`, which nearly
  every desktop has.
- **ZIPFoundation reads from memory only on macOS and Linux.** The player doesn't build on Windows until it has another way, such as a
  temporary file.
- **A game is in memory twice over while it starts,** and once as it plays. That's nothing for the examples, at a megabyte each.
- **Two games with the same `id` share what they remember,** which matters more once games are shared.
  [DP-4](../known-issues.md#dp-4-games-with-the-same-id-share-what-they-remember) has it.

## Still open

- How a game that can't start says so without a terminal. A plain window with the reason is the plan.
