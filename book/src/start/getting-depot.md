# Getting Depot

Build Depot from its source, and open a game in it.

## Overview

There are no downloads yet. Depot runs on macOS 15 or later, and on Linux. It's written for Windows too, but
[nobody has tried it there](https://github.com/tonytins/Depot/blob/main/docs/known-issues.md#dp-12-depot-is-untried-on-windows).

## What it needs

- The [.NET 10 SDK](https://dotnet.microsoft.com/download), for Depot itself.
- [Swift 6.3](https://www.swift.org/install/) or later, for the two programs that draw and play games.
- On Linux, the headers raylib is built with, and zlib's. On Ubuntu:

```sh
sudo apt-get install libx11-dev libxrandr-dev libxinerama-dev \
    libxcursor-dev libxi-dev libxext-dev libgl1-mesa-dev zlib1g-dev
```

## Building it

```sh
git clone https://github.com/tonytins/Depot.git
cd Depot
(cd depot-render && swift build)
(cd depot-player && swift build)
dotnet run --project src/Depot
```

That opens the welcome window, which starts a new game or document, and lists the ones opened lately. To open something right
away, name it:

```sh
dotnet run --project src/Depot -- examples/dress-up-zack
```

To have Depot as an app that doesn't need .NET or Swift,
[make a package](https://github.com/tonytins/Depot/blob/main/deploy/README.md).

## When it can't draw or play

Depot draws with `depot-render` and plays with `depot-player`. Without them it can still edit text and save. It looks for
each in this order:

1. The path in `DEPOT_RENDER` or `DEPOT_PLAYER`.
2. Beside Depot itself.
3. In the source Depot is run from, in the program's `.build/release` or `.build/debug`, whichever is newer.
4. In the `PATH`.

## See Also

- [Your First Game](your-first-game.md)
- [Finding Your Way Around](finding-your-way-around.md)
- [Games and Their Files](../games/files.md)
