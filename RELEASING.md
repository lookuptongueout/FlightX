# Releasing FlightX

This repository is the official public FlightX project and release location.

For each new release, update the version, credits and changelog, compile the project, regenerate and verify the matching asset pack, run the applicable tests, and build the KSM through the maintainer's local Maykr setup.

Stage only the reviewed source, assets with redistribution permission, documentation, approved previews and original license notices. Scan all staged files and release archives for credentials before creating the version tag and publishing the new GitHub release.

Build a fresh signed KSM with a new three-part version for every code change. Run `python Tools/package_release.py BUILD_FOLDER OUTPUT_FOLDER` with that versioned KSM and matching data. Publish exactly one attachment under the matching tag, `FlightX_vX.Y.Z_Install.zip`. Put its SHA-256 in the release notes. Multiple attachments can cause an updater to try to unzip a data file. Check the public latest release API for exactly one uploaded ZIP before testing.

Use two uncompressed ZIP entries at the archive root. The transport entry `FlightX.CarX.v1.8.8.ksm` must be byte-identical to the fresh versioned Maykr output so earlier KSL and FlightX updaters can replace the installed path. The data entry is `FlightX.vX.Y.Z.assets`. After startup the pair must be named `FlightX.CarX.vX.Y.Z.ksm` and `FlightX.vX.Y.Z.assets` inside `kino/mods/FlightX/`. Add the previous release version and SHA-256 digests of its original signed KSM and pack to Source/ReleaseHistory.cs. Verify both against the previous public installer before packaging. If the pack changes, update the fallback data source and checksum guard or remove it.

Test loose and single-folder KSM-only installs, extraction over previous releases, repeated startup, corrupt downloads and pre-existing conflicts. Confirm the pinned and latest release digests against the download. Record whether a live CarX restart was tested.

The signing key and Maykr configuration stay on the maintainer's machine. Build credentials, game and SDK assemblies and private logs stay out of the repository and release attachments.
