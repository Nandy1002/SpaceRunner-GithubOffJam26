using System;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    public static class StationFrontEndAuthoring
    {
        const string ScenePath = "Assets/_Scenes/Campaign/MainMenu.unity";
        const string RootName = "Front End Presentation - Editable";
        const string Log = "Logs/VisualIdentity/";

        public static void Apply()
        {
            Directory.CreateDirectory(Log);
            var model = StationFrontEndModel.Build();
            StationFrontEndLayout.Apply();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var existing = GameObject.Find(RootName);
            if (existing == null)
            {
                var root = new GameObject(RootName);
                var station = (GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
                station.transform.SetPositionAndRotation(new Vector3(20,0,0)*.32f,Quaternion.Euler(0,-16,-8));
                station.transform.localScale=Vector3.one*.32f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);
                foreach (var t in station.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
                var ring = station.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Orbital Ring");
                var motion = root.AddComponent<StationFrontEndMotion>();
                var config = new SerializedObject(motion);
                config.FindProperty("rotatingTransforms").arraySize=1;
                config.FindProperty("rotatingTransforms").GetArrayElementAtIndex(0).objectReferenceValue=ring;
                config.FindProperty("localRotationAxis").vector3Value=Vector3.forward;
                config.FindProperty("speedDegrees").floatValue=.9f;
                config.ApplyModifiedPropertiesWithoutUndo();
                Directional(root.transform,"Key - warm white",new Vector3(32,-28,0),new Color(1,.94f,.83f),2.4f,true);
                Directional(root.transform,"Rim - silver",new Vector3(145,140,0),new Color(.76f,.85f,1),1.3f,false);
                Directional(root.transform,"Low fill",new Vector3(-18,20,0),new Color(.81f,.86f,.90f),.35f,false);
                var volume=new GameObject("Front End Exposure").AddComponent<Volume>();volume.transform.SetParent(root.transform,false);volume.isGlobal=true;volume.priority=30;
                const string profilePath="Assets/Settings/FrontEndCinematicProfile.asset";
                var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                if(profile==null)
                {
                    profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);
                    var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);AssetDatabase.AddObjectToAsset(tone,profile);
                    var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.16f);bloom.threshold.Override(1.4f);bloom.scatter.Override(.55f);AssetDatabase.AddObjectToAsset(bloom,profile);
                    var grade=profile.Add<ColorAdjustments>(true);grade.contrast.Override(12);grade.postExposure.Override(.25f);grade.saturation.Override(-4);AssetDatabase.AddObjectToAsset(grade,profile);
                }
                volume.sharedProfile=profile;
                Object.FindAnyObjectByType<CampaignFrontEnd>().presentationRoot=root;
                var camera=Object.FindAnyObjectByType<Camera>();
                camera.transform.SetPositionAndRotation(new Vector3(-36,14,-124)*.32f,Quaternion.identity);
                camera.transform.LookAt(new Vector3(-28,3,0)*.32f);camera.fieldOfView=48;camera.nearClipPlane=.1f;camera.farClipPlane=600;
                camera.allowHDR=true;camera.allowMSAA=true;camera.clearFlags=CameraClearFlags.Skybox;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
                RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/Environment/Station/Station Star Sky.mat");
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.20f,.22f,.25f);RenderSettings.fog=false;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            }
            CaptureBackground();CaptureMenus();
            Debug.Log("FRONT_END_PRESENTATION_COMPLETE");
        }

        public static void RefinePresentation()
        {
            StationFrontEndLayout.Apply();
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var station=GameObject.Find(RootName).transform.Find("FrontEnd Transit Station");
            // Same screen composition, within the existing 50m PC shadow distance.
            station.SetPositionAndRotation(new Vector3(20,0,0)*.32f,Quaternion.Euler(0,-16,-8));
            station.localScale=Vector3.one*.32f;PrefabUtility.RecordPrefabInstancePropertyModifications(station);
            var camera=Object.FindAnyObjectByType<Camera>();camera.transform.position=new Vector3(-36,14,-124)*.32f;
            camera.transform.LookAt(new Vector3(-28,3,0)*.32f);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            CaptureBackground();CaptureMenus();Debug.Log("FRONT_END_REFINEMENT_COMPLETE");
        }

        static void Directional(Transform parent,string name,Vector3 rotation,Color color,float intensity,bool shadows)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.rotation=Quaternion.Euler(rotation);
            light.type=LightType.Directional;light.color=color;light.intensity=intensity;light.shadows=shadows?LightShadows.Soft:LightShadows.None;light.shadowStrength=.8f;
        }

        public static void CaptureBackground()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var camera=Object.FindAnyObjectByType<Camera>();
            const string path="Assets/Graphics/Interface/Backgrounds/StationTransitHub.png";
            StationLightingPolish.Capture(camera,path,1920,1080);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");catalog.menuBackground=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
        }

        public static void CaptureMenus()
        {
            Directory.CreateDirectory(Log);EditorSceneManager.OpenScene(ScenePath);
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            var root=(GameObject)PrefabUtility.InstantiatePrefab(catalog.interfacePrefab.gameObject);
            var ui=root.GetComponent<CampaignUI>();var camera=Object.FindAnyObjectByType<Camera>();
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            ui.background.sprite=catalog.menuBackground;
            // The still is a postprocessed rendering of this same scene. UI is composited after
            // grading, exactly as the runtime ScreenSpaceOverlay canvas; the saved home is live 3D.
            foreach (var page in new[]{"home","selection","settings"})
            {
                ui.home.SetActive(page=="home");ui.selection.SetActive(page=="selection");ui.settingsPanel.SetActive(page=="settings");
                foreach(var overlay in ui.staticBackdropOverlays)overlay.enabled=page!="home";
                if(page=="selection")
                {
                    ui.levelPreview.sprite=catalog.stages[4].preview;ui.stageTitle.text=catalog.stages[4].title;
                    ui.stageDescription.text=catalog.stages[4].description;ui.stageBest.text="PERSONAL BEST  02:16.42";
                }
                Canvas.ForceUpdateCanvases();StationLightingPolish.Capture(camera,Log+"front-end-"+page+".png",1920,1080,false);
            }
            Object.DestroyImmediate(root);EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
