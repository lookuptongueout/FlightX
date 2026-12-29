See [current aircraft sources and attribution](AircraftSources.md) for the replacement airframes and adapted landing gear. Original project sources and notices follow.

# FlightX 1.8.4 — Aircraft source and license notices

This build embeds converted visual meshes and textures (not upstream flight models, avionics, scripts, weapons systems, or game levels). Original model source and retained upstream notices are under `Models/`; the converter is under `Tools/`. Converted FLX7 geometry is under `Source/Assets/Fleet/`. Original F-35 supplied by the project maintainer with confirmed permission to redistribute it publicly with FlightX; UFO geometry created for FlightX. The C-130J is an approximate visual conversion of the original C130 mesh with six-bladed propellers; the Il-78 is an approximate conversion of the Il-76 with cosmetic tanker pods. Large aircraft have reduced gameplay dimensions. Retain this source bundle and the original copyright and license notices when redistributing the converted assets. GPL license obligations apply to the GPL-derived assets; no claim is made that third-party models are proprietary FlightX originals.

| Aircraft | Upstream source | License |
|---|---|---|
| A-10 Thunderbolt II | [FGMEMBERS/A-10](https://github.com/FGMEMBERS/A-10/blob/master/Models/A10-004-015l3.ac) | GPL-2.0 |
| An-12BK Cub | [HerbyW/AN-12BK](https://github.com/HerbyW/AN-12BK/blob/master/Models/an12-53.ac) | GPL (see bundled original COPYING/LICENSE) |
| B-1B Lancer | [FGMEMBERS/B-1B](https://github.com/FGMEMBERS/B-1B/blob/master/Models/b1b.ac) | GPL-2.0 |
| B-2 Spirit | [FGMEMBERS/B-2](https://github.com/FGMEMBERS/B-2/blob/master/Models/spirit.ac) | GPL-2.0 (upstream FlightGear distribution) |
| C-130J Super Hercules | [FGMEMBERS/C130](https://github.com/FGMEMBERS/C130/blob/master/Models/c130.ac) | GPL-2.0; adapted to J appearance |
| Cessna 172P Skyhawk | [FGMEMBERS/c172p](https://github.com/FGMEMBERS/c172p/blob/master/Models/c172p.ac) | GPL-2.0 (upstream FlightGear distribution) |
| Cessna 208 Caravan | [FGMEMBERS/Cessna-208-Caravan](https://github.com/FGMEMBERS/Cessna-208-Caravan/tree/bef8825540ff63fae760993211243e08493d9544), Emmanuel Baranger | GPL-2.0 (bundled COPYING and README) |
| F-15C Eagle | [FGMEMBERS/F-15](https://github.com/FGMEMBERS/F-15/blob/master/Models/f15c.ac) | GPL-2.0 (upstream FlightGear distribution) |
| F-16 Fighting Falcon | [FGMEMBERS/f16](https://github.com/FGMEMBERS/f16/blob/master/Models/f16.ac) | GPL-2.0 (upstream FlightGear distribution) |
| F-22 Raptor | [FGMEMBERS/F-22](https://github.com/FGMEMBERS/F-22/blob/master/Models/F-22.ac) | GPL-2.0 |
| Il-76 Candid | [FGMEMBERS/Il-76](https://github.com/FGMEMBERS/Il-76/blob/master/Models/il76.ac) | GPL-2.0 |
| KC-135 Stratotanker | [FGMEMBERS/KC135](https://github.com/FGMEMBERS/KC135/blob/master/Models/KC135.ac) | GPL-2.0 (upstream FlightGear distribution) |
| MiG-29 Fulcrum | [FGMEMBERS/MiG-29](https://github.com/FGMEMBERS/MiG-29/blob/master/Models/Mig-29.ac) | GPL-2.0 |
| Supermarine Spitfire Mk Vb | [FGMEMBERS/Spitfire](https://github.com/FGMEMBERS/Spitfire/tree/f69627982da91bb77fe38de8c2688d358980f98d), Vivian Meazza and contributors; [license confirmation](https://wiki.flightgear.org/Supermarine_Spitfire) | GPL-2.0-or-later |
| Su-25 Frogfoot | [FGMEMBERS/Su-25](https://github.com/FGMEMBERS/Su-25/blob/master/Models/Su-25.ac) | GPL-3.0 |
| Su-27 Flanker | [xcvb85/Su-27](https://github.com/xcvb85/Su-27/blob/main/Models/Su-27.ac) | GPL-3.0 |
| Su-57 Felon (T-50 airframe + matching Gear.ac and Engine.ac) | [ShFsn/Su-57](https://github.com/ShFsn/Su-57/blob/master/Models/T-50.ac) | GPL (see bundled original COPYING/LICENSE) |
| Tu-160 Blackjack | [HerbyW/Tu-160-Blackjack](https://github.com/HerbyW/Tu-160-Blackjack/blob/master/Models/TU-160-mitgears19.ac) | GPL-2.0 (as stated in upstream README) |
| Tu-22 Blinder | [FGMEMBERS/Tu-22-Blinder](https://github.com/FGMEMBERS/Tu-22-Blinder/blob/master/Models/tu22.ac) | GPL-2.0 |
| Tu-95MR Bear | [HerbyW/Tu-95MR](https://github.com/HerbyW/Tu-95MR/blob/master/Models/tu95-9.ac) | GPL (see bundled original COPYING/LICENSE) |
| Il-78 Midas | Adapted from the above Il-76 visual mesh | Same GPL license |
| UFO | Original procedural model in Tools/convert_fleet.py | FlightX original |

The propeller-engine loop is sourced from the same GPL C130 distribution (`Models/c130j/Sounds/running.wav`). It is reused and pitch-scaled on propeller aircraft. See AudioCredits.md for existing jet sounds. No externally sourced copyrighted paid asset packs are used.

## v1.7 source rig metadata
The XML rigid model-animation metadata was retrieved from the same source repositories listed above and stored alongside each imported aircraft in its RigXML directory. The source.json and rig_tree.json records identify the repository, revision and model path; the converter reads only geometry, hinge axes, pivots and interpolation. No upstream simulation or avionics code is executed. The original mesh authors and licenses remain applicable to the converted visual assets. Newly generated C-130 blade geometry and FlightX gameplay code are original project additions.

## v1.7.1 UFO
The expanded saucer, perimeter light mesh, landing pads, and tractor beam gradients are original FlightX-generated geometry and textures. No third-party UFO model or artwork is incorporated.

## Military pilot adaptation

FlightX 1.8.2 uses the pilot geometry and original Pilot_1.rgb, Pilot_2.rgb and Pilot_2n.rgb textures supplied with Vivian Meazza and contributors' [Spitfire Mk Vb](https://github.com/FGMEMBERS/Spitfire/tree/f69627982da91bb77fe38de8c2688d358980f98d). The original model, textures and license notices are under Models/spitfire. The GPL-2.0-or-later adaptation converts the coordinates and triangulates the geometry, adds breathing equipment and optional modern headgear, and animates the separate arm and leg pieces. See Tools/pilot_mesh.py, Source/PilotData.cs and Source/MilitaryPilot.cs. The native CarX driver is loaded from the running game and is not redistributed.

The c208 and spitfire source snapshots contain CC0 notices at the snapshot root and the original GPL notices under their refit directories. Both sets of notices are retained. The permissions for each upstream component follow its applicable source notice.

The five helicopter models and 26 instrument layouts are original FlightX meshes authored with Tools/airframes182.py in Blender. The flame and smoke fields are original procedural volumes from Tools/plume182.py. No Arma or server mod assets are included.

## FlightGear interiors added in 1.8.4

- [F-15C](https://github.com/FGMEMBERS/F-15/tree/ec74a747b5aac8b0f80d194b604d51c915168afd/Models/Cockpit) by Richard Harrison and contributors including Enrique Laso and Gene Buckle. [The FlightGear aircraft listing](https://wiki.flightgear.org/McDonnell_Douglas_F-15_Eagle) identifies GPL v2 or later. Retain Models/Interiors/f15/COPYING and README.txt.
- [An-12BK](https://github.com/HerbyW/AN-12BK/tree/7979019dd43627be559b265c0fbe04865b7558cf/Models/Interior/Panel) by Herbert Wagner and contributors. GPL v2 per Models/Interiors/an12/Read-Me.txt and COPYING.

The corresponding source geometry, XML placement data, texture files and notices are included under Models/Interiors. FlightX converted the cockpit coordinates, selected forward geometry, grouped movable controls, separated forward framing and converted textures for the game. The converted interior data retains the applicable upstream GPL terms. See Tools/interiors184.py. No Arma Workshop content is included.
