# FlightX

FlightX is a community aircraft mod for CarX Drift Racing Online, built for Kino/KSL. Fly fighters, bombers, transports, light aircraft and a UFO in Freeride.

**Current release — 1.8.1 (public test release)**

[Download FlightX 1.8.1](https://github.com/lookuptongueout/FlightX/releases/tag/v1.8.1) and follow the installation instructions below.

![FlightX logo](Previews/FlightX_Logo.png)

This project is independent of the developers of CarX Drift Racing Online. The compiled KSM was produced as a PrivateMod and remains subject to Kino access requirements.

## Install and roll back

Close CarX. Move the old FlightX folder outside `kino/mods` and keep it as a backup. Extract the install ZIP into `CarX Drift Racing Online/kino/mods/`. The only two files in the new FlightX folder should be

- `FlightX.CarX.v1.8.1.ksm` (409,004 bytes)
- `FlightX.v1.8.1.assets` (29,042,333 bytes)

Keep the files together. The asset file includes the new pilot. The old pack will fail verification. Maykr built this as a **PrivateMod**. Existing Kino access requirements apply. Start CarX, verify that Kino reports version 1.8.1, select the aircraft, park upright in Freeride and press Ctrl+F9. To roll back, close CarX and replace the whole folder with the backup.

## Multiplayer

Use 1.8.1 on both clients, enable sync, and join the same room with matching group codes. Keep native position mirroring on. Each client checks native vehicle identity and motion, including a repeated pose match when identity is unavailable. Ambiguous matches stay visible to avoid hiding unrelated drivers. A client without FlightX will still see the native car.

- **B-1B and B-2** — K opens the bay. Wait for OPEN, then L drops up to 12 bombs from a load of 24. Peers receive release position and velocity, simulate the fall against their own map and render blast effects. The bomb event includes a duplicate send with sequence filtering. Ground drivers need no aircraft to see it. Map differences, latency and lost packets can affect timing.
- **Ground cars** — Both participants must opt into FlightX combat for the blast to move the receiving car. The local client checks distance, obstruction and cooldown. The impulse sends it up and outward with falloff to 56 m. There is no car health bar, disable state or remote hit command. Aircraft use the existing combat damage system.
- **Fighters** — K selects the nearest eligible aircraft in the forward lock area within 460 m. Press K again to clear. Keep the target ahead for 0.85 seconds and press L once locked. Three confirmed missile hits destroy a full-health aircraft. J fires the gun and N releases flares. F7 is for solo practice.
- **UFO** — Start the engine, release the parking brake, and use L to scan beneath the saucer. Use K to select the nearest eligible passenger. A FlightX driver or pilot must enable requests this session and accept the lift with K. K or F5 releases. F5 also declines. The passenger follows the saucer's position and velocity through turns and warp. The beam tracks the accepted vehicle. Obstruction, separation, loss of consent or sync, and a two-minute timeout end capture. Release close to the ground.
- **Flybys** — Fast remote passes trigger separate synthesized jet and propeller sounds. The sound responds to distance, approach and screen position. The current thresholds include 155 km/h and a closest pass under 95 m.

## Views, pilots and controls

- V changes view. Hold the right mouse button to look around. FlightX stores its own sensitivity and field-of-view preferences. The speed setting adds up to 12 degrees by default in chase and about 5 degrees in the cockpit. Set the gain to zero to disable the effect. The game and mod share the active Unity camera. FlightX saves its pose, near clip and FOV before applying flight values and restores unchanged overrides at frame end and on exit.
- Leave **Clear first-person frames and propellers** enabled for an open forward view. The exterior model is restored in chase. Look down to see the suit, arms and controls. Military pilots use the bundled articulated Spitfire pilot with a period or contemporary helmet. The head, collar, mask, hose and wires are excluded from first person. The Cessnas use a CarX driver skin when available. Nearby remote Cessnas can use a local stand-in until a matched native driver is available.
- The original F-35 cockpit is retained. Other panels approximate the layouts of the represented aircraft with working FlightX telemetry and animated controls. These are simplified game instruments. Several variants share layouts and one military body model. The UFO uses its own first-person view.
- Engine start defaults to right-stick click (RS or R3) and secondary fire to left-stick click (LS or L3). D-pad Right changes view and D-pad Up deploys flares. In Input settings, use **Restore matching controller defaults** if previous saved assignments differ. Rebind records a key, button or axis. Esc cancels. A DualSense presented as virtual Xbox hardware follows the Xbox profile.
- Afterburner pulses, vapor, gun effects, blast fire, soot and tractor lighting use projected transparent textures. The renderer approximates occlusion against scenery. Check overlapping aircraft and terrain in the game.

## Verification

Maykr produced the private KSM. Offline builds passed 760 gameplay, geometry, texture, protocol and resource checks and 20 simulated input checks. The F-35 model cleared 700 of 700 sampled forward rays at the selected eye point. Each of 21 converted aircraft cleared 36 of 36 in the static clear view. The pilot tests checked first-person part selection and rest geometry. The previews use offline samples without the game's lighting, animation or full scene.

Live CarX rendering, camera restoration, controller hardware, FMOD playback, performance during multiple salvos and two-client behavior remain unverified. The repository includes the test checklist, source, build instructions and original asset credits.

## Design references

The aircraft models, rig geometry and licenses are included in this repository. Additional visual references include the [Air Force Test Center side-stick overview](https://www.aftc.af.mil/News/On-This-Day-in-Test-History/Article-Display-Test-History/Article/2272288/august-11-1956-f-102-side-stick-testing/) and [Lockheed Martin C-130J cockpit overview](https://www.lockheedmartin.com/content/dam/lockheed-martin/aero/documents/C-130J/C-130Brochure_NewPurchase_May2020_Web.pdf#page=11).


