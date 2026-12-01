using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // A cover-only model. No scene edits, runtime geometry, colliders or animation scripts.
    public static class StationFrontEndModel
    {
        public const string PrefabPath = "Assets/Prefabs/Environment/Station/Landmarks/FrontEnd Transit Station.prefab";
        const string MeshFolder = "Assets/Graphics/Meshes/Environment/Station/Landmarks/FrontEnd/";
        const string MaterialFolder = "Assets/Graphics/Materials/Environment/Station/Landmarks/FrontEnd/";
        static Material ceramic, graphite, alloy, titanium, orange, diffuser;
        static bool rebuildMeshes;

        public static GameObject Build()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) { Validate(existing); return existing; }
            InitializeMaterials();
            var root = new GameObject("FrontEnd Transit Station") { layer = 2 };
            try
            {
                Populate(root);
                Validate(root);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("FRONTEND_STATION_BUILT: " + TriangleCount(prefab) + " triangles, 6 materials; animate Orbital Ring.localRotation around Z.");
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        // Mesh assets are updated in place: their GUID/fileID and all existing prefab child
        // objects, animation targets and authored transform overrides remain intact.
        public static GameObject RebuildMeshes()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing == null) return Build();
            InitializeMaterials();
            var generated = new GameObject("FrontEnd mesh rebuild");
            GameObject contents = null;
            try
            {
                rebuildMeshes = true;
                Populate(generated);
                Validate(generated);
                contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                foreach (var source in generated.GetComponentsInChildren<MeshFilter>(true))
                {
                    var targetTransform = PreserveOrAdd(source.transform, generated.transform, contents.transform);
                    var target = targetTransform.GetComponent<MeshFilter>();
                    if (target == null) target = targetTransform.gameObject.AddComponent<MeshFilter>();
                    target.sharedMesh = source.sharedMesh;
                    var renderer = target.GetComponent<MeshRenderer>();
                    if (renderer == null) renderer = target.gameObject.AddComponent<MeshRenderer>();
                    // Submesh ordering can change as details change. Preserve the materials
                    // themselves while keeping each renderer's slots matched to its mesh.
                    renderer.sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }
                Validate(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("FRONTEND_STATION_MESHES_REBUILT: " + TriangleCount(contents) + " triangles; prefab hierarchy and mesh references preserved.");
                return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            finally
            {
                rebuildMeshes = false;
                if (contents != null) PrefabUtility.UnloadPrefabContents(contents);
                Object.DestroyImmediate(generated);
            }
        }

        // Add the rear modules without replacing existing objects targeted by scene animation.
        static Transform PreserveOrAdd(Transform source, Transform generated, Transform contents)
        {
            if (source == generated) return contents;
            var parent = PreserveOrAdd(source.parent, generated, contents);
            var existing = parent.Find(source.name);
            if (existing != null) return existing;
            var child = new GameObject(source.name) { layer = 2 }.transform;
            child.SetParent(parent, false);
            child.localPosition = source.localPosition;
            child.localRotation = source.localRotation;
            child.localScale = source.localScale;
            return child;
        }

        static void InitializeMaterials()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            ceramic = Surface("Ceramic Pressure Armor", new Color(.79f, .81f, .79f), .12f, .38f);
            graphite = Surface("Graphite Composite", new Color(.055f, .071f, .08f), .36f, .43f);
            alloy = Surface("Machined Edge Alloy", new Color(.62f, .64f, .63f), .85f, .70f);
            titanium = Surface("Satin Titanium", new Color(.25f, .285f, .30f), .72f, .54f);
            orange = Surface("Docking Safety Orange", new Color(.84f, .30f, .07f), .23f, .42f);
            diffuser = Surface("Warm White Diffuser", new Color(1, .90f, .71f), .05f, .30f, new Color(1.8f, 1.50f, 1.08f));

        }

        static void Populate(GameObject root)
        {
            // The animation controller should rotate only this transform about local Z.
            var rotating = new GameObject("Orbital Ring") { layer = 2 };
            rotating.transform.SetParent(root.transform, false);
            RingStructure(rotating.transform);
            RingArmor(rotating.transform);
            RingServices(rotating.transform);
            CentralDock(root.transform);
            Spokes(root.transform);
            Wings(root.transform);
            RearStation(root.transform);
        }

        static void RearStation(Transform parent)
        {
            var rear = new GameObject("Rear Station - Fixed Modules") { layer = 2 }.transform;
            rear.SetParent(parent, false);
            // A short transfer neck, two pressure vessels, one utility plant. Components
            // share measured collars and repeated fasteners instead of arbitrary greebles.
            var spine = new ArtMeshBuilder();
            BeveledArc(spine, 4.8f, 4.0f, 12, 148, 0, 360, 48, .12f, graphite);
            foreach (float z in new[] { 18f, 64f, 116f, 145f })
            {
                BeveledArc(spine, 7.2f, 4.6f, z-1.5f, z+1.5f, 0, 360, 48, .25f, titanium);
                BeveledArc(spine, 7.5f, 7.15f, z-.30f, z+.30f, 0, 360, 48, .08f, alloy);
            }
            foreach (var interval in new[] { new Vector2(6,22), new Vector2(58,72), new Vector2(110,120) })
                for (int i=0;i<4;i++)
                {
                    float a=45+i*90;
                    spine.Beam(Polar(8,a,interval.x),Polar(8,a,interval.y),.65f,titanium);
                    spine.Beam(Polar(8,a,interval.x),Polar(8,a+90,interval.y),.32f,alloy);
                }
            MeshChild("Transfer Spine and Couplings",spine,rear);
            PressureModule(rear,"Habitat Module A",40,36,11.8f);
            PressureModule(rear,"Habitat Module B",91,38,10.8f);
            PressureModule(rear,"Utility Plant",132,24,7.8f);

            var radiators=new ArtMeshBuilder();
            // One paired cooling array attached to the utility plant, with visible hinge
            // roots and support booms. It remains fixed while the front habitat ring rotates.
            foreach (int side in new[]{-1,1})
            {
                radiators.Beam(new Vector3(0,side*7,0),new Vector3(0,side*20,0),.72f,titanium);
                radiators.Beam(new Vector3(0,side*7,-5),new Vector3(0,side*18,0),.40f,alloy);
                Box(radiators,new Vector3(0,side*22,0),new Vector3(18,16,.7f),.25f,.09f,graphite);
                for(int column=0;column<6;column++)
                    for(int row=0;row<5;row++)
                        Box(radiators,new Vector3(-7.35f+column*2.94f,side*22-6.2f+row*3.1f,-.42f),
                            new Vector3(2.78f,2.92f,.17f),.06f,0,titanium);
                foreach(float x in new[]{-8.8f,8.8f})
                    Box(radiators,new Vector3(x,side*22,-.42f),new Vector3(.22f,15.8f,.25f),.04f,0,alloy);
                Box(radiators,new Vector3(0,side*14.1f,-.45f),new Vector3(17.8f,.25f,.25f),.04f,0,orange);
                Box(radiators,new Vector3(0,side*8,0),new Vector3(2.4f,2.8f,2.4f),.3f,.15f,alloy);
            }
            MeshChild("Utility Cooling Array",radiators,rear).localPosition=Vector3.forward*132;
        }

        static void PressureModule(Transform parent,string name,float z,float length,float radius)
        {
            var b=new ArtMeshBuilder();
            b.Barrel(radius-.22f,radius-1.5f,length,64,titanium);
            // Twelve consistent shell panels form an enclosed pressure vessel. Fine gaps
            // reveal the continuous inner hull; nothing is open to space between panels.
            for(int panel=0;panel<12;panel++)
            {
                float start=panel*30+.22f;
                BeveledArc(b,radius,radius-.30f,-length/2+2,length/2-2,start,start+29.56f,6,.075f,ceramic);
                if(panel%3==0)
                {
                    float angle=start+14.78f;
                    RadialBox(b,radius+.10f,angle,0,new Vector3(.28f,.22f,length-5),.03f,.03f,alloy);
                    foreach(float end in new[]{-length/2+3.2f,length/2-3.2f})
                        RadialBox(b,radius+.20f,angle,end,new Vector3(.70f,.35f,.75f),.08f,.06f,titanium);
                }
            }
            foreach(float end in new[]{-length/2+1,length/2-1})
            {
                BeveledArc(b,radius+.35f,radius-.6f,end-.5f,end+.5f,0,360,64,.16f,alloy);
                // Painted registration band at the coupling only, not a neon outline.
                BeveledArc(b,radius+.02f,radius-.30f,end-1.3f,end-.65f,25,115,18,.04f,orange);
            }
            // A small, repeated window cluster on the side of each habitat. The utility
            // plant uses solid service panels, making the module's function readable.
            foreach(int side in new[]{-1,1})
            {
                var q=Quaternion.Euler(0,side*90,0);
                var center=new Vector3(side*(radius+.04f),0,0);
                RotatedBox(b,center,q,new Vector3(length*.45f,2.8f,.45f),.20f,.08f,graphite);
                for(int window=0;window<4;window++)
                {
                    var c=center+new Vector3(side*.29f,0,(window-1.5f)*length*.10f);
                    RotatedBox(b,c,q,new Vector3(length*.075f,1.30f,.15f),.12f,0,
                        name=="Utility Plant"?titanium:diffuser);
                }
            }
            MeshChild(name,b,parent).localPosition=Vector3.forward*z;
        }

        static void RingStructure(Transform parent)
        {
            var b = new ArtMeshBuilder();
            b.Annulus(31.3f, 22.4f, -2.6f, 2.6f, 128, graphite);
            foreach (int face in new[] { -1, 1 })
            {
                // Continuous inner bearing and two outer service tracks provide depth from oblique views.
                BeveledArc(b, 23.15f, 22.1f, face * 3.0f - .32f, face * 3.0f + .32f,
                    0, 360, 64, 0, alloy);
                BeveledArc(b, 32.12f, 31.35f, face * 2.45f - .28f, face * 2.45f + .28f,
                    0, 360, 64, 0, titanium);
            }
            for (int segment = 0; segment < 12; segment++)
            {
                float angle = segment * 30f;
                BeveledArc(b, 32.3f, 31.62f, -.85f, .85f, angle + 1, angle + 29f, 4, .12f, alloy);
                // Mid-depth groove stays dark between the polished outer rails.
                RadialBox(b, 31.7f, angle, 0, new Vector3(.76f, 1.12f, 5.6f), .15f, .10f, titanium);
                foreach (int face in new[] { -1, 1 })
                    RadialBox(b, 23.0f, angle, face * 3.44f, new Vector3(1.1f, 1.2f, .34f), .14f, .07f, graphite);
            }
            MeshChild("Orbital Chassis and Tracks", b, parent);
        }

        static void RingArmor(Transform parent)
        {
            var b = new ArtMeshBuilder();
            for (int sector = 0; sector < 12; sector++)
            {
                // A 0.7-degree seam is approximately 33cm at the service ring, rather
                // than the old 1.4m black separation that read as a cartoon outline.
                float start = sector * 30f + .35f;
                float end = start + 29.3f;
                // The eight-sided radial cross section creates actual front, rear and radial bevels.
                BeveledArc(b, 31.6f, 23.55f, -3.25f, 3.25f, start, end, 4, .18f, ceramic);
                float a = sector * 30f + 15;
                foreach (int face in new[] { -1, 1 })
                {
                    BeveledArc(b, 30.4f, 30.08f, face * 3.36f - .09f, face * 3.36f + .09f,
                        start + 2, end - 2, 3, 0, titanium);
                    BeveledArc(b, 24.6f, 24.28f, face * 3.36f - .09f, face * 3.36f + .09f,
                        start + 2, end - 2, 3, 0, alloy);
                }
                if (sector % 4 == 0)
                {
                    // Three restrained registration stripes preserve the original orange
                    // identity; machined mounting clips still read as separate hardware.
                    foreach (int face in new[] { -1, 1 })
                        RadialBox(b, 27.5f, a, face * 3.38f, new Vector3(.72f, 6.6f, .14f), .04f, 0, orange);
                    foreach (float radius in new[] { 24.3f, 30.7f })
                        foreach (int face in new[] { -1, 1 })
                        {
                            RadialBox(b, radius, a, face * 3.47f, new Vector3(1.2f, 1.0f, .40f), .13f, .07f, titanium);
                            RadialBox(b, radius, a, face * 3.73f, new Vector3(.40f, .32f, .13f), .04f, .02f, orange);
                        }
                }
            }
            MeshChild("Beveled Pressure Armor", b, parent);
        }

        static void RingServices(Transform parent)
        {
            var b = new ArtMeshBuilder();
            for (int sector = 0; sector < 12; sector++)
            {
                float a = sector * 30f + 15f;
                if (sector % 4 == 1)
                {
                    ServiceBox(b, 27.15f, a, -3.51f, new Vector3(5.9f, 3.7f, .42f), .42f, .08f, graphite);
                    for (int fin = 0; fin < 5; fin++)
                        ServiceBox(b, 27.15f, a, -3.81f, new Vector3(.48f, 2.9f, .42f), .09f, .08f,
                            fin % 2 == 0 ? titanium : alloy, (fin - 2) * 1.05f);
                }
                else if (sector % 4 == 2)
                {
                    ServiceBox(b, 27.15f, a, -3.48f, new Vector3(5.9f, 3.8f, .38f), .48f, .07f, graphite);
                    foreach (int leaf in new[] { -1, 1 })
                    {
                        ServiceBox(b, 27.15f, a, -3.78f, new Vector3(2.5f, 3.18f, .42f), .35f, .09f, titanium, leaf * 1.42f);
                        ServiceBox(b, 27.15f, a, -4.03f, new Vector3(.17f, 1.35f, .20f), .04f, .04f, alloy, leaf * .55f);
                    }
                }
                else if (sector % 4 == 3)
                {
                    ServiceBox(b, 27.15f, a, -3.5f, new Vector3(5.8f, 3.4f, .38f), .4f, .07f, alloy);
                    ServiceBox(b, 27.15f, a, -3.75f, new Vector3(5.3f, 2.9f, .32f), .35f, .07f, ceramic);
                    ServiceBox(b, 27.9f, a, -3.98f, new Vector3(3.6f, .26f, .18f), .05f, .035f, graphite);
                    ServiceBox(b, 26.6f, a, -3.98f, new Vector3(1.0f, .62f, .18f), .10f, .035f, orange, 1.6f);
                }
                foreach (float offset in new[] { -3.2f, 3.2f })
                    ServiceBox(b, 27.2f, a, -3.48f, new Vector3(.22f, 2.8f, .20f), .04f, .04f, alloy, offset);
                // Recessed warm guidance windows. They do not become a continuous neon outline.
                ServiceBox(b, 29.2f, a, -3.55f, new Vector3(3.15f, .48f, .34f), .09f, .06f, graphite);
                ServiceBox(b, 29.2f, a, -3.75f, new Vector3(2.6f, .18f, .14f), .035f, .025f, diffuser);
                // Rear service plate has lower density than the hero-facing front.
                ServiceBox(b, 27.2f, a, 3.5f, new Vector3(4.6f, 2.5f, .36f), .32f, .07f, titanium);
                ServiceBox(b, 27.2f, a, 3.74f, new Vector3(3.4f, .22f, .15f), .04f, .03f, graphite);
            }
            MeshChild("Service Hatches and Warm Guidance", b, parent);
        }

        static void CentralDock(Transform parent)
        {
            var b = new ArtMeshBuilder();
            b.Barrel(4.85f, 4.15f, 25, 64, ceramic);
            foreach (float z in new[] { -9.7f, -3.9f, 3.9f, 9.7f })
                BeveledArc(b, 5.15f, 4.67f, z - .32f, z + .32f, 0, 360, 32, .13f, titanium);
            for (int rib = 0; rib < 8; rib++)
            {
                float a = rib * 45;
                RadialBox(b, 4.82f, a, 0, new Vector3(.65f, .34f, 17.6f), .08f, .08f, alloy);
                RadialBox(b, 4.95f, a, 5.6f, new Vector3(1.0f, .32f, 2.2f), .13f, .07f, graphite);
            }
            foreach (int face in new[] { -1, 1 })
            {
                float f = face;
                BeveledArc(b, 6.7f, 4.8f, f * 10.5f - .65f, f * 10.5f + .65f, 0, 360, 32, 0, graphite);
                BeveledArc(b, 6.15f, 4.30f, f * 12.1f - .6f, f * 12.1f + .6f, 0, 360, 32, .24f, alloy);
                BeveledArc(b, 5.52f, 3.7f, f * 13.7f - .9f, f * 13.7f + .9f, 0, 360, 32, .25f, ceramic);
                BeveledArc(b, 4.9f, 3.55f, f * 15 - .45f, f * 15 + .45f, 0, 360, 32, 0, titanium);
                BeveledArc(b, 3.88f, 3.52f, f * 15.3f - .18f, f * 15.3f + .18f, 0, 360, 32, 0, alloy);
                // The sealed pressure hatch is recessed behind the forward coupling ring.
                var doorCenter = new Vector3(0, 0, f * 14.7f);
                Box(b, doorCenter, new Vector3(5.5f, 5.5f, .24f), 1.05f, .055f, graphite);
                foreach (int leaf in new[] { -1, 1 })
                    Box(b, doorCenter + new Vector3(leaf * 1.13f, 0, f * .22f), new Vector3(2.08f, 4.55f, .30f), .55f, .075f, titanium);
                Box(b, doorCenter + new Vector3(0, 1.35f, f * .41f), new Vector3(3.2f, .28f, .15f), .05f, .03f, orange);
                for (int jaw = 0; jaw < 8; jaw++)
                {
                    float a = jaw * 45 + 22.5f;
                    RadialBox(b, 5.8f, a, f * 12.9f, new Vector3(1.02f, 1.58f, 2.5f), .18f, .12f, titanium);
                    RadialBox(b, 5.8f, a, f * 14.25f, new Vector3(.72f, 1.05f, .36f), .12f, .075f, alloy);
                    RadialBox(b, 5.8f, a, f * 14.49f, new Vector3(.22f, .32f, .12f), .03f, .02f, orange);
                    BeveledArc(b, 4.68f, 4.49f, f * 15.52f - .07f, f * 15.52f + .07f,
                        a - 10, a + 10, 3, 0, diffuser);
                }
            }
            MeshChild("Central Dock", b, parent);
        }

        static void Spokes(Transform parent)
        {
            var b = new ArtMeshBuilder();
            // Fixed bearing sits behind the rotating ring, so the structural struts remain believable in motion.
            BeveledArc(b, 23.5f, 21.6f, 3.95f, 5.35f, 0, 360, 64, .22f, titanium);
            BeveledArc(b, 22.0f, 21.4f, 4.15f, 4.95f, 0, 360, 64, 0, alloy);
            for (int spoke = 0; spoke < 6; spoke++)
            {
                float a = spoke * 60 + 30;
                Vector3 radial = Polar(1, a, 0);
                Vector3 tangent = new Vector3(-radial.y, radial.x, 0);
                foreach (int edge in new[] { -1, 1 })
                {
                    b.Beam(radial * 5.0f + tangent * edge * .65f + Vector3.forward * 5.0f,
                        radial * 22.3f + tangent * edge * 1.2f + Vector3.forward * 5.0f, .70f, graphite);
                    b.Beam(radial * 5.0f + tangent * edge * .65f + Vector3.forward * 6.3f,
                        radial * 22.3f + tangent * edge * 1.2f + Vector3.forward * 6.3f, .44f, alloy);
                }
                for (int brace = 0; brace < 4; brace++)
                {
                    float r = 6 + brace * 3.8f;
                    b.Beam(radial * r - tangent + Vector3.forward * 5.0f,
                        radial * (r + 3.5f) + tangent + Vector3.forward * 5.0f, .32f, alloy);
                    b.Beam(radial * (r + 3.5f) - tangent + Vector3.forward * 5.0f,
                        radial * r + tangent + Vector3.forward * 6.3f, .24f, titanium);
                }
                RadialBox(b, 21.2f, a, 4.35f, new Vector3(3.8f, 2.8f, 1.2f), .4f, .18f, graphite);
                RadialBox(b, 21.2f, a, 3.58f, new Vector3(2.5f, 1.5f, .45f), .2f, .09f, ceramic);
            }
            MeshChild("Spokes and Bearings", b, parent);
        }

        static void Wings(Transform parent)
        {
            var b = new ArtMeshBuilder();
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int y in new[] { -1, 1 })
                {
                    b.Beam(new Vector3(side * 22, y * 4, 6.7f), new Vector3(side * 38, y * 4, 6.7f), .85f, graphite);
                    b.Beam(new Vector3(side * 22, y * 4, 6.7f), new Vector3(side * 38, -y * 4, 6.7f), .42f, alloy);
                }
                Box(b, new Vector3(side * 44, 0, 6.7f), new Vector3(12.6f, 30.7f, 1.15f), .70f, .18f, graphite);
                foreach (float dx in new[] { -6.1f, 6.1f })
                    Box(b, new Vector3(side * 44 + dx, 0, 6.0f), new Vector3(.42f, 29.7f, .42f), .08f, .08f, alloy);
                foreach (float y in new[] { -14.9f, 14.9f })
                {
                    Box(b, new Vector3(side * 44, y, 6.0f), new Vector3(12.0f, .48f, .48f), .10f, .09f, titanium);
                    Box(b, new Vector3(side * 44 + 4.6f, y, 5.7f), new Vector3(.70f, .30f, .12f), .04f, .02f, orange);
                }
                for (int row = 0; row < 9; row++)
                    for (int column = 0; column < 4; column++)
                    {
                        Vector3 cell = new Vector3(side * 44 - 4.35f + column * 2.9f, -12.5f + row * 3.12f, 5.94f);
                        Box(b, cell, new Vector3(2.64f, 2.84f, .26f), .22f, .055f,
                            (row + column) % 3 == 0 ? graphite : titanium);
                        Box(b, cell + new Vector3(0, 0, -.18f), new Vector3(2.25f, .065f, .12f), .015f, .02f, alloy);
                    }
                Box(b, new Vector3(side * 44, 0, 5.4f), new Vector3(.45f, 29.0f, .38f), .08f, .07f, ceramic);
                foreach (float y in new[] { -10.5f, 0, 10.5f })
                {
                    Box(b, new Vector3(side * 44, y, 5.12f), new Vector3(1.55f, .9f, .3f), .16f, .06f, graphite);
                    Box(b, new Vector3(side * 44, y, 4.91f), new Vector3(.62f, .18f, .15f), .04f, .03f, diffuser);
                }
            }
            MeshChild("Radiator Wings", b, parent);
        }

        static Vector3 Polar(float radius, float degrees, float z)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius, z);
        }

        static void BeveledArc(ArtMeshBuilder b, float outer, float inner, float back, float front,
            float start, float end, int steps, float bevel, Material material)
        {
            steps = Mathf.Max(steps, Mathf.CeilToInt((end - start) / (outer >= 20 ? 3f : 5f)));
            if (bevel <= .001f)
            {
                SimpleArc(b, outer, inner, back, front, start, end, steps, material);
                return;
            }
            bevel = Mathf.Min(bevel, (outer - inner) * .4f, (front - back) * .4f);
            var section = new[] { new Vector2(outer - bevel, front), new Vector2(inner + bevel, front),
                new Vector2(inner, front - bevel), new Vector2(inner, back + bevel),
                new Vector2(inner + bevel, back), new Vector2(outer - bevel, back),
                new Vector2(outer, back + bevel), new Vector2(outer, front - bevel) };
            Vector3 P(int corner, float angle) => Polar(section[corner].x, angle, section[corner].y);
            Vector2 center = new Vector2((outer + inner) * .5f, (front + back) * .5f);
            for (int step = 0; step < steps; step++)
            {
                float a = Mathf.Lerp(start, end, (float)step / steps);
                float c = Mathf.Lerp(start, end, (float)(step + 1) / steps);
                for (int corner = 0; corner < section.Length; corner++)
                {
                    int next = (corner + 1) % section.Length;
                    Vector2 n = (section[corner] + section[next]) * .5f - center;
                    Vector3 normal = Polar(n.x, (a + c) * .5f, n.y);
                    b.Face(new[] { P(corner, a), P(corner, c), P(next, c), P(next, a) }, material, normal);
                }
            }
            if (end - start < 359.9f)
            {
                b.Face(Enumerable.Range(0, section.Length).Select(i => P(i, start)).ToArray(), material, Polar(1, start - 90, 0));
                b.Face(Enumerable.Range(0, section.Length).Select(i => P(i, end)).ToArray(), material, Polar(1, end + 90, 0));
            }
        }

        static void SimpleArc(ArtMeshBuilder b, float outer, float inner, float back, float front,
            float start, float end, int steps, Material material)
        {
            for (int step = 0; step < steps; step++)
            {
                float a = Mathf.Lerp(start, end, (float)step / steps);
                float c = Mathf.Lerp(start, end, (float)(step + 1) / steps);
                var n = Polar(1, (a + c) * .5f, 0);
                b.Face(new[] { Polar(outer, a, front), Polar(outer, c, front), Polar(inner, c, front), Polar(inner, a, front) }, material, Vector3.forward);
                b.Face(new[] { Polar(outer, a, back), Polar(outer, c, back), Polar(inner, c, back), Polar(inner, a, back) }, material, Vector3.back);
                b.Face(new[] { Polar(outer, a, back), Polar(outer, c, back), Polar(outer, c, front), Polar(outer, a, front) }, material, n);
                b.Face(new[] { Polar(inner, a, back), Polar(inner, c, back), Polar(inner, c, front), Polar(inner, a, front) }, material, -n);
            }
            if (end - start < 359.9f)
            {
                b.Face(new[] { Polar(inner, start, back), Polar(outer, start, back), Polar(outer, start, front), Polar(inner, start, front) }, material, Polar(1, start - 90, 0));
                b.Face(new[] { Polar(inner, end, back), Polar(outer, end, back), Polar(outer, end, front), Polar(inner, end, front) }, material, Polar(1, end + 90, 0));
            }
        }

        static void Box(ArtMeshBuilder b, Vector3 center, Vector3 size, float cut, float bevel, Material material)
            => RotatedBox(b, center, Quaternion.identity, size, cut, bevel, material);

        static void ServiceBox(ArtMeshBuilder b, float radius, float angle, float z, Vector3 size,
            float cut, float bevel, Material material, float tangentOffset = 0)
        {
            // Hatches are secondary equipment with quieter faces and shallower edges,
            // not the oversized dark plaques that previously dominated every armor tile.
            radius = 27.15f + (radius - 27.15f) * .76f;
            z = Mathf.Sign(z) * (3.25f + (Mathf.Abs(z) - 3.25f) * .70f);
            RadialBox(b, radius, angle, z, new Vector3(size.x * .76f, size.y * .76f, size.z * .70f),
                cut * .76f, bevel * .70f, material, tangentOffset * .76f);
        }

        static void RadialBox(ArtMeshBuilder b, float radius, float angle, float z, Vector3 size,
            float cut, float bevel, Material material, float tangentOffset = 0)
        {
            var rotation = Quaternion.Euler(0, 0, angle - 90);
            var center = Polar(radius, angle, z) + rotation * new Vector3(tangentOffset, 0, 0);
            RotatedBox(b, center, rotation, size, cut, bevel, material);
        }

        static void RotatedBox(ArtMeshBuilder b, Vector3 center, Quaternion rotation, Vector3 size,
            float cut, float bevel, Material material)
        {
            cut = Mathf.Clamp(cut, .00001f, Mathf.Min(size.x, size.y) * .45f);
            // Millimetre-thick face details need clipped corners, not another ring of bevel polygons.
            bevel = size.z < .30f ? 0 : Mathf.Clamp(bevel, 0, Mathf.Min(size.z * .4f, Mathf.Min(size.x, size.y) * .2f));
            Vector2[] Octagon(float width, float height, float corner) => new[] {
                new Vector2(-width/2+corner,-height/2), new Vector2(width/2-corner,-height/2),
                new Vector2(width/2,-height/2+corner), new Vector2(width/2,height/2-corner),
                new Vector2(width/2-corner,height/2), new Vector2(-width/2+corner,height/2),
                new Vector2(-width/2,height/2-corner), new Vector2(-width/2,-height/2+corner) };
            var outer = Octagon(size.x, size.y, cut);
            var inner = Octagon(size.x - 2 * bevel, size.y - 2 * bevel, Mathf.Max(.000001f, cut - bevel * .5f));
            Vector3[] At(Vector2[] points, float z) => points.Select(p => center + rotation * new Vector3(p.x, p.y, z)).ToArray();
            var front = At(inner, size.z / 2);
            var rear = At(inner, -size.z / 2);
            var outerFront = At(outer, size.z / 2 - bevel);
            var outerRear = At(outer, -size.z / 2 + bevel);
            b.Face(front, material, rotation * Vector3.forward);
            b.Face(rear, material, rotation * Vector3.back);
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                Vector3 n = rotation * new Vector3(outer[j].y - outer[i].y, outer[i].x - outer[j].x, 0).normalized;
                b.Face(new[] { outerFront[i], outerFront[j], outerRear[j], outerRear[i] }, material, n);
                if (bevel > 0)
                {
                    b.Face(new[] { front[i], front[j], outerFront[j], outerFront[i] }, material, n + rotation * Vector3.forward);
                    b.Face(new[] { outerRear[i], outerRear[j], rear[j], rear[i] }, material, n + rotation * Vector3.back);
                }
            }
        }

        static Material Surface(string name, Color color, float metallic, float smoothness, Color emission = default)
        {
            string path = MaterialFolder + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is unavailable.");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0)
            {
                material.SetColor("_EmissionColor", emission);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Transform MeshChild(string name, ArtMeshBuilder builder, Transform parent)
        {
            var mesh = builder.Make("FrontEnd " + name);
            SmoothCurvatureNormals(mesh);
            string path = MeshFolder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                if (rebuildMeshes)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    EditorUtility.SetDirty(existing);
                }
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            var child = new GameObject(name) { layer = 2 };
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = builder.Materials.ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return child.transform;
        }

        static void SmoothCurvatureNormals(Mesh mesh)
        {
            // ArtMeshBuilder intentionally emits separate vertices per flat face. Weld
            // normals only across shallow angular changes within one material. This
            // smooths the continuous circular tracks and barrel without rounding the
            // 45/90-degree armor, bevel or hatch boundaries, or editing the shared builder.
            var vertices = mesh.vertices;
            var originals = mesh.normals;
            var normals = (Vector3[])originals.Clone();
            var materialAtVertex = new int[vertices.Length];
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                foreach (int index in mesh.GetTriangles(submesh)) materialAtVertex[index] = submesh;
            var groups = new Dictionary<(int, int, int, int), List<int>>();
            for (int index = 0; index < vertices.Length; index++)
            {
                var p = vertices[index];
                var key = (Mathf.RoundToInt(p.x * 10000), Mathf.RoundToInt(p.y * 10000),
                    Mathf.RoundToInt(p.z * 10000), materialAtVertex[index]);
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new List<int>();
                    groups.Add(key, group);
                }
                group.Add(index);
            }
            float creaseLimit = Mathf.Cos(25 * Mathf.Deg2Rad);
            foreach (var group in groups.Values)
                foreach (int index in group)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (int adjacent in group)
                        if (Vector3.Dot(originals[index], originals[adjacent]) >= creaseLimit)
                            sum += originals[adjacent];
                    if (sum.sqrMagnitude > .00001f) normals[index] = sum.normalized;
                }
            mesh.normals = normals;
            mesh.RecalculateTangents();
        }

        static int TriangleCount(GameObject root) => root.GetComponentsInChildren<MeshFilter>(true)
            .Sum(filter => filter.sharedMesh != null ? filter.sharedMesh.triangles.Length / 3 : 0);

        static void Validate(GameObject root)
        {
            int triangles = TriangleCount(root);
            if (triangles >= 90000) throw new InvalidOperationException("FrontEnd station exceeds 90000 triangles: " + triangles);
            if (root.GetComponentsInChildren<Collider>(true).Length > 0)
                throw new InvalidOperationException("FrontEnd station must not contain colliders.");
            int materialCount = root.GetComponentsInChildren<MeshRenderer>(true).SelectMany(renderer => renderer.sharedMaterials).Distinct().Count();
            if (materialCount > 6) throw new InvalidOperationException("FrontEnd station exceeds six materials.");
            if (root.transform.Find("Orbital Ring") == null || root.transform.Find("Central Dock") == null)
                throw new InvalidOperationException("FrontEnd station is missing its independently animated ring or fixed central dock.");
        }
    }
}
