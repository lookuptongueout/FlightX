# Building FlightX 1.8.32

Use the SDK copy of `0Harmony.dll` alongside `KSL.API.dll` and the game copy of `UnityEngine.TextRenderingModule.dll`. Neither dependency is distributed with FlightX. The game references also include UnityEngine.UnityWebRequestModule, UnityEngine.JSONSerializeModule and the installed Assembly-CSharp.dll. The CarXGame alias isolates the native multiplayer types. Do not package the game assemblies. The update check uses the public GitHub releases API. Keep ReleaseRules.Current in sync with the project version and KSL metadata when preparing future releases. The input tests use CPU substitutes for Unity camera, cursor and network services. They run offline.

This repository contains the source snapshot. The working tree combines the 1.7.1 developer source, the 1.7.2 patch and the 1.7.3 Source_Patch files, followed by 1.8.32 edits. The earlier downloads are left intact. The supplied converted assets are sufficient to build. Model conversion may require the original upstream files and Python dependencies.

## Compile and test

Use Build-Offline.ps1 from the extracted project directory with the Unity editor Data directory, KSL API DLL and CarX Managed directory indicated in the script. It uses Unity's bundled .NET SDK 8 and Mono reference assemblies for .NET Framework 4.7.2. The script builds locally and runs all three suites without invoking Maykr. It writes EngineResults.log, InputResults.log and AudioResults.log. External SDK, game binaries and signing profiles are excluded.

For a standard .NET SDK 8 environment with NuGet access, use PowerShell from the source root with KslApi and GameManaged variables pointing to those files.

```powershell
dotnet build Source/DriftFlight.CarX.csproj -c Release "-p:KslApi=$KslApi" "-p:GameManaged=$GameManaged"
$dll=(Resolve-Path Source/bin/Release/net472/FlightX.CarX.dll).Path
dotnet run -c Release --project Tests/EngineTest.csproj -- --packed $dll
dotnet run -c Release --project InputTests/InputTests.csproj
dotnet run -c Release --project AudioTests/AudioTests.csproj
```

The engine tests resolve the manifest, geometry and sidecar relative to the DLL in the build tree. The packaged asset pack has 63 entries. Only Logo.png is embedded. To regenerate after editing assets, run Tools/pack_resources.py then Tools/make_asset_pack.py and rebuild the DLL with the regenerated AssetPackIdentity.cs. Rerun all three suites.

## Package

Use a fresh staging directory. Copy the Release DLL there as FlightX.CarX.v1.8.32.dll. Run the official local maykr.exe with the DLL path, -c pointing to the existing FlightX_maykr.kmc, -o pointing to the destination folder and -np. Maykr handles validation. Pair the resulting KSM with FlightX.v1.8.32.assets. Run `python Tools/package_release.py BUILD_FOLDER OUTPUT_FOLDER` with those two versioned files in BUILD_FOLDER. Attach only the installer ZIP to the GitHub release. Keep the checksums and the standalone data file as build evidence. The transport filename lets earlier versions replace the module in place. Startup renames the installed KSM to the current version. Keep the raw versioned Maykr output for verification. Keep private KMC files separate. The exact submitted DLL remains in the maintainer's local build evidence.

## Source map

- DriftFlightMod wires together lifecycle, input, cameras and the in-game menu. FlightKeys and PadInput/PadBindings handle recorded controls.
- FlightSession controls physics. UfoAbduction and UfoState implement automatic capture, voluntary release and carry behavior.
- FlightSync matches network peers. CombatEvent, ArcadeCombat and CombatFx separate transport, simulation and visual effects.
- FleetAsset loads FLX geometry. CrewStation holds model-specific offsets. FlightPresentation, FleetCockpit, PanelFace, MilitaryPilot, NativePilot, SoftFx, VaporFx and UfoBeamFx own presentation.
- Tests runs offline gameplay and packed-resource checks. InputTests uses test doubles for Rewired-style devices, Unity input and Kino preferences. AudioTests exercises FlightAudioMix and FmodJetAudio with simulated Kino settings, Unity timing and FMOD channels. The suites run without starting CarX.

## Rebuilding the data file

For local tests, download the unchanged data pack from [GitHub Releases](https://github.com/lookuptongueout/FlightX/releases/tag/v1.8.24). Copy the extracted FlightX.v1.8.24.assets to FlightX.v1.8.32.assets in the project root before running the offline tests. To regenerate it from the supplied sources, use Python 3 with NumPy. Run Tools/pack_resources.py and Tools/make_asset_pack.py from the project root in that order. The prebuilt geometry in Source/Assets is sufficient. To reproduce the 15 new control rigs from original meshes, run `python Tools/rig_controls.py PATH_TO_V1_8_22_CHECKOUT` before packing. Use a separate clean checkout of tag v1.8.22 as the input. To edit the 1.8.2 art, use Blender 5.3 in background mode before packing.

```text
blender -b --factory-startup -P Tools/airframes182.py -- deck rotor preview
blender -b --factory-startup -P Tools/damage182.py
python Tools/rotor_sound.py
```

The first script generates helicopter and cockpit meshes. The second bakes the flame and soot fields and renders the damage preview. The third generates the looping rotor sample.
 Compile the DLL again after regeneration because the pack identity is compiled into it. Compression may differ between Python versions.

Previews contains offline samples. Tools/Preview is for legacy 1.8.1 renders. It renders the raw BMPs using the same textures and pilot data. For this optional preview, create a sibling visual181 directory, build the project with .NET 8 and run the resulting DLL from the extracted project root. Captions are applied separately.



## Current airframes

The checked-in FLX files contain the converted aircraft. Use the supplied files for a release build. Older aircraft and cockpit generators reproduce earlier fleet layouts. The packer only includes separate decks for aircraft that still use them. See [aircraft sources](AircraftSources.md) for attribution.
