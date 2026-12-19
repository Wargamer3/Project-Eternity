# Xbox launchers

Open the solution for the game you want to build:

| Game | Solution | Startup project / executable |
| --- | --- | --- |
| Sorcerer Street | [Sorcerer Street Xbox.sln](Sorcerer%20Street%20Xbox.sln) | Sorcerer Street Xbox / `SorcererStreet.Xbox.exe` |
| Life Sim | [Life Sim Xbox.sln](Life%20Sim%20Xbox.sln) | Life Sim Xbox / `LifeSim.Xbox.exe` |

Both solutions reference the same `Runtime` UWP engine projects, MonoGame, and FMOD 2.03 UWP. Build them sequentially because those libraries share output directories. Each launcher has its own project, manifest, content list, executable, and output directory. The main PC solution contains neither launcher.

Sorcerer Street retains the installed `ProjectEternity.XboxAudioTest` package identity to preserve its existing saves. Life Sim uses `ProjectEternity.LifeSim.Xbox`, so the apps and local saves are separate.

Life Sim is currently a launcher foundation, not the gameplay port. See [Life Sim setup](Life%20Sim/README.md).

# Sorcerer Street on Xbox Dev Mode

This separate x64 UWP launcher starts the actual offline Sorcerer Street lobby. It uses the shared game screens, profiles, books, room setup, map loader, turn rules, battle renderer, and victory screen. The PC executable and its FMOD Ex backend remain separate. The Xbox executable uses FMOD Core 2.03.15 UWP.

## Run

1. Open `Sorcerer Street Xbox.sln` from this folder in Visual Studio 2022. Select **Debug | x64**, with **Sorcerer Street Xbox** as the startup project.
2. Use the already paired **Remote Machine** target and press **F5** while the Series X is in Dev Mode. This content package is about 2.6 GB uncompressed; the first full-content deployment takes longer than the previous test package.
3. The app opens the real **Lobby**. Move the yellow pointer with the **left stick** and select **Create a Room** with **A**. Accept the default room name.
4. Open **Room Settings**. Under **Game Type**, choose **PVP â†’ Deathmatch**. Under **Select Map**, choose **Small**, then close settings.
5. Empty player slots become available after the map is selected and settings are closed. Open the player-type dropdown on another slot and choose **Bot**, or add a local player from **Local Players Management** in the main lobby. Use the team and Configure dropdowns to change teams, characters, and books.
6. Select **Start**. Use **A** through the introduction and turn confirmation. At the card phase, **D-pad up** opens the dice; A rolls, D-pad chooses a direction, and A confirms. **D-pad down** from land information opens the available land/creature choices. The remaining menus use the existing game controls.
7. Victory returns to room preparation. **Leave** returns to the main lobby. Profiles, books, unlocks, and rewards are stored in the app's local data folder on Xbox and survive relaunches.

The existing campaign configuration references missions outside the available Sorcerer Street map set. Use **Deathmatch / Small** for the integrated offline match. Online services and arbitrary new content are not part of this validation.

## Controls

| Controller | Purpose |
| --- | --- |
| Left stick | Move the menu pointer |
| A | Click/select and confirm game choices |
| B | Right-click and cancel game choices |
| D-pad | Navigate game menus and choose movement direction |
| X / Y | Existing auxiliary game inputs |
| View | Show/hide diagnostics; gameplay pauses while diagnostics are open |

Keyboard/mouse also work. Enter maps to confirm; X/Z are the shared confirm/cancel keys. F1 toggles diagnostics. 

## Build and content

```powershell
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe' '.\Project Eternity Xbox\Sorcerer Street Xbox.sln' /restore /m /p:Configuration=Debug /p:Platform=x64
```

Release uses .NET Native. All runtime projects compile linked shared sources; they do not reference the desktop executable or its content-builder project. The `Runtime/Props` library adds the 3D model prop used by the normal map, with desktop editor selectors excluded on UWP. Built-in effects, scripts, timelines, and props continue to use DLL discovery and preserved reflection metadata.

The package includes the available Sorcerer Street card data, card art, models, effects, animations, map data, voices, and the shared lobby/game resources. Existing prepared PC XNB textures, fonts, and models are reused; selected shaders compile separately for **WindowsStoreApp**, including `Billboard 3D` for enchantment icons and projectiles. The prepared content comes from `Project Eternity/Project Eternity/bin/Debug/Content`, with shared source data taking precedence where available.

Run `python "Project Eternity Xbox/Prepare-GameContent.py"` from the workspace after preparing or changing PC content to refresh the explicit package list. Items are kept directly in the main project before the Windows XAML targets so Visual Studio F5 sees them. `Validate-RuntimeContent.ps1` rejects source C# formulas; `Validate-DeploymentContent.ps1` checks the actual F5 recipe and source files for all declared content assets. An APPX archive alone is not used as proof of F5 deployment.

Debug builds regenerate the SDK's CoreCLR launcher payload on every build. The native launcher belongs at the package root and the managed game EXE belongs under `entrypoint`. The deployment validator checks both PE headers and rejects the broken incremental layout that substitutes the managed EXE for the native launcher. This check also runs on unchanged builds.

