# Life Sim admin editor roadmap

Use this as the backlog for the in-game editor. The first milestone (editing a furnished building confidently with a mouse or controller), the second milestone (authoring and validating a village) and the workflows that span tabs are done. The next work is in **Next milestones**. Underground world generation is a separate milestone. The standalone dungeon already has its own map, seed and editor.

## Current editor

The surface editor has Assets, Terrain, Model, Scene, Characters, World, Environment, Trees and Remote Control tabs. A fixed top bar holds the tabs (< and > around the current page when their names do not fit), Play, Save (Save* while edits are unsaved), Undo, Redo, History, Perf, Keys and the interface size. The controls line under the status line names the current mode, the bound keys and what Esc or B does next.

- **Scene.** Surface dragging follows the reference prop's Catalog mounting rule; axis handles and Free drag give manual control. Point snap, box select, pick through, building shell and selection locks, Select supported props, Fit selection (F) and Top/Front/Side views are on the fixed toolbar or in Scene tools. Exact transform applies dimensions, position and yaw in one undoable edit, with Grid step, Snap angle and Group center or Last picked as pivot. Small decorative pieces also take pitch and roll; other pieces keep a level heading. A loose piece can cross into another loaded chunk while staying selected. Buildings can be renamed and searched; Back and Forward restore hierarchy searches.
- **Selection.** Named selection sets, type and floor filters, dimensions and distances, and snapping to edge midpoints, centers and sockets.
- **Assets and Catalog.** Thumbnails, category and pack filters, favorites, recent assets and missing-model diagnostics. Linked groups have named variants, explicit local overrides, dependencies and source navigation; Unlink and keep pieces is undoable. Saved groups can be packaged with their dependencies, imported from the Packages folder after a dependency preview, and renamed with their links.
- **Terrain, roads, water and trees.** Falloff and strength, sampled flatten height, lot masks, multi-material paint and affected-chunk previews. Spline roads and water with profiles and crossing readouts. Tree brushes with filters, mixed species, exclusion zones and cost previews.
- **World, lots and characters.** Generation settings with seed preview and protected region regeneration. Lot and interior overlays, room and floor names, entrances and cross-floor links. NPC homes, work, schedules, service points and reservations shown in context.
- **Environment and performance.** Light and sound emitters, weather and fog blending, day and night previews, sky look and sea colors (presets, then hue, saturation and brightness of the shallow, middle and deep colors, and clarity), bake scope and cost. Frame, triangle, draw-call, LOD and streaming overlays.
- **Playtests.** Pause, step, speed, time of day, spawn and reset for isolated playtests, ownership of interactions, reservations and doors with jump-to-character, and staleness after edits.
- **Saves.** Named map checkpoints with a restoration preview, a save journal and a last good snapshot.
- **Validation and diagnostics.** A map-wide issue list filtered by kind, floor and text, with jump-to-issue that frames the piece and floor. Overlays for collision, walkable area, headroom, floor height, light probes and active LOD. A measuring ruler.
- **Input.** A searchable shortcut list (Keys, F2 or Menu) with key and controller remapping, swap on conflict and Reset all, saved to `User data/Profiles/Life Sim/Editor Input.bin`. Controller focus navigation: View turns it on, the d-pad moves between buttons, A presses and B leaves. When the controller is active, names, searches and numeric fields open an on-screen keyboard.
- **Dungeon.** Selection, inspection, placement and test controls for chests and monsters on each floor, with per-entrance generation and regeneration.

## Done

Each row's acceptance check stays a regression case for the verification scenes.

### First milestone for everyday editing

| Work | Acceptance check |
| --- | --- |
| Consistent modes, previews and failures. Predictable Apply, Cancel, Undo and Redo. Contextual mouse, keyboard and controller prompts, scalable text, clear focus and markers distinguishable without color. | Complete a placement at a small window size and with a controller. An invalid drop explains what blocked it and leaves the selection intact. |
| Visible edit history, dirty indicators and recoverable saves. Scope previews for destructive edits, especially regeneration. | See which command changed a building, undo a batch, redo it and recover the last good map after an interrupted save. |
| Asset browser with thumbnails, category and pack filters, favorites, recently used assets and missing-model diagnostics. | Find all usable chairs from one pack, audition them upstairs and return to the same search. |
| Linked groups with named variants, explicit local overrides, dependencies and source navigation. | Trace a placed inn back to its source, update only selected instances and see which pieces have local changes. |

### Second milestone for villages

| Area | Acceptance check |
| --- | --- |
| Architecture and modeling | Build a catwalk with repeated railing sections. The joints line up and its stairs and openings remain walkable. |
| Terrain | Grade an approach to a tavern without burying its doorway or changing the neighboring lot. |
| Roads and water | Bend a road beside a river, place a bridge or ford, and verify walking, swimming and a dry approach. |
| Foliage | Scatter a forest around a village while keeping roads, doors and sightlines clear. |
| World generation | Generate distinct villages, keep demonic assets in their region and preserve a hand-edited inn. |
| Lots and interiors | Identify the public entrance, follow a route to the upper floor and spot a blocked or disconnected room. |
| Characters and interactions | Diagnose a missing innkeeper or occupied chair from the scene and reproduce the same service period. |
| Navigation and validation | Block the tavern door, select the table from the issue, undo, and rerun only the affected tests. |
| Environment | Preview the room at night, identify which lights need rebaking and hear an indoor transition at the door. |
| Performance | Zoom out from the inn, see which representation drew and locate a costly foliage or prop group. |
| Dungeon | Two stairs open different dungeons. Editing or regenerating one preserves the other and its return path. |

### Workflows that span tabs

