# 1.8.23 verification

The offline build passed 1,445 engine and asset checks, 381 input and integration checks and 51 audio checks.

- Measured mesh displacement in both directions for pitch, roll and yaw on 21 packed aircraft. Compared the asset pack with 1.8.22. Only 15 aircraft records changed. The other 48 records matched byte for byte.
- Tested Tab, player-list focus, loading a new target, watching with the overlay closed, returning to local control and solo mode with a stale target using simulated CarX contexts.
- Verified the installed files and backup. A live CarX restart, visual inspection in flight and a multiplayer spectator session remain untested.

# 1.8.16 verification

The offline build passed 1,335 engine and asset checks, 360 input and integration checks and 51 audio checks. All 499 checked API references resolved against the installed assemblies and SDK.

- Simulated altitude hold, banked lift, climb and descent at 30, 50 and 120 Hz across five helicopters and the saucer. Manual neutral still removes lift.
- Checked impact thresholds, streetlight names, spectator target conditions, keyboard layout separation, audio defaults and saved settings.
- Verified the new Maykr module and pack after simulated KSL extraction and a 1.8.15 FlightX update across two starts. Tested KSM-only repair from both supported directories with primary and fallback data.

## Live checks pending

- Spectate a mirrored pilot during a fast pass, switch targets, and check crash and respawn with a second client.
- Brush a tree, cross streetlights on several maps, try a hard landing with collision damage on and off, and verify weapons still reduce integrity.
- Check the guide on keyboard and gamepad. Test hands-off hover, collective nudges and banked turns near level attitude.

# 1.8.15 verification

Passed 1,275 engine and asset checks, 359 input and integration checks and 51 audio checks. All 496 direct Unity, Harmony and KSL member references resolved against the game assemblies and SDK.

- Tested signed collective at five forward speeds on the five helicopters and the saucer. Zero input produces zero manual lift. Down produces negative thrust and full up still allows a climb. Separate autohover trim balances weight in level flight.
- Tested keyboard release on both helicopter layouts and the saucer, plus simulated controller stick recentering. Simulated two starts after both KSL extraction and the 1.8.14 updater. Tested KSM-only repair and backup data recovery.
- Live CarX testing remains pending. In Freeride, verify release at a safe altitude, autohover engagement, warp and control handoff on a physical controller.

## 1.8.14 verification

The installed game reported Unity 6000.3.30f1 with Kino 3.40.0. The 1.8.13 binary required an integer from Scene.get_handle. The installed Unity assembly returns SceneHandle. The new build compares Scene values directly.

- All 496 direct Unity, KSL API and Harmony member references resolved against the installed game and local SDK. Checked Freeride state and local car control members in the game assembly.
- Passed 1,165 engine and asset checks, 339 input and integration checks and 51 audio checks. The engine tests inspect the compiled DLL for the scene getter and comparison operators.
- Tested the signed installer with simulated KSL extraction and the previous FlightX installer code. Both paths produced the expected 1.8.14 pair after two simulated starts. Tested KSM-only data recovery with a substitute for Unity networking.
- Live check pending. Confirm Ctrl+F9 spawns an aircraft in solo and online Freeride, then summon an air course with F6. Leave the room and verify cleanup, normal driving and no recurring scene exceptions.

## 1.8.13 verification

The offline suites passed 1,163 engine and asset checks, 339 input and integration checks and 51 audio checks.

- Compared the local 1.8.1 through 1.8.12 installer ZIPs against GitHub release digests and verified their members. The original 1.8 pair came from the archived installer.
- Simulated two starts after extraction over each original pair, a mixed 1.8.3 and 1.8.12 installation and a combination of loose, nested and single-folder installs. Checked all moved files by hash, the new signed module, the matching aircraft pack and repeat startup.
- Tested KSM-only recovery with a substitute for Unity networking. Live KSL installation and a CarX restart remain unverified.

## 1.8.12 verification

