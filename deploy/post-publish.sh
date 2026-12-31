#!/bin/sh
# Run by pupnet after `dotnet publish`: builds depot-render and depot-player for the package's
# architecture, with Swift's runtime built in, and puts them beside Depot, the first place Depot looks for them. Swift doesn't build for
# another architecture here, so a package for one needs a machine of that architecture.
#
# DEPOT_SWIFT_SCRATCH sets the folder where SwiftPM builds, so a Linux build in a container shared with a Mac checkout doesn't
# mix with the Mac's .build.
set -eu

: "${BUILD_APP_BIN:?BUILD_APP_BIN is unset; pupnet runs this script after dotnet publish.}"
: "${BUILD_ARCH:?BUILD_ARCH is unset; pupnet runs this script after dotnet publish.}"

case "$BUILD_ARCH" in
    x64) wanted=x86_64 ;;
    arm64) wanted=aarch64 ;;
    *) echo "post-publish: the Swift programs aren't built for $BUILD_ARCH." >&2; exit 1 ;;
esac
machine=$(uname -m)
if [ "$machine" != "$wanted" ]; then
    echo "post-publish: this is a $machine machine, so it can't build the Swift programs for $wanted. Package on $wanted." >&2
    exit 1
fi

# pupnet 1.10 doesn't always run this from its own folder, so paths start from the script.
root=$(cd "$(dirname "$0")/.." && pwd)
for program in depot-render depot-player; do
    package=$root/$program
    # Each has a folder of its own to build in.
    scratch=${DEPOT_SWIFT_SCRATCH:+$DEPOT_SWIFT_SCRATCH/$program}
    scratch=${scratch:-$package/.build}
    swift build --package-path "$package" --scratch-path "$scratch" -c release --static-swift-stdlib
    bin=$(swift build --package-path "$package" --scratch-path "$scratch" -c release --static-swift-stdlib --show-bin-path)
    cp "$bin/$program" "$BUILD_APP_BIN/$program"
    # Its debug symbols are a third of its size, and a package has no use for them.
    if command -v strip >/dev/null; then
        strip "$BUILD_APP_BIN/$program"
    else
        echo "post-publish: strip isn't installed, so $program keeps its debug symbols." >&2
    fi
done

# Whoever runs the package needs to read everything in it and run its programs, whatever the umask it was built under.
chmod -R a+rX "$BUILD_APP_BIN"
echo "post-publish: depot-render and depot-player are in $BUILD_APP_BIN."
