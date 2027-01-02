#!/usr/bin/env bash
# Makes Depot's package for this computer, with Velopack, in artifacts/packages: deploy/package.sh [system]
#
# A system is osx-arm64, osx-x64, linux-x64, linux-arm64, win-x64, or win-arm64, and this computer's own unless it's named. Swift builds
# depot-render and depot-player only for the system it's on, so each has to be made there, apart from a Mac, which makes both of its own.
# On Windows, run it in Git Bash. Nothing is signed with a certificate, so macOS and Windows warn before opening one.
#
# It builds in artifacts/build, or the folder DEPOT_BUILD names, such as a container's own disk.
set -euo pipefail
cd "$(dirname "$0")"
here=$PWD root=$(cd .. && pwd)
project=$root/src/Depot
out=$root/artifacts/packages

# Not "Depot": on Windows it's installed in a folder of this name beside the one Depot keeps its list and games' memories in, which is
# Depot, and uninstalling deletes it.
id=TonyBark.Depot

case "$(uname -s)-$(uname -m)" in
    Darwin-arm64) own=osx-arm64 ;;
    Darwin-x86_64) own=osx-x64 ;;
    Linux-x86_64) own=linux-x64 ;;
    Linux-aarch64) own=linux-arm64 ;;
    MINGW*-x86_64 | MSYS*-x86_64) own=win-x64 ;;
    MINGW*-aarch64 | MSYS*-aarch64) own=win-arm64 ;;
    *) echo "Depot has no package for $(uname -s) on $(uname -m)." >&2; exit 1 ;;
esac
system=${1:-$own}
case $system in
    osx-arm64 | osx-x64 | linux-x64 | linux-arm64 | win-x64 | win-arm64) ;;
    *) echo "There's no system called $system. They are osx-arm64, osx-x64, linux-x64, linux-arm64, win-x64, and win-arm64." >&2; exit 1 ;;
esac
if [ "$system" != "$own" ] && [ "${system%-*}-${own%-*}" != osx-osx ]; then
    echo "This computer is $own, and $system can only be made on one." >&2
    exit 1
fi
if [ "${system%-*}" = linux ] && ! command -v mksquashfs >/dev/null; then
    echo "$system needs mksquashfs, which is in squashfs-tools." >&2
    exit 1
fi

build=${DEPOT_BUILD:-$root/artifacts/build}/$system
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
app=$work/app
mkdir -p "$build" "$out" "$app/Licences"

# The tools are listed in the repository's folder.
cd "$root"
dotnet tool restore >/dev/null

echo "Building Depot for $system"
dotnet restore "$project" -r "$system" --artifacts-path "$build/dotnet" -v quiet
property() { dotnet msbuild "$project" -t:GitVersion -getProperty:"$1" -p:ArtifactsPath="$build/dotnet" | tr -d '\r'; }
version=$(property GitSemVerMajor).$(property GitSemVerMinor).$(property GitSemVerPatch)
[[ $version =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "GitInfo gave no version. It said \"$version\"." >&2; exit 1; }
[ "$(property GitIsDirty)" = 0 ] || version=$version-modified
dotnet publish "$project" -c Release -r "$system" --self-contained --artifacts-path "$build/dotnet" -p:Version="$version" \
    -p:DebugType=none -o "$app" -v quiet -clp:ErrorsOnly

# They go beside Depot, which is the first place it looks for them.
exe=
[ "${system%-*}" = win ] && exe=.exe
options=(-c release)
case $system in
    osx-arm64) options+=(--arch arm64) ;;
    osx-x64) options+=(--arch x86_64) ;;
    *) options+=(--static-swift-stdlib) ;; # A Mac has Swift's libraries already.
esac
if [ "${system%-*}" = linux ]; then
    echo "Building libxml2"
    "$here/libxml2.sh" "$build/libxml2"
    options+=(-Xlinker "-L$build/libxml2")
    export PKG_CONFIG_PATH=$build/libxml2${PKG_CONFIG_PATH:+:$PKG_CONFIG_PATH}
fi
for program in depot-render depot-player; do
    echo "Building $program"
    swift=(swift build --package-path "$root/$program" --scratch-path "$build/$program" "${options[@]}")
    "${swift[@]}" >"$work/$program.log" 2>&1 || { cat "$work/$program.log" >&2; exit 1; }
    cp "$("${swift[@]}" --show-bin-path)/$program$exe" "$app/"
    # Its debug symbols are a third of its size.
    if [ -z "$exe" ]; then strip -S "$app/$program"; fi
    if [ "${system%-*}" = linux ] && readelf -d "$app/$program" | grep -q 'NEEDED.*libxml2'; then
        echo "$program still needs the system's libxml2, and wouldn't start where it's newer." >&2
        exit 1
    fi
done

