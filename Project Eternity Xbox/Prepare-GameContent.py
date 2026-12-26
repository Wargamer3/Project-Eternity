"""Refresh explicit Xbox package items from the prepared PC content and shared source.
Shaders continue to be compiled for WindowsStoreApp. Run after preparing PC content.
"""
from pathlib import Path
from xml.sax.saxutils import escape
import xml.etree.ElementTree as ET
import re

root = Path(__file__).resolve().parent
workspace = root.parent
project = root / "Sorcerer Street Xbox.csproj"
source = workspace / "Project Eternity/Project EternityContent"
prepared = workspace / "Project Eternity/Project Eternity/bin/Debug/Content"
text = project.read_text(encoding="utf-8-sig")
text = re.sub(r'  <!-- Full game content begin -->.*?  <!-- Full game content end -->\n', '', text, flags=re.S)
ns = {"m": "http://schemas.microsoft.com/developer/msbuild/2003"}
existing = set()
for item in ET.fromstring(text).findall(".//m:Content", ns):
    name = item.findtext("m:Link", None, ns) or item.attrib["Include"]
    existing.add(name.replace("\\", "/").lower())
# Generated pipeline items are already explicitly declared by the board/UI targets.
for path in [project, root / "Runtime/UIContent.targets", root / "Runtime/ModelShaders.targets"]:
    for match in re.finditer(r'AssetPath="([^"]+)"', path.read_text(encoding="utf-8-sig")):
        existing.add("content/" + match[1].replace("\\", "/").lower())

folders = ["Sorcerer Street", "Animations", "Deathmatch/Lobby Menu", "Deathmatch/Battle Menu", "Deathmatch/Units", "Fonts", "Editors", "Title Screen/Main Menu", "Triple Thunder/Menus", "SFX", "Assets", "3D", "Visual Novels/Sorcerer Street"]
# The game loads the compiled .xnb of a picture, never its .png.
allowed = {".xnb", ".pec", ".pesc", ".pes", ".pese", ".pesh", ".pea", ".peab", ".pebo", ".pefx", ".pem", ".pet", ".glb", ".json", ".mp3", ".wav", ".peb", ".bin", ".ini", ".mp4", ".pevn"}
# The portraits of the lobby introduction; the rest of their folder belongs to other games.
portraits = ["Visual Novels/Bust Portraits/Original/Irina.xnb", "Visual Novels/Bust Portraits/Original/Katarina.xnb"]
assets = {}
for base in [prepared, source]:
    for folder in folders:
        for path in sorted((base / folder).rglob("*")):
            if not path.is_file() or path.suffix.lower() not in allowed:
                continue
            relative = path.relative_to(base).as_posix()
            if any(part in {"obj", "bin"} for part in path.relative_to(base).parts):
                continue
            if path.suffix.lower() == ".xnb" and base == source:
                continue
            key = ("Content/" + relative).lower()
            if key in existing:
                continue
            assets[key] = (relative, path)
    for path in sorted(base.glob("*")):
        if path.is_file() and path.suffix.lower() in {".ini", ".bin", ".xnb"}:
            key = ("Content/" + path.name).lower()
            if key not in existing:
                assets[key] = (path.name, path)
for relative in portraits:
    assets[("Content/" + relative).lower()] = (relative, prepared / relative)
items = []
for relative, path in sorted(assets.values()):
    # UWP cannot execute source formulas. Fail before writing package declarations.
    if path.suffix.lower() in {".pec", ".pesc", ".pes", ".pea", ".pefx", ".pem", ".ini", ".json", ".bin"}:
        data = path.read_bytes()
        if b"//C#" in data or "//C#".encode("utf-16-le") in data:
            raise SystemExit("Compile the runtime C# formula before packaging: " + str(path))
    import os
    include = os.path.relpath(path, root).replace("\\", "/")
    items.append('    <Content Include="' + escape(include, {'"': '&quot;'}) + '"><Link>Content/' + escape(relative) + '</Link><CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory></Content>')
block = '  <!-- Full game content begin -->\n  <ItemGroup>\n' + "\n".join(items) + '\n  </ItemGroup>\n  <!-- Full game content end -->\n'
marker = '  <Import Project="$(MSBuildExtensionsPath32)'
index = text.find(marker)
if index < 0:
    index = text.find('  <Import Project="$(MSBuildExtensionsPath)\\Microsoft\\WindowsXaml')
if index < 0:
    index = text.find('  <Import Project="$(MSBuildExtensionsPath32)\\Microsoft')
if index < 0:
    index = text.rfind('  <Import ')
assert index >= 0
text = text[:index] + block + text[index:]
project.write_bytes(text.replace("\n", "\r\n").encode("utf-8"))
print("Added", len(items), "runtime assets,", round(sum(p.stat().st_size for _, p in assets.values()) / 1048576), "MB")
