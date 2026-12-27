# Bright Sky on Xbox

Dark Cloud and Dark Cloud 2 (the mod `Mods/Project Eternity Bright Sky`) on an Xbox in Dev Mode. The app has its own identity, `ProjectEternity.BrightSky.Xbox`, so its saves are its own.

## Build

1. `python "Project Eternity Xbox/Bright Sky/Prepare-BrightSkyContent.py" "Bright Sky"` writes the list of the files (`Bright Sky Content.targets`). `"Bright Sky 2"` is the second game; without a name both go in. Run it again after the content changed.
2. MSBuild `Bright Sky Xbox.sln` (Debug, x64). It shares the `Runtime` projects with Sorcerer Street and Life Sim: never build two of them at once.

`Runtime/BrightSky`, `BrightSkyEffects` and `BrightSkyTimelines` compile the mod's own sources. What the Xbox's framework lacks is between `#if !WINDOWS_UAP` there: scripts compiled at run time and what only the editors use.

## Files of the launcher

- `Bright Sky Launcher.cs`: the game loop. It makes the package the current folder, so the mod reads `Content/...` as on the PC, and draws the PC's 640 x 480 screens enlarged to the television. The effects' and timelines' DLLs are registered by name there.
- `Game Choice Screen.cs`: the choice of the game when the package holds both.
- `Characters/Pad Keys.cs` of the mod: the keys each button stands for, one set for each game. The launcher gives those of the first pad to the game as a keyboard's; the mod reads the second player's pad (`Characters/Player Pad.cs`) and the sticks (`Characters/Pad Stick.cs`) itself.

Both sticks pressed together show the state of the app, or what stopped it.

## The pad

| Xbox | PlayStation 2 | Dark Cloud |
| --- | --- | --- |
| Left stick | Left stick | Walk |
| Right stick | Right stick | Turn the camera |
| A | Cross | Attack, OK |
| B | Circle | Lock on, back |
| X | Square | Use the item in hand |
| Y | Triangle | Menu |
| LB / RB | L1 / R1 | Turn the camera, RB guards when locked on |
| LT / RT | L2 / R2 | RT: first person; both turn a part when building |
| View | Select | Change the character, or build in a town |
| Menu | Start | Next item in hand, skip |
