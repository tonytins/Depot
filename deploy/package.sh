#!/bin/sh
# Builds one of Depot's packages with PupNet Deploy, at the version GitInfo gives the build.
#
#   deploy/package.sh <kind> [runtime]
#
# kind is appimage on Linux, or setup or zip on Windows (under a POSIX shell such as Git Bash); runtime defaults to
# this machine's, such as linux-x64 or linux-arm64. Packages land in artifacts/packages.
set -eu

kind=${1:?usage: deploy/package.sh <appimage|setup|zip> [runtime]}
cd "$(dirname "$0")/.."

if [ $# -ge 2 ]; then
    runtime=$2
else
    case "$(uname -s)-$(uname -m)" in
        Linux-x86_64) runtime=linux-x64 ;;
        Linux-aarch64) runtime=linux-arm64 ;;
        MINGW*-x86_64 | MSYS*-x86_64 | CYGWIN*-x86_64) runtime=win-x64 ;;
        *) echo "package: name the runtime for $(uname -s) $(uname -m), such as linux-x64." >&2; exit 1 ;;
    esac
fi

# GitInfo's version, without its +branch.commit, which packages don't take. GitInfo's targets come with the
# package, so a fresh checkout is restored first.
dotnet restore src/Depot/Depot.csproj >/dev/null
version=$(dotnet msbuild src/Depot/Depot.csproj -nologo -target:GitVersion -getProperty:GitSemVerMajor \
    -getProperty:GitSemVerMinor -getProperty:GitSemVerPatch | tr -d ' \r' \
    | sed -n 's/.*"GitSemVer\(Major\|Minor\|Patch\)":"\([0-9]*\)".*/\2/p' | paste -sd. -)
case "$version" in
    *.*.*) ;;
    *) echo "package: GitInfo gave no version (got \"$version\")." >&2; exit 1 ;;
esac

dotnet tool restore >/dev/null
exec dotnet pupnet deploy/Depot.pupnet.conf --kind "$kind" --runtime "$runtime" --app-version "$version" --skip-yes
