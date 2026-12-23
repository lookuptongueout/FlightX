# Releasing FlightX

This repository is the official public FlightX project and release location.

For each new release, update the version, credits and changelog, compile the project, regenerate and verify the matching asset pack, run the applicable tests, and build the KSM through the maintainer's local Maykr setup.

Stage only the reviewed source, assets with redistribution permission, documentation, approved previews and original license notices. Scan all staged files and release archives for credentials before creating the version tag and publishing the new GitHub release.

Run `python Tools/package_release.py BUILD_FOLDER OUTPUT_FOLDER` from the source tree with the versioned Maykr KSM and matching pack. Publish `FlightX_vX.Y.Z_Install.zip`, the identical standalone `FlightX.vX.Y.Z.assets` and `SHA256SUMS.txt` under tag `vX.Y.Z`.

KSL extracts beside the installed module and reopens the original path. The two stored entries must be at the ZIP root. Always use `FlightX.CarX.v1.8.8.ksm` as the module entry, regardless of version. Only the data filename changes to `FlightX.vX.Y.Z.assets`. Verify the KSM bytes against the new Maykr output. KSLMeta and the GitHub tag must carry the new version.

Run the extraction checks for flat, single-folder, clean and previously nested layouts before publishing. Confirm the latest and pinned GitHub release API digests against both downloads. Test both public repair URLs from an isolated KSM-only setup. Check that startup moves a loose module under `kino/mods/FlightX/` only once. Record whether a real KSL startup was tested.

The signing key and Maykr configuration stay on the maintainer's machine. Build credentials, game and SDK assemblies and private logs stay out of the repository and release attachments.