The offline suites passed 1,163 engine and asset checks, 332 input and integration checks and 51 audio checks.

- Simulated ZIP extraction over the signed 1.8.8, 1.8.10 and 1.8.11 modules in the mods root and in FlightX. Ran the 1.8.10 installer code separately in both locations. Checked signed bytes and exactly two files after two simulated starts.
- Tested KSM-only startup using the updater with a substitute for Unity networking. Verified the release ZIP and forced a damaged ZIP to exercise the identical backup data. Both paths mounted all 78 records.
- Live KSL 1.0.14 download and CarX restart remain unverified. Check the version in Kino, the two versioned files in `kino/mods/FlightX/` and aircraft selection after another restart.

## 1.8.11 verification

The offline suites passed 1,163 engine and asset checks, 328 input and integration checks and 51 audio checks. No gameplay changes in this patch.

- Test a KSM-only start with a direct download, a denied request, a bad hash, a ZIP fallback, immediate retry and unavailable storage.
- Verify a loose KSM is preserved until a verified pack exists in `mods/FlightX`. Confirm both files move into the expected layout, a second start keeps the same depth, and a conflicting module is left untouched.
- A separate Mono harness exercised the shipping repair logic with the signed KSM, standalone pack and actual ZIP, using a substitute for Unity networking. It mounted all 78 records on both paths.
- Live check pending. Install from Mod DB, restart CarX, confirm Kino reports 1.8.11 and select an aircraft. Check the KSM and pack are together in `kino/mods/FlightX/` and the next restart uses those files.

## 1.8.10 verification

The offline tests passed 1,163 engine and asset checks, 318 input and integration checks and 51 audio checks. The 1.8.9 gameplay code is unchanged.

- `Tools/package_release.py` checks the ZIP structure and simulates two consecutive extractions for clean, flat, single-folder and previously nested layouts.
- In an isolated copy of the reported layout, the 1.8.8 KSM path contained the exact new Maykr output after extraction. The nested 1.8.9 KSM was untouched. Only one KSM was visible at the two supported search depths.
- KSM-only tests recovered the matching pack both from nested 1.8.9 data and from the new install ZIP. The updater also refuses to replace a module changed concurrently by KSL.

**Live check pending** — Start CarX with KSL automatic updates enabled and the original 1.8.8 KSM in `kino/mods/FlightX`. Confirm that the log shows FlightX 1.8.10 loading and that the roster works. Repeat on a second start. The simulations do not execute KSL.

## 1.8.9 verification

The offline suites passed 1,163 engine and asset checks, 315 input and integration checks and 51 audio checks. Tests use substitute Unity and Kino services. They do not run CarX.

- The update tests restore the actual 78-record data pack from a test archive, reject bad hashes and unexpected files, reuse older matching data, and exercise a simulated module upgrade in a temporary directory.
- Import tests cover a plane, helicopter, quads, UVs, negative OBJ indices, invalid indices, mismatched aircraft types and nonfinite tuning.
- In the constant-speed attitude test below, a target 65 degrees directly below the nose settled in 3.32 seconds with 65.45 degrees of travel. Both sides of a low turn roll before pulling positive pitch.

## Live checks still required for 1.8.9

1. Install through Mod DB on a clean client. Check a KSM-only start, a damaged pack and an upgrade. Verify writes stay under the mods folder and the flight roster loads after repair.
2. Import one of each type. Confirm the custom exterior in the garage and chase view, clear cockpit, normal stock handling and stock appearance on a second client. Hide only the picker and change aircraft in Kino.
3. Test zero-collective pitch and roll in a powered airborne saucer. Compare coasting with 1.8.8. Test warp and capture, laser hits, shield timing, shield impacts and terrain crashes on two clients.
4. Check large low turns at altitude. Compare ordinary drifting, FOV and camera controls before and after a flight. Test sync off and on separately. Sync includes peer collision impulses, bomb blasts and automatic tractor capture.

