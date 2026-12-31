# Changelog

## 1.8.33

- Synced drivers can see aircraft gunfire, guided missiles and rockets from the car. Shots aimed at cars use a visual effect.
- Guided missiles deal 34% integrity damage per hit. Three hits destroy an intact aircraft. Moving targets get a wider proximity check and shots check the path between physics steps.
- Plane guns carry 250 rounds, fire 1.6 times as fast and deal 10% damage per hit. Hold fire for a continuous UFO beam at 10% damage per shot.
- Armed helicopters replace their guns with 64 unguided rockets at 25% damage per hit. Guided missiles remain available separately.
- On missile planes, press D-pad Up to switch weapons and Y or Triangle to toggle afterburner. Hold RB or R1 and tap D-pad Up for lights.
- A wider tractor beam picks up synced passengers more easily. Stronger braking and faster tracking help hold passengers through speed changes.
- Aircraft selection, swapping, returning to the car and air course controls appear first in General when available.
- Parked helicopters resist unintended yaw. The B-2 gains four moving inner elevons and a centre trim flap.
- Hard terrain and building impacts deal more damage. Wing loss reduces lift and steering authority and pulls the aircraft toward the damaged side.
- Flyby sounds reach 112 metres for ordinary passes and 200 metres for UFO warp passes.

## 1.8.32

### Helicopter handling

- Helicopters are less likely to tip over during takeoff and landing. Skid friction acts through the centre of mass, and you keep full pitch, roll and yaw control down to touchdown.
- At low speed, leveling assistance starts only when the gear touches the ground. It waits a quarter second after you release pitch or roll and stops as soon as you lift off.

### Helicopter controller defaults

- Press the **right stick (R3)** to start or stop the engine. Press **D-pad Right** to change camera view.
- On armed helicopters, **D-pad Left** locks or clears a target. Press the **left stick (L3)** to cycle targets and start a fresh lock. Switching targets cancels the remaining shots in a salvo. Hold the brake and press **D-pad Left** to preview a target.
- Tap **LB / L1** to toggle zoom. Press both bumpers together to change firing mode without toggling zoom. **Y / Triangle** still swaps weapons, **RT / R2** fires and **LT / L2** deploys flares.
- Saved standard layouts update automatically. If you've customized these buttons and want the new defaults, open **Kino → FlightX → Controls → Helicopter controls → Restore matching controller defaults**. This resets the helicopter controller layout.

### Planes with missiles

| Action | Keyboard and mouse | Xbox | PlayStation |
|---|---|---|---|
| Lock or clear a target | X | D-pad Left | D-pad Left |
| Cycle targets | T | Left stick click | L3 |
| Switch gun and missile | Space | Y | Triangle |
| Fire selected weapon | Left click | RT | R2 |
| Toggle afterburner where fitted | H | D-pad Up | D-pad Up |
| Toggle lights | FlightX menu | RB + D-pad Up | R1 + D-pad Up |

- The first lock picks the nearest eligible target ahead. Cycling skips unavailable targets and wraps around. Moving the left stick still controls yaw and throttle.
- The HUD and flight guide show the selected weapon. Hold fire for the gun or press once per missile after lock. If you switch weapons while holding fire, release and press again. Resetting the aircraft selects the gun.
- Other planes keep their existing afterburner and lights controls. Bombers keep **X / Space** or **D-pad Left / left stick click** for bomb bay and release.

### UFO

- Fire the twin lasers with **left click**. **J**, **RT** and **R2** still work. The extra mouse binding can be remapped under **UFO controls**.

## 1.8.29

### Separate controls for planes, helicopters and the UFO

- Open **Kino → FlightX → Controls** to remap keyboard, mouse and controller inputs for any aircraft group without spawning it. Expand a group to edit it. Collapse it or switch tabs to cancel a pending rebind.
- FlightX remaps take priority for that group. Reset one action or restore the layout to use saved KSL bindings again. Empty KSL entries fall back to standard controls. If a saved key is already taken, FlightX flags the conflict and restores a usable default.
- The flight guide, prompts, held actions and flight menu follow the active bindings. Extra mouse buttons are supported. Unnamed controller buttons and axes now have numbers, and unused slots no longer block assignments.
- Planes use the standard layout with your saved remaps. The old 1.8.4 plane toggle is gone. Helicopters still offer the 1.8.6 keyboard preset.

### Settings

