#!/usr/bin/env bash
# Builds libxml2 to go inside the Swift programs on Linux: deploy/libxml2.sh <folder>
#
# Swift's FoundationXML uses it, and --static-swift-stdlib leaves it out. Left to the system, a program starts only where there's a
# libxml2.so.2, which newer systems have replaced. The linker takes this one when it's told to look in the folder first:
#
#     PKG_CONFIG_PATH=<folder> swift build -c release --static-swift-stdlib -Xlinker -L<folder>
#
# A system's own static copy won't do, since it brings in ICU and more.
#
# The system's zlib.pc names the system's folder, which would go ahead of this one and give the linker the system's libxml2. The folder has
# a zlib.pc that names none, and PKG_CONFIG_PATH has it read instead.
set -euo pipefail

# The last that fits what Swift's Foundation was built against. 2.14 changed it, as libxml2.so.16.
version=2.13.9
sum=a2c9ae7b770da34860050c309f903221c67830c86e4a7e760692b803df95143a

[ $# = 1 ] || { echo "Name one folder to put libxml2 in." >&2; exit 1; }
[ "$(uname -s)" = Linux ] || { echo "Only the Linux programs need libxml2 built." >&2; exit 1; }
mkdir -p "$1"
folder=$(cd "$1" && pwd)
if [ -f "$folder/libxml2.a" ] && [ "$(cat "$folder/version" 2>/dev/null)" = "$version" ]; then exit; fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cd "$work"
curl -fsSL "https://download.gnome.org/sources/libxml2/${version%.*}/libxml2-$version.tar.xz" -o libxml2.tar.xz
echo "$sum  libxml2.tar.xz" | sha256sum --check --quiet || { echo "What came as libxml2 $version isn't it." >&2; exit 1; }
tar -xf libxml2.tar.xz
cd "libxml2-$version"

# Swift brings clang. What's left out is what would need another library, and Foundation uses none of it.
{
    CC=${CC:-clang} CFLAGS="-O2 -fPIC" ./configure --disable-shared --enable-static --without-python --without-icu \
        --without-lzma --without-zlib --without-http --without-readline --without-history --without-modules --without-debug
    make -j"$(nproc)" libxml2.la
} >"$work/build.log" 2>&1 || { cat "$work/build.log" >&2; exit 1; }

cp Copyright "$folder/libxml2-Copyright"
cp .libs/libxml2.a "$folder/"
printf 'Name: zlib\nDescription: The system zlib, with no folder named\nVersion: 1\nLibs: -lz\n' >"$folder/zlib.pc"
# Last, since it says the rest is there.
echo "$version" >"$folder/version"
