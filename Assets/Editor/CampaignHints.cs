using System.Collections.Generic;
using SpaceRunner.Campaign;
using UnityEngine;

namespace SpaceRunner.Editor
{
    // Instruction signs become hint placards: each kind is shown once per sector, the first
    // time the player reaches it. Short station signage (checkpoint, extraction) stays in the world.
    public static partial class CampaignAuthoring
    {
        sealed class Hint
        {
            public string key, title, body; public bool hold, danger;
            public Hint(string key, bool hold, string title, string body, bool danger = false) { this.key = key; this.hold = hold; this.title = title; this.body = body; this.danger = danger; }
        }

        static readonly Dictionary<string, Hint> SignHints = new()
        {
            ["SPACE  JUMP  /  KEEP MOVING"] = new("Space", false, "Jump the gap", "Keep running and jump at the caution edge."),
            ["SPACE + SHIFT  /  JUMP THEN DASH"] = new("Shift", false, "Jump, then dash", "Jump at the edge, then press Shift in the air to cross the long gap."),
            ["BLUE WALL  /  RUN + JUMP ALONG IT"] = new("Space", false, "Wall run", "Jump beside the blue strip and hold W to run along the wall."),
            ["HOLD TAB  /  TRANSFER TO THE LEFT WALL"] = new("Tab", true, "Walk the wall", "Hold Tab and choose the left wall. Switch back to the floor before the landing."),
            ["HOLD TAB  /  TRANSFER TO THE RIGHT WALL"] = new("Tab", true, "Walk the wall", "Hold Tab and choose the right wall. Switch back to the floor before the landing."),
            ["LANDING AHEAD  /  RETURN TO FLOOR"] = null,
            ["TAB  UP  /  WALK THE CEILING"] = new("Tab", false, "Walk the ceiling", "Press Tab to flip onto the ceiling over the gap. Press Tab again to drop onto the raised deck."),
            ["TAB  FLIP  /  FLOOR AND CEILING"] = new("Tab", false, "Flip gravity", "Press Tab to fall onto the ceiling and again to come back down. Each side has gaps the other does not."),
            ["DROP TO THE UPPER DECK"] = null,
            ["LASERS LOCK ON  /  CHANGE DIRECTION OR TAKE COVER"] = new("Laser", false, "Turrets lock on, then fire", "A thin beam means it's charging. When it blinks, change direction or get behind cover.", true),
            ["PURSUERS LUNGE  /  SPRINT AND JUMP THE GAPS"] = new("W", true, "Pursuers lunge", "A red glow means a lunge is coming. Keep sprinting and jump the gaps; they can't follow.", true),
            ["NARROW PLATFORMS  /  JUMP ON THE DIAGONAL"] = new("Space", false, "Narrow platforms", "The platforms are offset. Aim each jump at the next one, not straight ahead."),
            ["JUMP UNDER FIRE  /  BREAK THE LOCK MID-AIR"] = new("Laser", false, "Jump under fire", "The yard is split by a gap. Jumping changes your path and breaks a lock.", true),
            ["TURRETS COVER THE LANDING  /  LAND BEHIND COVER"] = new("Laser", false, "Guarded landing", "Turrets watch the far deck. Land and get straight behind the cover.", true),
            ["WALL RUN  /  JUMP TO THE OTHER WALL  /  HOLD TOWARD IT"] = new("Space", false, "Wall to wall", "Run the first wall, jump off it and hold toward the far wall to catch it."),
            ["C  SLIDE UNDER  /  THEN JUMP"] = new("C", false, "Slide, then jump", "Press C while running to slide under the bulkhead, then jump the gap."),
            ["TURRET WATCHES THE WALL  /  JUMP OFF TO BREAK THE LOCK"] = new("Laser", false, "Watched wall", "A turret covers this wall. A straight run is easy to hit; jump off it to break the lock.", true),
            ["16 M GAP  /  HOLD W TO SPRINT, JUMP AT THE EDGE"] = new("W", true, "Sprint jump", "Hold W until you hit full speed, then jump at the edge. Walking pace won't clear 16 m."),
        };

        static readonly HashSet<string> hintsUsed = new();
        static int hintCount, hintLevel;

        static void BeginHints(int index) { hintsUsed.Clear(); hintCount = 0; hintLevel = index; }

        // Returns true when the sign text was handled as a hint (or deliberately dropped).
        static bool TryHint(string text, Vector3 position)
        {
            if (!SignHints.TryGetValue(text, out var hint)) return false;
            if (hint == null || hintLevel == 0) return true;            // training uses lesson placards instead
            if (!hintsUsed.Add(hint.title)) return true;                 // once per sector
            Zone("Hint - " + hint.title, position.z, hint.key, hint.hold, hint.title, hint.body,
                $"S{hintLevel:00}-{++hintCount:00}", hint.danger, 7);
            return true;
        }

        static HintZone Zone(string name, float atZ, string key, bool hold, string title, string body, string code, bool danger, float seconds)
        {
            var go = new GameObject(name);
            go.transform.SetParent(segmentGeometry != null ? segmentGeometry : geometry, false);
            go.transform.position = new Vector3(0, 6, atZ);
            // Spans the deck top and its underside, so either route gets the hint.
            var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(34, 26, 6); box.center = new Vector3(0, -4, 0);
            var zone = go.AddComponent<HintZone>();
            zone.key = key; zone.hold = hold; zone.title = title; zone.body = body; zone.code = code; zone.danger = danger; zone.seconds = seconds;
            return zone;
        }
    }
}
