# User guide

New to this? The [getting started page](https://andrewf13.github.io/Flight-Tracker-StreamDeck/) gets you flying with ready-made pages. Come back here when you want to change a key or make your own.

- [Quick start](#quick-start)
- [What the colours mean](#what-the-colours-mean)
- [The keys](#the-keys)
- [Generic Toggle Button](#generic-toggle-button)
- [Switches inside an add-on aircraft](#switches-inside-an-add-on-aircraft)
- [Walk-around](#walk-around)
- [Cameras](#cameras)
- [Navigraph, SimBrief, VATSIM and other extras](#navigraph-simbrief-vatsim-and-other-extras)
- [Generic Gauge](#generic-gauge)
- [Preset keys](#preset-keys)
- [NAV & COM](#nav--com)
- [Runway](#runway)
- [NOW](#now)
- [Replay](#replay)
- [Report a problem](#report-a-problem)
- [Your own pictures](#your-own-pictures)
- [When something isn't working](#when-something-isnt-working)

## Quick start

1. Install the plugin and say yes to the **Quick start** profile.
2. Start a flight.
3. Press **MY PLANE**. It shows the aircraft you're in, and opens its pages. Stream Deck asks before it adds them the first time.

For a first flight, three keys do most of the work:

- **PREFLIGHT**: take off everything that's amber.
- **ENGINE**: press AUTO ON and the sim starts the aircraft for you.
- **NOW**: leave this open. Its keys change as you taxi, take off, cruise and land.

If MY PLANE says OTHER, there are no pages for that aircraft yet. Quick start works in it anyway. Press REPORT to send us its name.

To change aircraft, press FLIGHT, EXTRAS, then MY PLANE. Hold MY PLANE to go back to Quick start. The pages are for the 15-key Stream Deck. On other models the key shows a warning sign.

Stream Deck keeps the copy it added, so a new version of the plugin doesn't change pages you already have. To get the new ones, delete that aircraft's profile in the Stream Deck app and press MY PLANE again.

The pages are yours to change. If you'd like to keep an aircraft's page as the first thing you see, choose its profile in the Stream Deck app.

## What the colours mean

| Colour | Meaning |
|---|---|
| Green | On |
| Amber | On, and worth remembering, such as the parking brake |
| Cyan | A number you set, such as the heading bug |
| White | A live reading |
| Red | Past a limit |
| Blue bar | Opens another page |

## The keys

Drag these from the **Flight Tracker** group in the Stream Deck app.

| Key | Use it for |
|---|---|
| Generic Toggle Button | Any switch or number in the sim. The ready-made pages are mostly these. |
| Generic Gauge | A dial, or a two-sided bar such as left and right fuel. |
| Preset Toggle Buttons | Autopilot modes. Pick one from a list. |
| Increase value, Decrease value | Heading, altitude, speed, pressure and course. |
| Preset Dial Buttons | The same values on a Stream Deck + dial. |
| NAV & COM | Radios, with a number pad. |
| My plane | Opens the ready-made pages for the aircraft you're in. |
| Runway | The runway ahead across five keys, with your distance, height and crosswind. |
| Replay | Plays your last takeoff or landing. The dropdown has the rest of the player. |
| Report a problem | Sends us the plugin's log, and gives you a code to scan. |
| Horizon Button, Wind Button | Just what they say. |

## Generic Toggle Button

![Carb heat on, parking brake on, flaps at ten degrees](images/key-toggle.png)

Every field is optional. Leave out what you don't need.

| Field | What it does | Example |
|---|---|---|
| Header | The label. Nine letters or fewer looks best. | `HDG` |
| Toggle event | What happens when you press the key. | `HEADING_BUG_SET` |
| Toggle parameter | A number, or a variable to read, sent with the event. | `PLANE HEADING DEGREES MAGNETIC` |
| Hold event, Hold parameter | The same, when you hold the key for a second. | |
| Feedback value | Lights the key when this is on. | `AUTOPILOT HEADING LOCK` |
| Display value | Shows this number. | `AUTOPILOT HEADING LOCK DIR` |
| Unit & Decimals | Changes the unit or the number of decimals. | `psi`, `1` |
| Icon | Automatic picks one from the event. You can choose another, or none. | |

The example column makes a key that shows the heading bug, lights up in heading mode and, when pressed, sets it to where you're pointing.

**Feedback value** can compare. `FLAPS HANDLE INDEX==2` lights the key at the second flap setting. You can use `==`, `!=`, `>`, `<`, `>=` and `<=`, with a number or another variable on the right.

**Finding names.** Microsoft lists every [event](https://docs.flightsimulator.com/html/Programming_Tools/Event_IDs/Event_IDs.htm) and every [variable](https://docs.flightsimulator.com/html/Programming_Tools/SimVars/Simulation_Variables.htm). Both work as listed.

## Switches inside an add-on aircraft

Detailed aircraft often ignore the sim's own events and keep their switches in variables that start with `L:`. Put one in **Toggle event** or **Hold event** and the key works the switch directly.

| Type this | The key will |
|---|---|
| `L:NAME` | Swap it between 0 and 1 |
| `L:NAME=2` | Set it to 2 |
| `L:NAME=0,1,2` | Step to the next value in the list |
| `L:NAME!` | Press and let go: 1, then 0 a moment later |
| `L:NAME+1` or `L:NAME-1` | Turn a knob by that much. Any number works, such as `+100` for altitude |
| `L:NAME++` | Press and let go of a button that counts: 1 more, then 1 more again. The Fenix Airbuses use these |

The sim's own variables work the same way if you start them with `A:`, as long as Microsoft lists them as settable. You can add a unit after a comma: `A:CHASE CAMERA ZOOM,percent+5`.

**One key, several jobs.** Put `;` between them: `NAV_LIGHTS_SET;STROBES_SET` with `1` as the parameter turns both on. They're sent in order, and all get the same parameter.

`L:` names also work in **Feedback value** and **Display value**.

For example, the first battery on the FlyByWire A380 is `L:A32NX_OVHD_ELEC_BAT_1_PB_IS_AUTO` in both Toggle event and Feedback value.

[HubHop](https://hubhop.mobiflight.com) is the best place to look up names. Copy the part that starts with `L:` from inside the brackets. If the preset there uses `H:` or `B:` instead, this plugin can't reach it by itself. [MobiFlight can help](MOBIFLIGHT.md).

PMDG aircraft use one event for everything, `ROTOR_BRAKE`, and a number that says which switch. Put `ROTOR_BRAKE` in **Toggle event** and the number in the data field beside it. HubHop lists the numbers.

### What to know about the ready-made add-on pages

- **PMDG 737 and 777.** Some switches have more than two positions. Press moves the switch one way, hold moves it back. This goes for STROBE, NAV, LANDING, the APU, the engine starts, the generators and AUTOBRK.
- **Fenix.** Hold the number on SPD, HDG, ALT or VS to pull that knob. Press it to push.
- **Concorde.** NOSE moves the nose and visor. The sim treats them as flaps.
- **F-35.** SCREENS puts a page on the second or third part of the big display. HOOK is the tail hook on the A and C. On the B it opens the lift fan doors.
- **F-16.** AP PITCH steps through off, altitude hold and attitude hold.

## Walk-around

PREFLIGHT is on each aircraft's FLIGHT page, and on the first page of Quick start.

| Key | What it does |
|---|---|
| IN / OUT | Gets you out of the aircraft, and back in. It sends Shift+C, the sim's normal key for this. If you've changed that in the sim, change it here too. |
| WALK | A page of keys to walk, look around, run and crouch. Hold RUN to go back to walking. |
| PITOT, STATIC, ENGINE, PROP, WINDSHLD, GEAR PIN | Amber while that cover or pin is still on. Press to take it off or put it back. |
| CHOCKS | The same for the wheel chocks. |
| OTHER | Any cover the aircraft has that isn't in the list above. |
| ALL OFF | Takes everything off at once. |
| LIGHTS | All the outside lights on, so you can check them as you walk. Hold for all off. |
| PIT HEAT, FUEL | Pitot heat, and the total fuel. |

Aircraft don't have all of these. A key for one that isn't there stays dark. Putting covers back only works on the ground, and before the sim's update 4 the covers only answer while you're outside.

## Cameras

CAMERA is beside PREFLIGHT. It uses the sim's own cameras in MSFS 2024.

| Key | What it does |
|---|---|
| COCKPIT, OUTSIDE, FIXED, DRONE | Goes to that camera. The one you're using is green. FIXED is the set of cameras attached to the aircraft. |
| PILOT, CLOSE, LANDING, COPILOT | A view from the cockpit. LANDING sits you higher. |
| PANELS | Steps through close-ups of the instruments. |
| ANGLES | Steps around the outside of the aircraft. |
| ZOOM | Hold to keep going. |
| RESET | Puts the camera back. Hold to reset the zoom as well. |
| SMART | The smart camera, which follows points of interest. |

**ChasePlane** runs its own cameras, so these keys will fight with it. Use the Stream Deck app's Hotkey action with the keys you set in ChasePlane, or this free [ChasePlane plugin](https://flyawaysimulation.com/downloads/files/25126/chaseplane-direct-stream-deck-plugin-and-profiles/).

## Navigraph, SimBrief, VATSIM and other extras

The aircraft pages don't need any of these.

| | Today | Planned |
|---|---|---|
| Navigraph | Charts open in the cockpit or on the sim's tablet, using Navigraph's own add-ons | Keys that open the airport, departure and approach charts on the TBM's screens |
| SimBrief | Your plan loads through the sim's tablet or the aircraft's own | A flight plan page: route, fuel, next waypoint and top of descent |
| VATSIM | Radio and transponder keys work, because vPilot follows the aircraft's radios | A key for the controllers on around you, and their frequencies |

Anything that needs an account will be off until you turn it on.

**Navigraph.** With a Navigraph subscription, install its avionics plugin from Navigraph Hub to see its charts on the G1000, G3000 and G5000. That includes the TBM 930's screens. [Navigraph's G3000 notes](https://forum.navigraph.com/t/release-notes-navigraph-g3000-g5000-avionics-plugin/12204) say what each version does. The charts stay on the cockpit screens. This plugin won't draw them on the keys.

**VATSIM.** Tune with the COM1 key and set your squawk with XPDR on the RADIOS page. IDENT is there too. For push to talk, use the Stream Deck app's own Hotkey action with the key you chose in vPilot.

**SayIntentions.AI.** Press EXTRAS, then SAY INT.

| Key | What it does |
|---|---|
| COPILOT | The copilot handles the radio |
| ATC OFF | Turns its air traffic control off. Use this on VATSIM |
| TAXI LN | Shows the taxi path |
| FREEZE | Freezes everything SayIntentions does |
| CLR T/O, CLR LAND | Green once you're cleared to take off or land |
| ON RADIO | Green while you're talking |
| CREW, MECHANIC | Calls the cabin crew or the mechanic |
| VOL | Steps the volume through 0, 25, 50, 75 and 100 |

**GSX.** Press EXTRAS, then GSX. MENU opens the GSX menu, and the number keys pick from it. BOARD, REFUEL and DEPART are green while that service is under way. GSX doesn't publish these names, so tell us if a key does nothing.

## Generic Gauge

![Torque as a dial, fuel as a bar](images/key-gauge.png)

**Simple** is a dial with one number. **Custom** is a coloured bar with one or two values.

| Field | What it does |
|---|---|
| Display value | The variable to show. |
| Minimum, Maximum | The ends of the scale. Each can be a number or a variable. |
| Secondary value | A smaller number under the main one. Simple only. |
| Toggle value | An event to send when you press the key. |
| Bottom Header, Bottom Display value | The second value. Custom only. |
| Color Split by Percentage | The colours along the bar. `12:red,24:yellow,64:green` means the first 12% is red, the next 24% yellow and the rest green. |
| Orientation, Thickness, Chevron Size | The look of the bar. |
| Display absolute value | Drops the minus sign. |

If Minimum is larger than Maximum, the bar runs backwards. That's handy for trim.

## Preset keys

![Heading down, heading, heading up](images/key-preset.png)

**Preset Toggle Buttons** switch Avionics Master, AP Master, Heading, Nav, Altitude, Vertical Speed, FLC or Approach. Hold Heading to match the way you're pointing.

**Increase value** and **Decrease value** move a setting. Hold to move faster.

| Function | Press | Hold |
|---|---|---|
| Heading | 1 | 10 |
| Altitude | 100 ft | 1,000 ft |
| Vertical Speed | 100 ft/min | 100 ft/min |

They also do Air Speed, Altimeter, VOR1, VOR2 and ADF.

**Preset Dial Buttons** are for the dials on a Stream Deck +. Turn to change, press or tap the strip to switch on or off, and hold to match the aircraft.

## NAV & COM

![COM1, NAV1 and the transponder](images/key-radio.png)

The green number is in use and the cyan one is standby.

- **Press** to swap them.
- **Hold** to type a new frequency on a number pad. The Stream Deck app asks to install the number pad the first time.

**Tap/Hold functions** turns these around. **Dependencies** blanks the key until the battery or avionics are on. The number pad needs at least 15 keys, or a Stream Deck +.

## Runway

![The runway across the middle row, with distance, height and time above it](images/runway.png)

Every aircraft has a RUNWAY page. It wakes up when you're within ten miles of a runway and pointing roughly at it.

- **On the way in**, the aircraft slides along the row towards the runway. Inside the green wedge, you're lined up. The four lights by the runway work like the real ones: two white and two red is a normal descent, more red means you're low.
- **On the ground**, the row turns into the runway itself. DIST becomes LEFT FT, the runway you have left, and the last fifth is amber.
- **HEIGHT** is above the runway, not sea level.
- **XWIND** is the wind across the runway in knots, and the side it comes from.

It picks the runway you're pointing at. **Press** any runway key to choose the next one nearby. **Hold** it to go back to automatic.

To build your own, put five Runway keys side by side. Each one knows its column. The dropdown turns a key into a single reading instead.

It knows about 17,600 runways. Small strips are often missing, because nobody has recorded where both ends are.

## NOW

![The TBM 930's NOW page while taxiing, taking off, cruising and on final](images/now.png)

Every aircraft has a NOW page. Its keys change by themselves as the flight goes on, so the one you need next is usually there.

| Phase | Starts when | Main keys |
|---|---|---|
| PARKED | The engine is off and you're not moving | Battery, start, fuel, parking brake |
| TAXI | You start to move | Taxi light, pressure, flaps, transponder |
| TAKEOFF | You're lined up on a runway | The runway, power, speed, flaps |
| CLIMB | You pass 500 feet | Autopilot, altitude, gear, flaps |
| CRUISE | You've been level for 25 seconds | Heading, fuel, engine, sim rate |
| DESCENT | You've been going down for 10 seconds | Altitude, approach, pressure, landing light |
| FINAL | You're lined up and low enough to land | The runway, gear, flaps, speed |
| LANDED | You touch down | Lights, transponder, parking brake, watch the landing |

GEAR, FLAPS and LANDING stay in the same place whenever they're on the page. Nothing changes while you're holding a key, or for a moment after you let go.

The blue word at the top is the phase. **Press** it to move to the next one yourself, and it stays there. **Hold** it to go back to automatic.

It can guess wrong:

- Flying level in the circuit counts as CRUISE.
- Taxiing along a runway counts as TAKEOFF.
- At a strip the plugin doesn't know, FINAL won't start by itself, and TAKEOFF waits until you're doing 40 knots.

These keys come with the aircraft pages and have no settings.

## Replay

Watch your takeoffs and landings again, from any side, without leaving the flight. Open it from **EXTRAS**, then **REPLAY**. Once you've landed, there's a REPLAY key on the NOW page too. It goes straight to the landing.

![The replay page during a landing](images/replay.png)

There's nothing to start. The plugin remembers the last five minutes, and saves each takeoff and landing by itself.

| Key | What it does |
|---|---|
| TAKEOFF, LANDING | Plays the last one. Press it again to go back to flying. LANDING shows how hard you touched down, in feet per minute. |
| CLIPS | Goes through everything saved, newest first. |
| SAVE 1 MIN | Something good just happened? This keeps the last minute. |
| 5 SEC, PLAY | Back, pause and forward. |
| SPEED | Normal, half, quarter and double. |
| AUTO CAM | Changes the view every few seconds and slows down for the touchdown. It starts on. |
| ANGLES, COCKPIT, WING | Pick the view yourself. ANGLES goes around the aircraft, one press at a time. This turns AUTO CAM off. |
| GO LIVE | Goes back to flying. It's amber while a replay is on. |

Your flight waits while you watch. If you were in the air, you come back at the same place and speed **with the sim paused**, so you can get your hands on the controls first. Unpause when you're ready.

Good to know:

- It moves your own aircraft through the recording. The time of day, weather and traffic are the ones you have now.
- Flaps, gear and spoilers move. Rudder, ailerons and wheels don't. If you're parked, the gear stays down in a replay, so the aircraft is standing on it when you go back.
- **Watch replays while you're parked until you trust it.** Going back into the air can upset the autopilot in complex airliners.
- Don't use it on VATSIM or in multiplayer. Other pilots would see your aircraft jump.
- Clips last until you close the Stream Deck app. Each kind keeps the last 12.
- To keep one as a video, play it and record with the Windows Game Bar (Win+Alt+R).

The sim's own replay has no keys or events that a Stream Deck can reach, so this one is built into the plugin.

## Report a problem

REPORT is on each aircraft's FLIGHT page. When something looks wrong:

1. Press it. After a moment it shows a code.
2. Scan the code with your phone, say what went wrong, and send. Or hold the key to open the form on your PC.
3. Press it again to put the code away.

The report becomes a public [issue on GitHub](https://github.com/andrewf13/Flight-Tracker-StreamDeck/issues). You don't need an account.

It sends the plugin's log, your aircraft, the plugin and sim versions, and the last keys you pressed. Your Windows name, PC name, email addresses and flight plan names are taken out first. Nothing is sent until you press the key, and a report you don't finish deletes itself after three days.

## Your own pictures

Toggle, preset and radio keys can use your own pictures. Use a PNG of 144 x 144 pixels.

- **Embed** stores the picture in the profile, so it works on another PC.
- **Link** stores only the path. The profile stays small, and edits to the picture show up straight away.

## When something isn't working

**No key does anything.** Check you're sitting in the aircraft, not in the menus. Then restart the Stream Deck app.

**Something is wrong or missing.** Press REPORT and [tell us](#report-a-problem).

**One key does nothing.** The aircraft may use its own switch instead of the sim's. Look for an `L:` name, as above.

**Keys stop after you change their settings.** Restart the Stream Deck app.

**"Connected to Flight Simulator" keeps flashing in the sim.** Close the Stream Deck app, wait a few seconds and open it again.

**Everything is slow to react.** Plug the Stream Deck straight into the PC, not into a hub.

**"This custom action is already installed", but it isn't in the list.** Close the Stream Deck app, delete `tech.flighttracker.streamdeck.sdPlugin` from `%appdata%\Elgato\StreamDeck\Plugins`, and install again.
