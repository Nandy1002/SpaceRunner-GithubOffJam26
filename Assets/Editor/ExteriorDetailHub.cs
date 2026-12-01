using UnityEditor;
using UnityEngine;

namespace SpaceRunner.Editor
{
    public static partial class ExteriorDetailPass
    {
        const string HubPrefab = "Assets/Prefabs/Environment/Station/Landmarks/Transit Hub 64m.prefab";
        const string HubMeshes = "Assets/Graphics/Meshes/Environment/Station/Landmarks/";
        const string HubDetailChild = "Solar Arrays and Lit Windows";

        // Rotating habitat ring (radius 22.4-31.6 m), six spokes, docking core and two solar wings.
        // Split in two meshes so each renderer keeps at most four materials (landmark rule).
        // Mirror a front-face profile to the rear face; reversing keeps the outward orientation.
        static Vector2[] Mirror(Vector2[] profile)
        {
            var result = System.Array.ConvertAll(profile, q => V(-q.x, q.y));
            System.Array.Reverse(result);
            return result;
        }

        static string TransitHub()
        {
            var core = new ArtMeshBuilder();
            var detail = new ArtMeshBuilder();
            var ring = new[] { V(-2.7f, 22.4f), V(-3.1f, 22.8f), V(-3.1f, 30.9f), V(-2.7f, 31.6f), V(2.7f, 31.6f), V(3.1f, 30.9f), V(3.1f, 22.8f), V(2.7f, 22.4f), V(-2.7f, 22.4f) };
            var joint = new[] { V(-2.3f, 23.3f), V(-2.5f, 23.6f), V(-2.5f, 30.3f), V(-2.3f, 30.8f), V(2.3f, 30.8f), V(2.5f, 30.3f), V(2.5f, 23.6f), V(2.3f, 23.3f), V(-2.3f, 23.3f) };
            for (int s = 0; s < 12; s++)
            {
                float a0 = s * 30 + 1.4f, a1 = s * 30 + 28.6f;
                core.Lathe(ring, 14, hull, a0, a1);
                core.Lathe(joint, 2, graphite, s * 30 - 1.6f, s * 30 + 1.6f);
                // Raised shield panels on the outer face.
                for (int p = 0; p < 6; p++)
                {
                    float d0 = a0 + .5f + p * 4.5f, d1 = d0 + 4.0f;
                    foreach (var (z0, z1) in new[] { (-2.45f, -.15f), (.15f, 2.45f) })
                        core.Patch(31.6f, z0, z1, d0, d1, .07f, 2, hull);
                }
                if (s % 3 == 0) core.Lathe(Band(0, 3.15f, 31.6f, .12f), 2, orange, a0 + 12.6f, a0 + 14.6f);
                // Raised plates on both flat side faces (two radial rows, three plates per sector).
                foreach (int face in new[] { -1, 1 })
                    foreach (var (r0, r1) in new[] { (23.3f, 26.85f), (27.15f, 30.5f) })
                        for (int p = 0; p < 3; p++)
                        {
                            float d0 = a0 + .6f + p * 9.1f, d1 = d0 + 8.5f;
                            var mat = hull;
                            var plate = new[] { V(3.1f, r1), V(3.17f, r1 - .05f), V(3.17f, r0 + .05f), V(3.1f, r0) };
                            core.Lathe(face > 0 ? plate : Mirror(plate), 2, mat, d0, d1);
                        }
                // Side-face window row near the outer rim.
                foreach (int face in new[] { -1, 1 })
                    for (float d = a0 + 1.2f; d < a1 - 1; d += 2.2f)
                    {
                        var win = new[] { V(3.12f, 30.85f), V(3.2f, 30.85f - .02f), V(3.2f, 30.6f), V(3.12f, 30.58f) };
                        detail.Lathe(face > 0 ? win : Mirror(win), 1, glow, d, d + .9f);
                    }
                // Two rows of lit windows (scale cue) on the outer face, plus one on the inner face.
                for (float d = a0 + 1.2f; d < a1 - 1; d += 1.5f)
                {
                    foreach (float z in new[] { -1.55f, 1.55f })
                        detail.Lathe(new[] { V(z - .32f, 31.66f), V(z - .32f, 31.76f), V(z + .32f, 31.76f), V(z + .32f, 31.66f) }, 1, glow, d, d + .6f);
                    detail.Lathe(new[] { V(.3f, 22.34f), V(.3f, 22.26f), V(-.3f, 22.26f), V(-.3f, 22.34f) }, 1, glow, d, d + .6f);
                }
            }
            // Spokes: pressurised tube, two conduits and end collars.
            for (int k = 0; k < 6; k++)
            {
                float angle = (k * 60 + 30) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var tangent = new Vector3(-radial.y, radial.x, 0);
                core.Tube(radial * 4.4f, radial * 22.6f, .85f, 20, hull);
                foreach (int side in new[] { -1, 1 })
                    core.Tube(radial * 5f + tangent * side * 1.05f, radial * 22f + tangent * side * 1.05f, .2f, 8, alloy);
                foreach (float r in new[] { 5.2f, 12f, 21.6f })
                    core.Tube(radial * (r - .25f), radial * (r + .25f), 1.02f, 20, graphite);
            }
            // Docking core with tapered berthing cones at both ends.
            core.Lathe(new[] { V(-15, 0), V(-15, 1.6f), V(-14.6f, 2f), V(-14f, 2f), V(-13.2f, 3.6f), V(-12.6f, 4.4f), V(-11.8f, 4.6f), V(11.8f, 4.6f), V(12.6f, 4.4f), V(13.2f, 3.6f), V(14f, 2f), V(14.6f, 2f), V(15, 1.6f), V(15, 0) }, 64, hull);
            foreach (float z in new[] { -9.5f, -5.2f, -1.1f, 1.1f, 5.2f, 9.5f }) core.Lathe(Band(z, .3f, 4.6f, .16f), 64, graphite);
            foreach (var (z0, z1) in new[] { (-9.1f, -5.6f), (5.6f, 9.1f) })
                for (int c = 0; c < 16; c++)
                    core.Patch(4.6f, z0, z1, c * 22.5f + .8f, (c + 1) * 22.5f - .8f, .04f, 3, c % 5 == 0 ? graphite : hull);
            core.Lathe(new[] { V(-1.1f, 4.6f), V(-1.1f, 5.4f), V(1.1f, 5.4f), V(1.1f, 4.6f) }, 64, graphite);
            foreach (int side in new[] { -1, 1 })
                core.Lathe(side < 0 ? new[] { V(-15.4f, 0), V(-15.4f, 1.3f), V(-15f, 1.45f) } : new[] { V(15f, 1.45f), V(15.4f, 1.3f), V(15.4f, 0) }, 32, alloy);
            // Wing arms from the ring to the arrays.
            foreach (int side in new[] { -1, 1 })
                foreach (float y in new[] { -5f, 5f })
                {
                    core.Tube(new Vector3(side * 31.2f, y, 0), new Vector3(side * 38.4f, y, 0), .45f, 12, graphite);
                    core.Tube(new Vector3(side * 31.4f, y, 0), new Vector3(side * 38.2f, -y * .2f, 0), .22f, 8, alloy);
                }
            // Solar wings: central mast, two cell blankets split into hinged panels, gold end boxes.
            foreach (int side in new[] { -1, 1 })
            {
                float mx = side * 44;
                detail.Tube(new Vector3(mx, -15.6f, 0), new Vector3(mx, 15.6f, 0), .3f, 10, graphite);
                detail.Box(new Vector3(mx - side * 5.6f, 0, 0), new Vector3(1.2f, 2.4f, 1.2f), .2f, .08f, graphite);
                foreach (int half in new[] { -1, 1 })
                {
                    float cx = mx + half * 3.2f;
                    for (int p = 0; p < 12; p++)
                    {
                        float y = -14.3f + p * 2.6f;
                        detail.Box(new Vector3(cx, y, 0), new Vector3(5.0f, 2.48f, .05f), .02f, .01f, solar);
                        // Bus bars split each panel into cell strings; they keep the array readable against space.
                        foreach (float face in new[] { -.032f, .032f })
                        {
                            detail.Box(new Vector3(cx, y + 1.22f, face), new Vector3(5.0f, .05f, .012f), 0, 0, gold);
                            for (int c = 1; c < 4; c++)
                                detail.Box(new Vector3(cx - 2.5f + c * 1.25f, y, face), new Vector3(.03f, 2.4f, .012f), 0, 0, gold);
                        }
                    }
                    foreach (float y in new[] { -15.75f, 15.75f })
                        detail.Box(new Vector3(cx, y, 0), new Vector3(5.2f, .55f, .55f), .08f, .04f, gold);
                    // Light edge frame so the dark blanket keeps a silhouette against space.
                    foreach (float ex in new[] { cx - 2.58f, cx + 2.58f })
                        detail.Box(new Vector3(ex, 0, 0), new Vector3(.16f, 31.2f, .09f), 0, 0, gold);
                    detail.Tube(new Vector3(cx + half * 2.55f, -15.5f, 0), new Vector3(cx + half * 2.55f, 15.5f, 0), .05f, 6, graphite, false);
                }
            }
            string result = Save("Transit Hub 64m", core, HubPrefab, HubMeshes + "Transit Hub 64m.asset");
            // Detail mesh as a child renderer.
            string detailPath = HubMeshes + "Transit Hub 64m Arrays and Windows.asset";
            var mesh = detail.Make("Transit Hub 64m Arrays and Windows");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(detailPath);
            if (existing != null) AssetDatabase.DeleteAsset(detailPath);
            AssetDatabase.CreateAsset(mesh, detailPath);
            var root = PrefabUtility.LoadPrefabContents(HubPrefab);
            var child = root.transform.Find(HubDetailChild);
            if (child == null)
            {
                child = new GameObject(HubDetailChild) { layer = root.layer, isStatic = true }.transform;
                child.SetParent(root.transform, false);
                child.gameObject.AddComponent<MeshFilter>(); child.gameObject.AddComponent<MeshRenderer>();
            }
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            child.GetComponent<MeshRenderer>().sharedMaterials = detail.Materials.ToArray();
            PrefabUtility.SaveAsPrefabAsset(root, HubPrefab); PrefabUtility.UnloadPrefabContents(root);
            return result + $"; arrays/windows child {mesh.triangles.Length / 3} triangles, {detail.Materials.Count} materials";
        }
    }
}
