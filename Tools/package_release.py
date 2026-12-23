"""Build the KSL release and exercise extraction beside the installed KSM."""
from hashlib import sha256
from pathlib import Path
import argparse
import shutil
import re
import tempfile
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
# KSL reopens this specific file on the 1.8.8 -> 1.8.10 update.
MODULE = "FlightX.CarX.v1.8.8.ksm"


def digest(path):
    with path.open("rb") as src:
        h = sha256()
        for part in iter(lambda: src.read(262144), b""):
            h.update(part)
        return h.hexdigest()


def require(ok, message):
    if not ok:
        raise ValueError(message)


def simulate(archive, code, data):
    with zipfile.ZipFile(archive) as z:
        require(z.namelist() == [MODULE, data.name], "KSL requires two flat files")
        require(all(x.compress_type == zipfile.ZIP_STORED for x in z.infolist()), "Use stored ZIP entries")
        require(z.testzip() is None, "Corrupt ZIP")
        with tempfile.TemporaryDirectory(prefix="flightx-ksl-") as temp:
            for layout in ("clean", "flat", "subfolder", "nested"):
                mods = Path(temp) / layout / "mods"
                dest = mods if layout == "flat" else mods / "FlightX"
                dest.mkdir(parents=True)
                loaded = dest / MODULE
                if layout != "clean":
                    loaded.write_bytes(b"previous version")
                old = dest / "FlightX" / "FlightX.CarX.v1.8.9.ksm"
                if layout == "nested":
                    old.parent.mkdir()
                    old.write_bytes(b"nested version")
                    (old.parent / "FlightX.v1.8.9.assets").write_bytes(b"old data")
                for _ in range(2):
                    z.extractall(dest)
                    visible = list(mods.glob("*.ksm")) + list(mods.glob("*/*.ksm"))
                    require(visible == [loaded], "Ambiguous or missing KSM")
                    require(digest(loaded) == digest(code), "KSL would reopen stale code")
                    require(digest(dest / data.name) == digest(data), "Matching pack missing")
                    if layout == "nested":
                        require(old.read_bytes() == b"nested version", "Nested copy was touched")
                    else:
                        require(not old.parent.exists(), "Introduced a nested directory")
                print("PASS", layout, "and repeated update")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("build", type=Path, help="Folder with the versioned Maykr KSM and asset pack")
    parser.add_argument("output", type=Path, help="Release staging directory")
    args = parser.parse_args()
    source = ROOT / "Source"
    version = ET.parse(source / "DriftFlight.CarX.csproj").findtext(".//Version")
    require(re.fullmatch(r"\d+\.\d+\.\d+", version), "Use a three-part version")
    code = args.build / f"FlightX.CarX.v{version}.ksm"
    data = args.build / f"FlightX.v{version}.assets"
    require(code.is_file() and 0 < code.stat().st_size <= 8*1024*1024, "Check signed module")
    require(f'[KSLMeta("FlightX", "{version}",' in (source / "DriftFlightMod.cs").read_text("utf-8"), "KSL version mismatch")
    require(f'new Version({version.replace(".", ",")})' in (source / "ReleaseRules.cs").read_text("utf-8"), "Updater version mismatch")
    require(f'ModuleName="{MODULE}"' in (source / "ReleaseInstall.cs").read_text("utf-8"), "KSM path mismatch")
    identity = (source / "AssetPackIdentity.cs").read_text("utf-8")
    require(data.name in identity and digest(data) in identity, "Pack identity mismatch")
    args.output.mkdir(exist_ok=True, parents=True)
    archive = args.output / f"FlightX_v{version}_Install.zip"
    with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_STORED) as z:
        z.write(code, MODULE)
        z.write(data, data.name)
    require(archive.stat().st_size <= 128*1024*1024, "Archive exceeds updater limit")
    simulate(archive, code, data)
    # Mod DB may install just the KSM. Publish its data independently so a
    # clean install does not need release metadata or a working ZIP reader.
    standalone = args.output / data.name
    if standalone.resolve() != data.resolve():
        shutil.copyfile(data, standalone)
    require(digest(standalone) == digest(data), "Standalone asset mismatch")
    checksum = digest(archive)
    sums = f"{checksum}  {archive.name}\n{digest(data)}  {data.name}\n"
    (args.output / "SHA256SUMS.txt").write_bytes(sums.encode("ascii"))
    print(checksum, archive.name)


if __name__ == "__main__":
    main()
