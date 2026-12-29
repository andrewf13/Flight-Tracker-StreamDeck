#!/bin/sh
# Draws every page, then writes the profiles into docs/profiles
set -e
cd "$(dirname "$0")"
rm -rf out && mkdir out
python3 build.py describe out/pages.json
dotnet run -c Release --project ../preview/Preview.csproj -- out/pages.json out
python3 build.py pack out/tiles ../../docs/profiles
python3 build.py plugin
python3 site.py out/pages ../../docs
