# Releasing FlightX

This repository is the official public FlightX project and release location.

For each new release, update the version, credits and changelog, compile the project, regenerate and verify the matching asset pack, run the applicable tests, and build the KSM through the maintainer's local Maykr setup.

Stage only the reviewed source, assets with redistribution permission, documentation, approved previews and original license notices. Scan all staged files and release archives for credentials before creating the version tag and publishing the new GitHub release.

The release ZIP must include the version-matched KSM and asset pack together in the FlightX folder. Use the name `FlightX_vX.Y.Z_Install.zip` with exactly `FlightX/FlightX.CarX.vX.Y.Z.ksm` and `FlightX/FlightX.vX.Y.Z.assets` stored without compression. The updater verifies the digest from the GitHub release API. Provide a SHA-256 checksum and note the actual level of testing. Publish the build as a new release under its own version tag.

The signing key and Maykr configuration stay on the maintainer's machine. Build credentials, game/SDK assemblies and private logs stay out of the repository and release attachments.