| Workflow | Practical test |
| --- | --- |
| Editor layout | Opening a playtest no longer displaces the scene hierarchy. Panels resize and fold, and the layout is remembered per input device. |
| Selection and precision | Placing a rotated modular doorway preserves clearance. |
| Materials and effects | A roof chimney effect at different heights, and a lantern after a wall move. |
| Simulation controls | A repeated playtest starts from the same recorded conditions. |
| Save management and sharing | Missing models or effects show before import, and references stay valid after a rename. |
| Validation and diagnostics | Clicking a failed check frames the piece and floor in a large or streamed world. |
| Editor input | Find and remap a shortcut, then name a building and set an exact transform with only a controller. |
| Regression coverage | The automated tests below pass, and the smoke images show no overlapping or clipped panels. |

## Known gaps

- Not covered by automated tests: `GradedHousePlacementEdit` (its grading needs a render view), `FurniturePlacementEdit`, Catalog flows that read source files (apply, publish, variants, map scan) and the full editor driven by keyboard or controller input.

## Next milestones

- **Underground terrain and caverns.** Caverns are dug with the existing terrain cuts, lit as covered by rock and shown with the surface hidden above the eye. The Catalog's Cavern page holds the CaveOfHiddenTomb pieces, with column collision; rock pieces follow the rock under the pointer and hanging pieces hang from it. Water above a tunnel no longer reaches inside it. A pool or stream poured in a cave fills only the dug space, is lit through the rock like the ground around it and leaves the ground above dry. Lamps keep their whole light under rock by day. The follow camera stops short of the ground between it and the character, so it stays inside a tunnel. Still to check in game: a continuous surface-to-cave walk with collision, lighting, NPC navigation and save/reload, the camera in narrow tunnels, and cave water.
- **Gameplay authoring.** Add editable trigger volumes, conditions and actions using existing game systems. Start with a door, weather transition or NPC event. Add event tracing and an undoable test run before expanding to chains of events.
- **Reusable world fixtures.** Extend Catalog groups to capture supported interactions and intentionally remap references when placing a copy. A second staffed tavern should run its own checks against its own furniture.
- **Large-world workflows.** Add region filters, batch operations with previews, validation summaries and resumable expensive jobs. Make failures point to a named building, floor or chunk. Selection sets and jump-to-issue already exist.
- **Platform and input parity.** Exercise core workflows with keyboard and mouse, controller, split-screen panes and supported console builds. Controller focus, remapping, the on-screen keyboard and the window-size smoke test exist; split-screen panes and console builds are not checked yet.

## Handoff for the next session

The editor lives in `Mods/Project Eternity Life Sim/Action Panels/Admin`. `World Editor.cs` reads input and runs the tools; `World Editor UI.cs` lays out and draws the panels in layout units (`BeginScaledLayout`, `Layout`, `EndScaledLayout`). The top bar lays out its buttons from the right edge first, then shares the rest between the tabs. Side lists end above the Up and Down buttons.

- **Undo.** `World Edit History.cs` holds the history and the basic edits. Every `WorldEdit.Switch` returns false when its objects changed or unloaded, and the history then reports it without moving.
- **Input.** `Editor Shortcuts.cs` holds the remappable actions and their defaults, `Shortcut List.cs` the panel, `Editor Escape.cs` the order in which Esc closes things, `World Editor Prompts.cs` the controls line, `Screen Keyboard.cs` and `Editor Text Prompt.cs` text entry with a controller. `WorldEditorUI.GetClickableButtons` feeds controller focus and the smoke test.
- **Diagnostics.** `Scene Diagnostics.cs` owns the overlays (`* Overlay.cs`), `Map Validation.cs` and `Map Issue Filter.cs` the issue list, `Measure Ruler.cs` the ruler.
- **Sharing and saves.** `Asset Sharing.cs` and `Building Package.cs` for packages, `Saved Group Rename.cs` for renames, `World/Persistence` for checkpoints, the save journal and the last good snapshot.
- **Scene.** `Scene Transform Inspector.cs` and `Scene Transform Edit.cs` for exact transforms, `Scene Group.cs` for selection, Catalog placement and remounting in `Building Mode/Build Plan.cs`.

Tests are in `Project Eternity Unit Tests`. The Life Sim assembly gives its internal classes to that project with `InternalsVisibleTo`.

- `Life Sim World Editor Tests.cs`: terrain strokes, piece and house edits, moves across chunk edges and corners, excavation batches, dungeon floor edits, Catalog unlink and overrides, cancelled edits and lost references.
- `Life Sim World Editor Smoke Tests.cs`: every page, the shortcut list and the on-screen keyboard from 800×600 to 3840×2160 at 200%, checking that buttons stay on screen and do not overlap. It writes PNG images to `World Editor Smoke` beside the test binaries. It also keeps timing baselines: box selection over 20,736 pieces in 256 chunks (3.6 ms measured, fails above 40 ms) and Raise, Smooth and Flatten strokes over 144 chunks (about 0.1–0.2 ms per dab measured, fails above 2 ms; undo fails above 60 ms).
- Run them with `dotnet test "Project Eternity Unit Tests.csproj" --filter "FullyQualifiedName~LifeSimWorldEditor"`. On 2026-12-06 the test project did not compile because of `Racing Tests.cs`, which is unrelated work; both files were run in a separate project that compiles only them, and all 16 tests passed.

## Verification scenes

Keep a small surface map with a furnished roadside tavern, an upstairs landing, chairs, a wall decoration, a table with cups, a river crossing and two dungeon entrances. Keep a separate large village for streaming and performance. Test preview, cancel, apply, one-step undo, redo, save/reload, character traversal and NPC use on the affected feature. Keep the four-chair replacement, the ale playtests and the upstairs chair picked through the wall as regression cases. Keep test maps separate from player saves. Use the existing map and Catalog formats for persistent edits.
