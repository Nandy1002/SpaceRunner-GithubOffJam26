using System.IO;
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
    public static partial class CampaignAuthoring
    {
        [MenuItem("Space Runner/Campaign/Refresh Game Capture Backgrounds")]
        public static void CapturePreviews()
        {
            Directory.CreateDirectory(PreviewFolder); Directory.CreateDirectory("Logs/Campaign");
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
            int count=catalog.stages.Length;
            for(int i=0;i<count;i++)
            {
                string scene=i==0?"Assets/_Scenes/TutorialGreybox.unity":SceneFolder+"/"+Names[i]+".unity";
                EditorSceneManager.OpenScene(scene);
                // Capture clean environment artwork. Only the unsaved preview state hides labels/player.
                foreach(var text in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))text.GetComponent<Renderer>().enabled=false;
                foreach(var player in Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None))
                {
                    var r=player.GetComponent<Renderer>();if(r!=null)r.forceRenderingOff=true;
                }
                foreach(var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))cam.enabled=false;
                var camera=new GameObject("Preview Camera").AddComponent<Camera>();camera.fieldOfView=72;camera.nearClipPlane=.05f;camera.farClipPlane=1000;
                camera.transform.position=i==0?new Vector3(8,5,-6):new Vector3(-6,5,16);
                Vector3 target=i==0?new Vector3(0,5,22):new Vector3(2,4,72);
                if(i==4){camera.transform.position=new Vector3(7,6,42);target=new Vector3(0,12,83);}
                if(i==5||i==8){camera.transform.position=new Vector3(-10,6,36);target=new Vector3(7,3,78);}
                camera.transform.LookAt(target);
                var extra=camera.GetUniversalAdditionalCameraData();extra.renderPostProcessing=false;
                extra.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                extra.antialiasingQuality=AntialiasingQuality.High;
                string path=PreviewFolder+"/"+Names[i]+".png";
                Render(camera,path,1600,900);Object.DestroyImmediate(camera.gameObject);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
                catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
                catalog.stages[i].preview=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            }
            EditorSceneManager.OpenScene(SceneFolder+"/MainMenu.unity");
            catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
            var ui=(GameObject)PrefabUtility.InstantiatePrefab(catalog.interfacePrefab.gameObject);
            var view=ui.GetComponent<CampaignUI>();view.background.sprite=catalog.menuBackground!=null?catalog.menuBackground:catalog.stages[0].preview;
            var menuCamera=Object.FindAnyObjectByType<Camera>();menuCamera.nearClipPlane=.01f;
            var canvas=ui.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=menuCamera;canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases();Render(menuCamera,"Logs/Campaign/main-menu.png",1920,1080);
            Object.DestroyImmediate(ui);
            EditorSceneManager.OpenScene(SceneFolder+"/MainMenu.unity");
            Debug.Log("CAMPAIGN_PREVIEWS_COMPLETE: captured all ten environments and main menu.");
        }
        static void Render(Camera camera,string path,int width,int height)
        {
            StationLightingPolish.Capture(camera,path,width,height);
        }
    }
}
