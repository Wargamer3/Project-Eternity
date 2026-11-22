"""Regenerate the Life Sim Xbox package's runtime asset list without copying assets."""
from pathlib import Path
import os
import xml.etree.ElementTree as ET

project_root = Path(__file__).resolve().parent
repository = project_root.parent.parent
content_root = repository / "Project Eternity" / "Project EternityContent"
life_sim = content_root / "Life Sim"
namespace = "http://schemas.microsoft.com/developer/msbuild/2003"
ET.register_namespace("", namespace)
project = ET.Element("{" + namespace + "}Project")
items = ET.SubElement(project, "{" + namespace + "}ItemGroup")
excluded = {".fbx", ".blend", ".blend1", ".blend2", ".md", ".fx"}
count = 0
size = 0
for asset in sorted(life_sim.rglob("*")):
    if not asset.is_file() or asset.suffix.lower() in excluded:
        continue
    relative = asset.relative_to(content_root)
    source = "$(MSBuildThisFileDirectory)" + os.path.relpath(asset, project_root)
    item = ET.SubElement(items, "{" + namespace + "}Content", {"Include": source})
    ET.SubElement(item, "{" + namespace + "}Link").text = "Content/" + relative.as_posix()
    count += 1
    size += asset.stat().st_size
ET.indent(project, space="  ")
ET.ElementTree(project).write(project_root / "Life Sim Assets.targets", encoding="utf-8", xml_declaration=True)
print(str(count) + " Life Sim runtime files, " + str(round(size / 1048576, 1)) + " MiB")
