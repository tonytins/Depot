# Depot

Depot (working title) is a game designer, for games that are all interface: dress-up games, tycoon games, adventures, and
quizzes. Lay out the screens, give them pictures, write short scripts in Lua for what happens, and press Play.

![Depot with Dress Up Zack open: the game's files and an outline at the left, Zack's room on the canvas over its text, and the inspector and things to add at the right.](book/src/pictures/depot.png)

[Hudini](https://github.com/tonytins/Hudini) draws both the canvas and the game, so what you design is what's played. Depot
can also design the windows of games written in Swift with Hudini.

## Made with Depot

| [Dress Up Zack](examples/dress-up-zack/README.md) | [Distro Tycoon](examples/distro-tycoon/README.md) |
| --- | --- |
| ![Zack on his mat in a yellow room, beside a blue machine with a tile for each top](examples/dress-up-zack/closet.png) | ![A Linux desktop, with a window for making a distro](examples/distro-tycoon/desktop.png) |
| An old Flash game about what to wear | Run a Linux distro, and try each release in an emulator |

Both come with Depot, to open and take apart. Neither has any Swift in it.

## Trying it

There are no downloads yet. Depot runs on macOS 15 or later and on Linux, and nobody has tried it on Windows. It needs the
[.NET 10 SDK](https://dotnet.microsoft.com/download) and [Swift 6.3](https://www.swift.org/install/) or later, and on Linux,
[the headers raylib is built with](book/src/start/getting-depot.md#what-it-needs).

```sh
(cd depot-render && swift build)
(cd depot-player && swift build)
dotnet run --project src/Depot -- examples/dress-up-zack
```

Then press Play. Without a game named, Depot starts with its welcome window, where you can make a new one.

## Where to go next

- [Your First Game](book/src/start/your-first-game.md) makes a small one, from an empty screen to Play.
- [The guide](book/src/index.md) says how to design, script, and play a game, and has the reference for scripts and files.
- [The roadmap](docs/ROADMAP.md) has what's done, and what's next.
- [The known issues](docs/known-issues.md) have what's wrong, and what to do meanwhile.
- [Packaging](deploy/README.md) makes Depot into an app that needs nothing else installed.

## Contributing

Bug reports and changes are welcome on [GitHub](https://github.com/tonytins/Depot/issues). For anything large, open an issue
first, so nobody builds something Depot isn't meant to do.

- [Contributing](docs/contributing.md) says how to build and test Depot, and what a change keeps to.
- [Architecture](docs/architecture.md) says what the parts are and where to find them.
- [The designs](docs/design/README.md) say why it's built this way.
- [REVIEW.md](REVIEW.md) is what a change is checked against.

## Licence

Depot is under the [Mozilla Public License 2.0](LICENSE), and copies from before 31 December 2026 are under the GNU General Public
License, version 3. Some folders have a licence of their own:

- The Swift packages, which ship with the games people make, are under the [BSD 3-Clause License](depot-core/LICENSE).
- The lemonade stand that new games can start as is in the public domain, [its code](src/Depot/Starter/LICENSE) and
  [its art](src/Depot/Starter/art/LICENSE), so a game made from it is yours.
- [Dress Up Zack](examples/dress-up-zack/README.md#licences), [Distro Tycoon](examples/distro-tycoon/README.md#licence), and
  [Hudini's examples](tests/Fixtures/LICENSE) in the tests each say their own.

Depot began as a spin-off of Roundhouse, [VentureOS](https://github.com/tonytins/VentureOS)'s IDE.
