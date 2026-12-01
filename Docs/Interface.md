# Interface: station placards

All menus and in-run prompts are styled as the station's own printed placards: light ceramic panels with graphite type, a caution-yellow tile for the main action or the key to press, and signal red only for danger. Labels are plain sentence-case words; there are no eyebrow labels, slash-joined meta strings or arrows on every row.

| Token | Value | Use |
| --- | --- | --- |
| Ceramic | `#D8DDDF` | Placard face |
| Graphite | `#161C21` | Type on placards, dark panels |
| Caution | `#F2C230` | Primary action, key tile, current sector, selection edge |
| Signal | `#C8392B` | Danger hints, "Signal lost" |
| Wall-run blue | `#2D8FA8` | Only means "you can wall-run here" |
| Extraction green | `#3FA86B` | Sector complete |

Type: Rajdhani Bold for titles, keys and numbers; Barlow Medium for sentences; Station Barlow Tabular for times.

## Where it lives

- `Space Runner > Interface > Build Station Placard Interface` (`Assets/Editor/PlacardInterface*.cs`) rebuilds `Assets/Prefabs/Campaign/CampaignInterface.prefab` from scratch (same GUID, same `CampaignUI` fields) and restyles `HealthHUD.prefab` and `WatchMenu.prefab` in place. Generated sprites (stripes, keycap, dot, ring) are in `Assets/Graphics/Interface/Placard/`.
- `Capture Placard Pages` renders every page with sample data to `Logs/UIPreview/built-*.png`.
- Prefabs carrying `PlacardStyled` are skipped by the older typography, art-review and front-end layout passes, so re-running those passes cannot restyle them.

## Pages

- Home: title placard, a "Continue" row that names the sector you will enter (code, name, best time), then Training, Sectors, Settings and controls, Quit game. Rows show a caution edge on hover or keyboard selection.
- Sectors: a transit route board. Cleared sectors are filled stops with their best time, the current sector is yellow, locked sectors are hollow. The placard shows the preview, brief and four facts (route length, checkpoints, turrets or pursuers, your best), which the redesign tool writes into `Campaign.asset`.
- Settings and controls: sliders show their value; controls are keycaps; a colour legend explains wall-run strips and gates.
- Results: "Signal lost" / "Sector complete" / "Station cleared", the cause of death (`HealthComponent.LastCause`: turret fire, a pursuer, or falling off the route), run time, deaths and checkpoints, with one yellow primary action.
- HUD: sector code and name, run time, keycap hints, health number and bar, a caution-yellow dash ring, and a small "Checkpoint saved" placard.
- Watch: ceramic dial, graphite bezel, placard buttons, a yellow "Paused" tag.

## Hint placards

Instruction text is no longer placed in the world. Level authoring creates `HintZone` trigger volumes; the first time the player enters one, `HintPlacard` drops in from the top with a key tile (yellow, or red for danger), a title, one sentence and a placard code, then lifts away after 7 seconds (9 for training lessons). In sectors each hint kind appears once; the training sector has one lesson hint per control instead. Every hint is shown once per player, ever: `HintMemory` records seen titles in PlayerPrefs (`SpaceRunner.Hints.Seen`), and Settings > "Show all tips again" clears it. Hint zones are 26 m tall and reach below the deck, so the underside route triggers them too. Hint text lives in `Assets/Editor/CampaignHints.cs` and the lesson list in `CampaignRedesign.cs`.
