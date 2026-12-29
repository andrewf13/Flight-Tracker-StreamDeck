@echo off
rem Builds the plugin and puts it into the Stream Deck app on this PC
set PLUGIN=tech.flighttracker.streamdeck.sdPlugin
dotnet publish FlightStreamDeck.AddOn\FlightStreamDeck.AddOn.csproj -c Release -r win-x64 --self-contained -o build\%PLUGIN%
if %errorlevel% neq 0 exit /b %errorlevel%
taskkill -f -t -im StreamDeck.exe -fi "status eq running"
timeout 2
robocopy build\%PLUGIN% "%appdata%\Elgato\StreamDeck\Plugins\%PLUGIN%" /MIR /XD logs
if %errorlevel% geq 8 exit /b %errorlevel%
START /d "%ProgramW6432%\Elgato\StreamDeck" StreamDeck.exe
