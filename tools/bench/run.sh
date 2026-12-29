#!/bin/sh
# Builds and runs the speed test on Linux. Needs dotnet 9, node with ws, gcc.
set -e
cd "$(dirname "$0")"
export EnableWindowsTargeting=true
dotnet build Bench.csproj -c Release -v q --nologo
out=bin/Release/net9.0-windows
gcc -shared -fPIC -o $out/SimConnect.dll lastid.c
# The two halves measure different things on different cores, so they can run together
node deck.js $out/Bench.dll "$(command -v dotnet)" load & node deck.js $out/Bench.dll "$(command -v dotnet)" feel; wait
