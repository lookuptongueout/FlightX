# Audio origins
- Jet idle, dry-running and augmented-running loops: edited and equalized excerpts from **F101 - T-9 Jet Engine Test Cell.ogv**, Timothy Kirchner, U.S. Air Force, 12 August 2013. Public domain in the United States (official U.S. government work). [Original and licensing](https://commons.wikimedia.org/wiki/File:F101_-_T-9_Jet_Engine_Test_Cell.ogv). This is a different engine recording, not an F-35/F135 recording. Startup and shutdown use separately edited portions of the same recording, dynamic crossfades and pitch changes of the recorded loops; they are not dedicated recordings of actual F-35 start/shutdown sequences.
- Impacts, crash and gun effect: edited and layered excerpts from **Explosion-LS100155.ogg**, Fg2, recorded May 18, 2009, Toshogu Spring Festival; explicitly released to the public domain worldwide. [Original and licensing](https://commons.wikimedia.org/wiki/File:Explosion-LS100155.ogg). Gun, missile and flare sounds are fictional game sound design, not actual aircraft weapons.
- Wind, UI warning and flare noise layers: original generated sound design. Source in Tools/build_audio.py.
- All sound files are embedded PCM. To use your own licensed source recordings, drop PCM WAV files of the same filenames into the game's persistent data directory under DriftFlight/Audio (location displayed in the mod menu). The custom pack takes precedence. For loops use seamless mono/stereo PCM WAV.

## v1.2 revision

The existing public-domain jet recording-derived idle/roar/burner layers
were remixed and band-limited to reduce harsh upper frequencies. A new
missile launch effect combines the same recorded jet roar with an original
filtered ignition/low rumble envelope. Lock feedback is an original
continuous synthetic UI tone, not a real aircraft lock recording.
Tools/refine_audio_v12.py shows the revision; run on the original v1.1
embedded clips, not repeatedly on the derived v1.2 clips. Gun and flare WAVs
are unchanged from 1.1. All clips are subject to live game mix verification.

FlightX 1.8.2 adds an original synthesized rotor loop. Tools/rotor_sound.py regenerates the sample.