- **General**, **Controls** and **Visuals** sit above **About**, **Audio** and **Updater**. Audio replaces Keybinds. Use Controls for remapping, keyboard pitch inversion, keyboard sensitivity, mouse aim and freelook sensitivity.
- **Audio** puts Sound effects beside the seven volume sliders. Muting preserves your levels. **Visuals** groups propeller and canopy visibility, speed FOV and cockpit FOV.
- **Show in garage** is now **Show Aircraft in Garage**. Your saved setting carries over.

### Air course and ground handling

- Fly through the **cyan GATE** first. The **orange NEXT** ring shows where to turn afterward. Both have direction indicators when off screen. The preview advances on a successful crossing and clears at the last ring.
- Wheels and skids keep supporting parked aircraft when the Escape menu opens while physics continues running. This addresses planes sinking onto their bellies and helicopters dropping through the ground.

## 1.8.24

- Fly the UFO with the same mouse pitch and roll response used by modern helicopters. Mouse steering starts enabled. **Z** toggles it independently of helicopter preferences. **C** switches to freelook.
- Removed the center-screen tractor release prompt for passengers. **K** and **F5** still release you.
- Reduced the number of transparent effects in tractor beams, shared vehicle scans across players and skipped detailed collision tests for vehicles whose paths cannot overlap.
- Active UFO and tractor updates aim for 24 sends per second across different frame rates. A stalled frame no longer shifts every later update. The sync format, release controls and two-minute limit are unchanged.

## 1.8.23

- Pitch, roll and yaw move the exterior flight controls on 21 planes. Added hinges to 15 aircraft and corrected conventional rudder direction. The B-1 uses roll spoilers and the B-2 uses elevons and split drag rudders. The F-35, helicopters, UFO and Halo-inspired vehicles keep their existing controls.
- Use the CarX player list (**Tab**) to spectate during flight. FlightX releases the cursor, camera and flight controls, then resumes your previous view when you return. Your aircraft continues to simulate while you watch.

## 1.8.22

