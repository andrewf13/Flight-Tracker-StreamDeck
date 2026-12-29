# Aircraft profiles

These scripts write every `.streamDeckProfile` in `docs/profiles`.

- `aircraft.py` lists the aircraft, one line each. A line says what the aircraft has: engines, retractable gear, autopilot and so on.
- `pages.py` turns that line into pages. The Airbus and ATR pages are here too.
- `addons.py` has the add-on aircraft with switches of their own: FlyByWire A320, Headwind, Fenix, PMDG, Concorde, F-35 and F-16.
- `now.py` picks the keys for each phase of flight on the NOW page, from the keys on the other pages.
- `extras.py` has what every aircraft shares: the walk-around, cameras, GSX, SayIntentions, and the Quick start profile.
- `favourites.py` has the C152 and TBM 930, laid out by hand, and the home page of the Flight profile.
- `keys.py` is the list of key types.

To add an aircraft, add a line to `aircraft.py` and run the line below. Add the names the sim uses for it to `MATCH` as well, so MY PLANE can find it.

```
sh tools/profiles/build.sh
```

It needs Python 3 and the .NET 9 SDK. It draws every page to `tools/profiles/out/pages` so you can look before you fly.

Gauges never have limits typed in. They ask the sim for the aircraft's fuel capacity and rated rpm. The C152 and TBM 930 are the exception, because their limits are known.

`python3 build.py check <presets.json>` lists any event or variable that neither the plugin nor a HubHop preset export has heard of.

`build.py plugin` lists the profiles in the plugin's manifest and writes `planes.json`, the names MY PLANE looks for. Every profile ships inside the plugin.

`site.py` writes the keys and page list for the getting started page (`docs/keys` and `docs/aircraft.js`). `build.sh` runs it for you. It needs Pillow (`pip install pillow`).
