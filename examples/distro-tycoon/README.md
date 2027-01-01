# Distro Tycoon

[Distro Tycoon](https://github.com/tonytins/DistroTycoon2), a game about running your own Linux distro, made again in Depot.
It plays on a Linux desktop: the distro is made in Studio, its users report issues on Hubbub, and Terminal keeps a log. It
isn't finished, and [the roadmap](../../docs/ROADMAP.md) says what's next.

![A Linux desktop with a bar along the top and a launcher down the left. Studio is open, choosing the software in a distro called Tuxedo](desktop.png)

To play it, open `desktop.uix` in Depot and press Play, or:

```sh
cd depot-player && swift run depot-player ../examples/distro-tycoon
```

It's kept by itself as you go. There's no way to start over in the game yet. Until there is, `--memory` names another folder
to keep it in, which starts a new one.

| File | What it is |
| --- | --- |
| `game.xml` | What the game is, and which document it starts with |
| `desktop.uix` | The player's computer: the bar, the launcher, and the wallpaper. Its script counts the days |
| `studio.uix` | Where the distro is made, with a tab for each step: Start, Software, Configuration, and Build |
| `hubbub.uix`, `terminal.uix`, `news.uix` | Users' issues, the log, and the news |
| `settings.uix` | System Settings, for the player's computer rather than the distro |
| `desk.lua` | What the windows share: what's remembered, the days, Undo, and the two systems |
| `rules.lua` | Packages, issues, releases, and what each day does to a distro and its users. It knows nothing of windows |
| `words.lua` | What the scripts say, to reword or translate. Labels that never change are in the documents |
| `packages.json` | The software a distro can have, and what can be wrong with it |
| `appearance.xml`, `looks/` | The look, light and dark, and a file for each accent |
| `art/`, `fonts/` | The icons, the wallpapers' pictures, and a small picture of each look |

## How it plays

A distro starts with a name and a desktop environment. Its packages bring users, and bugs with them. Fixing one takes days,
and the fix helps nobody until it ships. Buzz brings users too, and fades a little each day.

There are three ways to release:

- **Whenever you like.** Releasing again soon earns little buzz.
- **Rolling.** Changes ship the next day, but a fix can bring its bug back.
- **Predictable.** A release is due every 60 days, and earns the most. Missing the date or dropping a package makes news, and
  a release loses users once its support ends. Every fourth can be an LTS, which is supported for longer.

Switching once it has shipped costs buzz.

The player's computer starts on a system of its own, Homestead. Once the distro has shipped, System Settings can switch to
it, and the whole desktop takes its colours and wallpaper. Each system remembers what the player changed about it, and none
of that changes what the distro's users get.

## Changing it

To add a package, add it to `packages.json`, in order of its name. These are what the rules read:

| Field | What it does |
| --- | --- |
| `id` | Names it in a saved game, so it should never change |
| `appeal`, `nerdCred` | Both bring users |
| `bugginess` | How often it gets issues, and how long they can take to fix. With 0 it has none |
| `type` | A distro needs one that's a `desktopEnvironment` |
| `preinstalled` | Every distro has it, and it can't be taken out |

The numbers are together at the top of `rules.lua`. Nearly all are the Swift game's, and they haven't been balanced. The
rules' tests are `depot-player`'s `DistroTycoonTests`, and `DistroTycoonGameTests` plays the windows.

To add an accent, add its name to `rules.accents` and `words.colours`, a file to `looks`, its two pictures to `art/looks`, and
its wallpaper, button, and ring to the documents, named like the others'.

The documents were written by hand, and so were the scripts. The bird on the distro's wallpaper is a placeholder.

## Licence

The code and data, which are the `.uix`, `.lua`, `.xml`, and `.json` files, are under the
[GNU General Public License, version 3](LICENSE). The game is inspired by Bryan Lunduke's
[Linux Tycoon](https://github.com/BryanLunduke/Linux-Tycoon-DOS), which is under the GPL, version 2 or later, and some of its
packages come from there. The packages are parodies, and aren't the software they bring to mind.

- `art` was made for this game, and is in the public domain under [CC0 1.0](art/LICENSE).
- `fonts` holds Fira Code, under the [SIL Open Font License 1.1](fonts/OFL.txt).
