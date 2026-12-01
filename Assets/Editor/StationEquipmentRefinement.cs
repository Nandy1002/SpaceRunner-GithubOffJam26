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
    // Offline authoring only. The resulting equipment is ordinary linked mesh prefabs.
    public static class StationEquipmentRefinement
    {
        const string RootName = "Station Equipment Refinement";
        const string Kit = "Assets/Prefabs/Environment/Station/";
        const string Meshes = "Assets/Graphics/Meshes/Environment/Station/";
        const string Mats = "Assets/Graphics/Materials/Environment/Station/";
        const string Log = "Logs/ArtPolish/equipment-preservation.txt";
        static readonly Vector3 Envelope = new Vector3(6, 3.4f, 4);
        static Material white, dark, orange;
        static GameObject cabinet, pump;

        sealed class Replacement
        {
            public BoxCollider box;
            public MeshRenderer original;
            public readonly List<MeshRenderer> faces = new List<MeshRenderer>();
        }

        public static void ApplyAll()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            Require(catalog != null, "Missing campaign catalog.");
            var paths = catalog.stages.Select(s => ScenePath(s.sceneName)).Distinct().ToArray();
            foreach (var path in paths) Require(File.Exists(path), "Missing scene: " + path);
            BuildModules();
            var report = new List<string>();
            foreach (var path in paths) ApplyScene(EditorSceneManager.OpenScene(path), report);
            Directory.CreateDirectory(Path.GetDirectoryName(Log));
            File.WriteAllLines(Log, report);
            AssetDatabase.SaveAssets();
            Debug.Log("STATION_EQUIPMENT_REFINEMENT_COMPLETE: " + paths.Length + " scenes inspected.");
        }

        static string ScenePath(string name) => name == "TutorialGreybox"
            ? "Assets/_Scenes/TutorialGreybox.unity" : "Assets/_Scenes/Campaign/" + name + ".unity";

        static void BuildModules()
        {
            white = Material("Station Powder Coat");
            dark = Material("Graphite Frame");
            orange = Material("Safety Orange");
            Directory.CreateDirectory(Kit);
            Directory.CreateDirectory(Meshes);
            AssetDatabase.Refresh();
            cabinet = SaveModule("Chamfered Maintenance Cabinet 6m", Cabinet());
            pump = SaveModule("Twin Tank Pump Assembly 6m", Pump());
        }

        static Material Material(string name)
        {
            var result = AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
            Require(result != null, "Missing shared material: " + name);
            return result;
        }

        static ArtMeshBuilder Cabinet()
        {
            var b = new ArtMeshBuilder();
            // A deep folded shell and chamfered shoulders replace the original straight cube.
            b.Box(new Vector3(0, .04f, 0), new Vector3(5.68f, 2.96f, 3.52f), .40f, .15f, white);
            b.Box(new Vector3(0, -1.43f, 0), new Vector3(5.86f, .30f, 3.82f), .13f, .055f, dark);
            b.Box(new Vector3(0, 1.48f, 0), new Vector3(5.04f, .28f, 3.12f), .22f, .065f, dark);
            foreach (float x in new[] { -2.35f, 2.35f })
                foreach (float z in new[] { -1.48f, 1.48f })
                    b.Box(new Vector3(x, -1.51f, z), new Vector3(.60f, .34f, .62f), .10f, .055f, dark);
            foreach (int side in new[] { -1, 1 })
            {
                // Both approaches have a readable hatch and an inset instrument, not a flat sticker.
                FaceBox(b, side, new Vector3(-1.43f, -.01f, 1.79f), new Vector3(1.95f, 2.18f, .16f), .19f, .045f, dark);
                FaceBox(b, side, new Vector3(-1.43f, .12f, 1.88f), new Vector3(1.64f, 1.78f, .12f), .15f, .035f, white);
                FaceBox(b, side, new Vector3(.03f, .22f, 1.82f), new Vector3(.86f, 1.42f, .22f), .12f, .045f, orange);
                FaceBox(b, side, new Vector3(.03f, .31f, 1.94f), new Vector3(.60f, .94f, .06f), .065f, .014f, dark);
                for (int i = 0; i < 3; i++)
                    FaceBox(b, side, new Vector3(-.15f + i * .18f, .31f, 1.978f), new Vector3(.07f, .28f + i * .13f, .018f), .01f, .003f, orange);
                for (int i = 0; i < 3; i++)
                    FaceBox(b, side, new Vector3(1.55f, -.60f + i * .53f, 1.82f), new Vector3(1.52f, .22f, .16f), .06f, .035f, dark);
                foreach (float y in new[] { -.53f, .67f })
                    FaceBox(b, side, new Vector3(-2.25f, y, 1.91f), new Vector3(.16f, .34f, .12f), .025f, .025f, orange);
                // Side lifting rails stay behind the 6 m collider boundary.
                float railX = side * 2.78f;
                b.Beam(new Vector3(railX, .72f, -.78f), new Vector3(railX, .72f, .78f), .18f, dark);
                foreach (float z in new[] { -.80f, .80f })
                    b.Box(new Vector3(side * 2.73f, .72f, z), new Vector3(.32f, .36f, .24f), .045f, .045f, dark);
            }
            return b;
        }

        static ArtMeshBuilder Pump()
        {
            var b = new ArtMeshBuilder();
            // The closed tray and back housing make the unchanged solid collision legible.
            b.Box(new Vector3(0, -.99f, 0), new Vector3(5.82f, 1.18f, 3.78f), .21f, .13f, dark);
            b.Box(new Vector3(0, .12f, -1.68f), new Vector3(5.46f, 2.62f, .34f), .30f, .09f, white);
            foreach (float x in new[] { -2.36f, 2.36f })
                foreach (float z in new[] { -1.42f, 1.42f })
                    b.Box(new Vector3(x, -1.51f, z), new Vector3(.62f, .34f, .68f), .09f, .055f, dark);
            foreach (float x in new[] { -1.38f, 1.38f })
            {
                var c = new Vector3(x, .12f, -.02f);
                Cylinder(b, c, Vector3.up, .99f, 2.76f, .18f, 20, white);
                foreach (float y in new[] { -.67f, .94f })
                    Cylinder(b, new Vector3(x, y, -.02f), Vector3.up, 1.06f, .18f, .025f, 16, dark);
                Cylinder(b, new Vector3(x, 1.53f, -.02f), Vector3.up, .36f, .20f, .03f, 16, orange);
                b.Box(new Vector3(x, .19f, 1.01f), new Vector3(.32f, 1.08f, .13f), .06f, .025f, orange);
                b.Box(new Vector3(x, .24f, 1.09f), new Vector3(.12f, .69f, .045f), .025f, .009f, dark);
                Cylinder(b, new Vector3(x, -.87f, 1.49f), Vector3.forward, .35f, .65f, .08f, 12, white);
                Cylinder(b, new Vector3(x, -.87f, 1.84f), Vector3.forward, .25f, .10f, .018f, 12, orange);
            }
            // A structural manifold and recessed control box connect the two pressure vessels.
            Cylinder(b, new Vector3(0, 1.31f, -.74f), Vector3.right, .12f, 2.78f, .025f, 12, dark);
            b.Box(new Vector3(0, -.02f, 1.40f), new Vector3(.94f, 1.33f, .78f), .16f, .10f, white);
            b.Box(new Vector3(0, .13f, 1.82f), new Vector3(.69f, .76f, .10f), .09f, .024f, dark);
            b.Box(new Vector3(0, .13f, 1.89f), new Vector3(.12f, .43f, .035f), .025f, .007f, orange);
            foreach (float x in new[] { -2.70f, 2.70f })
            {
                b.Beam(new Vector3(x, -.44f, -1.44f), new Vector3(x, -.44f, 1.48f), .22f, orange);
                b.Box(new Vector3(x, .04f, -.96f), new Vector3(.28f, 1.18f, .34f), .05f, .06f, dark);
            }
            return b;
        }

        static void FaceBox(ArtMeshBuilder builder, int side, Vector3 center, Vector3 size, float cut, float bevel, Material material)
        {
            center.x *= side;
            center.z *= side;
            builder.Box(center, size, cut, bevel, material);
        }

        // The faceted shoulders are geometry, so all three shared materials remain replaceable.
        static void Cylinder(ArtMeshBuilder b, Vector3 center, Vector3 axis, float radius, float length, float shoulder, int sides, Material material)
        {
            axis.Normalize();
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            float[] heights = { -length / 2, -length / 2 + shoulder, length / 2 - shoulder, length / 2 };
            float[] radii = { radius - shoulder, radius, radius, radius - shoulder };
            Vector3 Point(int ring, int i)
            {
                float angle = (i + .5f) * Mathf.PI * 2 / sides;
                return center + axis * heights[ring] + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * radii[ring];
            }
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 normal = Point(ring, i) + Point(ring, i + 1) - 2 * (center + axis * heights[ring]);
                    b.Face(new[] { Point(ring, i), Point(ring, i + 1), Point(ring + 1, i + 1), Point(ring + 1, i) }, material, normal);
                }
            b.Face(Enumerable.Range(0, sides).Select(i => Point(0, i)).ToArray(), material, -axis);
            b.Face(Enumerable.Range(0, sides).Select(i => Point(3, i)).ToArray(), material, axis);
        }

        static GameObject SaveModule(string name, ArtMeshBuilder builder)
        {
            var generated = builder.Make(name);
            int triangles = generated.triangles.Length / 3;
            Require(triangles >= 1000 && triangles <= 3000, name + " triangle budget exceeded: " + triangles);
            Require(builder.Materials.Count <= 3, name + " material budget exceeded.");
            foreach (var vertex in generated.vertices)
                Require(InEnvelope(vertex, Envelope / 2), name + " exceeds the original collision envelope: " + vertex);
            string meshPath = Meshes + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { mesh = generated; AssetDatabase.CreateAsset(mesh, meshPath); }
            else { EditorUtility.CopySerialized(generated, mesh); Object.DestroyImmediate(generated); EditorUtility.SetDirty(mesh); }
            string prefabPath = Kit + name + ".prefab";
            bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            var go = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(name);
            try
            {
                go.layer = 2;
                go.isStatic = true;
                if (!go.TryGetComponent<MeshFilter>(out var filter)) filter = go.AddComponent<MeshFilter>();
                if (!go.TryGetComponent<MeshRenderer>(out var renderer)) renderer = go.AddComponent<MeshRenderer>();
                filter.sharedMesh = mesh;
                renderer.sharedMaterials = builder.Materials.ToArray();
                Require(go.GetComponentsInChildren<Collider>(true).Length == 0, name + " must not contain collision.");
                Require(go.GetComponentsInChildren<Light>(true).Length == 0, name + " must not add lights.");
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            }
            finally { if (existing) PrefabUtility.UnloadPrefabContents(go); else Object.DestroyImmediate(go); }
            Debug.Log(name + ": " + triangles + " triangles / " + builder.Materials.Count + " shared materials.");
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        static void ApplyScene(Scene scene, List<string> report)
        {
            if (scene.GetRootGameObjects().Any(g => g.name == RootName))
            {
                report.Add(scene.name + ": existing equipment placements preserved; shared meshes refreshed.");
                return;
            }
            var colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).ToDictionary(c => c, Signature);
            var texts = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include)
                .ToDictionary(t => t, t => t.transform.localToWorldMatrix.ToString("R"));
            var boxes = colliders.Keys.OfType<BoxCollider>()
                .Where(b => b.name == "Cover Machinery" && !b.isTrigger && b.enabled)
                .OrderBy(b => b.transform.position.z).ThenBy(b => b.transform.position.x).ToArray();
            var replacements = new List<Replacement>();
            foreach (var box in boxes)
            {
                Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                if ((size - Envelope).sqrMagnitude > .0001f || Quaternion.Angle(box.transform.rotation, Quaternion.identity) > .01f)
                {
                    report.Add(scene.name + ": skipped nonstandard or rotated cover at " + box.transform.position);
                    continue;
                }
                var renderer = box.GetComponent<MeshRenderer>();
                Require(renderer != null, "Cover has no body renderer: " + box.transform.position);
                var replacement = new Replacement { box = box, original = renderer };
                MatchOldFaces(scene, replacement);
                replacements.Add(replacement);
            }
            if (replacements.Count == 0) { report.Add(scene.name + ": no matching cover; scene untouched."); return; }
            var root = new GameObject(RootName).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            int hiddenFaces = 0;
            for (int i = 0; i < replacements.Count; i++)
            {
                var replacement = replacements[i];
                var box = replacement.box;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(i % 2 == 0 ? cabinet : pump, root);
                model.transform.SetPositionAndRotation(box.transform.TransformPoint(box.center), box.transform.rotation);
                model.transform.localScale = Vector3.one;
                model.isStatic = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                ValidateInside(model, box);
                Hide(replacement.original);
                foreach (var face in replacement.faces) { Hide(face); hiddenFaces++; }
            }
            Physics.SyncTransforms();
            foreach (var pair in colliders) Require(pair.Key != null && Signature(pair.Key) == pair.Value, "Collision changed: " + pair.Key);
            Require(Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).Length == colliders.Count, "Equipment added collision.");
            foreach (var pair in texts)
                Require(pair.Key != null && pair.Key.transform.localToWorldMatrix.ToString("R") == pair.Value, "Teaching label moved: " + pair.Key);
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "Could not save scene: " + scene.path);
            report.Add(scene.name + ": " + replacements.Count + " covers replaced; " + hiddenFaces + " precisely matched old faces hidden; "
                + colliders.Count + " collider signatures and " + texts.Count + " teaching text poses preserved.");
        }

        static void MatchOldFaces(Scene scene, Replacement replacement)
        {
            var box = replacement.box;
            // CampaignAuthoring stores geometry and art in corresponding named segment folders.
            Transform geometry = box.transform.parent;
            bool segmented = geometry != null && geometry.parent != null && geometry.parent.name == "Gameplay Geometry - Editable";
            Transform geometryRoot = segmented ? geometry.parent : geometry;
            Transform artParent = null;
            if (geometryRoot != null && geometryRoot.name == "Gameplay Geometry - Editable" && geometryRoot.parent != null)
            {
                var artRoot = geometryRoot.parent.Find("Station Art - Editable");
                // Section names contain '/', which Transform.Find would interpret as a path.
                artParent = segmented && artRoot != null
                    ? artRoot.Cast<Transform>().SingleOrDefault(t => t.name == geometry.name) : artRoot;
                if (artParent != null && segmented)
                    Require((artParent.position - geometry.position).sqrMagnitude < .0001f, "Art segment does not match cover segment.");
            }
            var lightingRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Station Lighting and Detail");
            var lightingParent = lightingRoot != null ? lightingRoot.transform.Find("Model details - editable") : null;
            MatchFaces(replacement, artParent, "Equipment Cover Face 6m", .025f);
            MatchFaces(replacement, lightingParent, "Equipment Instrument Service Face", .08f);
        }

        static void MatchFaces(Replacement replacement, Transform expectedParent, string meshName, float offset)
        {
            if (expectedParent == null) return;
            Vector3 center = replacement.box.transform.TransformPoint(replacement.box.center);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 position = center + Vector3.forward * side * (Envelope.z / 2 + offset);
                var matches = expectedParent.Cast<Transform>().Where(t => (t.position - position).sqrMagnitude < .0001f
                    && Vector3.Dot(t.forward, Vector3.forward * side) > .999f)
                    .Select(t => t.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null && f.sharedMesh.name == meshName)
                    .Select(f => f.GetComponent<MeshRenderer>()).Where(r => r != null).ToArray();
                Require(matches.Length <= 1, "Ambiguous old equipment face: " + meshName + " at " + position);
                replacement.faces.AddRange(matches);
            }
        }

        static void ValidateInside(GameObject model, BoxCollider box)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    Vector3 local = box.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex)) - box.center;
                    Require(InEnvelope(local, box.size / 2), "Equipment protrudes beyond existing collision: " + model.name);
                }
        }

        static bool InEnvelope(Vector3 vertex, Vector3 half) => Mathf.Abs(vertex.x) <= half.x + .0001f
            && Mathf.Abs(vertex.y) <= half.y + .0001f && Mathf.Abs(vertex.z) <= half.z + .0001f;
        static void Hide(MeshRenderer renderer)
        {
            renderer.enabled = false;
            EditorUtility.SetDirty(renderer);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        static string Signature(Collider collider) => EditorJsonUtility.ToJson(collider) + collider.transform.localToWorldMatrix.ToString("R") + collider.gameObject.layer;
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