- The Mi-28N Havoc replaces the Mi-24 Hind in slot 24. Existing selections carry over. The Havoc uses its own cockpit, cyclic, main rotor, tail rotor and fixed landing gear.
- Open **F6 → Swap aircraft** during flight to switch aircraft. Finish recovery, tractor operations or warp first.
- Point the saucer's nose in the direction you want to warp. On exit, speed drops to at most 6 m/s.
- The roster now has 34 entries, including the AH-64E Apache Guardian and five Halo-inspired vehicles. [Fliqpy717](https://sketchfab.com/Fliqpy717) uploaded the Falcon, Sabre, Seraph and Space Banshee to Sketchfab. [dunealex](https://sketchfab.com/dunealex) uploaded the Pelican and credits kduffers’ Halo ships mod.
- Updated cockpit views, pilot poses and controls on multiple aircraft, including the Cessnas. Corrected Spitfire spawning. The Pelican, Seraph and Space Banshee use nose views.

## 1.8.16

FlightX 1.8.16 adds a first flight guide and gives helicopters and the saucer more lift in a climb.

- Autohover holds altitude while you pitch, roll and yaw. Hold collective up or down to adjust the target by up to 2 m/s. Release to hold it there. H or D-pad Down toggles autohover on the default helicopter and saucer layouts.
- Light taps and glancing impacts are more forgiving. Turn off **Collision damage** to practice. Weapons still deal damage. Aircraft can pass through recognized streetlight poles.
- When spectating a synced pilot at speed, FlightX aligns their aircraft with the car tracked by the spectator camera. Both players should enable sync and the pilot should keep native position mirroring on.
- The guide uses your current controls. Dismiss with F8 or reopen it from the FlightX menu.
- Master volume now defaults to 65%. Saved levels are preserved. Use **Reset audio levels** to apply the new defaults.

## 1.8.15

FlightX 1.8.15 changes helicopter and UFO collective.

- Hold W or push the left stick up to climb. Hold S or push down for additional downward thrust.
- Release the keys or center the stick for 0% manual collective. Lift stops and gravity takes over. Rotor RPM stays steady.
- Use autohover to hold altitude. Manual collective overrides autohover.
- With no directional input, UFO warp follows the horizontal heading. Releasing collective lets gravity act during warp.
- Fixed-wing throttle and flight physics are unchanged.

## 1.8.14

FlightX 1.8.14 restores compatibility with the Unity 6 update to CarX Drift Racing Online.

- Fixes the missing Scene.get_handle method error that could leave aircraft waiting to spawn.
- Updates Freeride room and air course checks to compare the active scene directly.
- Flight physics, keybinds, aircraft data and updater behavior are unchanged.

## 1.8.13

FlightX 1.8.13 cleans up old FlightX files after an update.

- Recognizes official modules and packs from 1.8 through 1.8.12, including mixed installations left by earlier KSL updates.
- Moves verified leftovers to `kino/FlightX-backups/` after checking the new aircraft pack. Custom aircraft, modified data and preferences stay in place.
- No gameplay or control changes.

## 1.8.12

FlightX 1.8.12 addresses the KSL “bad zip” update error and Mod DB installs that supply only a KSM.

- KSL gets a single uncompressed ZIP. No separate download is required.
- If the aircraft pack is missing, FlightX retrieves and verifies it at startup. The module and pack finish together in `kino/mods/FlightX/`.
- A fresh signed KSM takes the installed name `FlightX.CarX.v1.8.12.ksm` after asset verification. The ZIP retains the older transport name so existing updaters can replace the file they know.

## 1.8.11

- Fixes aircraft pack recovery after a KSM-only Mod DB install. FlightX requests the matching data directly and tries the release ZIP if necessary. Both paths verify the pack against the running module.
- FlightX now keeps both files in `kino/mods/FlightX/`. A loose KSM moves into that folder after the data is safely stored. Existing folders stay at the same depth.
- **Retry aircraft asset pack** starts another download when local data is missing. The menu identifies the failed step. A verified download can still run for the session if saving fails.

## 1.8.10

- Fixes the nested folder that left KSL loading 1.8.8 after downloading 1.8.9. The ZIP now puts both files directly beside the installed module.
- The filename **FlightX.CarX.v1.8.8.ksm** stays fixed so KSL can reopen it. Check **FlightX 1.8.10** in Kino to confirm the update.
- A KSM-only install can recover byte-identical data left in the nested 1.8.9 folder. The updater ignores the nested KSM.

## 1.8.9

- A KSM-only Mod DB installation now checks for missing or damaged aircraft data at startup. FlightX reuses identical local data when possible or downloads the matching release ZIP from GitHub. Future stable updates install the KSM and asset pack together. Restart CarX to activate a new KSM.
- Plane mouse aim rolls into larger maneuvers and pulls up toward the circle. Small corrections still allow nose-down input. Fixed-wing flight physics are unchanged.
- Import local OBJ planes and helicopters with an optional PNG, a stock template and solo handling settings. Other players see the standard aircraft.
- **Hide aircraft selection panel** keeps the garage preview visible when **Show in garage** is on.
- The saucer retains pitch and roll at zero collective in the air and sheds momentum faster. Fire twin lasers with J or RT. Use N or LT for the barrier shield.

## 1.8.8

- Fixed-wing mouse aim now banks toward the requested direction before pulling through a large turn. It uses the plane's own axes during steep dives, climbs and inverted flight.
- Small corrections use more of the available rudder. The steering accounts for the current rotation rate to slow the nose as it reaches the circle.
- Flight physics, aircraft limits, camera behavior, controller bindings, helicopter cyclic and the asset data are unchanged. Existing keybinds carry over.

## 1.8.7

- Fly helicopters with mouse pitch and roll. W/S adjusts collective, A/D controls yaw, Q/E rolls and Shift/Space pitches forward or back. H toggles autohover, Ctrl brakes, Z toggles mouse cyclic and RMB zooms. Use LMB for guns, T for lock, X for missiles and C for flares. Your old bindings remain available under **Use 1.8.6 helicopter keyboard bindings**.
- Hold RB or R1 and move the right stick to look around. Release the bumper to fly with the stick again. Keyboard freelook toggles with Alt on the new helicopter layout or C on the standard plane layout. Middle-click centers the view.
- The first-person aviation HUD shows ammunition and flares, with amber at a quarter remaining and red at zero. Bombers show bombs and flares. Armed helicopters show the controller weapon and firing mode in the HUD and flight panel. Y swaps weapons and LB + RB cycles modes.
- While FlightX has flight input, it suppresses the CarX events and voting wheel and the mouse activity that brings back the centered pointer. D-pad Right still starts the helicopter engine. F remains available for the native camera.
- Flight physics, aircraft assets and the multiplayer packet format are unchanged from 1.8.6.

## 1.8.6

- The plane chase camera follows the mouse circle independently of the aircraft. The 35° limit is removed. Mouse input follows the screen, with separate aim sensitivity and gentler response when zoomed. Starting a command inverted preserves the inverted attitude.
- FlightX hides the normal pointer while flying. It releases the cursor for menus, chat, native free camera and focus changes. F retains its normal function.
- Use the right stick for pitch and roll, and the left stick for yaw and power. Tap RB or R1 to toggle right-stick freelook. On the keyboard tap C. Middle-click centers the view on the aircraft and clears the mouse command. The previous default plane layout migrates automatically.
- High positive G darkens the edges progressively from +4 to +8 G, with a clear center and full control throughout.
- The FlightX menu checks for newer GitHub releases. Daily checks start enabled and can be turned off. Downloads and installation stay manual.

## 1.8.5

- Fly planes with mouse steering, manual keyboard overrides and smooth sight zoom. Use Z to switch steering on or off. The classic plane preset keeps earlier bindings available.
- Planes, helicopters and the saucer save independent bindings. Use LS for collective and pedals, RS for cyclic and D-pad Down for autohover on rotorcraft. Armed helicopters have a weapon selector and four firing modes.
- Helicopters use governed RPM, a persistent collective lever, reduced cyclic rates and lift along the mast. Rolls and flips lose height. The saucer has lighter gravity and partial stabilization. Warp and tractor controls remain available.
- Fighters have more turn authority at speed. The amber impact sight updates with the aircraft between ballistic checks. Flare discharge is softer.
- The barrier filter recognizes seven additional families of unrendered map boundary meshes. Terrain and ordinary walls remain solid. Unknown barriers may remain.

## 1.8.4

- Show in garage starts off. Show flight panel hides the upper-left readout independently of the HUD and sights. The guide reads live keyboard bindings.
- Helicopters use continuous cyclic pitch and roll, tilted lift and separate vertical and yaw controls. Release hover hold before maneuvering. Space helps recover level flight. Fixed-wing aircraft accelerate and respond more quickly while retaining their existing speed governors.
- The UFO shell spins at a constant 12 rpm. Hold B with the travel axes for pitch and roll, or hold the controller gun button. Warp tracking accounts for delayed passenger positions after capture. F5 still releases.
- The F-15C and An-12BK use the approved FlightGear cockpit models. The instrument graphics are mostly static. The An-12BK retains the moving FlightX yoke. The F-35 and remaining aircraft retain their previous cockpits. Helicopter meshes are unchanged.
- Flares have a tapered ember, sparks, smoke and a louder discharge. Incoming missiles use a louder pulsed alert. Missiles lead moving targets and use a swept proximity check. Three confirmed hits still destroy a full-health aircraft.
- Both synced clients check for impacts in collision-enabled rooms. Aircraft take damage, and ground cars receive an impulse. Native car hiding now accounts for fast movement and brief replication gaps.
- Explicitly marked, unrendered static barriers can be skipped. Unknown colliders remain solid. Map naming varies, so report a map and location for remaining invisible impacts.

## 1.8.3

Added seven saved volume sliders to FlightX. You can now turn down your engine, keep other aircraft audible, and adjust flybys, combat effects, wind and warnings separately. The master level scales all FlightX sounds. The existing mute switch preserves your settings, and Reset audio levels restores the defaults.

Added 51 offline checks for the mixer, live channel updates and saved settings. Aircraft sync uses the same packet format as 1.8.2.

## 1.8.2

FlightX 1.8.2 adds five helicopters, 26 modeled cockpit layouts, smoother pilot movement and a live G-force gauge. Look for amber at +4 or −2 G and red at +7 or −3 G.

- Fly the AH-1S Cobra, Mi-24 Hind, AH-6 or MH-6 Little Bird, and Ka-52 Alligator. Start with I, release parking with P and climb with W. Shift toggles helicopter hover hold.
- Toggle navigation, anti-collision, landing and formation lights independently in the flight menu.
- Track heading with the green cross and projected gun impact with the amber ring. K toggles the nearest forward target, including native cars. Hits on unmodified clients are local visual effects only.
- Engine, wing and tail hits can cause fires, falling sections and handling changes. Hard terrain impacts or zero integrity trigger an explosion and respawn.
- In the saucer, hold B and steer left or right to roll. Shift toggles directional warp. With no direction input, warp climbs vertically.

**Multiplayer requires matching 1.8.2 clients.** Aircraft sync includes combat and automatic tractor capture, including while driving. K or F5 releases a capture. Disable aircraft sync to leave these interactions.

## 1.8.1

- Military flight-suit pilot models and animated controls, with civilian driver skins.
- Revised cockpit instruments and cockpit sightlines.
- Updated afterburners, vapor, gun effects, explosions and tractor lighting.
- Flyby audio and speed-based field of view.
- Three confirmed missile hits destroy an intact aircraft. Toggle the nearest eligible aircraft lock.
- B-1B and B-2 bomb synchronization and impact impulses for opted-in ground drivers.
- Improved UFO capture motion, controller mappings and remote car visibility.

This is a public test release. Offline tests passed. Live multiplayer, hardware and rendering checks remain in progress.
