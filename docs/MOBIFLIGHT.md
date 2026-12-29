# Using MobiFlight as well

You may not need this. The plugin can now work `L:` switches by itself: see [Switches inside an add-on aircraft](USERGUIDE.md#switches-inside-an-add-on-aircraft).

MobiFlight is still the way to reach two things:

- names that start with `H:`, such as the buttons and knobs on a Garmin screen
- names that start with `B:`, which many MSFS 2024 aircraft use

It puts a small module in the sim. Once that's in, you don't need MobiFlight running.

## Set it up

These steps come from the original guide. MobiFlight now calls this feature legacy, so the menus may have moved.

1. Install [MobiFlight](https://www.mobiflight.com/) and open MobiFlight Connector.
2. Accept the prompt to install the WASM module and update the events. If it doesn't ask, look under `Extras > MSFS2020`.
3. Check your Community folder. It should have `mobiflight-event-module`, with `modules\events.txt` inside.
4. Restart the sim.

## Use an event on a key

Each line in `events.txt` starts with a name, then `#`, then what it does. Add `MobiFlight.` in front of the name and put that in **Toggle event** or **Hold event**.

For the line that starts `AS1000_PFD_SOFTKEYS_1#`, type `MobiFlight.AS1000_PFD_SOFTKEYS_1`.

There's a ready-made profile for the GNS 530 in [Assets/Starter Profiles](../Assets/Starter%20Profiles).

## Add an event of your own

1. In `mobiflight-event-module\modules`, rename `events.user.txt.inactive` to `events.user.txt`.
2. Add a line: a name, `#`, then the code from [HubHop](https://hubhop.mobiflight.com).
3. Restart the sim.

Don't edit `events.txt`. MobiFlight writes over it when it updates.

To share a preset with everyone, add it on HubHop instead.

## Find a name nobody has listed

The free version of FSUIPC lists an aircraft's `L:` names. Load the aircraft, then open `Add-ons > WASM > List Lvars`.
