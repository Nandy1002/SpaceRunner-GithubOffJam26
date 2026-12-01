using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Saved PBR assets, lighting and mesh refinements. No runtime texture or model generation.
    public static class StationRealisticFrontEnd
    {
        const string Materials="Assets/Graphics/Materials/Environment/Station/Landmarks/FrontEnd/";
        const string Textures="Assets/Graphics/Textures/Station/FrontEnd/";
        const string Scene="Assets/_Scenes/Campaign/MainMenu.unity";
        const string Log="Logs/ExtendedFrontEnd/";

        public static void Apply()
        {
            Directory.CreateDirectory(Log);Directory.CreateDirectory(Textures);AssetDatabase.Refresh();
            StationFrontEndModel.RebuildMeshes();
            StationFrontEndLayout.Apply();
            Surfaces();Lighting();Capture();
            Debug.Log("REALISTIC_FRONT_END_COMPLETE");
        }

        static float Grain(int x,int y)
        {
            uint h=unchecked((uint)(x*374761393+y*668265263+7919));h=(h^(h>>13))*1274126177u;
            return (h&65535)/65535f;
        }
        static float Height(int x,int y) => Mathf.PerlinNoise(x*.034f,y*.45f)*.65f+Grain(x,y)*.35f;

        static void Surfaces()
        {
            const int n=512;
            var albedo=new Color[n*n];var normals=new Color[n*n];var paint=new Color[n*n];var metal=new Color[n*n];var composite=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                int i=y*n+x;float slow=Mathf.PerlinNoise(x*.013f,y*.013f),brush=Height(x,y),fine=Grain(x,y);
                float shade=.85f+slow*.08f+brush*.045f+fine*.025f;
                albedo[i]=new Color(shade,shade,shade,1);
                var normal=new Vector3((Height(x-1,y)-Height(x+1,y))*.18f,(Height(x,y-1)-Height(x,y+1))*.18f,1).normalized;
                normals[i]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);
                paint[i]=new Color(.04f,0,0,.36f+slow*.12f+brush*.055f);
                metal[i]=new Color(.92f,0,0,.48f+slow*.13f+brush*.10f);
                composite[i]=new Color(.38f,0,0,.32f+slow*.12f+brush*.04f);
            }
            var baseMap=SaveTexture("Fine metal surface",albedo,n,false,true);
            var normalMap=SaveTexture("Fine brushed normal",normals,n,true,false);
            var paintMap=SaveTexture("Coated metal mask",paint,n,false,false);
            var metalMap=SaveTexture("Bare metal mask",metal,n,false,false);
            var compositeMap=SaveTexture("Composite mask",composite,n,false,false);
            Surface("Ceramic Pressure Armor",new Color(.81f,.83f,.83f),baseMap,normalMap,paintMap,.08f);
            Surface("Graphite Composite",new Color(.14f,.17f,.19f),baseMap,normalMap,compositeMap,.08f);
            Surface("Machined Edge Alloy",new Color(.62f,.65f,.67f),baseMap,normalMap,metalMap,.14f);
            Surface("Satin Titanium",new Color(.31f,.36f,.39f),baseMap,normalMap,metalMap,.12f);
            Surface("Docking Safety Orange",new Color(.95f,.38f,.09f),baseMap,normalMap,paintMap,.06f);
            var diffuser=AssetDatabase.LoadAssetAtPath<Material>(Materials+"Warm White Diffuser.mat");
            diffuser.SetColor("_BaseColor",new Color(.72f,.76f,.75f));diffuser.SetColor("_EmissionColor",new Color(1,.96f,.84f)*1.5f);
            diffuser.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;EditorUtility.SetDirty(diffuser);
            AssetDatabase.SaveAssets();
        }

        static Texture2D SaveTexture(string name,Color[] pixels,int size,bool normal,bool color)
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,!color);texture.SetPixels(pixels);texture.Apply();
            string path=Textures+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=color;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=8;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.maxTextureSize=512;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Surface(string name,Color color,Texture2D albedo,Texture2D normal,Texture2D mask,float bump)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Materials+name+".mat");
            m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",albedo);m.SetTextureScale("_BaseMap",Vector2.one*.22f);
            m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",bump);m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",mask);m.SetFloat("_Smoothness",1);m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_SpecularHighlights",1);m.SetFloat("_EnvironmentReflections",1);EditorUtility.SetDirty(m);
        }

        static Cubemap Reflections()
        {
            const int n=128;string path=Textures+"Front End Reflection Environment.asset";
            var cube=new Cubemap(n,TextureFormat.RGBAHalf,true){name="Front End Reflection Environment"};
            Vector3 Direction(int face,float u,float v) => (face switch {
                0=>new Vector3(1,-v,-u),1=>new Vector3(-1,-v,u),2=>new Vector3(u,1,v),
                3=>new Vector3(u,-1,-v),4=>new Vector3(u,-v,1),_=>new Vector3(-u,-v,-1)}).normalized;
            Vector3 sun=new Vector3(.72f,.47f,-.51f).normalized;
            for(int face=0;face<6;face++)
            {
                var colors=new Color[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    var d=Direction(face,(x+.5f)/n*2-1,(y+.5f)/n*2-1);
                    float key=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,sun)),100)*.9f;
                    float bounce=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.4f,-.5f,-.75f).normalized)),5)*.10f;
                    float fill=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.7f,.2f,.6f).normalized)),12)*.20f;
                    float front=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.2f,.25f,-1).normalized)),6)*.28f;
                    colors[y*n+x]=new Color(.018f,.021f,.025f)+new Color(1,.96f,.88f)*key+new Color(.62f,.72f,.85f)*bounce+new Color(.92f,.96f,1)*(fill+front);
                }
                cube.SetPixels(colors,(CubemapFace)face);
            }
            cube.Apply(true,false);
            var existing=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if(existing==null){AssetDatabase.CreateAsset(cube,path);return cube;}
            EditorUtility.CopySerialized(cube,existing);Object.DestroyImmediate(cube);EditorUtility.SetDirty(existing);return existing;
        }

        static void Lighting()
        {
            var scene=EditorSceneManager.OpenScene(Scene);
            var root=GameObject.Find("Front End Presentation - Editable");
            var key=root.transform.Find("Key - warm white").GetComponent<Light>();
            key.transform.rotation=Quaternion.Euler(38,-48,0);key.color=new Color(1,.97f,.91f);key.intensity=1.9f;
            key.shadows=LightShadows.Soft;key.shadowStrength=.78f;key.shadowBias=.05f;key.shadowNormalBias=.25f;
            var rim=root.transform.Find("Rim - silver").GetComponent<Light>();
            rim.transform.rotation=Quaternion.Euler(145,140,0);rim.color=new Color(.86f,.91f,1);rim.intensity=1.3f;
            var fill=root.transform.Find("Low fill").GetComponent<Light>();fill.intensity=.55f;fill.color=new Color(.82f,.87f,.93f);
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.13f,.15f,.18f);
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=Reflections();RenderSettings.reflectionIntensity=.9f;
            // Restore the original readable starfield while keeping its ordinary sky material.
            const string skyPath=Materials+"Front End Deep Space.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(sky==null){sky=new Material(RenderSettings.skybox){name="Front End Deep Space"};AssetDatabase.CreateAsset(sky,skyPath);}
            sky.SetFloat("_Exposure",1);sky.SetColor("_Tint",new Color(.5f,.5f,.5f));EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/FrontEndCinematicProfile.asset");
            if(profile.TryGet<ColorAdjustments>(out var grade)){grade.postExposure.Override(.20f);grade.contrast.Override(12);grade.saturation.Override(-3);EditorUtility.SetDirty(grade);}
            if(profile.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.10f);bloom.threshold.Override(1.5f);EditorUtility.SetDirty(bloom);}
            var camera=Object.FindAnyObjectByType<Camera>();
            var station=root.transform.Find("FrontEnd Transit Station");
            // A longer lens preserves the front-facing composition while keeping the rear
            // modules readable. Scale the display set together to stay inside shadow range.
            const float scale=.14f;
            station.SetPositionAndRotation(new Vector3(20,0,0)*scale,Quaternion.Euler(-14,-26,-8));station.localScale=Vector3.one*scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(station);
            camera.transform.position=new Vector3(-42.4f,22.8f,-223.2f)*scale;camera.transform.LookAt(new Vector3(-28,3,0)*scale);camera.fieldOfView=28;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }

        public static void Capture()
        {
            StationFrontEndAuthoring.CaptureBackground();StationFrontEndAuthoring.CaptureMenus();
            foreach(string page in new[]{"home","selection","settings"})File.Copy("Logs/VisualIdentity/front-end-"+page+".png",Log+page+".png",true);
        }

        public static void RefineLight() { Lighting();Capture(); }
    }
}
