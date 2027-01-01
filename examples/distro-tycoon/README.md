# Distro Tycoon

[Distro Tycoon](https://github.com/tonytins/DistroTycoon2), a game about running your own Linux distro, being made again in
Depot. It can't be played yet: only its rules are here, in [Lua](../../docs/scripts.md). [The roadmap](../../docs/ROADMAP.md)
says what's next.

| File | What it is |
| --- | --- |
| `rules.lua` | Packages, issues, releases, and what each day does to a distro and its users |
| `words.lua` | What the rules say, to reword or translate |
| `packages.json` | The software a distro can have, and what can be wrong with it |

## How it plays

A distro starts with a name and a desktop environment. Its packages bring users, and bugs with them. Fixing one takes days,
and the fix helps nobody until it ships. Buzz brings users too, and fades a little each day.

There are three ways to release:

- **Whenever you like.** Releasing again soon earns little buzz.
- **Rolling.** Changes ship the next day, but a fix can bring its bug back.
- **Predictable.** A release is due every 60 days, and earns the most. Missing the date or dropping a package makes news, and
  a release loses users once its support ends. Every fourth can be an LTS, which is supported for longer.

Switching once it has shipped costs buzz.

## Changing it

To add a package, add it to `packages.json`, in order of its name. These are what the rules read:

| Field | What it does |
| --- | --- |
| `id` | Names it in a saved game, so it should never change |
| `appeal`, `nerdCred` | Both bring users |
| `bugginess` | How often it gets issues, and how long they can take to fix. With 0 it has none |
| `type` | A distro needs one that's a `desktopEnvironment` |
| `preinstalled` | Every distro has it, and it can't be taken out |

The numbers are together at the top of `rules.lua`. Nearly all are the Swift game's, and they haven't been balanced. Its tests are
`depot-player`'s `DistroTycoonTests`.

## Licence

The code and data are under the [GNU General Public License, version 3](LICENSE). The game is inspired by Bryan Lunduke's
[Linux Tycoon](https://github.com/BryanLunduke/Linux-Tycoon-DOS), which is under the GPL, version 2 or later, and some of its
packages come from there. The packages are parodies, and aren't the software they bring to mind.
