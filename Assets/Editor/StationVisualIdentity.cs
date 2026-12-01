using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Offline composition pass. The game uses the saved scenes and replaceable assets.
    public static class StationVisualIdentity
    {
        const string Log = "Logs/VisualIdentity/";
        const string Mats = "Assets/Graphics/Materials/Environment/Station/";
        static string[] Scenes => AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset").stages.Select(s => s.sceneName).ToArray();
        static string ScenePath(string n) => n == "TutorialGreybox" ? "Assets/_Scenes/TutorialGreybox.unity" : "Assets/_Scenes/Campaign/" + n + ".unity";

        public static void ApplyAll()
        {
            Directory.CreateDirectory(Log);
            var before = Snapshot();
            StationLandmarks.ApplyAll();
            StationEquipmentRefinement.ApplyAll();
            StationTypography.ApplyAll();
            ApplyLook();
            var after = Snapshot();
            foreach (var item in before)
                if (!after.TryGetValue(item.Key, out string value) || value != item.Value)
                    throw new InvalidOperationException("Gameplay collider or existing label pose changed: " + item.Key);
            if (after.Count(k => k.Key.Contains("/COLLIDER/")) != before.Count(k => k.Key.Contains("/COLLIDER/")))
                throw new InvalidOperationException("Decorative pass changed collision count.");
            File.WriteAllLines(Log + "preservation.txt", new[]{"All " + before.Count + " original collider definitions and world-label poses preserved across ten scenes."});
            RefreshReflections();
            CampaignAuthoring.Audit();
            CampaignAuthoring.CapturePreviews();
            CaptureMenuBackground();
            StationArtReview.CaptureReview();
            CaptureDetails();
            Debug.Log("STATION_VISUAL_IDENTITY_COMPLETE");
        }

        static Dictionary<string, string> Snapshot()
        {
            var values = new Dictionary<string, string>();
            foreach (var name in Scenes)
            {
                EditorSceneManager.OpenScene(ScenePath(name));
                foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
                {
                    string key = name + "/COLLIDER/" + GlobalObjectId.GetGlobalObjectIdSlow(c);
                    string shape = c switch {
                        BoxCollider b => b.center.ToString("R") + b.size.ToString("R"),
                        CapsuleCollider a => a.center.ToString("R") + a.radius.ToString("R") + a.height.ToString("R") + a.direction,
                        SphereCollider s => s.center.ToString("R") + s.radius.ToString("R"),
                        MeshCollider m => AssetDatabase.GetAssetPath(m.sharedMesh) + m.convex,
                        _ => c.GetType().FullName
                    };
                    values[key] = c.enabled + "/" + c.isTrigger + "/" + c.gameObject.layer + "/" + shape + c.transform.localToWorldMatrix.ToString("R");
                }
                foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                    values[name + "/LABEL/" + GlobalObjectId.GetGlobalObjectIdSlow(t)] = t.transform.localToWorldMatrix.ToString("R");
            }
            return values;
        }

        static Material Material(string name, Color color, float metallic, float smoothness)
        {
            string path = Mats + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true }; AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Metallic", metallic); mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat); return mat;
        }

        public static void ApplyLook()
        {
            var powder = Material("Station Powder Coat", new Color(.90f,.91f,.88f), .04f, 1);
            // Existing texture: R=0 (paint), A=57..81/255 (subtle roughness variation).
            powder.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Graphics/Textures/PowderCoat/PowderCoat_MetallicSmoothness.png"));
            powder.EnableKeyword("_METALLICSPECGLOSSMAP");
            Material("Graphite Frame", new Color(.18f,.20f,.22f), .48f,.48f);
            Material("Brushed Edge", new Color(.59f,.60f,.60f), .75f,.68f);
            Material("Deck Plate Titanium", new Color(.25f,.27f,.28f), .32f,.45f);
            Material("Station Deck", new Color(.28f,.29f,.30f), .25f,.42f);
            var orange = Material("Safety Orange", new Color(.84f,.36f,.105f), .18f,.4f);
            var quiet = Material("Satin Deck Edge", new Color(.32f,.34f,.35f), .38f,.46f);
            var service = Material("Service Bay Coating", new Color(.34f,.38f,.39f), .12f,.38f);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/StationCinematicProfile.asset");
            if (profile.TryGet<ColorAdjustments>(out var grading)) { grading.contrast.Override(10); grading.saturation.Override(1); EditorUtility.SetDirty(grading); }
            AssetDatabase.SaveAssets();

            foreach (string name in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(name));
                // Mesh materials remain individually editable instance overrides.
                foreach (var filter in Object.FindObjectsByType<MeshFilter>())
                {
                    if (filter.sharedMesh == null || filter.gameObject.layer != 2) continue;
                    string model = filter.sharedMesh.name;
                    var renderer = filter.GetComponent<MeshRenderer>(); if (renderer == null) continue;
                    var materials = renderer.sharedMaterials; bool changed = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] == null) continue;
                        string current = materials[i].name;
                        if ((model == "Titanium Deck Plate 8m" || model == "Service Ceiling Cassette 8m") && current == "Brushed Edge") { materials[i] = quiet; changed = true; }
                        if (model == "Pressure Panel 8x6m" || model == "Service Ceiling Cassette 8m")
                        {
                            int bay = Mathf.FloorToInt(filter.transform.position.z / 24);
                            if (current == "Safety Orange" && bay % 3 != 0) { materials[i] = service; changed = true; }
                            if (current == "Station Powder Coat" && (bay + (filter.transform.position.x > 0 ? 1 : 0)) % 4 == 2) { materials[i] = service; changed = true; }
                        }
                    }
                    if (changed) { renderer.sharedMaterials = materials; PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); }
                }
                var owned = GameObject.Find("Station Lighting and Detail");
                if (owned != null)
                {
                    int disabled = 0, shadowLights = 0;
                    var keyPositions = new List<Vector3>();
                    foreach (var light in owned.GetComponentsInChildren<Light>(true).OrderBy(l => l.transform.position.z))
                    {
                        // These detached mid-wall points made arbitrary circles and erased equipment volume.
                        if (light.name == "Wall wash from service lamps") { light.enabled = false; disabled++; }
                        if (light.name == "Mounted pool light")
                        {
                            light.intensity = 145;
                            light.color = light.transform.position.x < 0 ? new Color(1,.90f,.77f) : new Color(.96f,.97f,1);
                            bool key = keyPositions.All(p => Vector3.Distance(p, light.transform.position) > 38);
                            light.shadows = key ? LightShadows.Soft : LightShadows.None;
                            light.shadowStrength = .7f; light.shadowBias = .08f; light.shadowNormalBias = .3f;
                            light.shadowCustomResolution = 512;
                            var lightData = new SerializedObject(light.GetUniversalAdditionalLightData());
                            lightData.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                            lightData.ApplyModifiedPropertiesWithoutUndo();
                            if (key) { keyPositions.Add(light.transform.position); shadowLights++; }
                        }
                    }
                    File.AppendAllText(Log + "lighting.txt", name + ": disabled " + disabled + " detached wall fills; " + shadowLights + " spaced shadow lights; " + owned.GetComponentsInChildren<Light>().Count(l=>l.enabled) + " active lights.\n");
                    if (owned.transform.Find("Relay focal lights - editable") == null)
                    {
                        var focus = new GameObject("Relay focal lights - editable").transform; focus.SetParent(owned.transform,false);
                        var fixture = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Station/Recessed Area Luminaire.prefab");
                        var level = Object.FindAnyObjectByType<CampaignLevel>();
                        foreach (var portal in level.portals)
                        {
                            float floor = portal.respawn.position.y - 2;
                            foreach (int side in new[]{-1,1})
                            {
                                var position = new Vector3(portal.transform.position.x + side*13.6f, floor+8.8f, portal.transform.position.z-2.25f);
                                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(fixture,focus);
                                lamp.transform.SetPositionAndRotation(position,Quaternion.Euler(0,180,0));
                                lamp.gameObject.isStatic=true; PrefabUtility.RecordPrefabInstancePropertyModifications(lamp.transform);
                                var light = new GameObject("Relay shoulder warm light").AddComponent<Light>(); light.transform.SetParent(focus,false);
                                light.transform.position=position+Vector3.back*.3f; light.transform.rotation=Quaternion.LookRotation(new Vector3(-side*.6f,-.8f,-.45f));
                                light.type=LightType.Spot;light.spotAngle=115;light.innerSpotAngle=65;light.range=22;light.intensity=220;
                                light.color=new Color(1,.88f,.70f);light.shadows=LightShadows.None;
                            }
                        }
                    }
                }
                RenderSettings.ambientLight = new Color(.39f,.40f,.42f);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
        }

        public static void RefreshReflections()
        {
            foreach (string name in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(name));
                var moving = Object.FindObjectsByType<FirstPersonController>().SelectMany(p => p.GetComponentsInChildren<Renderer>())
                    .Concat(Object.FindObjectsByType<SpaceRunner.Combat.EnemyActor>(FindObjectsInactive.Include).SelectMany(e => e.GetComponentsInChildren<Renderer>(true)))
                    .Distinct().ToDictionary(r => r,r => r.forceRenderingOff);
                try
                {
                    foreach (var r in moving.Keys) r.forceRenderingOff = true;
                    foreach (var probe in Object.FindObjectsByType<ReflectionProbe>())
                    {
                        string path = AssetDatabase.GetAssetPath(probe.bakedTexture);
                        if (!path.StartsWith("Assets/Graphics/Textures/Station/Reflections/")) continue;
                        if (!Lightmapping.BakeReflectionProbe(probe,path)) throw new InvalidOperationException("Reflection failed: " + probe.name);
                        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                        probe.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                    }
                }
                finally { foreach (var item in moving) item.Key.forceRenderingOff = item.Value; }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
        }

        public static void CaptureDetails()
        {
            Directory.CreateDirectory(Log);
            foreach (string name in new[]{"TutorialGreybox","Level01_DockingApproach","Level06_MaintenancePursuit"})
            {
                EditorSceneManager.OpenScene(ScenePath(name));
                var level = Object.FindAnyObjectByType<CampaignLevel>();
                foreach (var r in level.Player.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true;
                var camera = new GameObject("Identity review camera").AddComponent<Camera>(); camera.fieldOfView = 70; camera.nearClipPlane = .05f; camera.farClipPlane = 1000;
                var p = level.portals[0].transform.position;
                camera.transform.position = p + new Vector3(8,0,-18); camera.transform.LookAt(p + new Vector3(0,0,20));
                StationLightingPolish.Capture(camera,Log + name + "-relay.png",1600,900);
                Object.DestroyImmediate(camera.gameObject);
            }
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
        }

        public static void CaptureMenuBackground()
        {
            EditorSceneManager.OpenScene(ScenePath("TutorialGreybox"));
            var hub = GameObject.Find("Transit Hub - exterior landmark");
            if (hub == null) throw new InvalidOperationException("Missing authored station landmark.");
            foreach (var t in Object.FindObjectsByType<TextMesh>()) t.GetComponent<Renderer>().forceRenderingOff = true;
            foreach (var p in Object.FindObjectsByType<FirstPersonController>()) foreach (var r in p.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true;
            var camera = new GameObject("Station menu composition").AddComponent<Camera>();
            camera.fieldOfView = 50; camera.farClipPlane = 1200; camera.nearClipPlane = .1f;
            camera.transform.position = hub.transform.position + new Vector3(-54,1,-108);
            camera.transform.LookAt(hub.transform.position + new Vector3(-48,3,0));
            const string path = "Assets/Graphics/Interface/Backgrounds/StationTransitHub.png";
            StationLightingPolish.Capture(camera,path,1920,1080);
            Object.DestroyImmediate(camera.gameObject);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            catalog.menuBackground = AssetDatabase.LoadAssetAtPath<Sprite>(path); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
        }

        public static void FinishVisualReview()
        {
            ApplyLook();RefreshReflections();CampaignAuthoring.CapturePreviews();CaptureMenuBackground();
            StationArtReview.CaptureReview();CaptureDetails();CampaignAuthoring.Audit();
            Debug.Log("STATION_VISUAL_REVIEW_COMPLETE");
        }
    }
}
