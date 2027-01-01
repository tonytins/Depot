# Distro Tycoon

[Distro Tycoon](https://github.com/tonytins/DistroTycoon2), a game about running your own Linux distro, made again in Depot.
It plays on a Linux desktop: the distro is made in Studio, its users report issues on Hubbub, and Terminal keeps a log.

![A Linux desktop with a bar along the top and a launcher down the left. Studio is open, choosing the software in a distro called Tuxedo](desktop.png)

To play it, open this folder's `game.xml` in Depot and press Play, or:

```sh
cd depot-player && swift run depot-player ../examples/distro-tycoon
```

It's kept by itself as you go. Start Over is in System Settings, under System.

| File | What it is |
| --- | --- |
| `game.xml` | What the game is, and which document it starts with |
| `desktop.uix`, `desktop/` | The player's computer, with a scene for each way it's laid out. Its script counts the days |
| `studio.uix` | Where the distro is made, with a tab for each step: Start, Software, Configuration, and Build |
| `hubbub.uix`, `terminal.uix`, `news.uix` | Users' issues, the log, and the news |
| `emulator.uix`, `emulator/` | A test drive: the next release on a screen of its own, under a strip that goes back, with a scene for each layout |
| `parts/` | Scenes that more than one document uses, such as the wallpaper, a button on a bar, and an accent to pick |
| `app.uix`, `different.uix` | What opens in the emulator: a package, with what's wrong with it, and what the release changes |
| `settings.uix` | System Settings, for the player's computer rather than the distro |
| `desk.lua` | What the windows share: what's remembered, the days, Undo, and the two systems |
| `rules.lua` | Packages, issues, releases, and what each day does to a distro and its users. It knows nothing of windows |
| `words.lua` | What the scripts say, to reword or translate. Labels that never change are in the documents, apart from those in a row the scripts fill |
| `packages.json` | The software a distro can have, what it can start from, and what can be wrong with it |
| `appearance.xml`, `looks/` | The look, light and dark, and a file for each accent |
| `art/`, `fonts/` | The icons, the wallpapers' pictures, and a small picture of each look |

## How it plays

A distro starts with a name, a base, and a desktop environment. The base is a few packages to begin with, and is settled once
it ships. The rest can change with any release. Packages bring users, and bugs with them: some are there from a package's
first release, and others turn up later. Fixing one takes days, and users wait for the fix until it ships. Buzz brings more users
for a while, and fades a little each day. There are only so many nerds, so nerd cred does most for a small distro.

**Test Drive** opens the next release in an emulator before anyone has it. It takes 3 days when there's something new in it,
and finds some of the bugs users would have. They can be fixed first, or shipped as they are. Nothing is fixed during those
days. It pays best before a release with a lot of new software.

There are three ways to release:

- **Whenever you like.** Waiting longer earns more buzz, for up to 60 days. Releasing again within 14 costs some.
- **Rolling.** Changes ship the next day, but a fix can bring its bug back.
- **Predictable.** A release is due every 60 days, and earns the most. Missing the date or dropping a package makes news, and
  a release loses users once its support ends. Every fourth can be an LTS, which is supported for longer.

Switching once it has shipped costs buzz.

The player's computer starts on a system of its own, Homestead. Once the distro has shipped, System Settings can switch to
it, and the whole desktop takes its colours, its wallpaper, and the layout of its desktop environment. Each system remembers
what the player changed about it, and none of that changes what the distro's users get.

There are three desktop environments, and each is a riff on a real one:

- **QDE** has a flat bar along the bottom, as KDE does.
- **START** is QDE under a thin coat of paint, as Lindows was KDE. Its Start button is a sticker over QDE's badge, the
  distro's name is across the wallpaper, and packages go by names anybody would know.
- **UCDE** has a bevelled panel in the middle, as CDE does, and four workspaces that share out the packages.

## Changing it

To add a package, add it to `packages.json`, in order of its name. These are what the rules read:

| Field | What it does |
| --- | --- |
| `id` | Names it in a saved game, so it should never change |
| `appeal`, `nerdCred` | Both bring users |
| `bugginess` | How often it gets issues, and how long they can take to fix. With 0 it has none |
| `type` | A distro needs one that's a `desktopEnvironment` |
| `preinstalled` | Every distro has it, and it can't be taken out |
| `familiar` | What START calls it, if that's not its name. Hubbub and the window's title still have the real one |

To add a base, add it to `bases` in the same file. Studio has room for three across.

A new desktop environment is a package too, and Studio has room for three. It looks like QDE until it's in `LAYOUTS` in
`desk.lua`. Then it needs:

- a scene in `desktop/` and another in `emulator/`, with the properties the others have;
- each placed under its id in `desktop.uix` and `emulator.uix`, with a region there for its windows, such as `qdeRoom`;
- a place in the `LAYOUTS` at the top of both scripts;
- a picture in `art/looks` for each accent, light and dark.

The emulator has room for 24 packages.

The numbers are together at the top of `rules.lua`. They began as the Swift game's, and were balanced by playing thousands of
games of two years each, without a person in any of them. Over that time, each way to release does about as well as the
others, looking after a distro beats leaving it, and a bigger one does better if its bugs are kept up with. The rules'
tests are `depot-player`'s `DistroTycoonTests`, and `DistroTycoonGameTests` plays the windows.

To add an accent, add its name to `rules.accents`, and to `colours` and `accents` in `words.lua`, a file to `looks`, its eight
pictures to `art/looks`, its sticker to `art/start`, and its button's and wallpaper's styles to `appearance.xml`, named like the
others'. Widen the row of them in `studio.uix` and `settings.uix`.

## Why it's made this way

- **The player's computer and the distro are two systems.** Trying out colours on your own computer shouldn't change what users
  get, and switching back should find it as it was.
- **The desktop has all its layouts in one document, and shows one.** Opening another shell puts away the windows over the last, so
  switching systems would have closed System Settings under the player's hand. The emulator is a shell of its own for that very
  reason.
- **Each layout is a scene, sized to its bar.** One can be opened and changed by itself. What they share, such as QDE's bar and its
  buttons, is in `parts`.
- **The wallpaper is one box, whose style is a property.** The theme's `page` also fills lists, boxes, and plain buttons, so a
  wallpaper there coloured them too.
- **A test drive finds all it will as it starts, and puts it on Hubbub.** Having to open every package to find the bugs would be a
  chore with nothing to decide.
- **The numbers no longer match the Swift game's.** Played for two simulated years, releasing every week beat waiting, rolling beat a
  schedule by more than double, and a distro of packages with no bugs beat them all by four times.

The documents were written by hand, and so were the scripts. The bird on the distro's wallpaper is a placeholder.

## Licence

The code and data, which are the `.uix`, `.lua`, `.xml`, and `.json` files, are under the
[GNU General Public License, version 3](LICENSE). The game is inspired by Bryan Lunduke's
[Linux Tycoon](https://github.com/BryanLunduke/Linux-Tycoon-DOS), which is under the GPL, version 2 or later, and some of its
packages come from there. The packages are parodies, and aren't the software they bring to mind.

- `art` was made for this game, and is in the public domain under [CC0 1.0](art/LICENSE).
- `fonts` holds Fira Code and Figtree, both under the SIL Open Font License 1.1, in [Fira Code's copy](fonts/OFL.txt) and
  [Figtree's](fonts/Figtree-OFL.txt).
