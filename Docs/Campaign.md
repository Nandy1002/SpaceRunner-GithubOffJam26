# Space Runner campaign

The game contains the existing Orientation tutorial and nine additional sectors. Open `Assets/_Scenes/Campaign/MainMenu.unity` to enter the complete game flow. Playing a sector scene directly starts that sector immediately.

| Sector | Main challenge |
| --- | --- |
| 00 Orientation | Training: one lesson per control (move, jump, sprint, dash, slide, wall run, wall jump, gravity, ceiling, laser turret, pursuer). See TutorialGreybox.md |
| 01 Docking Approach | 6 / 8 / 10 metre jumps and a 14 metre jump-and-dash transfer |
| 02 Service Spine | Alternating left/right wall runs and a transfer jump |
| 03 Gravity Foundry | Three sealed floor/ceiling flip tunnels separated by safe landing decks |
| 04 Overhead Transit | Three ceiling routes, raised landings and return ramps |
| 05 Security Crossfire | Laser yards with 2, 3 and 4 turrets, yards split by gaps, turret-guarded landings and island hops |
| 06 Maintenance Pursuit | Machinery aisles with 1 to 4 lunging contact-kill pursuers, escapes over gaps, wall runs and a dash gap |
| 07 Array Traversal | Exposed jumps, wall running, gravity flips, dash and ceiling traversal |
| 08 Reactor Relay | Crossfire, gravity flips, ceiling traversal and melee pursuit |
| 09 Last Departure | Final gauntlet: dash, wall runs, gravity flips, ceiling route, laser yards, guarded jumps and pursuit halls (four checkpoints) |

## Controls

WASD moves, mouse looks, Space jumps/wall-jumps, Shift dashes, C slides, Tab flips gravity between floor and ceiling (left/right wall gravity was removed; wall running covers walls), and Escape opens the watch. Holding forward builds into a sprint, following the teammate's controller. The teammate's player prefab currently disables stationary crouching; C is used for sliding while moving.

The watch normally pauses the world, timer and controls. The existing `Pause Gameplay While Watch Open` option on the Watch Prototype component retains the previously agreed behaviour: turning it off lets the world, timer, movement and looking continue while the watch is visible.

## Progress and retry

Training and sector 01 are available immediately. Completing a sector unlocks the next one and saves its best time locally. Continue opens the next unlocked sector. Finished sectors remain replayable.

Amber gates record checkpoints in order. Extraction is the final green threshold and only accepts the run after its checkpoints. Retry Checkpoint restores health, enemies, normal gravity and the saved position; elapsed run time and death count continue. Restart Sector starts a fresh attempt from the entrance. Falling or leaving the play area ends the attempt. The watch's End Run returns to the main menu.

Checkpoints are positional. Recording a specific wall-run or ceiling-walk action to unlock a tutorial gate remains separate from this system; abilities stay freely usable.

## Editing the maps

These are saved scenes containing ordinary objects and linked station prefabs. No gameplay script generates the level geometry. Move the objects directly in Unity.

- `Gameplay Geometry - Editable`: collision surfaces grouped by route segment.
- `Station Art - Editable`: matching groups of decorative models, lights and signs. Move both matching groups when relocating an entire segment.
- `Station Art Refinement`: linked deck plates, perimeter girders, pressure wall panels, exterior connections and gate signs added in the art review. These are normal saved objects; move the corresponding pieces when relocating a route segment. Shared model and material assets live under the existing Station folders.
- `Enemy Layout - Editable`: duplicate or move turret and pursuer prefab instances here. Combat creates fresh instances from this layout for each attempt.
- `CampaignLevel`: catalog entry, ordered portal references and playable bounds. Expand the bounds when expanding a map.
- `CampaignPortal`: checkpoint order, finish flag and respawn transform. Keep respawns clear of walls and above a solid floor.

Gravity rooms are sealed: side walls and end caps stop a flipped player leaving the route. Wall-run walls extend 10 m below the deck and carry a second blue strip underneath, and checkpoint gates reach below the deck, so the underside is a playable route as well.

Only the blue-marked surfaces use the Wall layer and support wall running. Other collision surfaces use Ground and support gravity traversal. Station decoration uses Ignore Raycast and has no collision. Do not add decorative colliders across jump gaps or firing lanes.

The existing tutorial geometry and manually positioned signs are retained. Its campaign gates are collected under `Tutorial Campaign Gates`.

The art pass retains all original ground/wall colliders and teaching-label positions. Orange identifies station structure and hazards, blue is reserved for wall-run surfaces, and green marks extraction. Enemy shells are replaceable children of their existing combat prefabs; the tower head follows `Aim Pivot`. Their visual children must remain non-static. Overlapping pursuer starts are moved sideways into the same aisle; the saved-scene audit checks enemy clearance as well as player clearance.

`Station Lighting and Detail` contains the next material/lighting pass: ceiling service cassettes and conduits, equipment instrument panels, perimeter lamps, local lights and baked reflection probes. Matte painted walls, polished metal edges and semi-gloss deck plates use separate editable Station materials. The reflections are saved under `Assets/Graphics/Textures/Station/Reflections`; moving major walls or lights requires rebaking the affected Reflection Probe components. Moving players and enemies are excluded from those captures.

The scene's `Station Color and Bloom` volume references `Assets/Settings/StationCinematicProfile.asset`. Adjust Bloom and Color Adjustments there to tune the finish. Gameplay cameras enable post processing. Long world-space instructions retain their authored positions and use editable LOD Groups to stop distant sentences from stacking across the view; gate headings remain visible farther away. All of this is saved content, with no runtime level generator.

## Replaceable presentation and audio

