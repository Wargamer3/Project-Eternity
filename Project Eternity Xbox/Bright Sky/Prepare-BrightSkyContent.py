"""Writes the list of the files that go in the Bright Sky package, without copying them.

python "Project Eternity Xbox/Bright Sky/Prepare-BrightSkyContent.py" ["Bright Sky"] ["Bright Sky 2"]

Without a name both games go in. Run it again after the content of a game changed. The shaders are compiled for the Xbox by Runtime/ModelShaders.targets.
"""
from pathlib import Path
from xml.sax.saxutils import escape
import os
import sys

ROOT = Path(__file__).resolve().parent
CONTENT = ROOT.parent.parent / "Project Eternity" / "Project Eternity" / "bin" / "Debug" / "Content"
GAMES = ["Bright Sky", "Bright Sky 2"]

# What the engine itself loads.
SHARED_FOLDERS = ["Fonts", "Title Screen/Main Menu"]
SHARED_FILES = ["Pixel.xnb", "Deathmatch/Units/Default.xnb"]

# The models that only the scene editor shows.
EDITOR_FOLDERS = ["Bright Sky 2/Models/scene/"]


def main():
    games = sys.argv[1:] or GAMES
    for game in games:
        assert game in GAMES, game
    paths = [CONTENT / name for name in SHARED_FILES]
    for folder in SHARED_FOLDERS:
        paths += sorted((CONTENT / folder).rglob("*.xnb"))
    for game in games:
        for folder in (game, "Scenes/" + game, "Animations/" + game):
            for path in sorted((CONTENT / folder).rglob("*")):
                name = path.relative_to(CONTENT).as_posix()
                if path.is_file() and not any(name.startswith(editor) for editor in EDITOR_FOLDERS):
                    paths.append(path)
    size = 0
    lines = ['<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">', "  <ItemGroup>"]
    for path in paths:
        size += path.stat().st_size
        source = "$(MSBuildThisFileDirectory)" + os.path.relpath(path, ROOT).replace("%", "%25").replace(";", "%3B")
        link = "Content/" + path.relative_to(CONTENT).as_posix().replace("%", "%25").replace(";", "%3B")
        lines.append('    <Content Include="' + escape(source, {'"': "&quot;"}) + '"><Link>' + escape(link) + "</Link></Content>")
    lines += ["  </ItemGroup>", "</Project>", ""]
    (ROOT / "Bright Sky Content.targets").write_text("\r\n".join(lines), encoding="utf-8", newline="")
    print(len(paths), "files,", round(size / 2 ** 30, 2), "GB:", ", ".join(games))


main()
