# 1.8.4 verification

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
| Mi-24 Hind | — | — | — | — | — | — |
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
