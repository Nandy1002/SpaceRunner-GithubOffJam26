using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRunner.Editor
{
    public static partial class CampaignAuthoring
    {
        const string RimLightName = "Space Rim Light";

        // Space lighting: a strong warm key (the sun), a weak cool rim from the opposite side so
        // shadowed hulls keep their silhouette, and a lower flat ambient so forms read instead of
        // flattening out. Interior point lights are untouched, so the route keeps its readability.
        [MenuItem("Space Runner/Art/Tune Station Lighting")]
        public static void TuneStationLighting()
        {
            for (int i = 0; i < Names.Length; i++)
            {
                var scene = EditorSceneManager.OpenScene(ScenePathFor(i));
                var key = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                    .FirstOrDefault(l => l.type == LightType.Directional && l.name != RimLightName);
                if (key != null)
                {
                    key.intensity = 2.15f; key.color = new Color(1f, .95f, .88f);
                    key.shadows = LightShadows.Soft; key.shadowStrength = .92f;
                    var old = GameObject.Find(RimLightName);
                    if (old != null) Object.DestroyImmediate(old);
                    var rim = new GameObject(RimLightName).AddComponent<Light>();
                    rim.type = LightType.Directional; rim.shadows = LightShadows.None;
                    // URP casts directional shadows from the main light only, so this light also reaches
                    // interiors; keep it faint and nearly neutral so rooms are not tinted blue.
                    rim.color = new Color(.78f, .85f, 1f); rim.intensity = .18f;
                    rim.transform.rotation = Quaternion.Euler(16, key.transform.eulerAngles.y + 165, 0);
                }
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.30f, .32f, .37f);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("STATION_LIGHTING_TUNED");
        }
    }

    public static partial class ExteriorDetailPass
    {
        const string FrontEndMaterials = "Assets/Graphics/Materials/Environment/Station/Landmarks/FrontEnd/";
        const string FrontEndPrefab = "Assets/Prefabs/Environment/Station/Landmarks/FrontEnd Transit Station.prefab";

        // Brings the menu station in line with the level exterior: light ceramic hull instead of
        // dark titanium, warm lit windows, and blue cell arrays with gold edging on the wings.
        [MenuItem("Space Runner/Art/Menu Station Realism")]
        public static void MenuStationRealism()
        {
            PrepareMaterials();
            var titanium = AssetDatabase.LoadAssetAtPath<Material>(FrontEndMaterials + "Satin Titanium.mat");
            titanium.SetColor("_BaseColor", new Color(.74f, .75f, .73f));
            titanium.SetFloat("_Metallic", .2f);
            EditorUtility.SetDirty(titanium);
            var windows = AssetDatabase.LoadAssetAtPath<Material>(FrontEndMaterials + "Warm White Diffuser.mat");
            windows.SetColor("_BaseColor", new Color(.9f, .78f, .6f));
            windows.SetColor("_EmissionColor", new Color(1f, .74f, .45f) * 1.8f);
            EditorUtility.SetDirty(windows);
            var graphite = AssetDatabase.LoadAssetAtPath<Material>(FrontEndMaterials + "Graphite Composite.mat");
            var safety = AssetDatabase.LoadAssetAtPath<Material>(FrontEndMaterials + "Docking Safety Orange.mat");
            var root = PrefabUtility.LoadPrefabContents(FrontEndPrefab);
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Radiator Wings"))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == graphite) mats[i] = solar;
                    else if (mats[i] == safety) mats[i] = gold;
                }
                renderer.sharedMaterials = mats;
            }
            PrefabUtility.SaveAsPrefabAsset(root, FrontEndPrefab); PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("MENU_STATION_REALISM_APPLIED");
        }

        public static void CaptureMenu(string tag)
        {
            Directory.CreateDirectory(Log);
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
            var camera = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.isActiveAndEnabled);
            StationLightingPolish.Capture(camera, Log + tag + "-menu.png", 1600, 900);
        }
        public static void CaptureMenuBefore() => CaptureMenu("before");
        public static void MenuStationAndCapture() { MenuStationRealism(); CaptureMenu("after"); }
    }
}