Packaged reads use `ContentPaths.GetReadPath`. Profile and unlock I/O uses `ContentPaths.GetUserPath`, rooted at `ApplicationData.Current.LocalFolder` on UWP. Both helpers preserve relative PC paths. The app identity is unchanged from the test launcher so existing app data stays associated with it.

The launcher renders the actual screen stack, maps controller input to the existing keyboard/mouse helpers, and scales the authored 1920 Ã— 1080 canvas to the backbuffer. Screen and battle-phase changes reset frame timing after drawing, preventing synchronous asset loading from consuming the next animation's playback time.

## FMOD

The PC and Xbox builds share FMOD Engine 2.03.15. The official C# bindings, the managed wrapper `SoundSystem.cs` and the license are under `External/FMOD`, with the native libraries in `External/FMOD/Windows x64` and `External/FMOD/UWP x64`. The wrapper's assembly is named `Project Eternity Audio.dll` to avoid colliding with native `fmod.dll`.

To replace the SDK files, download **FMOD Engine 2.03.15 Universal Windows Platform** from [FMOD downloads](https://www.fmod.com/download), then run:

```powershell
& '.\Project Eternity Xbox\Import-FmodUwp.ps1' -SdkPath 'C:\path\to\FMOD UWP SDK'
```

The PC library comes from **FMOD Engine 2.03.15 Windows**: copy its `api/core/lib/x64/fmod.dll` to `External/FMOD/Windows x64`.

The project has no signing key. Visual Studio remote deployment uses the paired console. Manual Device Portal installation needs an appropriately signed development package and its dependencies; do not commit a private signing key.

## Deployment storage

`DEP0600` with COM `E_FAIL` can also mean that Xbox development storage is full. On 2026-11-20 the development share reported zero free bytes out of 5 GB: existing files could update, but adding `Billboard 3D.xnb` failed. An obsolete `CodexSandboxOffline` deployment duplicated files from the active `Nine` deployment. Keep deployment under the same Windows account to avoid duplicate remote layouts. Remove obsolete deployment folders only after checking the active layout and backing up their contents; game saves are separate in `LocalAppData`. The obsolete 1,612-file deployment was copied to `obj/xbox-storage-backups/CodexSandboxOffline-20261120` and verified with SHA-256 before removal, recovering about 350 MB of available space. The active `Nine` layout and game saves were preserved.

The always-visible top-right performance overlay reports rendered FPS, average milliseconds per frame, and the longest frame in each half-second sample. It uses a monotonic wall clock, so fixed-step catch-up updates and `ResetElapsedTime` do not inflate the count or conceal loading stalls. These are frame intervals, not separate CPU or GPU timings.

## Rendering performance

Xbox Debug builds use compiler optimization while retaining debug symbols. The UWP MonoGame device enables Direct3D/Direct2D validation only when `GraphicsAdapter.UseDebugLayers` is explicitly enabled; desktop device defaults are unchanged.

The shared animated renderer compacts active morph weights once per part instead of checking eight weights for every sorting vertex. Translucent cluster storage is reused across frames, and triangle depth keys include file order so equal-depth triangles retain their original ordering without a comparison callback. Each material owns its GPU effect state; a separate pose constant buffer is uploaded once per changed pose and reused across opaque/translucent passes. Shader parameter handles are cached, and shared lighting is prepared once per model draw. The shader skips channels marked absent. SharpGLTF expands Goblin's missing normal morphs into repeated base normals, so those channels are retained; no Goblin normal-texture memory saving is claimed.

A local WindowsDX probe with eight animated Goblins measured model update/draw submission at approximately 6.30/6.21 ms before and 1.22/3.67 ms after. Air arena update/draw submission measured approximately 0.35/1.09 ms before and 0.06/0.57 ms after. These are local CPU-side measurements, not Xbox FPS or GPU timings. The eight-creature captures are byte-identical. Logs: `obj/render-performance-before.log`, `obj/render-performance-after.log`. A separate 30-creature stress roster uses six different creatures from each of the five elements. After the initial morph/sorting fixes it measured about 7.86 ms update and 8.60 ms draw submission; keeping per-material pose buffers resident and caching shader bindings reduced that sample to about 4.17/5.40 ms. All 173 draws remain, and the before/after 30-creature captures are byte-identical. These remain local measurements, not a measured Xbox frame rate.

The final graphics, CPU/GPU parity, creature, terrain, effect, and timeline regression selection passed **1,436** tests. Earlier focused graphics/material/morph and battle timeline checks passed **73** tests. The real lobby/map/repeated-victory/profile flow and both rendered invasion outcomes passed. Logs: `obj/render-performance-complete-regressions.log`, `obj/render-performance-live-flow.log`, `obj/render-performance-invasions.log`. The real 7Ã—7 Small map was also rendered with all 16 elemental territories occupied, measuring about 2.94 ms update and 4.39 ms render submission locally (`obj/render-performance-populated-board.log`). The 30-creature mixed-roster test is separate from that map.

## Map viewing and spell targeting

View-map panels copy the active board camera's view, projection, and position. Panning translates that view without changing its orientation; returning from a child menu retains the parent's panned camera. Cancellation restores the previous camera, and reopening starts from the current board view. Terrain picking unprojects the logical UI pointer through the same camera and selects the closest intersected tile surface, including elevated layers. Rendering uses the active camera for map geometry and 3D backgrounds.

The focused camera/spell/territory selection passed 51 tests, including five view angles, different logical sizes, elevated surfaces, nested restoration, stationary-pointer repicking after camera movement, and horizontal-camera edge panning. The real rendered Small map passed entry/panning/picking across all 20 non-void tiles, nested cancellation, and exact restoration of the original camera. Logs: `obj/view-map-final-regressions.log`, `obj/view-map-live-render.log`; captures: `obj/OfflineCheck/fixture-packaged/view-map-panned.png` and `view-map-returned.png`. The update was deployed to Series X with saves preserved; remote game/launcher bytes matched, and activation returned HTTP 200 with the process running. Console behavior still requires player confirmation.

## Verification

The 30-creature performance build was deployed and registered on Series X. Remote renderer/runtime/shader/entrypoint bytes matched the local build, and activation returned HTTP 200 with `ProjectEternity.Xbox.exe` running. Game data was preserved. This confirms deployment and activation; the local model timings above are not a console FPS measurement. Logs: `obj/render-performance-deploy.log`, `obj/render-performance-register.log`, `obj/render-performance-console-verification.log`.

The FPS overlay was rendered over the real lobby in the local GPU probe. A deliberate 250 ms pause appeared in the maximum frame interval readout (286 ms including the surrounding frame). This verifies the counter and stall reporting, not Xbox performance. Logs: `obj/fps-counter-debug.log` and `obj/fps-counter-gpu.log`; capture: `obj/OfflineCheck/fixture-packaged/fps-overlay.png`.

Sorcerer Street overrides the shared map interface loader with its own board presentation. It does not create the tactical status menu, attack picker, phase HUD, or tactical HP/EN bars. The packaged-content GPU check uses the actual Xbox content layout (without `Deathmatch/Status Screen/Ground.xnb`) and verifies match startup and repeated victory/save flows. The broader PC regression selection passes **150** tests. Logs for this change are under `obj/sorcerer-interface-*`.

- The shared-source WindowsDX GPU check renders the real lobby, room creation, map settings, character previews, the Small map, turns, and victory results. It selects a bot through the real player dropdown, loads all **487** card definitions, exercises two matches, returns to the lobby, and reloads a profile with **310** saved reward currency and a single map record. Victory is triggered by setting the test match's team magic above its goal; this is not a claim that a complete natural-length match was played.
- **106** selected PC battle/context, preparation, displacement, opponent return, scene timeline, and book-cover regression tests passed.
- `Billboard 3D` compiles for WindowsStoreApp and is explicitly included in the F5 package. A GPU probe using the real `Enchant` constructor and packaged shader rendered 272,484 colored pixels. Logs: `obj/billboard-debug.log` and `obj/billboard-gpu.log`. The initial Xbox transfer returned `E_FAIL` because development storage was full. After backing up and removing the obsolete deployment, transfer and registration passed; the remote shader matched the local file byte for byte, and activation returned HTTP 200 with the game process running. Logs: `obj/billboard-storage-fixed-*`.
- Debug package build and its **10,492-asset** F5 recipe validation passed. Native launcher validation passes on both a changed build and an unchanged incremental build; the captured invalid recipe is rejected. The corrected layout was copied and registered on Series X using the installed Windows SDK 26100 deployment utility, and Device Portal confirmed successful activation with the game process running. Build, GPU, and test logs are under `obj/offline-*`.
- The previous fullscreen animated invasion test was confirmed working on Series X. The full lobby integration requires its own console playthrough; successful PC rendering and package builds do not establish that every card/effect has been exercised on Xbox.

Vendor .NET Native warnings for unused SharpDX Media Foundation imports, FMOD DSP layout, and ILT0012 remain from earlier port stages.

## Launcher cleanup

The temporary FMOD music/effect tests, animated creature preview, synthetic map and character, sample dialogue, and startup dependency test screens have been removed. The launcher starts the actual Sorcerer Street lobby. Effect, AI, timeline, and script DLL registration now happens during normal launcher initialization. Audio initialization, updates, suspend/resume, and shutdown use `Runtime/XboxAudioSystem.cs`; no test sounds are loaded.

View/F1 still opens the game/audio diagnostic overlay, and the in-game FPS counter remains available. UI textures and fonts use the real game resources; the dialogue-test font aliases are removed. Life Sim's separate launcher foundation remains available for its future gameplay port.

`SorcererStreetLauncher` owns the MonoGame loop, controller input, screen stack, rendering, diagnostics, and cleanup. `XboxApplication` creates the UWP window and forwards suspend/resume events. There is no separate game host.