## Earlier 1.8.8 verification

## Fixed-wing mouse steering

InputTests/Release188.cs samples the shipping mouse controller with a simplified angular response at constant speed. Each run starts at rest in rotation. Settling time is the last time the nose was more than 0.5 degrees off the commanded heading during a 12-second run. Path length adds the angular distance the nose traveled between samples.

| F-35 at 300 km/h, 50 Hz | 1.8.7 | 1.8.8 |
|---|---:|---:|
| 5 degree right correction, time to settle | 6.22 s | 0.56 s |
| 90 degree right turn, time to settle | 11.80 s | 2.96 s |
| 60 degree right turn from a vertical dive, nose path | 72.01 degrees | 60.01 degrees |

The model excludes gravity, lift, drag, sideslip, stalls and scene collisions. Results describe control response in this test, and live timing will vary. The suite also exercises all 22 fixed-wing profiles at 30, 50 and 100 Hz, mouse commands directly behind the plane, reversal, rate damping, manual override and the separation of helicopter and saucer input.

At a safe altitude in Freeride, compare small corrections left and right, steep dives, inverted passes, roll-out, switching to keyboard input and recovery from a rapid reversal. Check both chase and cockpit views. The circle is a heading request and provides no terrain avoidance.


The input suite exercises the shipping mouse controller using a CPU rotation model. Checks cover commands 90° and 180° off the nose, motion through vertical, camera lag, steering at 0°, 165°, 180° and 195° roll, cursor capture and release, the default stick migration, RB freelook, peripheral shading, version comparison and simulated GitHub responses. These checks do not run the Unity renderer or the CarX flight solver.

The 1.8.7 tests cover direct mouse cyclic, separate helicopter keys, selected mode labels, ammo thresholds, and registration against a test double for HUD.UIRaceModeContext. They do not execute Harmony inside CarX.

### Live checks for this build

- In solo and online Freeride, start and stop the AH-1S using D-pad Right. Verify no voting wheel appears. Use X for a missile after lock. Return to the car with F10 and confirm that its event wheel works normally.
- Move the mouse continuously in flight, including after closing chat, free camera and the settings menu. Watch for a flashing arrow in the center.
- Check helicopter cyclic in both axes at low and high frame rates. Test keyboard override on one axis, Z, Alt freelook, MMB reset, a custom binding and the saved 1.8.6 layout.
- Hide the flight panel in first person. Check counts during gun fire, missile launch, flares, bomber releases and reset. Check amber at 45 rounds, 1 missile, 12 flares or 6 bombs and red at zero. Cycle single, salvo, full salvo and ripple with LB + RB.

- Point left, right, up and down while upright and inverted. In chase, let the camera settle on a distant landmark and compare the circle with the aircraft heading. Repeat at zoom. Check the cockpit retains its own orientation.
- Test menu, chat, F free camera, focus loss, respawn, switching to a controller and returning to the car. Check pointer visibility after each transition.
- Hold RB and move the right stick. Release it and check that pitch and roll resume immediately. Test with yaw and power on the left stick. Try R1 on DualSense. Middle-click during freelook and check the forward view and steering reset. On an armed helicopter, check LB + RB changes firing mode without panning.
- Hold a high-G turn, ease off and check that the center, controls and sights remain usable. Confirm negative G adds no shading.
- Check startup from a KSM alone and with a corrupt sidecar. Test offline reuse, retry after a network failure and restart after a stable upgrade.

