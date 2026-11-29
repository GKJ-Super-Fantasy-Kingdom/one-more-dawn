"""Build a Thunderstore import ZIP from a Release build or a tested DLL."""

from argparse import ArgumentParser
import json
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image

root = Path(__file__).resolve().parent
parser = ArgumentParser(description=__doc__)
parser.add_argument("--dll", type=Path, help="Reuse a verified OneMoreDawn.dll.")
parser.add_argument("--output-dir", type=Path, default=root / "dist")
args = parser.parse_args()

project = root / "OneMoreDawn.csproj"
listing = root / "thunderstore"
manifest = json.loads((listing / "manifest.json").read_text(encoding="utf-8"))
properties = ElementTree.parse(project)
version = properties.findtext(".//Version")
framework = properties.findtext(".//TargetFramework")
if manifest["name"] != project.stem or manifest["version_number"] != version:
    raise ValueError("Manifest name or version disagrees with the project.")

with Image.open(listing / "icon.png") as icon:
    if icon.format != "PNG" or icon.size != (256, 256):
        raise ValueError("Expected a 256-by-256 PNG package icon.")
    icon.load()

if args.dll is None:
    subprocess.run(["dotnet", "build", str(project), "-c", "Release"], cwd=root, check=True)
    dll = root / "bin" / "Release" / framework / "OneMoreDawn.dll"
else:
    dll = args.dll.resolve(strict=True)
    if dll.name != "OneMoreDawn.dll":
        parser.error("--dll must identify OneMoreDawn.dll")

inputs = {
    "manifest.json": listing / "manifest.json",
    "icon.png": listing / "icon.png",
    "README.md": root / "thunderstore/README.md",
    "CHANGELOG.md": root / "CHANGELOG.md",
    "LICENSE": root / "LICENSE",
    "plugins/OneMoreDawn.dll": dll,
}
dist = args.output_dir
dist.mkdir(parents=True, exist_ok=True)
output = dist / f"{project.stem}-{version}.zip"
with TemporaryDirectory(dir=dist) as temp:
    staging = Path(temp) / output.name
    with ZipFile(staging, "w", ZIP_DEFLATED) as archive:
        for member, source in inputs.items():
            archive.write(source, member)
    with ZipFile(staging) as archive:
        if archive.testzip() or any(archive.read(member) != source.read_bytes() for member, source in inputs.items()):
            raise ValueError("The archive did not round-trip its build inputs.")
    staging.replace(output)
print(output)
