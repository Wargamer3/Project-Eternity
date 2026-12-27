"""Makes the folder of the Bright Sky app from the last Debug build, and sends it to the console.

python Deploy-BrightSky.py              the folder alone, made of hard links: bin/x64/Debug/AppX
python Deploy-BrightSky.py 192.168.2.21 the folder, then the console: only what changed is sent, the saves stay

Close the game on the console first.
"""
from pathlib import Path
from urllib.parse import unquote
import os
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

BUILD = Path(__file__).resolve().parent / "bin" / "x64" / "Debug"
LAYOUT = BUILD / "AppX"
NAMESPACE = "{http://schemas.microsoft.com/developer/msbuild/2003}"
TOOL = r"C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\WinAppDeployCmd.exe"
REMOTE = "ProjectEternity.BrightSky.Xbox.Debug_x64"


def make_folder():
    recipe = ET.parse(BUILD / "Bright Sky Xbox.build.appxrecipe").getroot()
    wanted = {}
    for tag in ("AppxPackagedFile", "AppXManifest"):
        for entry in recipe.iter(NAMESPACE + tag):
            target = entry.find(NAMESPACE + "PackagePath")
            if target is not None:
                name = os.path.normpath(unquote(target.text))
                wanted[name.lower()] = (unquote(entry.get("Include")), name)
    present = {}
    for folder, _, names in os.walk(LAYOUT):
        for name in names:
            path = os.path.join(folder, name)
            present[os.path.relpath(path, LAYOUT).lower()] = path
    size = changed = 0
    for key, (source, name) in wanted.items():
        size += os.path.getsize(source)
        old = present.pop(key, None)
        if old and os.path.samefile(old, source):
            continue
        if old:
            os.remove(old)
        changed += 1
        target = LAYOUT / name
        target.parent.mkdir(parents=True, exist_ok=True)
        try:
            os.link(source, target)
        except OSError:
            shutil.copy2(source, target)
    for path in present.values():
        os.remove(path)
    print(len(wanted), "files,", round(size / 2 ** 30, 2), "GB,", changed, "new or changed,", len(present), "removed", flush=True)


def send(address):
    manifest = str(LAYOUT / "AppxManifest.xml")
    subprocess.run([TOOL, "deployfiles", "-file", manifest, "-remotedeploydir", REMOTE, "-ip", address, "-deleteextrafiles"], check=True)
    subprocess.run([TOOL, "registerfiles", "-remotedeploydir", REMOTE, "-ip", address], check=True)


make_folder()
if len(sys.argv) > 1:
    send(sys.argv[1])
