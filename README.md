# FlightX CarX Mod — Planes and Helicopters for CarX Drift Racing Online

The **FlightX CarX mod** by [lookuptongueout](https://github.com/lookuptongueout) adds 34 aircraft, including six helicopters and five Halo-inspired vehicles, to CarX Drift Racing Online on PC. Fly solo in Freeride, join friends in formation or try synced multiplayer combat with guns, missiles, bombs and flares. FlightX runs with Kino and KSL.

[Download FlightX and learn to fly in CarX](https://lookuptongueout.github.io/FlightX/) · [Plane controls](#plane-controls) · [Helicopter controls](#helicopter-controls)

**FlightX 1.8.24 — public test build**

[Download FlightX 1.8.24](https://github.com/lookuptongueout/FlightX/releases/tag/v1.8.24) and follow the installation instructions below.

**UFO mouse controls** are on by default. Push the mouse forward to lower the nose, pull back to raise it, and move sideways to roll. Press **Z** to toggle mouse steering just for the UFO. Press **C** to switch between steering and freelook. Use **W/S** for lift, **Q/E** to turn, and **H** to hold altitude. The arrow keys still work.

Pitch, roll and yaw now move the corresponding control surfaces on all 21 conventional planes besides the F-35. The F-35 keeps its existing rig.

Use **Tab** to open the CarX player list and watch another player while in flight mode. FlightX releases the camera and flight inputs until you return. Your aircraft keeps simulating, so park before watching if you want it to stay put.

Press **F6** during flight and choose **Swap aircraft**. The Mi-28N Havoc takes the former Hind slot. Use the same version on all clients for matching aircraft.

[Aircraft authors, source links and license notices](AircraftSources.md)

**Halo-inspired models** · [Fliqpy717](https://sketchfab.com/Fliqpy717) uploaded the Falcon, Sabre, Seraph and Space Banshee to Sketchfab. [dunealex](https://sketchfab.com/dunealex) uploaded the Pelican and credits kduffers’ Halo ships mod. All five listings specify [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

**KC-135R** · [MirzaArrafiERV_45](https://sketchfab.com/3d-models/boeing-kc-135r-stratotanker-86f1e11310e546db9bf323fa1a62f069) describes the Stratotanker as a conversion from Microsoft Flight Simulator. Microsoft Flight Simulator © Microsoft Corporation. FlightX follows Microsoft's [Game Content Usage Rules](https://www.xbox.com/en-US/Developers/Rules) and is independent of Microsoft.

![FlightX logo](Previews/FlightX_Logo.png)

This is an independent mod. You can install **FlightX** by **lookuptongueout** from the KSL Mod DB or use the manual download below.

## Install and roll back

**Mod DB installs and updates** — Restart CarX with KSL automatic updates on. Look for **FlightX 1.8.24** in Kino. A single KSM in `kino/mods` is a supported starting point. If the pack is missing, leave the game at the menu while FlightX downloads and verifies it. Both files belong in `kino/mods/FlightX/` after startup. If KSL shows “bad zip” on an older version, check for updates again and use the manual steps below if it persists.

**Manual installation and recovery** — Use these steps for a clean install, a renamed module, unrecognized duplicate entries or a stuck update.

1. Close CarX. Back up the old `FlightX` folder and any loose FlightX KSMs by moving them outside `kino/mods`. Leave `FlightXAircraft` and your Kino preferences in place.
2. Create `CarX Drift Racing Online/kino/mods/FlightX`. Extract **FlightX_v1.8.24_Install.zip** directly into it. The archive contains two files at its root.
3. Start CarX. The ZIP uses a compatibility filename ending in `v1.8.8.ksm` so older updaters can replace their existing file. Leave it as extracted. The new module renames itself once the data is verified. Check these paths after startup.

```text
kino/mods/FlightX/FlightX.CarX.v1.8.24.ksm
kino/mods/FlightX/FlightX.v1.8.24.assets
```

Verify **1.8.24** in Kino, select an aircraft, park upright in Freeride and press Ctrl+F9. To roll back, close CarX and restore the backup. Automatic updates may apply again on startup.

## Updates

**Older installations** — After verifying the current aircraft pack, FlightX moves recognized old KSMs and packs from 1.8 through 1.8.23 into `kino/FlightX-backups/`, outside KSL's mod search. It also checks the old nested `FlightX/FlightX` folder. Existing backups, custom aircraft, modified packs and preferences stay in place. An unrecognized FlightX module can still trigger a warning. Close CarX and move that file to a safe location before restarting.

After installing through Mod DB, restart CarX and open **Kino > FlightX**. FlightX collects a loose module and matching data in `kino/mods/FlightX/`. If the installed KSM has no data, FlightX looks for an identical local pack first. It then requests the matching release ZIP from GitHub and reads just the data. Retry the matching ZIP if the download fails. Only the data matching the size, SHA-256 and record checks built into your KSM will load.

**Retry aircraft asset pack** checks disk and restarts a failed download. Report the stage and error shown in Kino if it fails again. If saving is blocked, verified data can still load for that session. If a different KSM already occupies the folder, follow the backup and manual installation steps above.

Automatic downloads are enabled in this build. FlightX checks GitHub for the latest stable version outside flight at startup and daily in longer sessions. It installs the matching pair in a standard FlightX installation. Restart CarX when prompted. Players on 1.8.8 or earlier need KSL or the full ZIP once to get this updater. The built-in 1.8.9 updater only understands the previous archive layout. If KSL does not complete that upgrade, use the manual steps above. Use the ZIP for renamed or nonstandard installations. Backups of older packs may remain on disk. GitHub receives standard connection details, including your IP address. The updater sends no account credentials or player IDs.

## Custom aircraft and garage

[Import your own OBJ model](CUSTOM_AIRCRAFT.md) and select a plane or helicopter template. Use **Custom aircraft · Reload models** in the FlightX menu while out of flight. Enable **Show in garage** and **Hide aircraft selection panel** together to keep the 3D preview without the picker. The roster remains available through Kino.

## Audio settings

Open **Kino > FlightX > Audio settings** to change the volume of FlightX sounds. Each player controls their own mix. Changes take effect as you adjust the sliders and save locally.

| Level | Default |
|---|---:|
| Master FlightX volume | 65% |
| Your engine | 80% |
| Other players' engines | 100% |
| Flybys | 100% |
| Weapons and explosions | 85% |
| Wind and aerodynamic effects | 65% |
| Cockpit warnings | 80% |

For quieter engines without losing the sound of a fast pass, lower **Other players' engines** and leave **Flybys** up. Engine levels also cover propellers and helicopter rotors. **Cockpit warnings** controls target lock and incoming missile tones.

Use **Sound effects** to mute FlightX while keeping your levels. **Reset audio levels** restores all seven defaults. The sliders leave CarX's own audio settings alone.

## First flight

The first flight guide shows the active engine, parking brake and steering controls for your aircraft. Wait for the engine to start, release the parking brake and increase power. For a plane, build speed and gently pitch up. For a helicopter or the saucer, hold collective up to climb.

The guide closes after 12 seconds airborne. Press F8 (or your guide binding) to dismiss it earlier. Use **Show first flight guide** in the FlightX menu to reopen it. A manually opened guide stays up until dismissed.

## Display options

**Show in garage** controls the main menu aircraft selector and preview. It starts off. The FlightX menu still offers aircraft selection. **Show flight panel** controls the upper-left status and controls panel, independently of the aviation HUD, course and sights. Both settings persist. Guide labels use active FlightX overrides or the current Kino key combination.

With the aviation HUD enabled, first-person views show live gun, missile and flare counts for armed aircraft, or bomb and flare counts for bombers. The numbers turn amber at 25% or less and red at zero. Armed helicopters also show the selected controller weapon and firing mode. These readouts stay visible when the flight panel is hidden.

## Plane controls

Mouse steering starts on. For large changes of heading, the plane banks to put the target above its nose and pulls toward it. Small vertical corrections can still push the nose down. Leave room to roll near terrain. In chase view, the camera tracks your circle independently of the plane. You can aim behind the aircraft and through vertical. The horizon stays level through a roll. The aircraft takes time to turn. Use **Mouse aim sensitivity** for steering and **Mouse freelook sensitivity** for looking around. FlightX hides the normal pointer during flight and releases it for menus, chat and the native free camera. F remains available.

Move the hollow circle toward the desired heading. For a large turn, the plane banks to bring the target into its pitch axis. Small corrections use the rudder more directly, with less bank. The steering accounts for the current rotation rate as the nose approaches the circle. Keyboard pitch, roll or yaw overrides the mouse. Release the keys and move the mouse to pick a fresh heading. Z toggles steering. FlightX uses the same flight limits for both inputs.

| Action | Keyboard and mouse | Xbox |
|---|---|---|
| Engine / parking | I / P | RS click / B |
| Pitch down, up / roll | W, S / A, D | RS vertical / horizontal |
| Yaw / throttle | Q, E / Shift, Ctrl or wheel | LS horizontal / vertical |
| Boost / gear / brake | H / G / Left Alt | Y / X / A |
| Gun / missile or bombs | LMB / Space | RT / LS click |
| Target or bay / flares | X / N | D-pad Left / LB |
| Zoom / freelook / view | Hold RMB / tap C and move mouse / V | Hold LT / hold RB and move RS / D-pad Right |

Enable a controller in FlightX input settings. The right stick controls pitch and roll. Hold RB (R1 on DualSense) and move the right stick to look around. Release the bumper to return to flight controls. The left stick still controls yaw and power. The 1.8.5 default stick arrangement migrates on first use. Other custom axes and saved button assignments are retained. Choose **Use 1.8.4 plane bindings** to use the earlier plane controls and saved customizations. Each new layout saves its own rebinds. Select the aircraft before editing. F8 toggles the guide, R resets, and F10 returns to the car.

## Helicopter controls

Wait for full RPM and release parking. Hold W or push the left stick up to climb. Hold S or push down to descend. Release the keys or center the stick to return the collective command to 0%. At 0% manual collective there is no lift. Gravity takes over, so a climb can coast briefly before turning into a descent. Holding down adds downward thrust relative to the aircraft. To hold altitude, use autohover or keep the stick near 60% up when level at full RPM. Banking costs altitude, and inverted lift accelerates the descent. Autohover holds world altitude while you pitch, roll and yaw. Use collective to change the target height by up to 2 metres per second. Release to hold the new altitude. Steep banks, inverted flight and engine damage can exceed available lift. Watch for rising terrain. The saucer retains lighter effective gravity and partial leveling.

Mouse motion controls cyclic directly. Push forward to lower the nose and move sideways to roll. Keyboard pitch and roll override mouse motion on the same axis. Z toggles mouse cyclic. Adjust **Mouse aim sensitivity** in FlightX. To recover saved helicopter keys, select a helicopter and enable **Use 1.8.6 helicopter keyboard bindings**. Both layouts retain their own overrides.

| Action | Keyboard and mouse | Xbox |
|---|---|---|
| Engine / parking / wheel brake | I / P / Ctrl | D-pad Right / B / A |
| Collective / yaw | W, S / A, D | LS vertical / horizontal |
| Cyclic forward, back / left, right | Mouse or Shift, Space / Q, E | RS vertical / horizontal |
| Autohover | H | D-pad Down |
| Gear / lights | G / FlightX menu | X / D-pad Up |
| Zoom / freelook / view | Hold RMB / tap Alt and move mouse / V | RS click / hold RB and move RS / D-pad Left |
| Target / lock | T selects and starts locking | LS click + A finds, LS click locks or clears |
| Gun / missile / flares | LMB / X / C | RT fires, Y swaps, LT deploys flares |

During flight, FlightX suppresses the CarX voting wheel so D-pad Right can start the engine and X can launch missiles. Returning to the car restores normal wheel access. The keyboard layout adapts the cyclic and collective arrangement in [this Arma Reforger helicopter guide](https://www.youtube.com/watch?v=8paWbV8ec9U) to FlightX.

On armed helicopters, LB + RB cycles single, two-shot salvo, full salvo and four-shot ripple. Full salvo uses the remaining missiles or a 12-round gun burst. Each missile requires lock and follows the normal cooldown. The MH-6 is a utility helicopter.

**Saucer** controls use W/S for collective, Q/E for yaw, the mouse or arrow keys for pitch and roll, Z to toggle mouse steering, Space for brakes, C for freelook, Shift for warp, L for beam and K to select or release. On Xbox use Y for warp, LB for beam and LS click to select or release. H or D-pad Down toggles saucer autohover. Starting warp turns autohover off. If you already assigned H, set a free key for saucer autohover. Warp follows the nose, including climbs and dives. Releasing warp caps speed at 6 m/s. The shell spins continuously. Pitch and roll work at zero collective while airborne with the engine running and parking released.

Use J or RT for twin lasers and N or LT for the barrier. The shield lasts 2.5 seconds and can be activated every 7 seconds. It blocks weapon hits and blast damage. The shield has no effect on collision damage. Reset to replenish 180 pulses and 48 charges. DualSense uses R2 and L2.

## Multiplayer

The 1.8.2 flight packet is unchanged. For testing, use 1.8.24 on both clients, enable sync, and join the same room with matching group codes. Keep native position mirroring on. Each client checks native vehicle identity and motion, including a repeated pose match when identity is unavailable. Ambiguous matches stay visible to avoid hiding unrelated drivers. A client without FlightX will still see the native car.

- **B-1B and B-2** — X opens the bay. Wait for OPEN, then Space drops up to 12 bombs from a load of 24. Peers receive release position and velocity, simulate the fall against their own map and render blast effects. The bomb event includes a duplicate send with sequence filtering. Ground drivers need no aircraft to see it. Map differences, latency and lost packets can affect timing.
- **Ground cars** — Enabling aircraft sync includes combat and tractor beams automatically, including when driving. Turn sync off to leave both systems. The local client checks distance, obstruction and cooldown. The impulse sends it up and outward with falloff to 56 m. There is no car health bar, disable state or remote hit command. Aircraft use the existing combat damage system.
- **Fighters** — X selects the nearest aircraft or native car in the forward lock area within 460 m. Press X again to clear. Keep the target ahead for 0.85 seconds and press Space once locked. Three confirmed missile hits destroy a full-health aircraft. Native cars can be locked and fired upon locally. Unmodified clients receive no FlightX damage or lift. LMB fires the gun and N releases flares. The green cross marks aircraft heading. The amber ring uses the same muzzle, gravity and collision checks as the gun, ending at the range limit when the path is clear. It does not predict future target movement. F7 is for solo practice.
- **UFO** — Start the engine, release the parking brake, and use L to scan beneath the saucer. Use K to select the nearest eligible passenger. Synced FlightX cars and aircraft lift automatically. Press K or F5 to release. The center-screen release prompt has been removed. Obstruction, separation, loss of sync or a two-minute timeout end capture. Release close to the ground.
- **Damage** — Hits affect the fuselage, engine, wings and tail. Engine fire reduces thrust. Detached sections tumble away, and losing a wing or control surface affects handling. At zero integrity the aircraft explodes and respawns. **Collision damage** starts on. Switch it off to practice without losing integrity from impacts. Physical contact and weapon damage still apply. FlightX ignores recognized streetlight poles during flight. Ground cars retain their normal controls.
- **Flybys** — Fast remote passes trigger separate synthesized jet and propeller sounds. The sound responds to distance, approach and screen position. The current thresholds include 155 km/h and a closest pass under 95 m.

## Views, pilots and controls

- Both the flight readout and cockpit HUD show signed G along the aircraft’s up axis. Steady level flight shows +1 G, free fall shows 0 G and steady inverted flight shows −1 G. Amber begins at +4 or −2 G and red at +7 or −3 G. These are gameplay thresholds. Above +4 G the edges of the screen gradually darken, reaching at most 75% opacity in the corners at +8 G. The center stays clear. Flight controls remain active throughout. Easing off restores peripheral vision.

- V changes view. Toggle freelook with Alt on the new helicopter layout, RMB on classic planes, or C on the remaining layouts. Middle-click exits freelook, clears the mouse steering command and centers the camera on the aircraft heading. FlightX stores its own sensitivity and field-of-view preferences. The speed setting adds up to 12 degrees by default in chase and about 5 degrees in the cockpit. Set the gain to zero to disable the effect. The game and mod share the active Unity camera. FlightX saves its pose, near clip and FOV before applying flight values and restores unchanged overrides at frame end and on exit.
- Leave **Clear first-person frames and propellers** enabled for an open forward view. The exterior model is restored in chase. Look down to see the suit, arms and controls. Military pilots use the bundled articulated Spitfire pilot with a period or contemporary helmet. The head, collar, mask, hose and wires are excluded from first person. The Cessnas use a CarX driver skin when available. Nearby remote Cessnas can use a local stand-in until a matched native driver is available.
- The original F-35 cockpit is retained. The F-15C and An-12BK use sourced FlightGear interiors with static instrument textures, moving controls and the FlightX HUD. The An-12BK retains the FlightX yoke. Other panels approximate the layouts of the represented aircraft with working FlightX telemetry and animated controls. These are simplified game instruments. The 26 Blender-built layouts share instrument designs and use moving needles, pedals and flight controls. Pilot motion is smoothed locally and on remote aircraft. The UFO uses its own first-person view.
- DualSense uses the equivalent physical buttons. In Input settings, use **Restore matching controller defaults** if previous saved assignments differ. Rebind records a key, button or axis. Esc cancels. A DualSense presented as virtual Xbox hardware follows the Xbox profile.
- Afterburner pulses, vapor, gun effects, blast fire, soot and tractor lighting use projected transparent textures. The renderer approximates occlusion against scenery. Check overlapping aircraft and terrain in the game.

![Blender preview of the Cobra](Previews/ah1s.png)

[Havoc](Previews/mi28.jpg) · [AH-6](Previews/ah6.png) · [MH-6](Previews/mh6.png) · [Ka-52](Previews/ka52.png) · [F-16 cockpit](Previews/deck-f16.png) · [Engine fire and wing damage](Previews/damage-volume.png)

## Verification

The 1.8.24 offline suites passed 1,462 engine and asset checks, 386 input, camera, importer and update checks and 51 audio checks. These include both wing cuts on each fixed-wing hull, both sourced deck formats, simulated missile passes and delayed tractor following. Test both clients on the same build. See [validation notes](AIRCRAFT_VALIDATION.md).

Live CarX rendering, camera restoration, controller hardware, FMOD playback, performance during multiple salvos and two-client behavior remain unverified. The repository includes the test checklist, source, build instructions and original asset credits.

## Design references

The aircraft models, rig geometry and licenses are included in this repository. Additional visual references include the [Air Force Test Center side-stick overview](https://www.aftc.af.mil/News/On-This-Day-in-Test-History/Article-Display-Test-History/Article/2272288/august-11-1956-f-102-side-stick-testing/) and [Lockheed Martin C-130J cockpit overview](https://www.lockheedmartin.com/content/dam/lockheed-martin/aero/documents/C-130J/C-130Brochure_NewPurchase_May2020_Web.pdf#page=11).
