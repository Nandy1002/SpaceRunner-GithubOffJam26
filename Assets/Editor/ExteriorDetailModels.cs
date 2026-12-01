using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SpaceRunner.Editor
{
    // Realistic rebuild of the distant station kit on the existing footprints:
    // smooth chamfered hulls, quilted MMOD/MLI blanket panels, structural frames, framed lit
    // ports, gold handrails, conduits, antennas, RCS quads, thin radiators and solar arrays.
    // Dimensions, pivots, axes and attachment points of the original modules are preserved.
    public static partial class ExteriorDetailPass
    {
        const string Meshes = "Assets/Graphics/Meshes/Environment/Station/";
        const string Prefabs = "Assets/Prefabs/Environment/Station/";
        const string ExteriorMaterials = "Assets/Graphics/Materials/Environment/Station/Exterior/";
        static Material hull, blanket, graphite, alloy, gold, glow, orange, solar, radiator;

        [MenuItem("Space Runner/Art/Rebuild Exterior Station Detail")]
        public static void Apply()
        {
            PrepareMaterials();
            var report = new[]
            {
                Habitat(), DockingHub(), RadiatorWing(), Truss(), TransitHub()
            };
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Log);
            File.WriteAllLines(Log + "rebuild-report.txt", report);
            Debug.Log("EXTERIOR_DETAIL_APPLIED\n" + string.Join("\n", report));
        }

        static Vector2 V(float z, float r) => new(z, r);
        static Vector2[] Band(float z, float half, float r, float h) =>
            new[] { V(z - half, r), V(z - half + .04f, r + h), V(z + half - .04f, r + h), V(z + half, r) };

        static void PrepareMaterials()
        {
            Directory.CreateDirectory(ExteriorMaterials);
            hull = Lit("Exterior Hull Ceramic", new Color(.86f, .87f, .85f), .05f, .42f);
            blanket = Lit("Exterior MLI Blanket", new Color(.78f, .77f, .72f), 0, .22f);
            graphite = Lit("Exterior Structure Graphite", new Color(.11f, .125f, .14f), .55f, .45f);
            alloy = Lit("Exterior Satin Alloy", new Color(.6f, .61f, .6f), .82f, .6f);
            gold = Lit("Exterior Kapton Gold", new Color(.78f, .56f, .22f), .9f, .58f);
            orange = Lit("Exterior Safety Orange", new Color(.84f, .34f, .11f), .15f, .4f);
            solar = Lit("Exterior Solar Cell", new Color(.05f, .085f, .22f), .3f, .62f);
            radiator = Lit("Exterior Radiator Coating", new Color(.92f, .93f, .92f), 0, .62f);
            glow = Glow("Exterior Window Glow", new Color(1f, .74f, .45f), 1.8f);
            AssetDatabase.SaveAssets();
        }

        // Copies the project's proven emissive material so URP keeps the emission keyword.
        static Material Glow(string name, Color color, float strength)
        {
            string path = ExteriorMaterials + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/Environment/Station/Extraction Lamp.mat");
            var m = new Material(source) { name = name };
            m.SetColor("_BaseColor", color * .35f); m.SetColor("_EmissionColor", color * strength);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material Lit(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            string path = ExteriorMaterials + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- Habitat module, 18 m, radius 4, axis Z ----------------
        static string Habitat()
        {
            var b = new ArtMeshBuilder();
            const float R = 4f;
            b.Lathe(new[] { V(-9, 0), V(-9, 3.3f), V(-8.92f, 3.62f), V(-8.62f, 3.9f), V(-8.2f, R), V(8.2f, R), V(8.62f, 3.9f), V(8.92f, 3.62f), V(9, 3.3f), V(9, 0) }, 64, hull);
            // Gold MLI wraps the end shoulders.
            foreach (int s in new[] { -1, 1 })
            {
                var shoulder = new[] { V(s * 8.97f, 3.4f), V(s * 8.9f, 3.66f), V(s * 8.6f, 3.94f), V(s * 8.22f, 4.035f) };
                b.Lathe(s < 0 ? shoulder : shoulder.Reverse().ToArray(), 64, gold);
            }
            float[] frames = { -8.05f, -4.05f, 0, 4.05f, 8.05f };
            foreach (float z in frames) b.Lathe(Band(z, .16f, R, .09f), 64, graphite);
            QuiltedBays(b, R, frames, 12, 7);
            // Framed, lit observation ports along one side.
            foreach (float z in new[] { -6.05f, -2.05f, 2.05f, 6.05f })
            {
                b.Push(new Vector3(-R - .03f, .35f, z), Quaternion.LookRotation(Vector3.left, Vector3.up));
                b.Box(new Vector3(0, 0, .07f), new Vector3(1.2f, .98f, .16f), .24f, .045f, graphite);
                b.Box(new Vector3(0, 0, .155f), new Vector3(.86f, .64f, .02f), .17f, .006f, glow);
                b.Pop();
            }
            Handrails(b, R, frames, new[] { 50f, 130f });
            Conduits(b, R, -8.4f, 8.4f, 270, 2.1f);
            Dish(b, new Vector3(0, R + .05f, 5.6f), Quaternion.LookRotation(Vector3.up, Vector3.forward), .75f);
            foreach (float z in new[] { -6.4f, -5.7f }) b.Tube(new Vector3(.6f, R, z), new Vector3(.6f, R + 2.3f, z), .025f, 6, alloy);
            Rcs(b, R, -7.25f, 225); Rcs(b, R, 7.25f, 45);
            return Save("Exterior Habitat 18m", b);
        }

        // ---------------- Docking node, 12 m, radius 5, axis Z, three radial berths ----------------
        static string DockingHub()
        {
            var b = new ArtMeshBuilder();
            const float R = 5f;
            b.Lathe(new[] { V(-6, 0), V(-6, 3.75f), V(-5.85f, 4.35f), V(-5.2f, 4.85f), V(-4.6f, R), V(4.6f, R), V(5.2f, 4.85f), V(5.85f, 4.35f), V(6, 3.75f), V(6, 0) }, 72, hull);
            foreach (int s in new[] { -1, 1 })
            {
                var shoulder = new[] { V(s * 5.95f, 3.9f), V(s * 5.82f, 4.4f), V(s * 5.18f, 4.9f), V(s * 4.6f, 5.035f) };
                b.Lathe(s < 0 ? shoulder : shoulder.Reverse().ToArray(), 72, gold);
            }
            float[] frames = { -4.55f, -2.6f, 2.6f, 4.55f };
            foreach (float z in frames) b.Lathe(Band(z, .15f, R, .1f), 72, graphite);
            QuiltedBays(b, R, new[] { -4.55f, -2.6f }, 16, 9);
            QuiltedBays(b, R, new[] { 2.6f, 4.55f }, 16, 9);
            // Common berthing ports on three sides, with flange, petal hatch and latches.
            foreach (float deg in new[] { 0f, 90f, 180f })
            {
                var radial = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
                b.Push(radial * (R - .3f), Quaternion.LookRotation(radial, Vector3.forward));
                b.Lathe(new[] { V(0, 2.05f), V(.75f, 2.05f), V(.8f, 2.32f), V(1.02f, 2.32f), V(1.06f, 2.05f), V(1.06f, 1.72f), V(1.1f, 1.6f), V(1.1f, 0) }, 40, graphite);
                b.Lathe(new[] { V(1.1f, 1.45f), V(1.16f, 1.38f), V(1.16f, 0) }, 40, hull);
                for (int i = 0; i < 8; i++)
                {
                    float a = (i * 45 + 22.5f) * Mathf.Deg2Rad;
                    b.Push(new Vector3(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 2.2f, .95f), Quaternion.Euler(0, 0, i * 45 + 22.5f));
                    b.Box(Vector3.zero, new Vector3(.32f, .2f, .24f), .04f, .02f, alloy);
                    b.Pop();
                }
                b.Pop();
            }
            // Rear berthing ring kept where the original hatch attachments sit.
            b.Lathe(new[] { V(-6.16f, 3.7f), V(-6.16f, 4.3f), V(-6.0f, 4.38f) }, 72, graphite);
            Handrails(b, R, frames, new[] { 225f, 315f });
            Conduits(b, R, -5.8f, 5.8f, 270, 1.9f);
            // Floodlight on the top.
            b.Push(new Vector3(0, R + .08f, -3.6f), Quaternion.LookRotation(Vector3.up, Vector3.forward));
            b.Box(new Vector3(0, 0, .2f), new Vector3(.55f, .35f, .4f), .08f, .03f, graphite);
            b.Box(new Vector3(0, 0, .41f), new Vector3(.44f, .26f, .02f), .05f, .005f, glow);
            b.Pop();
            Rcs(b, R, -5.0f, 135);
            return Save("Exterior Docking Hub 12m", b);
        }

        // ---------------- Radiator wing, 12 x 8 m in XY, thin in Z ----------------
        static string RadiatorWing()
        {
            var b = new ArtMeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                float x = -5 + i * 2;
                b.Box(new Vector3(x, 0, 0), new Vector3(1.86f, 7.5f, .07f), .06f, .018f, radiator);
                for (int k = 0; k < 6; k++)
                {
                    float ox = x - .72f + k * .288f;
                    foreach (float face in new[] { -1f, 1f })
                        b.Tube(new Vector3(ox, -3.62f, face * .045f), new Vector3(ox, 3.62f, face * .045f), .018f, 5, alloy, false);
                }
                // Hinge blocks between panels.
                if (i < 5) foreach (float y in new[] { -3.4f, 0, 3.4f })
                        b.Box(new Vector3(x + 1, y, 0), new Vector3(.16f, .34f, .14f), .03f, .015f, graphite);
            }
            // Coolant manifolds and torque frame.
            foreach (float y in new[] { -3.86f, 3.86f })
            {
                b.Tube(new Vector3(-6.05f, y, 0), new Vector3(6.05f, y, 0), .075f, 10, alloy);
                b.Tube(new Vector3(-6.05f, y + Mathf.Sign(y) * .2f, 0), new Vector3(6.05f, y + Mathf.Sign(y) * .2f, 0), .05f, 8, graphite);
            }
            foreach (float x in new[] { -6.05f, 6.05f }) b.Tube(new Vector3(x, -4.1f, 0), new Vector3(x, 4.1f, 0), .07f, 8, graphite);
            // Root hinge actuator on the attachment side.
            b.Box(new Vector3(-6.35f, 0, 0), new Vector3(.5f, 1.6f, .5f), .1f, .05f, graphite);
            b.Tube(new Vector3(-6.6f, 0, 0), new Vector3(-6.1f, 0, 0), .32f, 16, alloy);
            string result = Save("Exterior Radiator Wing 12m", b);
            // The thin panels replace the old slab; its separate rear "cooling cells" board would float behind.
            var root = PrefabUtility.LoadPrefabContents(Prefabs + "Exterior Radiator Wing 12m.prefab");
            var rear = root.transform.Find("Radiator rear cooling cells");
            if (rear != null) { Object.DestroyImmediate(rear.gameObject); PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "Exterior Radiator Wing 12m.prefab"); }
            PrefabUtility.UnloadPrefabContents(root);
            return result;
        }

        // ---------------- Truss segment, 6 m along Z, 1.6 m square ----------------
        static string Truss()
        {
            var b = new ArtMeshBuilder();
            const float h = .8f;
            foreach (float x in new[] { -h, h }) foreach (float y in new[] { -h, h })
                    b.Tube(new Vector3(x, y, -3), new Vector3(x, y, 3), .075f, 6, alloy, false);
            foreach (float z in new[] { -3f, 0, 3f })
            {
                b.Tube(new Vector3(-h, -h, z), new Vector3(h, -h, z), .05f, 5, graphite, false);
                b.Tube(new Vector3(-h, h, z), new Vector3(h, h, z), .05f, 5, graphite, false);
                b.Tube(new Vector3(-h, -h, z), new Vector3(-h, h, z), .05f, 5, graphite, false);
                b.Tube(new Vector3(h, -h, z), new Vector3(h, h, z), .05f, 5, graphite, false);
                foreach (float x in new[] { -h, h }) foreach (float y in new[] { -h, h })
                        b.Box(new Vector3(x, y, z), new Vector3(.2f, .2f, .2f), .02f, 0, graphite);
            }
            foreach (float x in new[] { -h, h }) foreach (float z in new[] { -3f, 0 })
                    b.Tube(new Vector3(x, -h, z), new Vector3(x, h, z + 3), .04f, 5, alloy, false);
            foreach (float y in new[] { -h, h }) foreach (float z in new[] { -3f, 0 })
                    b.Tube(new Vector3(-h, y, z), new Vector3(h, y, z + 3), .04f, 5, alloy, false);
            // Utility tray with two fluid lines on one side.
            b.Box(new Vector3(h + .14f, 0, 0), new Vector3(.06f, .34f, 5.9f), 0, 0, graphite);
            foreach (float y in new[] { -.08f, .08f }) b.Tube(new Vector3(h + .2f, y, -3), new Vector3(h + .2f, y, 3), .045f, 6, gold, false);
            return Save("Exterior Truss 6m", b);
        }

        // ---------------- Shared detail helpers ----------------

        // Quilted shield/blanket panels in the bays between frames. Panels are slightly raised
        // with real gaps, so seams catch light; material patchwork follows a fixed pattern.
        static void QuiltedBays(ArtMeshBuilder b, float r, float[] frames, int columns, int seed)
        {
            float step = 360f / columns;
            for (int bay = 0; bay + 1 < frames.Length; bay++)
            {
                float z0 = frames[bay] + .2f, z1 = frames[bay + 1] - .2f;
                int rows = z1 - z0 > 3 ? 2 : 1;
                for (int row = 0; row < rows; row++)
                {
                    float a = Mathf.Lerp(z0, z1, (float)row / rows) + (row > 0 ? .04f : 0);
                    float c = Mathf.Lerp(z0, z1, (float)(row + 1) / rows) - (row < rows - 1 ? .04f : 0);
                    for (int col = 0; col < columns; col++)
                    {
                        int h = (col * 7 + row * 3 + bay * 5 + seed) % 11;
                        var mat = h == 0 ? gold : h < 4 ? blanket : hull;
                        b.Patch(r, a, c, col * step + .9f, (col + 1) * step - .9f, h < 4 ? .045f : .03f, 3, mat);
                    }
                }
            }
        }

        static void Handrails(ArtMeshBuilder b, float r, float[] frames, float[] angles)
        {
            foreach (float deg in angles)
            {
                var radial = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
                for (int bay = 0; bay + 1 < frames.Length; bay++)
                {
                    float z0 = frames[bay] + .45f, z1 = frames[bay + 1] - .45f;
                    if (z1 - z0 < .8f) continue;
                    b.Tube(radial * (r + .3f) + Vector3.forward * z0, radial * (r + .3f) + Vector3.forward * z1, .028f, 6, gold);
                    foreach (float z in new[] { z0, (z0 + z1) * .5f, z1 })
                        b.Tube(radial * (r + .02f) + Vector3.forward * z, radial * (r + .3f) + Vector3.forward * z, .022f, 5, gold, false);
                }
            }
        }

        static void Conduits(ArtMeshBuilder b, float r, float z0, float z1, float deg, float clampSpacing)
        {
            foreach (float offset in new[] { -6f, 6f })
            {
                float a = (deg + offset) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                b.Tube(radial * (r + .17f) + Vector3.forward * z0, radial * (r + .17f) + Vector3.forward * z1, .07f, 8, alloy);
            }
            var center = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
            for (float z = z0 + .4f; z < z1; z += clampSpacing)
            {
                b.Push(center * (r + .12f) + Vector3.forward * z, Quaternion.LookRotation(Vector3.forward, center));
                b.Box(Vector3.zero, new Vector3(1.25f, .22f, .16f), .05f, .02f, graphite);
                b.Pop();
            }
        }

        // Parabolic-style dish on a mast. Local +Z of the rotation points away from the hull.
        static void Dish(ArtMeshBuilder b, Vector3 at, Quaternion rotation, float radius)
        {
            b.Push(at, rotation);
            b.Tube(Vector3.zero, new Vector3(0, 0, .9f), .06f, 8, alloy);
            b.Lathe(new[] { V(.88f, 0), V(.96f, radius * .55f), V(1.18f, radius), V(1.22f, radius), V(1.04f, radius * .5f), V(.98f, 0) }, 28, hull);
            b.Tube(new Vector3(0, 0, .98f), new Vector3(0, 0, 1.5f), .03f, 6, graphite);
            b.Lathe(new[] { V(1.5f, 0), V(1.5f, .07f), V(1.62f, .05f), V(1.62f, 0) }, 10, graphite);
            b.Pop();
        }

        // Four-nozzle reaction control quad on the hull surface.
        static void Rcs(ArtMeshBuilder b, float r, float z, float deg)
        {
            var radial = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
            b.Push(radial * (r + .02f) + Vector3.forward * z, Quaternion.LookRotation(radial, Vector3.forward));
            b.Box(new Vector3(0, 0, .2f), new Vector3(.55f, .55f, .4f), .1f, .04f, graphite);
            foreach (var dir in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right })
            {
                b.Push(new Vector3(0, 0, .22f) + dir * .27f, Quaternion.LookRotation(dir, Vector3.forward));
                b.Lathe(new[] { V(0, .06f), V(.06f, .07f), V(.22f, .13f), V(.22f, .11f), V(.07f, .045f), V(.07f, 0) }, 10, alloy);
                b.Pop();
            }
            b.Pop();
        }

        // Rewrites the mesh asset in place (same GUID) and the prefab root's material list.
        static string Save(string name, ArtMeshBuilder b, string prefabPath = null, string meshPath = null)
        {
            meshPath ??= Meshes + name + ".asset";
            prefabPath ??= Prefabs + name + ".prefab";
            var fresh = b.Make(name);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            int before = mesh != null ? mesh.triangles.Length / 3 : 0;
            if (mesh == null) { AssetDatabase.CreateAsset(fresh, meshPath); mesh = fresh; }
            else
            {
                mesh.Clear();
                mesh.indexFormat = fresh.indexFormat;
                mesh.SetVertices(fresh.vertices); mesh.SetNormals(fresh.normals); mesh.SetUVs(0, fresh.uv);
                mesh.subMeshCount = fresh.subMeshCount;
                for (int i = 0; i < fresh.subMeshCount; i++) mesh.SetTriangles(fresh.GetTriangles(i), i);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh); Object.DestroyImmediate(fresh);
            }
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            var renderer = root.GetComponent<MeshRenderer>();
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer.sharedMaterials = b.Materials.ToArray();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath); PrefabUtility.UnloadPrefabContents(root);
            return $"{name}: {before} -> {mesh.triangles.Length / 3} triangles, {b.Materials.Count} materials";
        }
    }
}
