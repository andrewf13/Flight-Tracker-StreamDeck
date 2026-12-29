# Ideas for the next version (December 2026)

Drawings from before the work started. The runway across the 15-key deck is built (version 0.58). The rest is not, and the numbers and frequencies are made up.

| | |
|---|---|
| ![Runway across the 15-key deck](Approach15.png) | ![Runway on the touch strip](ApproachPlus.png) |
| ![Landing roll on the touch strip](LandingPlus.png) | ![SimBrief flight plan](Plan15.png) |
| ![VATSIM](Vatsim15.png) | ![Charts on the TBM's screen](Charts15.png) |

## Where the data comes from

| Page | Source | Notes |
|---|---|---|
| Runway | [OurAirports](https://ourairports.com/data/) `runways.csv`, public domain | Ship a small copy with the plugin. No taxiway exits in it: those need the sim's own airport data. |
| SimBrief | `simbrief.com/api/xml.fetcher.php?username=NAME&json=1` | No key needed. Fetch when LOAD is pressed. Navigraph's developer terms apply. |
| VATSIM | `data.vatsim.net/v3/vatsim-data.json` | About 1.8 MB, renewed every 15 seconds. Fetch only while the page is showing. |
| Charts | A Working Title G3000 plugin in the Community folder | See below. |

## Charts on the TBM

The G3000 loads plugins written against `@microsoft/msfs-wtg3000-gtc` and `@microsoft/msfs-wtg3000-common`. The Stream Deck plugin would write `L:` variables, and the G3000 plugin would watch them and open the chart on a display pane.

- [Writing a touchscreen plugin](https://microsoft.github.io/msfs-avionics-mirror/2024/docs/avionics/g3000/gtc-plugins)
- [Chart sources](https://microsoft.github.io/msfs-avionics-mirror/2024/docs/avionics/g3000/features/electronic-charts). LIDO and FAA are built in. Navigraph's plugin adds its own.
- [Navigraph's rules](https://developers.navigraph.com/docs/general/restrictions) don't allow charts in desktop apps, so no chart is ever drawn on the Stream Deck.

To check first: that the TBM 930 in MSFS 2024 loads a third plugin beside Navigraph's, and what its pane events accept.

## Draw them again

`node source/draw.js .` needs Playwright.