# What's in the package, at the versions that are.
packages=$(dotnet nuget locals global-packages --list | sed 's/^[^:]*: //' | tr -d '\r')
packages=${packages%/}
assets=$build/dotnet/obj/Depot/project.assets.json
package() { echo "$packages/$1/$(sed -n "s|^ *\"$1/\([^\"]*\)\": {.*|\1|Ip" "$assets" | head -1)"; }
licences=$app/Licences
cp "$here/Licences.txt" "$licences/"
cp LICENSE "$licences/Depot.txt"
cp depot-render/LICENSE "$licences/depot-render-LICENSE"
cp depot-player/LICENSE "$licences/depot-player-LICENSE"
cp "$(package skiasharp)/LICENSE.txt" "$licences/SkiaSharp-LICENSE.txt"
cp "$(package skiasharp.nativeassets.linux)/THIRD-PARTY-NOTICES.txt" "$licences/SkiaSharp-THIRD-PARTY-NOTICES.txt"
cp "$(package harfbuzzsharp)/LICENSE.txt" "$licences/HarfBuzzSharp-LICENSE.txt"
cp "$(package avalonia.angle.windows.natives)/LICENSE" "$licences/Angle-LICENSE"
cp "$(package onigwrap)/THIRD-PARTY-NOTICES.TXT" "$licences/Onigwrap-THIRD-PARTY-NOTICES.TXT"
runtime=$(ls -d "$packages/microsoft.netcore.app.runtime.$system"/* | sort -V | tail -1)
cp "$runtime/LICENSE.TXT" "$licences/DotNet-LICENSE.TXT"
cp "$runtime/THIRD-PARTY-NOTICES.TXT" "$licences/DotNet-THIRD-PARTY-NOTICES.TXT"
checkouts=$build/depot-player/checkouts
cp "$checkouts/Hudini/LICENSE" "$licences/Hudini-LICENSE"
cp "$checkouts/Hudini/Licenses/Figtree-OFL.txt" "$licences/"
cp "$checkouts/Nightwing/LICENSE" "$licences/Nightwing-LICENSE"
cp "$checkouts/swift-argument-parser/LICENSE.txt" "$licences/swift-argument-parser-LICENSE.txt"
cp "$checkouts/ZIPFoundation/LICENSE" "$licences/ZIPFoundation-LICENSE"
cp "$checkouts/raylib-swift/LICENSE" "$licences/raylib-swift-LICENSE"
cp "$checkouts/raylib-swift/Sources/CRaylib/raylib/LICENSE" "$licences/raylib-LICENSE"
cp "$checkouts/raylib-swift/Sources/CRaylib/raylib/external/glfw/LICENSE.md" "$licences/GLFW-LICENSE.md"
if [ "${system%-*}" != osx ]; then
    resources=$(swift -print-target-info | tr -d '\r' | sed -n 's/.*"runtimeResourcePath" *: *"\(.*\)".*/\1/p' | sed 's|\\\\|/|g')
    cp "$resources/../../share/swift/LICENSE.txt" "$licences/Swift-LICENSE.txt"
fi
if [ "${system%-*}" = linux ]; then cp "$build/libxml2/libxml2-Copyright" "$licences/"; fi

# Whoever runs it needs to read everything in it, whatever the umask it was built under. Swift's checkouts are read-only, and a
# Mac's signature is written on the files.
chmod -R u+w,a+rX "$app"

echo "Packing $version"
options=(--packId "$id" --packVersion "$version" --packTitle Depot --packAuthors "Tony Bark" --packDir "$app"
    --outputDir "$work/packed" --runtime "$system" --channel "$system")
case $system in
    osx-*)
        # A Mac's icon is every size in one file, made from the one picture.
        mkdir "$work/depot.iconset"
        for size in 16 32 128 256; do
            sips -z $size $size "$here/depot.256x256.png" --out "$work/depot.iconset/icon_${size}x$size.png" >/dev/null
            sips -z $((size * 2)) $((size * 2)) "$here/depot.256x256.png" --out "$work/depot.iconset/icon_${size}x$size@2x.png" >/dev/null
        done
        iconutil -c icns "$work/depot.iconset" -o "$work/depot.icns"
        # An ad hoc signature, with no name on it, which an arm64 Mac needs to run anything.
        options+=(--mainExe Depot --icon "$work/depot.icns" --bundleId dev.tonytins.depot --signAppIdentity - --noInst)
        ;;
    linux-*) options+=(--mainExe Depot --icon "$here/depot.256x256.png" --categories Development) ;;
    win-*) options+=(--mainExe Depot.exe --icon "$here/depot.ico" --shortcuts StartMenuRoot) ;;
esac
dotnet vpk pack "${options[@]}" >"$work/vpk.log" 2>&1 || { cat "$work/vpk.log" >&2; exit 1; }

# What Velopack makes for updates is left out, since Depot doesn't look for any.
made=$work/packed/$id-$system name=$out/Depot-$version
case $system in
    osx-*) mv "$made-Portable.zip" "$name-macos-${system#osx-}.zip" ;;
    linux-*) mv "$work/packed"/*.AppImage "$name-$system.AppImage" ;;
    win-*) mv "$made-Setup.exe" "$name-windows-${system#win-}-setup.exe"; mv "$made-Portable.zip" "$name-windows-${system#win-}.zip" ;;
esac
(cd "$out" && ls -1 | grep -F "Depot-$version-" | sed "s|^|artifacts/packages/|")
