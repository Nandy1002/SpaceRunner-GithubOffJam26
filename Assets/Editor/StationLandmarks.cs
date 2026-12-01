using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Offline authoring only. The result is ordinary editable prefab instances and mesh assets.
    public static class StationLandmarks
    {
        const string RootName = "Station Landmarks";
        const string Prefabs = "Assets/Prefabs/Environment/Station/Landmarks/";
        const string Meshes = "Assets/Graphics/Meshes/Environment/Station/Landmarks/";
        const string Materials = "Assets/Graphics/Materials/Environment/Station/Landmarks/";
        const string ReportPath = "Logs/ArtPolish/landmark-preservation-audit.txt";
        static Material hull, graphite, alloy, orange;
        static GameObject hub, relay;

        [MenuItem("Space Runner/Art/Add Station Landmarks (Preserve Existing)")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before authoring station landmarks.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before authoring station landmarks.");

            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            if (catalog == null || catalog.stages == null || catalog.stages.Length == 0)
                throw new InvalidOperationException("The campaign catalog has no stages.");
            var paths = catalog.stages.Select(stage => ScenePath(stage.sceneName)).ToArray();
            foreach (var path in paths)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new InvalidOperationException("Missing campaign scene: " + path);

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var report = new List<string>();
            MakeKit();
            try
            {
                for (int index = 0; index < paths.Length; index++)
                {
                    var scene = EditorSceneManager.OpenScene(paths[index]);
                    if (scene.GetRootGameObjects().Any(go => go.name == RootName))
                    {
                        report.Add(scene.name + ": existing landmark root preserved, including manual changes.");
                        continue;
                    }
                    var roots = scene.GetRootGameObjects();
                    var level = roots.SelectMany(go => go.GetComponentsInChildren<CampaignLevel>(true)).FirstOrDefault();
                    if (level == null || level.portals == null || level.portals.Length == 0)
                        throw new InvalidOperationException("No campaign portals in " + scene.name);
                    var portals = level.portals.Where(portal => portal != null).OrderBy(portal => portal.order).ToArray();
                    if (portals.Length == 0) throw new InvalidOperationException("No valid portals in " + scene.name);
                    var colliders = roots.SelectMany(go => go.GetComponentsInChildren<Collider>(true))
                        .ToDictionary(collider => collider, CollisionSignature);
                    var textPoses = roots.SelectMany(go => go.GetComponentsInChildren<TextMesh>(true))
                        .ToDictionary(text => text, text => text.transform.localToWorldMatrix.ToString("R"));
                    var frames = roots.SelectMany(go => go.GetComponentsInChildren<MeshFilter>(true))
                        .Where(filter => filter.sharedMesh != null && filter.sharedMesh.name == "Open Bulkhead 28m")
                        .ToArray();

                    var root = new GameObject(RootName);
                    root.layer = 2;
                    root.isStatic = true;
                    // The 100m overall wing span stays outside the 28m gameplay corridor.
                    int side = index % 2 == 0 ? -1 : 1;
                    var hubPosition = new Vector3(side * 82, 32, portals[0].transform.position.z + 45);
                    var station = Place(hub, root.transform, hubPosition, Quaternion.Euler(0, side * 15, 0), Vector3.one);
                    station.name = "Transit Hub - exterior landmark";
                    foreach (var portal in portals)
                    {
                        var frame = frames.OrderBy(filter => Vector3.Distance(filter.transform.position,
                            new Vector3(portal.transform.position.x, FloorHeight(portal), portal.transform.position.z)))
                            .FirstOrDefault();
                        Vector3 position = new Vector3(portal.transform.position.x, FloorHeight(portal), portal.transform.position.z);
                        Quaternion rotation = Quaternion.identity;
                        Vector3 scale = Vector3.one;
                        if (frame != null && Mathf.Abs(frame.transform.position.z - portal.transform.position.z) < 1)
                        {
                            position = frame.transform.position;
                            rotation = frame.transform.rotation;
                            scale = frame.transform.lossyScale;
                        }
                        var gate = Place(relay, root.transform, position, rotation, scale);
                        gate.name = portal.isFinish ? "Heavy Extraction Gateway" : "Heavy Relay Gateway " + (portal.order + 1).ToString("00");
                    }

                    foreach (var pair in colliders)
                        Require(pair.Key != null && CollisionSignature(pair.Key) == pair.Value, "Gameplay collision changed in " + scene.name);
                    Require(scene.GetRootGameObjects().Sum(go => go.GetComponentsInChildren<Collider>(true).Length) == colliders.Count,
                        "Landmarks must not add colliders.");
                    foreach (var pair in textPoses)
                        Require(pair.Key != null && pair.Key.transform.localToWorldMatrix.ToString("R") == pair.Value,
                            "Authored text moved in " + scene.name);
                    Require(root.GetComponentsInChildren<Transform>(true).All(t => t.gameObject.layer == 2 && t.gameObject.isStatic),
                        "Landmarks must be static and on Ignore Raycast.");
                    EditorSceneManager.MarkSceneDirty(scene);
                    Require(EditorSceneManager.SaveScene(scene), "Could not save " + scene.name);
                    report.Add(scene.name + ": one hub, " + portals.Length + " gateways; " + colliders.Count +
                        " colliders and " + textPoses.Count + " authored text poses preserved. Hub at " + hubPosition);
                }
                AssetDatabase.SaveAssets();
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllLines(ReportPath, report);
                Debug.Log("STATION_LANDMARKS_COMPLETE\n" + string.Join("\n", report));
            }
            finally
            {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        static string ScenePath(string name) => name == "TutorialGreybox"
            ? "Assets/_Scenes/TutorialGreybox.unity" : "Assets/_Scenes/Campaign/" + name + ".unity";

        static float FloorHeight(CampaignPortal portal) => portal.respawn != null
            ? portal.respawn.position.y - 2 : portal.transform.position.y - 5;

        static string CollisionSignature(Collider collider) => EditorJsonUtility.ToJson(collider) + collider.transform.localToWorldMatrix.ToString("R");
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        static void MakeKit()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Meshes);
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            hull = Material("Landmark Ceramic Hull", new Color(.81f, .83f, .82f), .12f, .40f);
            graphite = Material("Landmark Structural Graphite", new Color(.12f, .15f, .17f), .52f, .45f);
            alloy = Material("Landmark Satin Alloy", new Color(.58f, .60f, .60f), .78f, .67f);
            orange = Material("Landmark Safety Orange", new Color(.84f, .34f, .11f), .20f, .42f);
            hub = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Transit Hub 64m.prefab");
            if (hub == null) hub = MakeHub();
            relay = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Heavy Relay Gateway 30m.prefab");
            if (relay == null) relay = MakeRelay();
            ValidatePrefab(hub, 60000);
            ValidatePrefab(relay, 9000);
        }

        static GameObject MakeHub()
        {
            var b = new ArtMeshBuilder();
            b.Annulus(30.8f, 22, -2.7f, 2.7f, 64, graphite);
            // Broad segmented armor and real depth remain readable from the playable route.
            for (int sector = 0; sector < 12; sector++)
            {
                float start = sector * 30 + 2.4f;
                Arc(b, 32, 22.35f, -3.1f, 3.1f, start, start + 25.2f, 4, hull);
                Arc(b, 29.7f, 28.9f, -3.3f, -3.1f, start + 2, start + 22.5f, 4, alloy);
                Arc(b, 29.7f, 28.9f, 3.1f, 3.3f, start + 2, start + 22.5f, 4, alloy);
                if (sector % 3 == 0)
                    Arc(b, 32.35f, 23.1f, -3.4f, 3.4f, start + 9.5f, start + 12.5f, 1, orange);
            }
            b.Barrel(4.5f, 3.7f, 28, 24, hull);
            foreach (float z in new[] { -10.2f, -4.6f, 4.6f, 10.2f })
                b.Annulus(4.72f, 4.35f, z - .35f, z + .35f, 24, graphite);
            foreach (int side in new[] { -1, 1 })
            {
                b.Annulus(3.9f, 2.85f, side * 14 - .25f, side * 14 + .25f, 24, alloy);
                b.Box(new Vector3(0, 0, side * 14.2f), new Vector3(4.2f, 5.2f, .24f), .7f, .06f, graphite);
                b.Box(new Vector3(0, 1.7f, side * 14.36f), new Vector3(2.8f, .32f, .10f), .06f, .015f, orange);
            }
            for (int spoke = 0; spoke < 6; spoke++)
            {
                float angle = (spoke * 60 + 30) * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                Vector3 tangent = new Vector3(-radial.y, radial.x, 0);
                foreach (int side in new[] { -1, 1 })
                {
                    var from = radial * 4.3f + tangent * side * .7f + Vector3.forward * 2.3f;
                    var to = radial * 23.5f + tangent * side * 1.5f + Vector3.forward * 2.3f;
                    b.Beam(from, to, .65f, graphite);
                }
                for (int brace = 0; brace < 4; brace++)
                {
                    float r = 6 + brace * 4;
                    b.Beam(radial * r - tangent + Vector3.forward * 2.3f,
                        radial * (r + 3.7f) + tangent + Vector3.forward * 2.3f, .32f, alloy);
                }
            }
            // Two wings are attached by thick structural arms rather than floating separately.
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float y in new[] { -5f, 5f })
                {
                    b.Beam(new Vector3(side * 30, y, 0), new Vector3(side * 38, y, 0), .9f, graphite);
                    b.Beam(new Vector3(side * 30, y, 0), new Vector3(side * 38, -y, 0), .45f, alloy);
                }
                b.Box(new Vector3(side * 44, 0, 0), new Vector3(12, 30, 1.1f), .6f, .12f, graphite);
                foreach (float face in new[] { -.68f, .68f })
                {
                    for (int blade = 0; blade < 8; blade++)
                        b.Box(new Vector3(side * 44, -12.3f + blade * 3.5f, face), new Vector3(11.2f, 2.65f, .28f), .25f, .06f, alloy);
                    b.Box(new Vector3(side * 44, 0, face * 1.4f), new Vector3(.45f, 28, .3f), .08f, .04f, hull);
                }
                foreach (float y in new[] { -14.5f, 14.5f })
                    b.Box(new Vector3(side * 44, y, 0), new Vector3(12.4f, .55f, 1.5f), .13f, .07f, orange);
            }
            return Module("Transit Hub 64m", b, 15000);
        }

        static GameObject MakeRelay()
        {
            var b = new ArtMeshBuilder();
            // These six inner points follow the original Open Bulkhead 28m aperture,
            // enlarged by 3cm. Only its existing solid rim gains forward/backward depth.
            var outside = new[] { new Vector2(-15.3f, 0), new Vector2(-15.3f, 11.5f),
                new Vector2(-13.8f, 13), new Vector2(13.8f, 13), new Vector2(15.3f, 11.5f), new Vector2(15.3f, 0) };
            var inside = new[] { new Vector2(-12.98f, 0), new Vector2(-12.98f, 9.68f),
                new Vector2(-11.68f, 10.98f), new Vector2(11.68f, 10.98f), new Vector2(12.98f, 9.68f), new Vector2(12.98f, 0) };
            b.OpenFrame(outside, inside, -1.65f, 1.65f, graphite);
            foreach (int side in new[] { -1, 1 })
            {
                b.Box(new Vector3(side * 14.35f, 5.35f, 0), new Vector3(2.6f, 9.7f, 3.6f), .55f, .16f, hull);
                foreach (int face in new[] { -1, 1 })
                {
                    b.Box(new Vector3(side * 14.38f, 7.1f, face * 1.88f), new Vector3(1.8f, 4.4f, .32f), .28f, .07f, alloy);
                    b.Box(new Vector3(side * 14.38f, 2.5f, face * 1.88f), new Vector3(1.8f, 2.8f, .32f), .22f, .06f, graphite);
                    for (int slit = 0; slit < 5; slit++)
                        b.Box(new Vector3(side * 14.38f, 1.65f + slit * .4f, face * 2.08f), new Vector3(1.35f, .12f, .16f), .02f, .035f, alloy);
                    b.Box(new Vector3(side * 14.38f, 9.45f, face * 1.86f), new Vector3(1.8f, .48f, .25f), .1f, .05f, orange);
                    // An asymmetric orange equipment plate supplies a readable focal mass.
                    if (side < 0)
                        b.Box(new Vector3(side * 14.38f, 6.8f, face * 2.09f), new Vector3(1.32f, 2.6f, .16f), .18f, .035f, orange);
                    else
                        b.Box(new Vector3(side * 14.38f, 6.8f, face * 2.09f), new Vector3(.48f, 2.6f, .16f), .08f, .035f, graphite);
                }
            }
            // Shallow facing occupies only the original header silhouette. Its lower edge
            // remains above the aperture and the existing relay text remains unobstructed.
            foreach (int face in new[] { -1, 1 })
            {
                b.Box(new Vector3(0, 11.78f, face * 1.73f), new Vector3(22.7f, 1.5f, .22f), .32f, .055f, hull);
                b.Box(new Vector3(-7.6f, 11.78f, face * 1.90f), new Vector3(5.9f, .9f, .14f), .16f, .035f, orange);
                b.Box(new Vector3(6.3f, 11.78f, face * 1.90f), new Vector3(7.4f, .52f, .14f), .09f, .035f, graphite);
                for (int slot = 0; slot < 5; slot++)
                    b.Box(new Vector3(3.6f + slot * 1.3f, 11.78f, face * 1.99f), new Vector3(.55f, .12f, .07f), .02f, .015f, alloy);
            }
            return Module("Heavy Relay Gateway 30m", b, 9000);
        }

        static void Arc(ArtMeshBuilder b, float outer, float inner, float back, float front,
            float startDegrees, float endDegrees, int steps, Material material)
        {
            Vector3 P(float radius, float degrees, float z) => new Vector3(
                Mathf.Cos(degrees * Mathf.Deg2Rad) * radius, Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, z);
            for (int step = 0; step < steps; step++)
            {
                float a = Mathf.Lerp(startDegrees, endDegrees, (float)step / steps);
                float c = Mathf.Lerp(startDegrees, endDegrees, (float)(step + 1) / steps);
                Vector3 normal = P(1, (a + c) * .5f, 0);
                b.Face(new[] { P(outer, a, front), P(outer, c, front), P(inner, c, front), P(inner, a, front) }, material, Vector3.forward);
                b.Face(new[] { P(outer, a, back), P(outer, c, back), P(inner, c, back), P(inner, a, back) }, material, Vector3.back);
                b.Face(new[] { P(outer, a, back), P(outer, c, back), P(outer, c, front), P(outer, a, front) }, material, normal);
                b.Face(new[] { P(inner, a, back), P(inner, c, back), P(inner, c, front), P(inner, a, front) }, material, -normal);
            }
            Vector3 startNormal = P(1, startDegrees - 90, 0), endNormal = P(1, endDegrees + 90, 0);
            b.Face(new[] { P(inner, startDegrees, back), P(outer, startDegrees, back), P(outer, startDegrees, front), P(inner, startDegrees, front) }, material, startNormal);
            b.Face(new[] { P(inner, endDegrees, back), P(outer, endDegrees, back), P(outer, endDegrees, front), P(inner, endDegrees, front) }, material, endNormal);
        }

        static Material Material(string name, Color color, float metallic, float smoothness)
        {
            string path = Materials + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Require(shader != null, "URP Lit shader is unavailable.");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static GameObject Module(string name, ArtMeshBuilder builder, int maximumTriangles)
        {
            var mesh = builder.Make(name);
            Require(mesh.triangles.Length / 3 < maximumTriangles, name + " exceeds its triangle budget.");
            Require(builder.Materials.Count <= 4, name + " uses too many materials.");
            string path = Meshes + name + ".asset";
            var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existingMesh == null) AssetDatabase.CreateAsset(mesh, path);
            else { Object.DestroyImmediate(mesh); mesh = existingMesh; }
            var root = new GameObject(name) { layer = 2, isStatic = true };
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = builder.Materials.ToArray();
                return PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void ValidatePrefab(GameObject prefab, int maximumTriangles)
        {
            Require(prefab != null, "Landmark prefab was not saved.");
            Require(prefab.GetComponentsInChildren<Collider>(true).Length == 0, prefab.name + " has a collider.");
            int triangles = prefab.GetComponentsInChildren<MeshFilter>(true).Sum(filter => filter.sharedMesh == null ? 0 : filter.sharedMesh.triangles.Length / 3);
            Require(triangles < maximumTriangles, prefab.name + " exceeds its triangle budget.");
            Require(prefab.GetComponentsInChildren<MeshRenderer>(true).All(renderer => renderer.sharedMaterials.Length <= 4),
                prefab.name + " uses more than four materials per mesh.");
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
            foreach (var transform in instance.GetComponentsInChildren<Transform>(true))
            {
                transform.gameObject.layer = 2;
                transform.gameObject.isStatic = true;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }
    }
}
