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
    // Offline authoring. All results are ordinary editable objects and shared assets.
    public static class StationLightingPolish
    {
        const string Kit = "Assets/Prefabs/Environment/Station/";
        const string Mats = "Assets/Graphics/Materials/Environment/Station/";
        const string Meshes = "Assets/Graphics/Meshes/Environment/Station/";
        const string Reflections = "Assets/Graphics/Textures/Station/Reflections/";
        const string Log = "Logs/ArtPolish/";
        static Material white, dark, metal, orange, recess, lamp, amber;
        static GameObject ceiling, machinery, luminaire, pipe, edgeLamp;
        static VolumeProfile profile;

        public static void Pilot()
        {
            Prepare();Polish("Assets/_Scenes/Campaign/Level06_MaintenancePursuit.unity");
            CaptureScene("Level06_MaintenancePursuit");
        }
        public static void RebuildPilot()
        {
            Prepare();var scene=EditorSceneManager.OpenScene(ScenePath("Level06_MaintenancePursuit"));
            var owned=GameObject.Find("Station Lighting and Detail");if(owned!=null)Object.DestroyImmediate(owned);
            EditorSceneManager.SaveScene(scene);Polish(ScenePath("Level06_MaintenancePursuit"));CaptureScene("Level06_MaintenancePursuit");
        }

        public static void ApplyAll()
        {
            Prepare();
            var names=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset").stages.Select(s=>s.sceneName).ToArray();
            foreach(var name in names)
            {
                Polish(ScenePath(name));CaptureScene(name);
            }
            CampaignAuthoring.Audit();CampaignAuthoring.CapturePreviews();StationArtReview.CaptureReview();
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
            Debug.Log("STATION_LIGHTING_POLISH_COMPLETE");
        }
        public static void FinalizeSignVisibility()
        {
            var names=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset").stages.Select(s=>s.sceneName).ToArray();
            foreach(var name in names)
            {
                var scene=EditorSceneManager.OpenScene(ScenePath(name));
                foreach(var text in Object.FindObjectsByType<TextMesh>())
                {
                    if(text.text.StartsWith("RELAY ")||text.text.StartsWith("SECTOR ")||text.text=="EXTRACTION")continue;
                    var group=text.GetComponent<LODGroup>();if(group==null)group=text.gameObject.AddComponent<LODGroup>();
                    group.SetLODs(new[]{new LOD(.035f,new Renderer[]{text.GetComponent<MeshRenderer>()})});
                    // A fixed reference size keeps long instruction sentences from remaining visible across the whole map.
                    var scale=text.transform.lossyScale;
                    group.size=2.25f/Mathf.Max(.001f,Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));
                    group.localReferencePoint=Vector3.zero;group.animateCrossFading=false;
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);CaptureScene(name);
            }
            CampaignAuthoring.Audit();CampaignAuthoring.CapturePreviews();StationArtReview.CaptureReview();
            Debug.Log("STATION_SIGN_VISIBILITY_COMPLETE");
        }

        static string ScenePath(string name)=>name=="TutorialGreybox"?"Assets/_Scenes/TutorialGreybox.unity":"Assets/_Scenes/Campaign/"+name+".unity";
        static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Mats+name+".mat");

        static void Surface(string name,Color color,float metallic,float smoothness,float normal=0)
        {
            var material=Mat(name);
            material.SetColor("_BaseColor",color);material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",smoothness);
            material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_SpecularHighlights",1);material.SetFloat("_EnvironmentReflections",1);
            material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.SetFloat("_BumpScale",normal);EditorUtility.SetDirty(material);
        }

        static void Emission(string name,Color color,float strength)
        {
            var material=Mat(name);material.SetColor("_EmissionColor",color*strength);material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;EditorUtility.SetDirty(material);
        }

        static void Prepare()
        {
            Directory.CreateDirectory(Log);Directory.CreateDirectory(Reflections);AssetDatabase.Refresh();
            Surface("Station Powder Coat",new Color(.98f,.97f,.94f),.08f,.50f,.09f);
            Surface("Graphite Frame",new Color(.13f,.18f,.23f),.72f,.65f);
            Surface("Brushed Edge",new Color(.70f,.77f,.83f),.92f,.84f);
            Surface("Deck Plate Titanium",new Color(.23f,.26f,.30f),.48f,.68f);
            Surface("Station Deck",new Color(.27f,.31f,.36f),.42f,.53f,.08f);
            Surface("Safety Orange",new Color(.92f,.32f,.065f),.38f,.57f);
            Surface("Recess Graphite",new Color(.032f,.048f,.065f),.3f,.37f);
            Surface("Observation Glass",new Color(.44f,.55f,.64f,.055f),.05f,.85f);
            Emission("Warm Diffuser",new Color(1,.91f,.76f),5);
            Emission("Amber Indicator",new Color(1,.42f,.08f),3);
            Emission("Wall Run Identification",new Color(.08f,.58f,.7f),.65f);
            white=Mat("Station Powder Coat");dark=Mat("Graphite Frame");metal=Mat("Brushed Edge");orange=Mat("Safety Orange");
            recess=Mat("Recess Graphite");lamp=Mat("Warm Diffuser");amber=Mat("Amber Indicator");
            BuildModules();
            string path="Assets/Settings/StationCinematicProfile.asset";
            profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(profile==null){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
            var bloom=Effect<Bloom>();bloom.intensity.Override(.28f);bloom.threshold.Override(1.2f);bloom.scatter.Override(.6f);
            var tone=Effect<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
            var color=Effect<ColorAdjustments>();color.postExposure.Override(.40f);color.contrast.Override(12);color.saturation.Override(5);
            var vignette=Effect<Vignette>();vignette.intensity.Override(.14f);vignette.smoothness.Override(.5f);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        }

        static T Effect<T>() where T:VolumeComponent
        {
            if(profile.TryGet<T>(out var result))return result;
            result=profile.Add<T>(true);AssetDatabase.AddObjectToAsset(result,profile);return result;
        }

        static void BuildModules()
        {
            var b=new ArtMeshBuilder();
            b.Box(Vector3.zero,new Vector3(8,8,.028f),.16f,.006f,dark);
            foreach(float x in new[]{-2f,2f})
            {
                b.Box(new Vector3(x,0,.018f),new Vector3(3.75f,7.65f,.022f),.28f,.005f,white);
                b.Box(new Vector3(x,0,.035f),new Vector3(2.3f,3.7f,.022f),.18f,.005f,recess);
                for(int j=0;j<9;j++)b.Box(new Vector3(x,-1.55f+j*.39f,.05f),new Vector3(2.1f,.14f,.018f),.028f,.004f,metal);
                foreach(float y in new[]{-2.8f,2.8f})b.Box(new Vector3(x,y,.038f),new Vector3(2.7f,.12f,.02f),.024f,.005f,orange);
            }
            ceiling=Module("Service Ceiling Cassette 8m",b);
            b=new ArtMeshBuilder();
            b.Box(Vector3.zero,new Vector3(5.5f,2.75f,.08f),.15f,.025f,dark);
            b.Box(new Vector3(-1.8f,.05f,.07f),new Vector3(1.6f,2.1f,.10f),.17f,.025f,metal);
            for(int i=0;i<8;i++)b.Box(new Vector3(-1.8f,-.8f+i*.24f,.135f),new Vector3(1.3f,.11f,.045f),.02f,.008f,recess);
            b.Box(new Vector3(.05f,0,.08f),new Vector3(1.6f,2.1f,.14f),.18f,.03f,orange);
            b.Box(new Vector3(.05f,.15f,.16f),new Vector3(1.25f,1.1f,.05f),.10f,.009f,recess);
            for(int i=0;i<4;i++)b.Box(new Vector3(-.38f+i*.28f,.15f,.195f),new Vector3(.12f,.3f+i*.12f,.018f),.012f,.003f,amber);
            b.Box(new Vector3(1.9f,0,.07f),new Vector3(1.45f,2.1f,.08f),.13f,.018f,white);
            foreach(float y in new[]{-.8f,.8f})b.Box(new Vector3(1.9f,y,.125f),new Vector3(.86f,.08f,.035f),.015f,.008f,metal);
            foreach(float x in new[]{-2.55f,2.55f})foreach(float y in new[]{-1.15f,1.15f})b.Box(new Vector3(x,y,.065f),new Vector3(.13f,.13f,.06f),.04f,.012f,metal);
            machinery=Module("Equipment Instrument Service Face",b);
            b=new ArtMeshBuilder();
            b.Box(Vector3.zero,new Vector3(1.0f,2.2f,.22f),.18f,.055f,dark);
            b.Box(new Vector3(0,0,.14f),new Vector3(.72f,1.8f,.10f),.12f,.025f,metal);
            b.Box(new Vector3(0,0,.20f),new Vector3(.40f,1.5f,.08f),.09f,.02f,lamp);
            foreach(float y in new[]{-.82f,.82f})b.Box(new Vector3(0,y,.24f),new Vector3(.75f,.09f,.09f),.018f,.015f,orange);
            luminaire=Module("Recessed Area Luminaire",b);
            b=new ArtMeshBuilder();b.Annulus(.12f,.075f,-3,3,12,metal);
            foreach(float z in new[]{-2.85f,0,2.85f})b.Annulus(.16f,.11f,z-.09f,z+.09f,12,orange);
            pipe=Module("Service Conduit 6m",b);
            b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(1.5f,.38f,.035f),.08f,.008f,dark);
            b.Box(new Vector3(0,0,.025f),new Vector3(1.2f,.16f,.025f),.03f,.006f,lamp);
            edgeLamp=Module("Deck Perimeter Marker Light",b);
        }

        static void Polish(string path)
        {
            var scene=EditorSceneManager.OpenScene(path);var signature=Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c)+c.transform.localToWorldMatrix.ToString("R"));
            var texts=Object.FindObjectsByType<TextMesh>().ToDictionary(t=>t,t=>t.transform.localToWorldMatrix.ToString("R"));
            var previous=GameObject.Find("Station Lighting and Detail");
            if(previous!=null){Debug.Log("Preserved existing polish: "+scene.name);return;}
            var root=new GameObject("Station Lighting and Detail").transform;
            var models=Group("Model details - editable",root);var lighting=Group("Local lights - editable",root);var reflections=Group("Baked reflections",root);
            var volume=new GameObject("Station Color and Bloom").AddComponent<Volume>();volume.transform.SetParent(root,false);volume.isGlobal=true;volume.priority=20;volume.sharedProfile=profile;
            foreach(var light in Object.FindObjectsByType<Light>())
            {
                if(light.type==LightType.Directional){light.intensity=1.8f;light.color=new Color(.96f,.97f,1);light.shadowStrength=.88f;}
                else if(light.type==LightType.Point){light.intensity=8;light.color=new Color(1,.85f,.68f);}
            }
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.40f,.43f,.48f);
            RenderSettings.reflectionIntensity=1;RenderSettings.fogDensity=.0012f;
            foreach(var camera in Object.FindObjectsByType<Camera>())
            {
                camera.allowHDR=true;camera.allowMSAA=true;var extra=camera.GetUniversalAdditionalCameraData();extra.renderPostProcessing=true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);PrefabUtility.RecordPrefabInstancePropertyModifications(extra);
            }
            var boxes=signature.Keys.OfType<BoxCollider>().Where(c=>!c.isTrigger&&(c.gameObject.layer==6||c.gameObject.layer==7)).ToArray();
            foreach(var box in boxes)
            {
                var size=Vector3.Scale(box.size,box.transform.lossyScale);var center=box.transform.TransformPoint(box.center);
                var lowerName=box.name.ToLowerInvariant();
                if((lowerName.Contains("ceiling")||lowerName.Contains("roof"))&&size.x>10&&size.z>10&&Mathf.Abs(Vector3.Dot(box.transform.up,Vector3.up))>.99f)
                {
                    float underside=center.y-size.y/2;int nx=Mathf.CeilToInt(size.x/8),nz=Mathf.CeilToInt(size.z/8);
                    for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)
                        Place(ceiling,models,new Vector3(center.x-size.x/2+(x+.5f)*size.x/nx,underside-.016f,center.z-size.z/2+(z+.5f)*size.z/nz),Quaternion.LookRotation(Vector3.down,Vector3.forward),new Vector3(size.x/nx/8,size.z/nz/8,.35f));
                    for(float z=center.z-size.z/2+6;z<center.z+size.z/2;z+=18)
                    {
                        foreach(int side in new[]{-1,1})
                        {
                            Vector3 p=new Vector3(center.x+side*(size.x/2-3),underside-.12f,z);
                            Place(luminaire,models,p,Quaternion.LookRotation(Vector3.down,Vector3.forward),Vector3.one);
                            Spot(lighting,p+Vector3.down*.18f,new Vector3(-side*.45f,-1,.15f),side<0?new Color(1,.87f,.68f):new Color(.92f,.96f,1),180,24,95);
                            var fill=new GameObject("Wall wash from service lamps").AddComponent<Light>();fill.transform.SetParent(lighting,false);
                            fill.transform.position=new Vector3(center.x+side*(size.x/2-2),underside*.48f,z);
                            fill.type=LightType.Point;fill.range=11;fill.intensity=55;fill.color=side<0?new Color(1,.86f,.66f):new Color(.91f,.95f,1);fill.shadows=LightShadows.None;
                        }
                    }
                    // Conduits remain at the perimeter; the central ceiling-walking lane stays flat.
                    for(float z=center.z-size.z/2+3;z<center.z+size.z/2-2;z+=6)
                        foreach(int side in new[]{-1,1})Place(pipe,models,new Vector3(center.x+side*(size.x/2-.8f),underside-.16f,z),Quaternion.identity,Vector3.one);
                    Probe(reflections,new Vector3(center.x,Mathf.Max(2,underside*.4f),center.z),new Vector3(size.x+2,underside+5,size.z+8),scene.name+"-room-"+reflections.childCount);
                }
                if(box.name=="Cover Machinery")
                    foreach(int side in new[]{-1,1})Place(machinery,models,center+new Vector3(0,0,side*(size.z/2+.08f)),Quaternion.Euler(0,side<0?180:0,0),new Vector3(size.x/6,size.y/3.4f,1));
                if(size.y<1.6f&&size.x>12&&size.z>12&&!lowerName.Contains("ramp")&&!lowerName.Contains("roof")&&!lowerName.Contains("ceiling")&&Mathf.Abs(Vector3.Dot(box.transform.up,Vector3.up))>.99f)
                {
                    float top=center.y+size.y/2;
                    if(!Physics.Raycast(new Vector3(center.x,top+1,center.z),Vector3.up,30,1<<6,QueryTriggerInteraction.Ignore))
                        for(float z=center.z-size.z/2+3;z<center.z+size.z/2-1;z+=14)foreach(int side in new[]{-1,1})
                        {
                            var p=new Vector3(center.x+side*(size.x/2-.6f),top+.025f,z);
                            Place(edgeLamp,models,p,Quaternion.LookRotation(Vector3.up,Vector3.forward),Vector3.one);
                            Fill(lighting,p+Vector3.up*.8f,new Color(1,.90f,.73f),22,8,"Exterior perimeter fill");
                        }
                }
                if(size.x<2&&size.y>6&&size.z>12)
                {
                    int side=center.x>=0?1:-1;Vector3 inner=center-new Vector3(side*(size.x/2+2),0,0);
                    if(!Physics.Raycast(inner,Vector3.up,size.y,1<<6,QueryTriggerInteraction.Ignore))
                        for(float z=center.z-size.z/2+6;z<center.z+size.z/2;z+=16)
                            Fill(lighting,new Vector3(inner.x,center.y,z),new Color(1,.93f,.83f),42,12,"Traversal wall lamp fill");
                }
            }
            // Exterior pools of light are mounted on the existing gate frames.
            foreach(var filter in Object.FindObjectsByType<MeshFilter>())
                if(filter.sharedMesh!=null&&filter.sharedMesh.name=="Open Bulkhead 28m")
                {
                    var frame=filter.transform;Vector3 basePoint=frame.position;
                    if(Physics.Raycast(basePoint+Vector3.up*2,Vector3.up,20,1<<6,QueryTriggerInteraction.Ignore))continue;
                    foreach(int side in new[]{-1,1})
                    {
                        var p=frame.TransformPoint(new Vector3(side*11.8f,9.5f,0));
                        Place(luminaire,models,p,Quaternion.LookRotation(new Vector3(-side*.3f,-1,0),Vector3.forward),Vector3.one);
                        Spot(lighting,p,new Vector3(-side*.5f,-1,.3f),new Color(1,.85f,.64f),175,26,95);
                    }
                }
            var level=Object.FindAnyObjectByType<CampaignLevel>();
            Probe(reflections,new Vector3(0,7,level.playBounds.center.z),new Vector3(160,80,level.playBounds.size.z),scene.name+"-exterior",0);
            foreach(var item in signature)if(item.Key==null||EditorJsonUtility.ToJson(item.Key)+item.Key.transform.localToWorldMatrix.ToString("R")!=item.Value)throw new InvalidOperationException("Changed collision: "+item.Key);
            if(Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).Length!=signature.Count)throw new InvalidOperationException("Decorative collision added");
            foreach(var item in texts)if(item.Key==null||item.Key.transform.localToWorldMatrix.ToString("R")!=item.Value)throw new InvalidOperationException("Teaching label moved");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.AppendAllText(Log+"preservation.txt",scene.name+": "+signature.Count+" colliders and "+texts.Count+" label poses preserved; "+lighting.childCount+" local lights, "+reflections.childCount+" baked probes.\n");
        }

        static void Probe(Transform parent,Vector3 position,Vector3 size,string name,int importance=2)
        {
            var probe=new GameObject(name).AddComponent<ReflectionProbe>();probe.transform.SetParent(parent,false);probe.transform.position=position;
            probe.mode=ReflectionProbeMode.Baked;probe.resolution=128;probe.hdr=true;probe.boxProjection=true;probe.size=size;probe.blendDistance=5;probe.importance=importance;probe.intensity=1;
            probe.cullingMask=~(1<<5);probe.nearClipPlane=.15f;probe.farClipPlane=400;
            string output=Reflections+name+".exr";
            var moving=Object.FindObjectsByType<FirstPersonController>().SelectMany(p=>p.GetComponentsInChildren<Renderer>())
                .Concat(Object.FindObjectsByType<SpaceRunner.Combat.EnemyActor>(FindObjectsInactive.Include).SelectMany(e=>e.GetComponentsInChildren<Renderer>(true))).Distinct().ToDictionary(r=>r,r=>r.forceRenderingOff);
            try
            {
                foreach(var renderer in moving.Keys)renderer.forceRenderingOff=true;
                if(!Lightmapping.BakeReflectionProbe(probe,output))throw new InvalidOperationException("Reflection bake failed: "+name);
            }
            finally{foreach(var item in moving)item.Key.forceRenderingOff=item.Value;}
            AssetDatabase.ImportAsset(output,ImportAssetOptions.ForceSynchronousImport);
            probe.bakedTexture=AssetDatabase.LoadAssetAtPath<Texture>(output);
            if(probe.bakedTexture==null)throw new InvalidOperationException("Missing reflection texture: "+output);
        }

        static void Spot(Transform parent,Vector3 position,Vector3 direction,Color color,float intensity,float range,float angle)
        {
            var light=new GameObject("Mounted pool light").AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.position=position;light.transform.rotation=Quaternion.LookRotation(direction);
            light.type=LightType.Spot;light.color=color;light.intensity=intensity;light.range=range;light.spotAngle=angle;light.innerSpotAngle=angle*.55f;light.shadows=LightShadows.None;
        }
        static void Fill(Transform parent,Vector3 position,Color color,float intensity,float range,string name)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.position=position;
            light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
        }

        static GameObject Module(string name,ArtMeshBuilder builder)
        {
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+name+".prefab");if(existing!=null)return existing;
            var mesh=builder.Make(name);AssetDatabase.CreateAsset(mesh,Meshes+name+".asset");
            var go=new GameObject(name){layer=2};go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=builder.Materials.ToArray();
            var result=PrefabUtility.SaveAsPrefabAsset(go,Kit+name+".prefab");Object.DestroyImmediate(go);return result;
        }
        static void Place(GameObject prefab,Transform parent,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.transform.SetPositionAndRotation(position,rotation);go.transform.localScale=scale;go.isStatic=true;PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }
        static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}

        static void CaptureScene(string name)
        {
            var level=Object.FindAnyObjectByType<CampaignLevel>();
            foreach(var renderer in level.Player.GetComponentsInChildren<Renderer>())renderer.forceRenderingOff=true;
            var camera=new GameObject("Polish Review Camera").AddComponent<Camera>();camera.fieldOfView=70;camera.nearClipPlane=.05f;camera.farClipPlane=1000;
            var p=level.portals[0].transform.position;
            camera.transform.position=p+new Vector3(8,0,-18);camera.transform.LookAt(p+new Vector3(0,0,20));
            Capture(camera,Log+name+"-relay.png",1600,900);
            camera.transform.position=name=="TutorialGreybox"?new Vector3(0,2,-5):new Vector3(7,3,38);camera.transform.LookAt(name=="TutorialGreybox"?new Vector3(0,3,28):new Vector3(0,4,68));
            Capture(camera,Log+name+"-route.png",1600,900);Object.DestroyImmediate(camera.gameObject);
        }

        public static void Capture(Camera camera,string output,int width,int height,bool postProcessing=true)
        {
            camera.allowHDR=true;camera.allowMSAA=true;
            var extra=camera.GetUniversalAdditionalCameraData();extra.renderPostProcessing=false;extra.antialiasing=postProcessing?AntialiasingMode.SubpixelMorphologicalAntiAliasing:AntialiasingMode.None;extra.antialiasingQuality=AntialiasingQuality.High;
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){antiAliasing=4};rt.Create();camera.targetTexture=rt;
            // A batch editor can report a 640px display while rendering a 1920px target.
            // Rasterize dynamic UI fonts at the target scale, then restore the live canvas.
            var canvases=Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceCamera&&c.worldCamera==camera).ToArray();
            var canvasStates=canvases.Select(c=>(canvas:c,scale:c.scaleFactor,scaler:c.GetComponent<UnityEngine.UI.CanvasScaler>(),enabled:c.GetComponent<UnityEngine.UI.CanvasScaler>()!=null&&c.GetComponent<UnityEngine.UI.CanvasScaler>().enabled)).ToArray();
            foreach(var state in canvasStates)
            {
                var reference=state.scaler!=null?state.scaler.referenceResolution:new Vector2(1920,1080);
                float match=state.scaler!=null?state.scaler.matchWidthOrHeight:.5f;
                if(state.scaler!=null)state.scaler.enabled=false;
                state.canvas.scaleFactor=Mathf.Pow(width/reference.x,1-match)*Mathf.Pow(height/reference.y,match);
                foreach(var text in state.canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))text.SetAllDirty();
            }
            Canvas.ForceUpdateCanvases();
            var request=new RenderPipeline.StandardRequest{destination=rt,isPreview=false};
            RenderPipeline.SubmitRenderRequest(camera,request);
            // Single-camera editor requests need an explicit volume update after pipeline initialization.
            VolumeManager.instance.ResetMainStack();VolumeManager.instance.Update(camera.transform,~0);
            extra.renderPostProcessing=postProcessing&&Object.FindAnyObjectByType<Volume>()!=null;
            RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
            var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            var pixels=image.GetPixels32();int min=255,max=0;long sum=0;int count=0;
            for(int i=0;i<pixels.Length;i+=31){int value=Mathf.Max(pixels[i].r,Mathf.Max(pixels[i].g,pixels[i].b));min=Mathf.Min(min,value);max=Mathf.Max(max,value);sum+=value;count++;}
            if(max-min<20||sum/(float)count<10)throw new InvalidOperationException("Empty or unreadably dark capture: "+output);
            File.WriteAllBytes(output,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
            foreach(var state in canvasStates)
            {
                state.canvas.scaleFactor=state.scale;if(state.scaler!=null)state.scaler.enabled=state.enabled;
                foreach(var text in state.canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))text.SetAllDirty();
            }
            rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);
        }
    }
}
