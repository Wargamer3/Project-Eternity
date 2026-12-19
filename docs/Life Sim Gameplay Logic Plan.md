# Life Sim gameplay logic plan

Goal: the roadmap's **Gameplay authoring** milestone. Let the in-game world editor place areas and wire events, conditions and actions to existing game systems, test them right away and undo them. The first slice is a door that opens, a weather change and an NPC message, fired by a character entering an area.

## Starting from the existing model

The engine already has this model in `Core/Project Eternity Cutscene/Map Scripting.cs`, present in `master`:

- **The graph.** A `MapScript` graph has three kinds of nodes:
  - a `MapEvent` is an entry point, with `IsValid()`;
  - a `MapCondition` branches between named outputs;
  - a `MapTrigger` is the action and can chain to the next node.
- **Links.** Links are `EventInfo` (node index, input port), one list per output port. A node runs its logic in `Update(input)` and pushes on with `ExecuteFollowingScripts`.
- **Plugins.** Conditions and triggers are plugins found by `MapScript.LoadConditions<T>` / `LoadTriggers<T>` in `Scripts/*.dll`, built with the map as constructor argument. Their settings are ordinary properties with `[Category]` and `[Description]`.
- **Events.** Events are instances the game registers by name (`BattleMap.LoadMapScripts`). The game fires them with `UpdateMapEvent(name, output)`. Context goes through map state (`ActiveSquad`, `GlobalContext`), not through an event payload.
- **Saving.** `MapScript.SaveMapScripts` / `LoadMapScripts` write and read the graph block. Every map type uses it.
- **Longer sequences.** These go to cutscenes through a trigger (`StartCutsceneTrigger`).

Life Sim already inherits this through `LifeSimMap : BattleMap`, but only for old `.pem` grid maps. The streamed chunk world has no graph:
- `NavMapGameManager` is a `GameScreen`, not a `BattleMap`;
- `world.bin` does not save scripts;
- nothing calls `UpdateMapEvent` in Life Sim.

The Deathmatch-specific nodes are dead code to avoid copying: `DeathmatchCondition` and `DeathmatchTrigger` do not derive from the base the map loads, so they are never offered.

## Design

### Owner of the graph

The proposal is a `WorldLogic` class in the Life Sim project, owned by `NavMapGameManager`. It holds `ListMapScript`, `ListMapEvent`, `DicMapEvent`, `DicMapCondition` and `DicMapTrigger`, and its own `UpdateMapEvent` and `ExecuteFollowingScripts`. Those two are about twenty lines, copied from `BattleMap` rather than inherited.

Life Sim nodes derive from `MapCondition` / `MapTrigger` through two small bases, `WorldCondition` and `WorldTrigger`. They hold the `WorldLogic`, the same way `BattleCondition` holds the `BattleMap`, and are loaded with `LoadConditions<WorldCondition>` / `LoadTriggers<WorldTrigger>`.

The other choice is a world-level `LifeSimMap` instance, so that the Battle Map nodes (Gate, Counter, Expression, Start Cutscene) work as they are. It is heavier, because a `BattleMap` carries layers, players and tilesets the open world does not use.

### Context

While a dispatch runs, `WorldLogic` keeps the character that set off the event (`EventCharacter`), the area, and the chunk. This is the Life Sim equivalent of `ActiveSquad`. Conditions and triggers read these values.

### Areas

An area is a named world-space `ZoneShape` (rectangle or oval) with a floor range. It reuses the author's `MapZone` shape and follows the weather zones closely:
- drawing modes: drag a rectangle or circle, reshape, move, rename;
- an outline drawn along the ground;
- `WorldEdit` undo that swaps before and after by index, plus a revision counter.

Event nodes refer to an area by name, the way `EventPoint` is referred to by tag.

### Runtime

- **Where it runs.** One call in `NavMapGameManager.UpdateSimulation`, right after the Characters pass. It walks the characters of the simulated chunks, computes world X/Y and floor, and keeps a `Dictionary<area, HashSet<PlayerCharacter>>`.
- **Edges.** Entering or leaving an area fires `UpdateMapEvent`.
- **Reset.** The sets are cleared when the world loads or reloads and when a chunk goes to sleep.
- **Other events.** "World start" fires once after load, and "Hour" fires when the clock passes an hour.

### Saving

The graph and the areas go in a new section of `world.bin`, after the recent assets, with `Format` 19 and `if (Version >= 19)` on read:
- the graph uses the existing `MapScript.SaveMapScripts` layout;
- the areas use the `MapZone` shape fields.

A `LogicNeedsSave` flag joins `HasUnsavedEdits()`. Because the section lives in `world.bin`, "Play here" copies and checkpoints carry it with no extra work.

Doors are referenced with the existing `PlaytestStop` record (chunk, house, furniture GUID through `BindFurniture` / `Resolve`). NPCs are referenced with the `PlaytestStart` key (`town/<id>` or `character/<guid>`).

### Authoring in the world editor

A new **Logic** page in the in-game editor:

- **Left panel.** The areas and the nodes. **Add** lists events, conditions and actions by name from the loaded dictionaries.
- **Viewport.** A node canvas over the viewport. It draws the same boxes, ports and links as the WinForms `MapScriptGUIHelper`, but through the editor's own buttons, so the mouse, controller focus and the on-screen keyboard work. The helper itself takes `System.Drawing` points from WinForms, so it is not reused directly.
- **Right panel.** The selected node's properties, read by reflection from its public properties with `[Category]` and `[Description]`:
  - text and numbers go through `EditorTextPrompt`;
  - enums and booleans cycle in place;
  - an area, a door or an NPC is picked in the world with the existing pick tools.
- **Undo.** Every add, delete, link, move and property change is a `WorldEdit`.

### Testing

- **Now.** "Play here" already copies `world.bin` to a throwaway world and runs it in a child process. Once logic is saved there and evaluated in `UpdateSimulation`, it runs isolated, and nothing leaks back.
- **Later.** An in-editor **Test** button on the Logic page, modeled on `SceneRoute`, `PlaytestPeriod` and `PlaytestReturn`:
  - it records the doors, weather and NPCs that the actions touch;
  - it defers those NPCs' idle AI;
  - it restores everything on stop;
  - it cancels if the history revision changes.

## Slices

1. **Core loop.** Done on 2026-12-06: `World/Logic/`, `Mods/Project Eternity Life Sim Scripts/`, the Logic page and `Life Sim World Editor Logic Tests.cs`. The live tavern check is still to run.
   - Build `WorldLogic`, the areas and the `world.bin` section.
   - Add the events World start, Enter area and Leave area.
   - Add the conditions Who entered (player, any NPC, a specific NPC) and Hour between.
   - Add the actions Open or close door (instant, guarded by `BuiltDoor.CanResetClosed`, then `LifeKnowledge.ShareFurnitureState`), Set weather (global override) and Message (the character's log).
   - Add the Logic page with undo.
   - Check: walk into an area at the tavern door, the door opens, and the weather turns to rain. Undo the wiring, save and reload, and the same thing happens in Play here.
2. **NPCs and time.** Done on 2026-12-06: Hour reached, Door opened and Door closed; Send NPC to a point (a short-term errand pushed on the NPC's orders); a fade of at least `SkyFade.WeatherBlendSeconds` for the global override, the forecast and the authored zones; Set variable, Counter and Gate. Variables start at 0 with the world and are not saved. While the admin is open the logic pauses and resyncs without firing.
   - Add the Hour and Door opened events.
   - Add a Send NPC to a point action (`CharacterJourney.AppendTravelSteps` + `TavernLife.StartAIPlan`).
   - Add a weather blend for the override and the authored zones, which snap today because `SkyFade` only fades the root and chunk zones.
   - Add Life Sim variables with Set, Counter and Gate nodes.
3. **Tracing and validation.** Done on 2026-12-06: `WorldLogic.ListTrace` (each output taken, with refusal reasons) shown by Trace on the Logic page; Test runs the logic in the editor from a fresh start and `LogicTestRecord` puts back the doors, global weather, sent NPCs and variables on Stop, an edit, Save, Play here or leaving the page; map validation lists unlinked nodes, missing or empty areas, and empty doors and destinations. It also lists doors no longer in the world, destinations whose floor is gone and town people no longer in the town book, through the three typed getters of `LogicGraph`, the only casts of the logic editor. The Areas view rings the door, character and destination of the selected node.
   - An event trace panel showing which node ran, which condition branch was taken and why an action was refused.
   - The in-editor Test run.
   - Map validation issues: a missing area, a door or NPC reference that no longer resolves, a node without links.
4. **Locks, bubbles and cutscenes.** Done on 2026-12-06: `FurnitureItem.Locked`, saved by furniture block -7; a locked shut leaf refuses the player's Open choice ("The door is locked."), NPC passages, entrance walks, tavern entries and a swing that reaches a door locked on the way, while Open or close door still moves it. Lock or unlock door locks both leaves and a test run puts the lock back. `PlayerCharacter.Speech` holds the line a character says; `SpeechBubbles` counts it down with the simulation and draws it over the head in each player's view and on the Logic page; the Say action shows one. The empty Sorcerer Street copy gave way to `LifeSimCutsceneScriptHolder` and `WorldCutsceneScript` (built with the `WorldLogic`); the grid `LifeSimMap` no longer loads a holder. Play cutscene pushes `Content/Cutscenes/<path>.pec` over the running world with the core, visual novel and world scripts, continues through Started, then Ended with the starting event's context, or Refused; the first world script, World Say, chains bubble lines.
   - Door locks on built leaves (a new furniture block version).
   - Speech bubbles.
   - A Life Sim cutscene holder so that long sequences go to cutscenes.

## Decisions to confirm

Confirmed on 2026-12-06: the Life Sim `WorldLogic`, the Format 19 section and the Life Sim scripts DLL in `Scripts/`.

1. **Owner of the graph:** a Life Sim `WorldLogic` that copies `UpdateMapEvent` / `ExecuteFollowingScripts` (recommended), or a world-level `LifeSimMap` that reuses `BattleMap` and its Battle Map nodes as they are.
2. **Saving:** a `world.bin` section, Format 19, in the existing `SaveMapScripts` layout. This extends the existing file rather than creating a new one, but it does change the save format.
3. **Where the nodes ship:** in the existing `Scripts/` plugin folder as a Life Sim scripts DLL, following the Battle Map Scripts precedent, or in the Life Sim Effects DLL next to the other Life Sim plugins.
