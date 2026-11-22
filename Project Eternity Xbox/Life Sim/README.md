# Life Sim Xbox

Open `../Life Sim Xbox.sln` in Visual Studio 2022 and use **Debug | x64**, with **Life Sim Xbox** as startup project. Set the remote machine to your Xbox Dev Mode address and deploy with F5.

The launcher initializes the shared MonoGame UWP graphics engine and FMOD 2.03.15 and reports the number of packaged Life Sim runtime files. It currently displays an engine/audio status screen. It does not load `LifeSimLoadScreen` or `NavMapGameManager`; gameplay still needs a UWP port. The desktop load screen uses Win32 window/message APIs, and Life Sim's Roslyn, physics, navigation, asset loading and rendering dependencies need validation before that integration.

`Life Sim Xbox.csproj` references the existing engine projects under `../Runtime`. It does not duplicate them or reference Sorcerer Street gameplay projects. Its package identity is `ProjectEternity.LifeSim.Xbox`, assembly is `LifeSim.Xbox`, and manifest entry point is `ProjectEternity.LifeSim.Xbox.LifeSimApplication`. Its app data is separate from Sorcerer Street.

## Assets

`Life Sim Assets.targets` links runtime files directly from `Project Eternity/Project EternityContent/Life Sim`; assets are not copied into the source project. The package currently includes 231 files (about 256 MiB). Packaging artwork and the FMOD runtime/license are shared launcher dependencies. No Sorcerer Street, Deathmatch, or Triple Thunder content enters this package.

Blender files, backups, FBX source models, notes, and shader source are excluded. The launcher does not use content-pipeline XNB files. The gameplay port must provide UWP-compiled shaders and convert/import any FBX-only runtime models it needs; desktop XNB shaders cannot be reused blindly.

After changing Life Sim assets, run:

```powershell
python '.\Project Eternity Xbox\Life Sim\Prepare-LifeSimContent.py'
```

Build from the repository root:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe' '.\Project Eternity Xbox\Life Sim Xbox.sln' /restore /m /p:Configuration=Debug /p:Platform=x64
```

Debug builds generate the deployment recipe without compressing an appx on every build. The shared deployment validator checks the native CoreCLR launcher, managed entry point, all declared payload files, and the `Content/Life Sim/` restriction. Keep the manifest identity stable to retain Life Sim saves as its gameplay is implemented.
