# FlightX

FlightX is a flight mod for CarX Drift Racing Online, built for Kino/KSL. It brings a diverse fleet of military and civilian aircraft to Freeride.

**Current release — 1.8.4 (public test release)**

[Download FlightX 1.8.4](https://github.com/lookuptongueout/FlightX/releases/tag/v1.8.4) and follow the installation instructions below.

![FlightX logo](Previews/FlightX_Logo.png)

This project is independent of the developers of CarX Drift Racing Online. FlightX is publicly available through Kino.

## Install and roll back

Close CarX. Move the old FlightX folder outside `kino/mods` and keep it as a backup. Extract the install ZIP into `CarX Drift Racing Online/kino/mods/`. The only two files in the new FlightX folder should be

- `FlightX.CarX.v1.8.4.ksm`
- `FlightX.v1.8.4.assets`

Keep the files together. The asset file includes the helicopter, cockpit, audio and effect data. Start CarX, verify that Kino reports version 1.8.4, select the aircraft, park upright in Freeride and press Ctrl+F9. To roll back, close CarX and replace the whole folder with the backup.

## Audio settings

Open **Kino > FlightX > Audio settings** to change the volume of FlightX sounds. Each player controls their own mix. Changes take effect as you adjust the sliders and save locally.

| Level | Default |
|---|---:|
| Master FlightX volume | 100% |
| Your engine | 80% |
| Other players' engines | 100% |
| Flybys | 100% |
| Weapons and explosions | 85% |
| Wind and aerodynamic effects | 65% |
| Cockpit warnings | 80% |

For quieter engines without losing the sound of a fast pass, lower **Other players' engines** and leave **Flybys** up. Engine levels also cover propellers and helicopter rotors. **Cockpit warnings** controls target lock and incoming missile tones.

Use **Sound effects** to mute FlightX while keeping your levels. **Reset audio levels** restores all seven defaults. The sliders leave CarX's own audio settings alone.

## Display options

**Show in garage** controls the main menu aircraft selector and preview. It starts off. The FlightX menu still offers aircraft selection. **Show flight panel** controls the upper-left status and controls panel, independently of the aviation HUD, course and sights. Both settings persist. Guide labels use active FlightX overrides or the current Kino key combination.

## Flying the aircraft

Choose the AH-1S Cobra, Mi-24 Hind, AH-6 or MH-6 Little Bird, or Ka-52 Alligator from Helicopters. The MH-6 is the utility variant. All five use assisted flight. The Ka-52 has counter-rotating main rotors.

| Control | Helicopter | Saucer |
|---|---|---|
| I, then P after startup | Start, then release parking brake | Same |
| W and S | Climb and descend | Climb and descend |
| Arrows | Pitch and roll using cyclic | Forward, back and strafe |
| Q and E | Yaw | Yaw |
| Space | Brake to hover | Brake and suspend warp |
| Left Shift | Toggle hover hold | Toggle warp in the requested direction, straight up when neutral |
| B and arrows | — | Pitch or roll continuously while airborne. Hold the controller gun button and move the stick for the same action. |

Release hover hold to maneuver. A centered helicopter stick damps rotation and keeps the bank. Apply opposite cyclic to recover or hold Space to level and brake. Lift follows the rotor mast, so steep banks and inverted flight lose altitude. The saucer shell spins at a constant 12 rpm, including while parked and in warp. Use the FlightX menu during flight to switch navigation lights, anti-collision lights, landing lights and formation strips independently.

## Multiplayer

The 1.8.2 flight packet is unchanged. For testing, use 1.8.4 on both clients, enable sync, and join the same room with matching group codes. Keep native position mirroring on. Each client checks native vehicle identity and motion, including a repeated pose match when identity is unavailable. Ambiguous matches stay visible to avoid hiding unrelated drivers. A client without FlightX will still see the native car.

- **B-1B and B-2** — K opens the bay. Wait for OPEN, then L drops up to 12 bombs from a load of 24. Peers receive release position and velocity, simulate the fall against their own map and render blast effects. The bomb event includes a duplicate send with sequence filtering. Ground drivers need no aircraft to see it. Map differences, latency and lost packets can affect timing.
- **Ground cars** — Enabling aircraft sync includes combat and tractor beams automatically, including when driving. Turn sync off to leave both systems. The local client checks distance, obstruction and cooldown. The impulse sends it up and outward with falloff to 56 m. There is no car health bar, disable state or remote hit command. Aircraft use the existing combat damage system.
- **Fighters** — K selects the nearest aircraft or native car in the forward lock area within 460 m. Press K again to clear. Keep the target ahead for 0.85 seconds and press L once locked. Three confirmed missile hits destroy a full-health aircraft. Native cars can be locked and fired upon locally. Unmodified clients receive no FlightX damage or lift. J fires the gun and N releases flares. The green cross marks aircraft heading. The amber ring uses the same muzzle, gravity and collision checks as the gun, ending at the range limit when the path is clear. It does not predict future target movement. F7 is for solo practice.
- **UFO** — Start the engine, release the parking brake, and use L to scan beneath the saucer. Use K to select the nearest eligible passenger. Synced FlightX cars and aircraft lift automatically. K or F5 releases. Obstruction, separation, loss of sync or a two-minute timeout end capture. Release close to the ground.
- **Damage** — Hits affect the fuselage, engine, wings and tail. Engine fire reduces thrust. Detached sections tumble away, and losing a wing or control surface affects handling. A hard terrain impact or zero integrity causes an explosion and automatic respawn. Ground cars retain their normal controls.
- **Flybys** — Fast remote passes trigger separate synthesized jet and propeller sounds. The sound responds to distance, approach and screen position. The current thresholds include 155 km/h and a closest pass under 95 m.

## Views, pilots and controls

- Both the flight readout and cockpit HUD show signed G along the aircraft’s up axis. Steady level flight shows +1 G, free fall shows 0 G and steady inverted flight shows −1 G. Amber begins at +4 or −2 G and red at +7 or −3 G. These are gameplay thresholds.

- V changes view. Hold the right mouse button to look around. FlightX stores its own sensitivity and field-of-view preferences. The speed setting adds up to 12 degrees by default in chase and about 5 degrees in the cockpit. Set the gain to zero to disable the effect. The game and mod share the active Unity camera. FlightX saves its pose, near clip and FOV before applying flight values and restores unchanged overrides at frame end and on exit.
- Leave **Clear first-person frames and propellers** enabled for an open forward view. The exterior model is restored in chase. Look down to see the suit, arms and controls. Military pilots use the bundled articulated Spitfire pilot with a period or contemporary helmet. The head, collar, mask, hose and wires are excluded from first person. The Cessnas use a CarX driver skin when available. Nearby remote Cessnas can use a local stand-in until a matched native driver is available.
- The original F-35 cockpit is retained. The F-15C and An-12BK use sourced FlightGear interiors with static instrument textures, moving controls and the FlightX HUD. The An-12BK retains the FlightX yoke. Other panels approximate the layouts of the represented aircraft with working FlightX telemetry and animated controls. These are simplified game instruments. The 26 Blender-built layouts share instrument designs and use moving needles, pedals and flight controls. Pilot motion is smoothed locally and on remote aircraft. The UFO uses its own first-person view.
- Engine start defaults to right-stick click (RS or R3) and secondary fire to left-stick click (LS or L3). D-pad Right changes view and D-pad Up deploys flares. In Input settings, use **Restore matching controller defaults** if previous saved assignments differ. Rebind records a key, button or axis. Esc cancels. A DualSense presented as virtual Xbox hardware follows the Xbox profile.
- Afterburner pulses, vapor, gun effects, blast fire, soot and tractor lighting use projected transparent textures. The renderer approximates occlusion against scenery. Check overlapping aircraft and terrain in the game.

![Blender preview of the Cobra](Previews/ah1s.png)

[Hind](Previews/mi24.png) · [AH-6](Previews/ah6.png) · [MH-6](Previews/mh6.png) · [Ka-52](Previews/ka52.png) · [F-16 cockpit](Previews/deck-f16.png) · [Engine fire and wing damage](Previews/damage-volume.png)

## Verification

The offline suites passed 1,106 engine and asset checks, 23 input checks and 51 audio checks. These include both wing cuts on each fixed-wing hull, both sourced deck formats, simulated missile passes and delayed tractor following. Test both clients on the same build. See [validation notes](AIRCRAFT_VALIDATION.md).

Live CarX rendering, camera restoration, controller hardware, FMOD playback, performance during multiple salvos and two-client behavior remain unverified. The repository includes the test checklist, source, build instructions and original asset credits.

## Design references

The aircraft models, rig geometry and licenses are included in this repository. Additional visual references include the [Air Force Test Center side-stick overview](https://www.aftc.af.mil/News/On-This-Day-in-Test-History/Article-Display-Test-History/Article/2272288/august-11-1956-f-102-side-stick-testing/) and [Lockheed Martin C-130J cockpit overview](https://www.lockheedmartin.com/content/dam/lockheed-martin/aero/documents/C-130J/C-130Brochure_NewPurchase_May2020_Web.pdf#page=11).