The camera design draws on the separation between screen-relative aim and a following orbit camera described in [Mouse Flight](https://github.com/brihernandez/MouseFlight). FlightX uses independent steering and camera logic.

## Earlier regression checks

The vertical model at full collective and a fixed 165 km/h predicts 59–85 m lost in a roll and 101–141 m in a flip. It integrates one axis at the commanded rate. The fighter test checks a commanded 8.5–8.9 G turn at 320 km/h before stall, drag and control response. Neither test measures live telemetry.

1. Test all five helicopters from hover and forward flight. Record entry speed, altitude, time through inversion and recovery height. Check trim at about 60% collective. Test release and cyclic override of autohover.
2. Try low and high collective in the saucer. Check drift, pitch and roll, then carry a passenger through warp and recovery.
3. Change between plane, helicopter, saucer and classic layouts. Rebind a key and axis in each, restart and check the guide. Try both physical controllers. Check that opening chat or the menu ends mouse steering and any burst.
4. Compare the heading cross with the amber impact marker during a hard turn. Check zoom while changing views. Fly through the high perimeter collision meshes on Los Angeles, Red Ring, Ebisu and Silverstone, then check solid scenery. Inspect the static collision log for unidentified objects.
5. Record a full-stick turn with each fighter at 320 km/h. Check actual G, speed loss and radius.

Control references include [War Thunder keyboard layouts](https://forum.warthunder.com/t/what-is-a-good-keybind-for-air-ab-rb/217346), [Xbox layouts](https://www.reddit.com/r/Warthunder/comments/xsjc4d), Bohemia’s [manual collective notes](https://reforger.armaplatform.com/news/experimental-august-26-2025) and [assisted collective notes](https://reforger.armaplatform.com/news/experimental-october-22-2025). The presets combine community suggestions with FlightX-specific controls. No usage census was available.

## Regression coverage

The offline geometry suite evaluates both wing cut planes on all 22 fixed-wing hulls, checks the two sourced cockpit records, reads texture headers, tests the central sightline vertex envelope and verifies control groups. The simulated flight checks exercise cyclic rate reversal, missile passes from three headings and delayed warp tracking. They do not launch Unity.

## Live checks still required

1. On two clients in a collision-enabled room, fly parallel, overtake, cross and approach a stationary aircraft. Repeat on the runway with an aircraft and with a car. Check for duplicate impacts, visible mirrors, and restored cars on exit.
2. Try a missile tail chase, crossing pass and head-on pass, then test flares, nearby terrain and three registered hits. Check a wing impact from both clients. Test the two audio sliders independently.
3. Capture a car and an aircraft separately. Try warp acceleration, a turn, deceleration, voluntary release, obstruction and disconnection. Confirm rotation is independent of the camera.
4. Check the F-15C and An-12BK for sightline, pilot hands, texture loading and performance. Check the garage and panel toggles after restart and rebind inputs in FlightX and Kino.
5. Verify ordinary scenery and terrain still cause collisions. Record the map, coordinates and object name for any invisible barrier that remains solid.

## Flight model references

The cyclic, collective and hover controls draw on the [WARDOGS guide](https://www.thrustmaster.com/en-us/news/wardogs-helicopter-guide-master-transport-resupply-and-flight/), [Bohemia controller API](https://community.bistudio.com/wikidata/external-data/arma-reforger/ArmaReforgerScriptAPIPublic/interfaceHelicopterControllerComponent.html) and [community rotorcraft model](https://reforger.armaplatform.com/workshop/6A4320961CBBA026-RFM-RotorcraftFlightModel). The fixed-wing changes draw on [War Thunder flight model notes](https://warthunder.com/en/game/changelog/current/1915). FlightX uses its own arcade tuning for CarX maps.

## Earlier validation record

# FlightX 1.8.2 | CarX test plan

All live checks are pending. Record each test with aircraft, client, input device and supporting screenshots or capture. A geometry bounds check does not establish visibility through a windscreen.

For each plane verify the camera at neutral, maximum freelook, and on returning to chase. Check the pilot through the canopy from both clients. Apply pitch, roll, throttle and yaw separately. Cycle gear, turn under load and check plume placement where applicable. Check frame times and reset cleanup. Recheck after switching aircraft.

| Aircraft | View and clipping | Pilot and controls | Gear and ground | Effects and audio | Peer view | Reset |
|---|---|---|---|---|---|---|
| F-35 Lightning II | — | — | — | — | — | — |
| F-15C Eagle | — | — | — | — | — | — |
| A-10 Thunderbolt II | — | — | — | — | — | — |
| F-16 Fighting Falcon | — | — | — | — | — | — |
| F-22 Raptor | — | — | — | — | — | — |
| C-130J Super Hercules | — | — | — | — | — | — |
| KC-135 Stratotanker | — | — | — | — | — | — |
| B-1B Lancer | — | — | — | — | — | — |
| B-2 Spirit | — | — | — | — | — | — |
| Su-27 Flanker | — | — | — | — | — | — |
| MiG-29 Fulcrum | — | — | — | — | — | — |
| Su-25 Frogfoot | — | — | — | — | — | — |
| Su-57 Felon | — | — | — | — | — | — |
| An-12BK Cub | — | — | — | — | — | — |
| Il-76 Candid | — | — | — | — | — | — |
| Il-78 Midas | — | — | — | — | — | — |
| Tu-160 Blackjack | — | — | — | — | — | — |
| Tu-22 Blinder | — | — | — | — | — | — |
| Tu-95MR Bear | — | — | — | — | — | — |
| Cessna 172P Skyhawk | — | — | — | — | — | — |
| Cessna 208 Caravan | — | — | — | — | — | — |
| Supermarine Spitfire Mk Vb | — | — | — | — | — | — |
| UFO • Flying Saucer | — | — | — | — | — | — |
| AH-1S Cobra | — | — | — | — | — | — |
| Mi-28N Havoc | — | — | — | — | — | — |
| AH-6 Little Bird | — | — | — | — | — | — |
| MH-6 Little Bird | — | — | — | — | — | — |
| Ka-52 Alligator | — | — | — | — | — | — |

## Two-client scenarios

1. Use the same permitted room and group code. Confirm the remote car disappears only during matched flight and returns when the peer restores their car or leaves.
2. With combat enabled on both clients, target the aircraft and record the same missile on both machines. Check a miss, hit and flare diversion. Disable sync and confirm no peer damage.
3. Test the UFO scan, automatic capture, flight with direction changes, warp, normal return and voluntary release with both a native vehicle and an aircraft. Check voluntary release, lost signal, reset and disconnect.
4. Repeat with DualSense and Xbox. Test a new button and axis, label updates, duplicate handling, Esc, reconnect and restart. Confirm keyboard controls and Ctrl+F9.
5. Test B-1B and B-2 full salvos in solo flight. Confirm all map impacts and frame time recovery.

6. With the second client driving a car, test both bombers. Confirm the driver sees releases and blasts during sync. Check upward and outward movement near the impact, then confirm no kick outside 56 m or behind solid terrain.
7. Check the nearest-target toggle with two eligible aircraft at different distances. Verify a healthy aircraft survives two hits and crashes on the third. Keep the aircraft clear of other collisions.
8. Record CarX view, FOV and sensitivity before flight. Change FlightX sensitivity and speed FOV in chase, then cockpit. Check CarX settings and actual view after leaving flight, resetting, switching cars and rejoining. Try speed FOV at zero.
9. Run opposing and parallel passes on either side of the other player. Listen for a single flyby on a fast close pass and no repeated trigger while circling slowly.
10. In each aircraft look straight ahead, then down and over both shoulders while moving all controls. Check the helmet and hose are absent in first person and restored in chase. Test the Cessnas with the native driver setting off as well as on.

11. Check rotor animation, hover hold, landing supports and individual lighting switches from both clients.
12. Compare the reticles with tracer impacts while pitching, banking and moving past terrain. Lock a native car and verify local-only impacts.
13. Target the left wing, right wing, engine and tail separately. Check the breakaway, smoke, fire, impact handling and respawn on both clients.
14. Verify +1 G parked and at steady level flight. Compare acceleration, inversion and recovery. Test a roll and a directional warp at each input rate.
