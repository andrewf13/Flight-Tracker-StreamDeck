# Stretch goals

Ideas for after 0.61, best first. Nothing here is built. Each one can be its own change.

## Next

| | What you'd get | How | Size |
|---|---|---|---|
| **1. Flight plan page** | Press LOAD and see your SimBrief route, fuel, next waypoint and time to go. A TOP DN key counts down to the top of descent, then goes amber. | SimBrief needs only a username, no key or password. Drawing in [mockups/next](mockups/next/Plan15.png). | Medium |
| **2. Landing logbook** | Every landing with its rate, runway, distance past the threshold and distance off the centreline. Best and latest on one key. | Replay already records all of it, and the runway row knows where the runway is. Needs a small file and one page. | Small |
| **3. Checklists that tick themselves** | One key shows the next item, such as FUEL PUMP. Do it and the key moves on. Items the sim can't see wait for a press. | The keys already read the switches. Start with the C152 and TBM 930. Lists have to be written for each aircraft. | Medium |

## Replay

- **Keep clips.** Save the good ones to disk, so they're still there tomorrow.
- **Race yourself.** Show height and speed beside your last approach to the same runway.
- **Your own shots.** Let AUTO CAM use the cameras you choose.
- **Rudder, ailerons and wheels.** Only if the sim lets a plugin move them. Test this in the sim first.

## Online

- **Controllers.** Who's on around you on VATSIM. Press one to put the frequency in COM1 standby. [Drawing](mockups/next/Vatsim15.png).
- **Weather.** Wind, pressure and runway in use at your destination. Press to set the pressure.
- **Charts on the TBM's own screens.** Needs a small add-on inside the sim, and stays off until you turn it on. [Notes](mockups/next/README.md#charts-on-the-tbm).

## Other decks

- **Pages for the + and XL.** Today's pages only fit 15 keys.
- **Runway on the touch strip.** [Approach](mockups/next/ApproachPlus.png) and [landing roll](mockups/next/LandingPlus.png).
- **A general dial.** Trim, mixture and radios on the + need one. Today's dials do heading, altitude, speed and the like.

## Small things

- **Update my pages.** Stream Deck never replaces pages it has already added. A key that says NEW PAGES when the plugin has newer ones would save people wondering.
- **MY PLANE for other makers' versions.** Collect the names people report through REPORT and match them to the closest pages.
- **Failure practice.** One key fails something at random within ten minutes. A second key puts it right.

## Before any of these

Fly 0.61 in the real sim. What breaks there matters more than anything on this list.
