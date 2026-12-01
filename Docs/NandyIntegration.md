# Integration with the nandy gameplay branch

Initial integration base: `8943e7e25cde5b238273624c528cdc7775db47a8` (2026-11-09). The campaign update fetched and fully merged `origin/nandy` at `9cbff9b` on 2026-11-28.

The current branch includes the teammate's original PrototypeScene, skybox collection, player prefab, input asset, dash HUD and four-direction gravity selector. The campaign uses those player and enemy systems rather than replacing them.

The following small hooks were added to the imported gameplay code:

- **InputManager**: opt-in gameplay-input and gravity-selection gates, external cursor ownership, and a one-frame look suppression around cursor changes. Defaults preserve standalone behaviour.
- **FirstPersonController**: respects those opt-in gates and adds `ResetForRun` so restarting a run clears motion / camera / slide state.
- **GravityManager**: accepts a player binding for the optional selector prefab. Its gravity-direction calculation is unchanged.
- **SpaceRunner.Player.asmdef**: places those scripts in a named assembly so the independent watch runtime can reference them. Existing MonoScript GUIDs are preserved.

The campaign update additionally fixes three integration cases: `FirstPersonController.ResetForRun` restores standing movement speed; `DashAbility` sweeps the actual scaled capsule and clears cooldown when reset; and `GravityChangerUI` offers an optional time-scale callback so GameSession can coordinate slow motion with the watch's pause. Standalone gravity UI retains its own time-scale fallback. `NandyPlayerBridge.SetRespawnPose` provides checkpoint positioning without adding campaign dependencies to the player assembly.

WallRunAbility, PlayerState, IAbility, PlayerSpeedVFX, GravityManager, the generated input wrapper and the input asset retain the merged teammate implementation. InputManager still owns locomotion input. Shift is dash, sustained W activates sprint, C slides, Tab opens gravity selection, and the watch's menu-only reader listens for Esc. The teammate's player prefab currently disables stationary crouching.

The existing input asset contains an unused **Time** action bound to R. No gameplay script in this inspected revision consumes it. The watch uses Esc; R remains available for a future time ability. If the future time ability is implemented, coordinate its binding with WatchSystem's configurable Watch Binding rather than sharing the Esc watch binding.

For merging back into nandy later, retain the original script and prefab GUIDs and reconcile the three hook-bearing scripts against any newer teammate changes. Do not add the old demo FirstPersonMotor; the watch demo now uses the existing FirstPersonController and Player prefab.

Read `WatchPrototype.md` for artist, animator and level integration steps.

After the folder reorganization, `SpaceRunner.Player.asmdef` lives in `Assets/Scripts/Player`. Assembly reference files keep `Assets/Scripts/Input` and `Assets/Scripts/UI/Gravity` in that same assembly. The gravity UI script moved into the latter folder with its original metadata. See `ProjectStructure.md` for all current locations and the status of the teammate's original PrototypeScene.
