# Packaging Depot

`package.sh` makes Depot's package for the computer it's run on, in `artifacts/packages`. .NET, `depot-render`, and
`depot-player` are inside, so nothing else needs installing. [Velopack](https://velopack.io) puts it together.

```sh
deploy/package.sh            # a zipped app on a Mac, an AppImage on Linux, or an installer and a zip on Windows
deploy/package.sh osx-x64    # on a Mac, for the other kind of Mac
```

It needs what [building Depot](../book/src/start/getting-depot.md#what-it-needs) does, and also:

- on Linux, `mksquashfs`, from `squashfs-tools`;
- on Windows, Git Bash. Nobody has made [the Windows packages](../docs/known-issues.md#dp-12-depot-is-untried-on-windows) yet.

Each has to be made on its own system, since Swift builds `depot-render` and `depot-player` only for the one it's on.

It builds in `artifacts/build`, or the folder `DEPOT_BUILD` names. The version is `GitInfo.txt`'s, plus the commits since it
changed.

## Opening one

The packages [aren't signed](../docs/known-issues.md#dp-13-the-packages-arent-signed), so macOS and Windows warn before opening
one. On a Mac, try to open Depot once, then choose Open Anyway in System Settings ▸ Privacy & Security. It needs macOS 15 or
later.

Depot never looks for updates, and its icon is a placeholder.

## What's here

| File | What it is |
| --- | --- |
| `package.sh` | The script |
| `Licences.txt` | The licences of everything in a package. A new dependency is added here too |
| `depot.svg`, `depot.256x256.png`, `depot.ico` | The icon |
