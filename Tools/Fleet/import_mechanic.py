"""Run from the project root after downloading Floreswa Low Poly Character Pack.
Usage: python Tools/Fleet/import_mechanic.py path/to/pack.unitypackage
Only the local character prefab and FBX are needed. Materials are set at runtime.
"""
from pathlib import Path
import sys
import tarfile

root = Path("Assets/Resources/LocalFleet/Mechanic")
root.mkdir(parents=True, exist_ok=True)
wanted = {"male03_1.fbx", "male03_1.prefab"}
with tarfile.open(sys.argv[1]) as package:
    for member in package:
        if not member.name.endswith("/pathname"):
            continue
        name = package.extractfile(member).read().decode().splitlines()[0].split("/")[-1]
        if name not in wanted and not name.endswith(".mat"):
            continue
        folder = member.name.rsplit("/", 1)[0]
        for suffix, source in [("", "asset"), (".meta", "asset.meta")]:
            path = root / (name + suffix)
            if not path.exists():
                path.write_bytes(package.extractfile(folder + "/" + source).read())
        wanted.discard(name)
if wanted:
    raise SystemExit("Missing " + ", ".join(sorted(wanted)))
