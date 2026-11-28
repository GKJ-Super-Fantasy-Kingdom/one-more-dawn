"""Build a local Thunderstore import ZIP from the Release output."""

import json
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image

root = Path(__file__).resolve().parent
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

subprocess.run(["dotnet", "build", str(project), "-c", "Release"], cwd=root, check=True)
inputs = {
    "manifest.json": listing / "manifest.json",
    "icon.png": listing / "icon.png",
    "README.md": root / "README.md",
    "plugins/OneMoreDawn.dll": root / "bin" / "Release" / framework / "OneMoreDawn.dll",
}
dist = root / "dist"
dist.mkdir(exist_ok=True)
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
