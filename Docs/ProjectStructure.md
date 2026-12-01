# Project structure

Resources use the existing team categories. Gameplay modules are grouped below Scripts; prefabs and art have their own shared locations.

```text
Assets/
  Scripts/
    Core/                  Pause, timer, health and projectile lifetime state
    Input/                 Teammate input manager and generated input actions
    Player/                Teammate movement, dash, wall run and gravity
    Watch/                 Watch presentation and interaction
      Input/               Esc menu input
    Combat/                Health, tower, projectile, melee and encounter setup
    Session/               Run lifecycle, pause ownership and saved settings
    Campaign/              Sector catalog, progression, checkpoints and game menus
    Audio/                 Persistent music and player movement/gravity effects
    Integration/           Adapters connecting the session to teammate controls
    UI/                    Watch menu, settings, main menu and health HUD
      Gravity/             Teammate gravity selector
    Demo/                  Scene references and example composition
  Prefabs/
    Player.prefab          Teammate's original player asset
    Watch/                 Watch system, rig and placeholder arm
    UI/                    Watch menu, screen UI, gravity menu and health HUD
    Combat/                Combat system, tower, melee and projectile
    Campaign/              Editable campaign interface and audio prefab
  Audio/
    Music/                 Supplied background track
    SFX/                   Supplied gravity and movement sounds
  Graphics/
    Materials/             Shared materials and existing shader graph
    Sprites/               Replaceable UI images
    ParticleEffects/       Teammate speed particles
    Interface/Backgrounds/ Actual level captures used by the menus
  _Scenes/
    Campaign/              MainMenu and nine formal sector scenes
    TutorialGreybox.unity  Existing tutorial with added campaign checkpoints/exit
    PrototypeScene.unity   Teammate's original prototype, retained after latest merge
    WatchPrototype.unity   Editable octagonal watch + combat example
    SampleScene.unity      Existing template scene, also used by test teardown
  Editor/                  Prefab authoring and Windows build tools
  Tests/
    EditMode/              Pure state tests
    PlayMode/              Watch and combat integration tests
Docs/                      Team handoff and setup instructions
Builds/SpaceRunner/        Complete Windows game; ignored by Git
```

## Teammate's original prototype

The campaign work fetched and merged `origin/nandy` at `9cbff9b`. The teammate's `Assets/_Scenes/PrototypeScene.unity`, skybox collection, player prefab, dash HUD and four-direction gravity selector are present in this working branch. The original prototype was not deleted or moved into WatchPrototype.

WatchPrototype remains an additional editable example that reuses the teammate's player. The complete game starts from `Campaign/MainMenu.unity`; the original prototype and WatchPrototype remain available as separate test scenes.

## Assembly and reference preservation

Existing assets were moved with their `.meta` files, preserving script, prefab, material, sprite and scene GUIDs. Existing C# namespaces and assembly names remain the same.

- `Scripts/SpaceRunner.Runtime.asmdef` owns the new Unity gameplay and UI modules.
- `Scripts/Player/SpaceRunner.Player.asmdef` owns the teammate's player code. Assembly references in `Scripts/Input` and `Scripts/UI/Gravity` keep those existing scripts in the same player assembly.
- `Scripts/Core/SpaceRunner.Core.asmdef` keeps state logic independent of Unity.
- Editor and test assemblies have their own folders.

The movement implementation is retained. Campaign integration adds focused fixes for gravity-wheel/watch pause ownership, scaled-capsule dash sweeps and reset state. The existing pause/reset/binding hooks remain documented in [NandyIntegration.md](NandyIntegration.md).

Use [Campaign.md](Campaign.md) for the complete game, current controls, map editing, audio, progression and build instructions.

Use [WatchPrototype.md](WatchPrototype.md) for watch/animation setup and [CombatPrototype.md](CombatPrototype.md) for health/enemy setup. Prefab creation tools and the build command use these paths; they do not recreate the previous top-level feature folder.

## Reorganization validation

All 91 existing asset-file GUIDs were preserved. Existing scripts retain their assembly membership. Unity 6000.6.8f1 passed all 15 EditMode and 13 PlayMode tests after the move. Both prefab authoring commands resolved the new paths without changing existing prefab contents; all prefab and build-scene script references resolved. The Windows prototype was rebuilt successfully from the new structure.

The prototype now contains saved level geometry, a scene player and a visible enemy layout. See [SceneEditing.md](SceneEditing.md) to change their placement.