`Assets/Prefabs/Campaign/CampaignInterface.prefab` contains the editable menu, sector cards, settings, results, HUD, confirmation and loading screens. Runtime code only binds their behaviour. Backgrounds in `Assets/Graphics/Interface/Backgrounds` are camera captures of the actual levels.

The home page shows a live station under `MainMenu / Front End Presentation - Editable`. Its `FrontEnd Transit Station` prefab keeps the original front ring and adds `Rear Station - Fixed Modules`: two habitat modules, a utility plant, transfer couplings and a cooling array. These are saved, individually movable mesh objects with shared replaceable materials; the generator only runs in the Editor. Rotate only `Orbital Ring` with the existing motion component. The rear modules and docking structure remain fixed. Front-end meshes and materials live under their respective `Environment/Station/Landmarks/FrontEnd` folders. The two-line white/amber title and original menu actions are retained; home-page slogans and metadata are disabled.

`Assets/Settings/Campaign.asset` is the scene list, text and preview catalog. New sectors are added here and to Build Settings; their gameplay objects remain in their scene.

`Assets/Prefabs/Campaign/GameAudio.prefab` references the supplied music and effects. The music source persists between scenes and continues through pause menus. Footsteps follow movement on the current gravity surface and stop in the air or when stationary. A gravity change plays the supplied switch effect. Master, music, effects and look sensitivity are adjustable in Settings; the watch also retains its settings page.

## Build and verify

Use **Space Runner > Campaign > Build Windows Game**. The output is `Builds/SpaceRunner/SpaceRunner.exe`; distribute the entire folder, including its Data directory and DLLs.

**Create Missing Campaign Assets** is an editor authoring tool. It skips existing scenes and prefabs so it does not erase manual edits. Normal editing does not require running it. **Refresh Game Capture Backgrounds** updates the screenshots; **Audit Saved Campaign** checks scene references, checkpoint clearance, portal order, wall-run markings and turret firing lanes.

Automated checks are in `Assets/Tests`. Play Mode tests cover the original mechanics, tutorial traversal, all nine sectors' retry/completion flow, menu transitions and the new jump/dash/wall/ceiling routes. They exercise physics and triggers; a full human playthrough is still useful for pacing, navigation clarity and personal difficulty preferences.

## Redesign (longer sectors, lasers)

Sectors 01-09 were regenerated with roughly three times the original route length (885-1230 m each, three or four checkpoints). Layouts live in `CampaignAuthoring.BuildLayout` (`Assets/Editor/CampaignRedesign.cs`). They reuse the proven segments and add three new ones:

- **ISLAND HOPS**: narrow 9 m platforms offset left/right with 6-9 m gaps; there is no straight line through, so every hop is diagonal.
- **SECURITY GAP / LASER YARD**: a laser yard split by an 8 m gap, so the player commits to a jump while turrets charge.
- **GUARDED JUMP**: a 9 m jump whose landing deck is covered by turrets, with cover just past the landing.

`Space Runner > Campaign > Redesign Levels 01-09 (Regenerate + Art Passes)` rebuilds the nine scenes and re-runs the art pipeline (ArtReview, LightingPolish, sign visibility, VisualIdentity, audit). It **deletes manual edits in those scenes**; the previous scenes are copied to `Logs/CampaignRedesign/backup/` first. `CampaignTraversalTests.IslandHopsSecurityGapsAndGuardedJumpsCanBeCrossed` jumps every new deck pair with the real controller.

### Combination segments

These chain two mechanics without a resting deck in between:

- **WALL CHAIN**: run the first wall over a pit, wall-jump while holding toward the far wall, run the second wall, drop to the exit. The pit is 54 m; one wall run cannot cover it.
- **SLIDE GATE**: a full-width bulkhead with 2.2 m clearance (standing height is 3 m), followed 17 m later by an 8 m gap. Slide (C while running) under it, then jump.
- **WATCHED WALL RUN**: a wall run with a laser turret at the far end. A straight run is easy to predict; jump off the wall or drop behind the cover to break the lock.
- **SPRINT JUMP**: a 16 m gap after a 44 m runway. Walking speed carries about 14 m, so you must hold W until sprinting (or dash).
- Pursuit halls lead straight into a ceiling route, slide gate or sprint jump, so the exit is the escape.

`CampaignTraversalTests.WallChainSlideGateAndSprintJumpCanBeCleared` plays each one with the real controller.

### Threat feedback

- Turrets play a rising charge hum while tracking, a triple beep on lock and a crack on fire (3D positional). Pursuers growl during the lunge wind-up. The clips are generated procedurally by `CombatAudio`; assign Charge/Lock/Fire clips on `TriggerTower.prefab` or Wind Up Clip on `MeleeEnemy.prefab` to replace them.
- `ThreatIndicatorHud` (created by CombatSystem) draws chevrons on a ring around the crosshair pointing at charging (orange, growing) and locked (red, blinking) turrets and winding-up pursuers, including ones behind the player. A hit adds a red marker toward its source, a red edge flash and a hit sound.

### Lighting and interface fixes

- `Space Runner > Art > Tune Station Lighting` sets the space lighting on all ten scenes: a warm key light (2.15), a faint cool rim light from the opposite side (0.18, no shadows; it also reaches interiors, so it stays weak) and a lower flat ambient (0.30/0.32/0.37). The redesign tool runs it after the art passes.
- The art review pass no longer re-darkens already-styled buttons; `Restore Primary Button Colours` puts the amber primary buttons (START RUN, ENTER SECTOR, NEXT) back on a white image so their dark labels are readable.
- Generated sectors no longer place a free-standing title sign at the start; the wall-mounted sector title from the art refinement remains.
