using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRunner.Editor
{
    // Longer campaign layouts (roughly 2.5x the original routes) and the laser security pass.
    // The layout functions reuse the proven traversal segments; distances stay inside what the
    // controller and traversal tests can clear (jumps <= 10 m, one dash gap, single-wall runs).
    public static partial class CampaignAuthoring
    {
        const float TowerRange = 38f;
        const string LaserMaterialPath = "Assets/Graphics/Materials/Combat/Security Laser.mat";

        static void BuildLayout(int index)
        {
            switch (index)
            {
                // 00: training. One lesson per control, each with a header sign, in order of complexity.
                case 0:
                    Lesson("01", "Move and look", "WASD", false, "Steer around the machinery with WASD and look with the mouse. Esc opens the watch to pause."); Slalom();
                    Lesson("02", "Jump", "Space", false, "Keep running and jump at the caution edge."); Jump(4, 0); Jump(6, 2);
                    Lesson("03", "Sprint", "W", true, "Hold W until you hit full speed, then jump at the edge. Walking pace won't clear the 16 m gap."); SprintJump();
                    Rest();
                    Lesson("04", "Dash", "Shift", false, "Jump at the edge, then press Shift in the air to cross the long gap."); DashGap();
                    Lesson("05", "Slide", "C", false, "Press C while running to slide under the low bulkhead, then jump the gap."); SlideGate();
                    Rest();
                    Lesson("06", "Wall run", "Space", false, "Jump beside the blue strip and hold W to run along the wall."); WallRun(-1);
                    Lesson("07", "Wall jump", "Space", false, "Press Space on the wall and hold toward the far wall to catch it."); WallChain(1);
                    Rest();
                    Lesson("08", "Gravity", "Tab", false, "Press Tab to fall onto the ceiling, and again to come back down. The floor and ceiling have different gaps."); FlipGauntlet();
                    Lesson("09", "Ceiling", "Tab", false, "Press Tab to walk the ceiling over the gap, then press Tab again to drop onto the raised deck."); Ceiling();
                    Rest();
                    Lesson("10", "Laser turret", "Laser", false, "A thin beam means it's charging. When it blinks, change direction or get behind cover.", true); Crossfire(1);
                    Lesson("11", "Pursuer", "W", true, "A red glow means a lunge is coming. Sprint away and jump the gap.", true); Pursuit(1); Jump(8, 0);
                    break;
                // 01: movement fundamentals, then the sprint jump and the first slide gate.
                case 1: Jump(6,-3); Jump(8,3); Rest(); Islands(4); DashGap(); Rest(); SprintJump(); SlideGate(); Islands(5); Rest(); DashGap(); Jump(10,3); break;
                // 02: single wall runs, then wall chains (jump between walls) and slide gates.
                case 2: WallRun(-1); Jump(8,3); WallRun(1); Rest(); WallChain(1); SlideGate(); WallRun(-1); Rest(); WallChain(-1); SprintJump(); Rest(); WallRun(1); WallChain(1); break;
                // 03: gravity walls in sequence, with platforming and a wall chain between.
                case 3: FlipGauntlet(); Jump(8,0); FlipGauntlet(); Rest(); FlipGauntlet(); SlideGate(); FlipGauntlet(); Rest(); Islands(4); FlipGauntlet(); DashGap(); FlipGauntlet(); Rest(); WallChain(1); SprintJump(); break;
                // 04: ceiling routes chained with wall gravity and a wall chain.
                case 4: Ceiling(); Rest(); Ceiling(); SlideGate(); Jump(8,3); Rest(); Ceiling(); FlipGauntlet(); WallChain(-1); Rest(); Ceiling(); SprintJump(); break;
                // 05: laser yards, gap yards, guarded landings and a turret-watched wall run.
                case 5: Crossfire(2); Jump(8,-3); Rest(); Crossfire(3); SecurityGap(2); Rest(); GuardedJump(2); WatchedWallRun(1); Crossfire(4); Rest(); SecurityGap(3); SlideGate(); Crossfire(4); break;
                // 06: pursuit halls whose exits are escapes: ceiling, slide gate into a wall chain, sprint jump.
                case 6: Pursuit(1); WallRun(-1); Rest(); Pursuit(2); Ceiling(); Rest(); Pursuit(3); SlideGate(); WallChain(1); Rest(); Pursuit(4); SprintJump(); Jump(9,0); break;
                // 07: exposed traversal with guarded transfers and chains.
                case 7: Jump(10,-4); WallChain(1); Islands(4); Rest(); FlipGauntlet(); DashGap(); GuardedJump(1); Rest(); Ceiling(); WatchedWallRun(-1); Rest(); SecurityGap(2); SprintJump(); Jump(10,3); break;
                // 08: combat and traversal interleaved.
                case 8: Crossfire(3); FlipGauntlet(); Rest(); Pursuit(2); Ceiling(); Rest(); SecurityGap(3); WatchedWallRun(-1); GuardedJump(2); Rest(); Pursuit(3); SlideGate(); Islands(3); Crossfire(4); break;
                // 09: final gauntlet.
                case 9: DashGap(); WallChain(-1); Rest(); FlipGauntlet(); Ceiling(); Rest(); Crossfire(4); Pursuit(3); SlideGate(); Rest(); Islands(4); SecurityGap(3); WatchedWallRun(1); Rest(); WallChain(1); Pursuit(4); Ceiling(); SprintJump(); Jump(10,0); break;
            }
        }

        // Diagonal hops between narrow offset platforms: there is no straight line through.
        static void Islands(int count)
        {
            float start=z; Section("ISLAND HOPS");
            Deck(0,z,z+16,24); z+=16;
            for(int i=0;i<count;i++)
            {
                float gap=6+(i%3)*1.5f; float x=i%2==0?-5:5;
                Deck(x,z+gap,z+gap+12,9); z+=gap+12;
            }
            Deck(0,z+8,z+28,24); z+=28;
            Sign("NARROW PLATFORMS  /  JUMP ON THE DIAGONAL",new Vector3(-9,3,start+8));
            Exterior(start+20);
        }

        // A laser yard split by a gap: the player must commit to a jump while turrets charge.
        static void SecurityGap(int count)
        {
            Section("SECURITY GAP / LASER YARD"); float start=z;
            Deck(0,z,z+34,32); Deck(0,z+42,z+80,32);
            float[] along={18,56,70,28};
            for(int i=0;i<count;i++)
            {
                int side=i%2==0?1:-1; float at=z+along[i%along.Length];
                Tower(new Vector3(side*12,0,at));
                Cover(new Vector3(-side*5,0,at-7));
            }
            Edge(z+33.5f,0,30); Edge(z+42.4f,0,30);
            Sign("JUMP UNDER FIRE  /  BREAK THE LOCK MID-AIR",new Vector3(-12,3,z+8));
            z+=80; Exterior(start+40);
        }

        // A normal jump whose landing deck is watched by turrets.
        static void GuardedJump(int count)
        {
            float start=z; Section("GUARDED JUMP");
            const float gap=9; float offset=count%2==0?3:-3;
            Deck(0,z,z+18,24); Deck(offset,z+18+gap,z+50+gap,22);
            float landing=z+18+gap;
            Cover(new Vector3(offset,0,landing+9));
            for(int i=0;i<count;i++) Tower(new Vector3(offset+(i%2==0?8:-8),0,landing+26));
            Edge(start+17.5f,0,20); Edge(landing+.4f,0,20);
            Sign("TURRETS COVER THE LANDING  /  LAND BEHIND COVER",new Vector3(-9,3,start+8));
            z+=50+gap; Exterior(start+25);
        }

        // ---- Training helpers ----

        // Training lesson: a hint placard the first time the player reaches this point.
        static void Lesson(string number, string title, string key, bool hold, string sentence, bool danger = false)
        {
            Zone("Lesson " + number + " - " + title, z + 2, key, hold, title, sentence, "TRN-" + number, danger, 9);
        }

        // Steering warm-up: offset machinery blocks to walk around.
        static void Slalom()
        {
            Section("MOVE / STEER AROUND THE MACHINERY"); float start = z;
            Deck(0, z, z + 48, 26); Interior(0, z, z + 48, 26);
            for (int i = 0; i < 4; i++) Cover(new Vector3(i % 2 == 0 ? -4.5f : 4.5f, 0, z + 10 + i * 10));
            z += 48; Exterior(start + 24);
        }

        // ---- Combination segments: mechanics chained without a resting deck in between ----

        // Wall run on the left, wall jump across the pit, wall run on the right, drop to the exit.
        static void WallChain(int firstSide)
        {
            Section("WALL CHAIN / JUMP BETWEEN WALLS"); float start=z;
            Deck(0,z,z+16,10); Deck(0,z+70,z+90,12);
            Chain(firstSide,z+10,z+42); Chain(-firstSide,z+38,z+72);
            Sign("WALL RUN  /  JUMP TO THE OTHER WALL  /  HOLD TOWARD IT",new Vector3(0,4,start+4));
            z+=90; Exterior(start+45);
        }
        static void Chain(int side,float from,float to)
        {
            float length=to-from,center=(from+to)/2;
            // Chain walls are taller: the wall-to-wall jump peaks near 12 m.
            Box("Wall-run Surface",new Vector3(side*5.5f,7,center),new Vector3(1,14,length),hull,7);
            Box("Wall-run Surface (Underside)",new Vector3(side*5.5f,-5.5f,center),new Vector3(1,9,length),hull,7);
            Box("Blue Wall-run Identification",new Vector3(side*4.97f,2.6f,center),new Vector3(.025f,.18f,length-1),blue,2,false);
            Box("Blue Wall-run Identification (Underside)",new Vector3(side*4.97f,-3.6f,center),new Vector3(.025f,.18f,length-1),blue,2,false);
            for(float at=from+5;at<to-2;at+=10)
                Kit("Flush Hull Perimeter 8x12m",new Vector3(side*4.95f,3,at),Quaternion.Euler(0,-side*90,0),new Vector3(1.2f,.82f,1));
        }

        // A low bulkhead that has to be slid under, straight into a jump.
        static void SlideGate()
        {
            Section("SLIDE GATE / SLIDE THEN JUMP"); float start=z;
            Deck(0,z,z+44,20); Deck(0,z+52,z+72,22);
            Box("Low Bulkhead - 2.2 m Clearance",new Vector3(0,7.1f,z+26),new Vector3(20,9.8f,2),hull,6);
            Box("Low Bulkhead Hazard Edge",new Vector3(0,2.15f,z+24.98f),new Vector3(19.6f,.12f,.03f),accent,2,false);
            foreach(int side in new[]{-1,1})Box("Gate Side Wall",new Vector3(side*10.5f,6,z+26),new Vector3(1,12,6),hull,6);
            Edge(z+43.5f,0,18); Edge(z+52.4f,0,20);
            Sign("C  SLIDE UNDER  /  THEN JUMP",new Vector3(0,4,start+6));
            z+=72; Exterior(start+36);
        }

        // A wall run with a turret at the far end: a straight run is easy to predict, so wall jump
        // off and back on, or drop behind the deck edge to break the lock.
        static void WatchedWallRun(int side)
        {
            float start=z; Section("WATCHED WALL RUN / TURRET COVERS THE WALL");
            Deck(0,z,z+20,26); Deck(0,z+40,z+60,26);
            Box("Wall-run Surface",new Vector3(side*12.8f,5,z+30),new Vector3(1,10,30),hull,7);
            Box("Wall-run Surface (Underside)",new Vector3(side*12.8f,-5.5f,z+30),new Vector3(1,9,30),hull,7);
            Box("Blue Wall-run Identification",new Vector3(side*12.27f,2.6f,z+30),new Vector3(.025f,.18f,29),blue,2,false);
            Box("Blue Wall-run Identification (Underside)",new Vector3(side*12.27f,-3.6f,z+30),new Vector3(.025f,.18f,29),blue,2,false);
            for(int i=0;i<3;i++) Kit("Flush Hull Perimeter 8x12m",new Vector3(side*12.25f,5,z+20+i*10),Quaternion.Euler(0,-side*90,0),new Vector3(1.2f,.82f,1));
            Tower(new Vector3(-side*9,0,z+56));
            Cover(new Vector3(side*4,0,z+47));
            Sign("TURRET WATCHES THE WALL  /  JUMP OFF TO BREAK THE LOCK",new Vector3(side*7,3,z+10));
            z+=60; Exterior(start+30);
        }

        // Floor/ceiling flip tunnel: pit (walk the ceiling), hanging bulkhead (back to the floor),
        // pit again (back up), then drop onto the exit. Sealed on all sides so nobody escapes.
        static void FlipGauntlet()
        {
            Section("GRAVITY FLIP / FLOOR AND CEILING"); float start=z;
            Deck(0,z,z+20,20); Deck(0,z+48,z+80,20); Deck(0,z+100,z+124,20);
            Box("Flip Ceiling",new Vector3(0,12.5f,z+62),new Vector3(20,1,124),hull,6);
            Box("Left Tunnel Wall",new Vector3(-10.5f,5.5f,z+62),new Vector3(1,17,124),hull,6);
            Box("Right Tunnel Wall",new Vector3(10.5f,5.5f,z+62),new Vector3(1,17,124),hull,6);
            Box("Ceiling Bulkhead - Return To Floor",new Vector3(0,9,z+61.5f),new Vector3(20,6,3),hull,6);
            Box("Tunnel Entry Cap",new Vector3(0,9.5f,z),new Vector3(20,5,1),hull,6);
            Box("Tunnel Exit Cap",new Vector3(0,9.5f,z+124),new Vector3(20,5,1),hull,6);
            Box("Bulkhead Hazard Edge",new Vector3(0,6.05f,z+59.98f),new Vector3(19.6f,.12f,.03f),accent,2,false);
            for(int i=0;i<11;i++) Kit("Flush Ceiling Rib 8m",new Vector3(0,11.98f,z+6+i*11),Quaternion.LookRotation(Vector3.down,Vector3.forward),new Vector3(2.4f,1,1));
            Light(new Vector3(0,6,z+30)); Light(new Vector3(0,6,z+88));
            Edge(z+19.5f,0,18); Edge(z+48.4f,0,18); Edge(z+79.5f,0,18); Edge(z+100.4f,0,18);
            Sign("TAB  FLIP  /  FLOOR AND CEILING",new Vector3(0,3,start+6));
            z+=124; Exterior(start+60);
        }

        // A 16 m gap: only a full sprint (hold W on the long runway) clears it; a dash also works.
        static void SprintJump()
        {
            float start=z; Section("SPRINT JUMP / FULL SPEED ONLY");
            Deck(0,z,z+44,22); Deck(0,z+60,z+84,22);
            Edge(z+43.5f,0,20); Edge(z+60.4f,0,20);
            Sign("16 M GAP  /  HOLD W TO SPRINT, JUMP AT THE EDGE",new Vector3(-9,3,start+8));
            z+=84; Exterior(start+40);
        }

        static string ScenePathFor(int index) => index == 0 ? "Assets/_Scenes/TutorialGreybox.unity" : SceneFolder + "/" + Names[index] + ".unity";

        static readonly string[] RedesignDescriptions = {
            "Training run: every control is introduced once, in order. Move, jump, sprint, dash, slide, wall run, wall jump, gravity, ceilings, lasers and pursuers.",
            "Cross the exposed docking platforms. Build momentum, hop the offset islands diagonally and dash the long transfers.",
            "Chain wall runs on both sides of the service spine. Blue strips identify wall-run surfaces.",
            "Flip gravity between floor and ceiling to cross the foundry. Each side has gaps the other does not.",
            "The floor route is broken. Walk the ceilings and flip back down onto the raised decks.",
            "Laser turrets track you, lock on and fire. Change direction during the lock or break line of sight behind cover.",
            "Maintenance units wake when you get close, chase hard and lunge. Sprint, jump the gaps and use the walls to escape.",
            "An exposed relay array: offset hops, wall runs, gravity flips and turret-guarded landings.",
            "Cross the reactor through laser yards, gravity flips and pursuit halls.",
            "The final gauntlet combines every movement tool with crossfire and pursuit. Reach the departure gate."
        };

        static void SetupLaserTower()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LaserMaterialPath));
            var material = AssetDatabase.LoadAssetAtPath<Material>(LaserMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Security Laser" };
                AssetDatabase.CreateAsset(material, LaserMaterialPath);
            }
            // Additive and HDR so the beam blooms; vertex colour carries the phase tint.
            material.SetColor("_BaseColor", new Color(5f, 0.55f, 0.35f, 1f));
            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 2);
            material.SetFloat("_SrcBlend", (float)BlendMode.One); material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            const string towerPath = "Assets/Prefabs/Combat/TriggerTower.prefab";
            var root = PrefabUtility.LoadPrefabContents(towerPath);
            var data = new SerializedObject(root.GetComponent<TriggerTower>());
            data.FindProperty("beamMaterial").objectReferenceValue = material;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, towerPath); PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
        }

        // Fast iteration: rebuild one sector's layout without the art passes (for traversal tests).
        public static void PreviewLayoutLevel02()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string path = SceneFolder + "/" + Names[2] + ".unity";
            Directory.CreateDirectory("Logs/CampaignRedesign/preview-backup");
            if (File.Exists(path)) { File.Copy(path, "Logs/CampaignRedesign/preview-backup/" + Names[2] + ".unity", true); AssetDatabase.DeleteAsset(path); }
            CreateMissing();
        }

        [MenuItem("Space Runner/Campaign/Redesign Levels 01-09 (Regenerate + Art Passes)")]
        public static void RedesignCampaign()
        {
            string backup = "Logs/CampaignRedesign/backup-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + "/";
            Directory.CreateDirectory(backup);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLaserTower();
            for (int i = 0; i < Names.Length; i++)
            {
                string path = ScenePathFor(i);
                if (!File.Exists(path)) continue;
                File.Copy(path, backup + Names[i] + ".unity", true);
                AssetDatabase.DeleteAsset(path);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
            for (int i = 0; i < catalog.stages.Length && i < RedesignDescriptions.Length; i++)
                catalog.stages[i].description = RedesignDescriptions[i];
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            CreateMissing();
            StationArtReview.Apply();
            StationArtReview.FinishReview();
            StationLightingPolish.ApplyAll();
            StationLightingPolish.FinalizeSignVisibility();
            FinishRedesign();
        }

        // Second half of the pipeline (decoration, lighting, interface, previews, audit, summary).
        // Re-runnable on its own once the first half has regenerated the scenes.
        public static void FinishRedesign()
        {
            StationVisualIdentity.ApplyAll();
            StationVisualIdentity.FinishVisualReview();
            TuneStationLighting();
            PlacardInterface.BuildAll();
            CapturePreviews();
            Audit();
            var lengths = Enumerable.Range(0, Names.Length).Select(i =>
            {
                string n = Names[i];
                EditorSceneManager.OpenScene(ScenePathFor(i));
                var level = Object.FindAnyObjectByType<CampaignLevel>();
                var stage = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath).stages[i];
                stage.routeLength = level.portals.Last().transform.position.z;
                stage.checkpoints = level.portals.Length - 1;
                stage.turrets = Object.FindObjectsByType<TriggerTower>().Length;
                stage.pursuers = Object.FindObjectsByType<MeleeEnemy>().Length;
                return $"{n}: route {stage.routeLength:0} m, {stage.checkpoints} checkpoints, {stage.turrets} lasers, {stage.pursuers} pursuers, " +
                       $"{Object.FindObjectsByType<HintZone>().Length} hint zones";
            }).ToArray();
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath)); AssetDatabase.SaveAssets();
            File.WriteAllLines("Logs/CampaignRedesign/layout-summary.txt", lengths);
            EditorSceneManager.OpenScene(SceneFolder + "/MainMenu.unity");
            Debug.Log("CAMPAIGN_REDESIGN_COMPLETE\n" + string.Join("\n", lengths));
        }
    }
}
