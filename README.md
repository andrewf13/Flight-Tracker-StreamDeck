# Flight Tracker for Stream Deck

Fly Microsoft Flight Simulator from an Elgato Stream Deck. Keys show what the aircraft is doing: they light up when a switch is on, and the dials move as you fly.

![The C152 page: lights, radios, flaps, carb heat, fuel and the runway page](docs/images/c152.png)

**New here? Start with the [getting started page](https://andrewf13.github.io/Flight-Tracker-StreamDeck/).** Install one file, press MY PLANE and fly.

This is a fork of [nguyenquyhy/Flight-Tracker-StreamDeck](https://github.com/nguyenquyhy/Flight-Tracker-StreamDeck). The original did the hard part. This version adds:

- **Ready-made pages for 136 aircraft.** Everything in MSFS 2024 up to the Aviator edition, plus popular add-ons:
  - Airliners: Fenix A320 family, FlyByWire A320 and A380, iniBuilds A350, Headwind A330-900neo, PMDG 737 and 777, and DC Designs Concorde.
  - Fighters: IndiaFoxtEcho F-35 and SC Designs F-16.
- **One file to install.** All the pages come with the plugin. MY PLANE sees what you're flying and opens the right ones.
- **The walk-around.** Covers, chocks and gear pins show amber until they're off. There are keys to walk around the aircraft too.
- **Cameras.** Cockpit, outside, drone, pilot and copilot views, and zoom, one press each.
- **Replay.** Every takeoff and landing is saved by itself. Press REPLAY to watch it from outside, with the touchdown in slow motion, then go back to flying.
- **GSX and SayIntentions.AI pages**, if you have them.
- **New keys.** More than 80 icons, chosen to be read at a glance.
- **The runway across the middle row.** See how far out you are, whether you're lined up and how much runway is left.
- **Keys that follow the flight.** The NOW page shows what you need at this moment: lights and pressure while you taxi, the runway on final.
- **Less work for your PC.** It only redraws a key when its picture changes.
- **Easy bug reports.** Press REPORT, scan the code and say what went wrong.
- **Switches inside add-on aircraft**, without MobiFlight. See [the guide](docs/USERGUIDE.md#switches-inside-an-add-on-aircraft).

| | |
|---|---|
| ![TBM 930](docs/images/tbm.png) | ![TBM 930 autopilot](docs/images/autopilot.png) |
| ![Radios](docs/images/radios.png) | ![A350 autopilot](docs/images/a350-autopilot.png) |

![The NOW page in the TBM 930 while taxiing, taking off, cruising and on final](docs/images/now.png)

## Install

You need Windows 10 or 11, the Stream Deck app 6.6 or later, and MSFS.

1. Download the [plugin](https://github.com/andrewf13/Flight-Tracker-StreamDeck/releases/latest/download/tech.flighttracker.streamdeck.streamDeckPlugin) and double-click it.
2. Say yes when Stream Deck offers to add the **Quick start** profile.
3. Start a flight, then press **MY PLANE**. The first time you open an aircraft's pages, Stream Deck asks if it can add them.

Quick start also works by itself in any aircraft, including ones without pages of their own. Hold MY PLANE to come back to it.

You can still download one aircraft at a time from [docs/profiles](docs/profiles). The aircraft pages are laid out for the 15-key Stream Deck. The plugin itself runs on the other models, where you place the keys yourself.

If you already use the original plugin, this one takes its place and your own keys keep their settings. Back up your profiles first anyway, in the Stream Deck app's settings.

## What's been tested

The plugin is built and started on Windows for every change. The aircraft pages have been checked against Microsoft's lists of controls, but most haven't been flown yet. If a key does nothing or shows the wrong thing, press the REPORT key, or [open an issue](https://github.com/andrewf13/Flight-Tracker-StreamDeck/issues) with the aircraft and the key.

The add-on pages use switch names from the makers' documents and from lists that owners publish on [HubHop](https://hubhop.mobiflight.com).

## Navigraph, SimBrief and VATSIM

You don't need any of them. If you have them, [the guide](docs/USERGUIDE.md#navigraph-simbrief-vatsim-and-other-extras) says what works now and what's planned.

## Make your own keys

The [user guide](docs/USERGUIDE.md) covers each kind of key and every setting.

## Build it

You need the .NET 9 SDK on Windows.

```
git clone --recursive https://github.com/andrewf13/Flight-Tracker-StreamDeck
cd Flight-Tracker-StreamDeck
dotnet test FlightStreamDeck.LogicsTests
deploy.bat
```

`deploy.bat` closes the Stream Deck app, builds the plugin, puts it in place and starts the app again.

- `tools/profiles` writes the aircraft pages. Adding an aircraft is usually one line. [How it works](tools/profiles/README.md).
- `tools/runways` packs the runway list from OurAirports.
- `tools/bench` runs the plugin against a pretend simulator and measures it.
- `report` is the website behind the REPORT key. [How it works](report/README.md).
- To publish, push a tag such as `v0.61`. GitHub builds the plugin and makes a release.

## Licence and thanks

GPL v3, the same as the original by Hy, Pieter and rmroc451. Most icons are [Material Design Icons](https://pictogrammers.com/library/mdi/) (Apache 2.0). The typeface is [B612](https://b612-font.com/), made for cockpit screens (Open Font License). Runway positions are from [OurAirports](https://ourairports.com/data/) (public domain).

Not connected with Elgato, Microsoft or any aircraft maker. For the simulator only.
