# Run by pupnet after `dotnet publish` on Windows, as post-publish.sh is on Linux: builds depot-render and
# depot-player for the package's architecture, with Swift's runtime built in, and puts them beside Depot, the first place
# Depot looks for them.
# Swift doesn't build for another architecture here, so a package for one needs a machine of that architecture.
#
# Not yet run: it needs Windows with Swift, and raylib-swift and Hudini haven't been built on Windows.
$ErrorActionPreference = 'Stop'

if (-not $env:BUILD_APP_BIN -or -not $env:BUILD_ARCH) {
    throw 'post-publish: BUILD_APP_BIN or BUILD_ARCH is unset; pupnet runs this script after dotnet publish.'
}

$wanted = switch ($env:BUILD_ARCH) {
    'x64' { 'AMD64' }
    'arm64' { 'ARM64' }
    default { throw "post-publish: the Swift programs aren't built for $($env:BUILD_ARCH)." }
}
if ($env:PROCESSOR_ARCHITECTURE -ne $wanted) {
    throw "post-publish: this is an $($env:PROCESSOR_ARCHITECTURE) machine, so it can't build the Swift programs for $wanted. Package on $wanted."
}

foreach ($program in 'depot-render', 'depot-player') {
    $package = Join-Path $PSScriptRoot "..\$program"
    # Each has a folder of its own to build in.
    $scratch = if ($env:DEPOT_SWIFT_SCRATCH) { Join-Path $env:DEPOT_SWIFT_SCRATCH $program } else { Join-Path $package '.build' }
    $arguments = @('build', '--package-path', $package, '--scratch-path', $scratch, '-c', 'release', '--static-swift-stdlib')

    swift @arguments
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $bin = swift @arguments --show-bin-path
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Copy-Item (Join-Path $bin "$program.exe") $env:BUILD_APP_BIN
}
Write-Output "post-publish: depot-render.exe and depot-player.exe are in $($env:BUILD_APP_BIN)."
