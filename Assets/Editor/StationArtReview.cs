using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Offline art pass: ordinary mesh assets, linked prefabs and scene objects only.
    public static class StationArtReview
    {
        const string Kit="Assets/Prefabs/Environment/Station/";
        const string Mats="Assets/Graphics/Materials/Environment/Station/";
        const string Meshes="Assets/Graphics/Meshes/Environment/Station/";
        const string Log="Logs/ArtReview";
        static Material white,dark,metal,orange,ink,floor,lamp,green,red;
        static GameObject wallPanel,deckPlate,edgeGirder,hazard,bulkheadTrim,routeBoard;
        static Font font;
        static readonly List<string> report=new();

        public static void Apply()
        {
            Directory.CreateDirectory(Log);report.Clear();font=StationTypography.DisplayFont;
            MakeKit();ImproveEnemies();ImproveInterface();
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.msaaSampleCount=4;EditorUtility.SetDirty(pipeline);
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            var paths=catalog.stages.Select(s=>s.sceneName=="TutorialGreybox"?"Assets/_Scenes/TutorialGreybox.unity":"Assets/_Scenes/Campaign/"+s.sceneName+".unity").ToArray();
            for(int index=0;index<paths.Length;index++)
            {
                var scene=EditorSceneManager.OpenScene(paths[index]);
                var colliders=Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).ToDictionary(c=>c,Signature);
                var texts=Object.FindObjectsByType<TextMesh>().ToDictionary(t=>t,t=>t.transform.localToWorldMatrix.ToString("R"));
                var level=Object.FindAnyObjectByType<CampaignLevel>();
                var original=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Station Art Refinement");
                if(original!=null){report.Add(scene.name+": already refined; manual artwork preserved.");continue;}
                var art=new GameObject("Station Art Refinement").transform;
                var structure=Group("01 Deck structure and plates",art);var surfaces=Group("02 Pressure panels and services",art);
                var exterior=Group("03 Connected exterior structures",art);var signs=Group("04 Sector markings and gates",art);
                var boxes=colliders.Keys.OfType<BoxCollider>().Where(c=>!c.isTrigger&&(c.gameObject.layer==6||c.gameObject.layer==7)).ToArray();
                foreach(var box in boxes)
                {
                    Vector3 size=Vector3.Scale(box.size,box.transform.lossyScale);
                    string n=box.name.ToLowerInvariant();
                    if(size.y<1.6f&&size.x>7&&size.z>7&&Mathf.Abs(Vector3.Dot(box.transform.up,Vector3.up))>.95f&&!n.Contains("roof")&&!n.Contains("ceiling")&&!n.Contains("ramp"))
                        DetailDeck(box,structure,size,index);
                    else if(index>0&&size.x<2&&size.y>5&&size.z>10)
                        DetailWall(box,surfaces,size);
                }
                ConnectExterior(exterior);
                foreach(var portal in level.portals)Gate(portal,signs);
                foreach(var light in Object.FindObjectsByType<Light>())
                {
                    if(light.type==LightType.Point){light.intensity=Mathf.Clamp(light.intensity*2.4f,18,40);light.color=new Color(1,.83f,.62f);light.shadows=LightShadows.None;}
                    if(light.type==LightType.Directional){light.color=new Color(.79f,.87f,1);light.intensity=1.35f;light.shadowStrength=.85f;}
                }
                RenderSettings.ambientLight=new Color(.25f,.29f,.36f);
                foreach(var camera in Object.FindObjectsByType<Camera>()){camera.allowMSAA=true;EditorUtility.SetDirty(camera);PrefabUtility.RecordPrefabInstancePropertyModifications(camera);}
                // Colored identification belongs on side walls and gate headers, never across the aiming view.
                if(index>0)
                {
                    Label("SECTOR "+index.ToString("00"),signs,new Vector3(11.9f,6,16),Quaternion.Euler(0,90,0),.14f,new Color(1,.65f,.25f));
                    Label(catalogTitle(index),signs,new Vector3(-11.9f,5,12),Quaternion.Euler(0,-90,0),.07f,new Color(.86f,.9f,.94f));
                }
                Physics.SyncTransforms();
                foreach(var pair in colliders)Require(pair.Key!=null&&Signature(pair.Key)==pair.Value,"Gameplay collision changed: "+pair.Key);
                Require(Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).Length==colliders.Count,"Art must not add collision");
                foreach(var pair in texts)Require(pair.Key!=null&&pair.Key.transform.localToWorldMatrix.ToString("R")==pair.Value,"Original teaching text moved");
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                report.Add(scene.name+": "+colliders.Count+" colliders preserved; "+texts.Count+" existing text transforms preserved; "+art.GetComponentsInChildren<MeshRenderer>().Length+" new linked art modules.");
            }
            AssetDatabase.SaveAssets();File.WriteAllLines(Log+"/art-preservation-audit.txt",report);
            FinishReview();
            Debug.Log("ART_REVIEW_COMPLETE");
        }
        static string catalogTitle(int index)
        {
            var c=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");return c.stages[index].title.Split('/').Last().Trim().ToUpperInvariant();
        }
        static void MakeKit()
        {
            white=Mat("Station Powder Coat");dark=Mat("Graphite Frame");metal=Mat("Brushed Edge");lamp=Mat("Warm Diffuser");
            orange=ColorMaterial("Safety Orange",new Color(.88f,.31f,.065f),.2f,.32f);
            ink=ColorMaterial("Recess Graphite",new Color(.045f,.065f,.08f),.4f,.3f);
            floor=ColorMaterial("Deck Plate Titanium",new Color(.26f,.30f,.34f),.45f,.32f);
            green=Emissive("Extraction Lamp",new Color(.22f,1,.57f),2);
            red=Emissive("Security Optics",new Color(1,.15f,.055f),2);
            var b=new ArtMeshBuilder();
            b.Box(Vector3.zero,new Vector3(8,6,.035f),.1f,.005f,ink);
            foreach(float x in new[]{-1.98f,1.98f})
            {
                b.Box(new Vector3(x,0,.027f),new Vector3(3.87f,5.7f,.032f),.28f,.008f,white);
                b.Box(new Vector3(x,-2.32f,.05f),new Vector3(3.3f,.48f,.025f),.06f,.004f,dark);
                for(int i=0;i<9;i++)b.Box(new Vector3(x-1.4f+i*.35f,-2.32f,.067f),new Vector3(.18f,.28f,.018f),.035f,.004f,metal);
                b.Box(new Vector3(x,1.9f,.05f),new Vector3(3.2f,.24f,.025f),.04f,.004f,orange);
                b.Box(new Vector3(x-1.3f,1.42f,.052f),new Vector3(.46f,.38f,.028f),.05f,.006f,dark);
                b.Box(new Vector3(x-1.3f,1.42f,.07f),new Vector3(.25f,.08f,.012f),.02f,.002f,lamp);
                foreach(float y in new[]{-1.7f,.9f})b.Box(new Vector3(x+1.55f,y,.055f),new Vector3(.075f,.34f,.018f),.015f,.004f,metal);
            }
            wallPanel=Module("Pressure Panel 8x6m",b);
            b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(8,8,.014f),.12f,.003f,floor);
            foreach(float side in new[]{-1f,1f})
            {
                b.Box(new Vector3(side*3.82f,0,.010f),new Vector3(.065f,7.5f,.009f),.01f,.002f,metal);
                b.Box(new Vector3(0,side*3.82f,.010f),new Vector3(7.5f,.065f,.009f),.01f,.002f,metal);
                for(int i=0;i<4;i++)b.Box(new Vector3(side*3.55f,-2.8f+i*1.85f,.013f),new Vector3(.10f,.28f,.008f),.02f,.001f,ink);
                b.Box(new Vector3(side*3.35f,3.35f,.013f),new Vector3(.50f,.12f,.008f),.015f,.001f,orange);
            }
            deckPlate=Module("Titanium Deck Plate 8m",b);
            b=new ArtMeshBuilder();b.Box(new Vector3(0,0,-.18f),new Vector3(8,1.65f,.4f),.2f,.06f,dark);
            foreach(float y in new[]{-.67f,.67f})b.Box(new Vector3(0,y,.07f),new Vector3(8,.18f,.22f),.05f,.025f,metal);
            for(int i=0;i<4;i++)
            {
                float x=-3+i*2;b.Box(new Vector3(x,0,.065f),new Vector3(1.80f,.96f,.10f),.16f,.018f,ink);
                b.Beam(new Vector3(x-.75f,-.5f,.16f),new Vector3(x+.75f,.5f,.16f),.12f,metal);
                b.Box(new Vector3(x,.42f,.16f),new Vector3(.72f,.12f,.07f),.02f,.01f,orange);
            }
            edgeGirder=Module("Deck Edge Girder 8m",b);
            b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(8,.7f,.012f),.06f,.002f,orange);
            for(float x=-3.6f;x<3.8f;x+=.6f)b.Face(new[]{new Vector3(x-.12f,-.35f,.009f),new Vector3(x+.12f,-.35f,.009f),new Vector3(x+.52f,.35f,.009f),new Vector3(x+.28f,.35f,.009f)},ink,Vector3.forward);
            hazard=Module("Hazard Threshold 8m",b);
            b=new ArtMeshBuilder();
            foreach(float x in new[]{-13.38f,13.38f})
            {
                b.Box(new Vector3(x,5.2f,0),new Vector3(.22f,6.1f,.05f),.03f,.009f,orange);
                b.Box(new Vector3(x,8.7f,0),new Vector3(.35f,.8f,.08f),.08f,.018f,ink);
                b.Box(new Vector3(x,8.7f,.05f),new Vector3(.12f,.52f,.025f),.025f,.004f,lamp);
            }
            b.Box(new Vector3(-4.6f,11.55f,0),new Vector3(8.8f,.22f,.04f),.04f,.009f,orange);
            bulkheadTrim=Module("Bulkhead Identification Trim",b);
            b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(5,1.4f,.10f),.18f,.025f,ink);
            b.Box(new Vector3(-2.25f,0,.07f),new Vector3(.14f,1.08f,.04f),.02f,.007f,orange);
            b.Box(new Vector3(0,-.5f,.06f),new Vector3(4.1f,.06f,.025f),.015f,.004f,metal);
            routeBoard=Module("Navigation Plate 5m",b);
            DecorateBulkheadPrefab();AssetDatabase.SaveAssets();
        }
        static void DecorateBulkheadPrefab()
        {
            string path=Kit+"Open Bulkhead 28m.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            if(root.transform.Find("Identification Trim Front")==null)
            {
                var a=Place(bulkheadTrim,root.transform,new Vector3(0,0,-.90f),Quaternion.Euler(0,180,0),Vector3.one);a.name="Identification Trim Front";
                a=Place(bulkheadTrim,root.transform,new Vector3(0,0,.90f),Quaternion.identity,Vector3.one);a.name="Identification Trim Rear";
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        static void DetailDeck(BoxCollider box,Transform parent,Vector3 size,int index)
        {
            Vector3 center=box.transform.TransformPoint(box.center);float top=center.y+size.y/2;
            int across=Mathf.Max(1,Mathf.CeilToInt(size.x/8)),along=Mathf.Max(1,Mathf.CeilToInt(size.z/8));
            float dx=size.x/across,dz=size.z/along;
            // In the existing tutorial retain the authored deck hatches and apply perimeter structure only.
            if(index>0)
            {
                for(int x=0;x<across;x++)for(int z=0;z<along;z++)
                    Place(deckPlate,parent,new Vector3(center.x-size.x/2+(x+.5f)*dx,top+.012f,center.z-size.z/2+(z+.5f)*dz),Quaternion.LookRotation(Vector3.up,Vector3.forward),new Vector3(dx/8,dz/8,1));
            }
            foreach(int side in new[]{-1,1})for(int i=0;i<along;i++)
                Place(edgeGirder,parent,new Vector3(center.x+side*(size.x/2+.015f),top-.84f,center.z-size.z/2+(i+.5f)*dz),Quaternion.Euler(0,side*90,0),new Vector3(dz/8,1,1));
            // Hazard bars only at exposed ends, never where two decks meet.
            foreach(int side in new[]{-1,1})
            {
                Vector3 point=new Vector3(center.x,top+1,center.z+side*(size.z/2+.6f));
                if(!Physics.Raycast(point,Vector3.down,1.8f,1<<6,QueryTriggerInteraction.Ignore))
                    Place(hazard,parent,new Vector3(center.x,top+.035f,center.z+side*(size.z/2-.5f)),Quaternion.LookRotation(Vector3.up,Vector3.forward),new Vector3(Mathf.Min(size.x-1,20)/8,1,1));
            }
        }
        static void DetailWall(BoxCollider box,Transform parent,Vector3 size)
        {
            Vector3 center=box.transform.TransformPoint(box.center);int side=center.x>=0?1:-1;
            int columns=Mathf.CeilToInt(size.z/8);int rows=Mathf.Max(1,Mathf.RoundToInt(size.y/6));
            float width=size.z/columns,height=size.y/rows;
            for(int x=0;x<columns;x++)for(int y=0;y<rows;y++)
                Place(wallPanel,parent,new Vector3(center.x-side*(size.x/2+.005f),center.y-size.y/2+(y+.5f)*height,center.z-size.z/2+(x+.5f)*width),Quaternion.Euler(0,-side*90,0),new Vector3(width/8,height/6,box.gameObject.layer==7?.18f:.4f));
        }
        static void ConnectExterior(Transform parent)
        {
            var habitats=Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh!=null&&f.sharedMesh.name=="Exterior Habitat 18m").Select(f=>f.transform).ToArray();
            var radiators=Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh!=null&&f.sharedMesh.name=="Exterior Radiator Wing 12m").Select(f=>f.transform).ToArray();
            var truss=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"Exterior Truss 6m.prefab");
            foreach(var habitat in habitats)
            {
                Vector3 a=habitat.position+Vector3.down*5;
                Vector3 b=new Vector3(Mathf.Sign(a.x)*19,-6,a.z);
                Span(truss,parent,a,b);
            }
            foreach(var radiator in radiators)
            {
                var nearest=habitats.Where(t=>Mathf.Sign(t.position.x)==Mathf.Sign(radiator.position.x)).OrderBy(t=>Vector3.Distance(t.position,radiator.position)).FirstOrDefault();
                Vector3 b=nearest!=null?nearest.position+Vector3.down*5:new Vector3(Mathf.Sign(radiator.position.x)*20,-6,radiator.position.z);
                Span(truss,parent,radiator.position,b);
            }
        }
        static void Span(GameObject prefab,Transform parent,Vector3 a,Vector3 b)
        {
            Vector3 delta=b-a;int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/6));
            for(int i=0;i<count;i++)Place(prefab,parent,a+delta*((i+.5f)/count),Quaternion.LookRotation(delta.normalized),new Vector3(.6f,.6f,delta.magnitude/count/6));
        }
        static void Gate(CampaignPortal portal,Transform parent)
        {
            float bottom=portal.transform.position.y-5;float z=portal.transform.position.z;
            var sign=Place(routeBoard,parent,new Vector3(0,bottom+9.4f,z-.94f),Quaternion.Euler(0,180,0),new Vector3(1.6f,1,1));
            Label(portal.isFinish?"EXTRACTION":"RELAY "+(portal.order+1).ToString("00"),parent,new Vector3(0,bottom+9.4f,z-1.02f),Quaternion.identity,.15f,portal.isFinish?new Color(.4f,1,.65f):new Color(1,.78f,.4f));
            foreach(float side in new[]{-1f,1f})
            {
                var b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(.16f,4,.12f),.03f,.02f,portal.isFinish?green:lamp);
                // Shared module assets rather than one mesh per gate.
                var module=Module(portal.isFinish?"Extraction Guide Light":"Checkpoint Guide Light",b);
                Place(module,parent,new Vector3(side*12.1f,bottom+3.5f,z-.3f),Quaternion.identity,Vector3.one);
            }
        }
        static void ImproveEnemies()
        {
            var b=new ArtMeshBuilder();
            b.Box(new Vector3(0,.14f,0),new Vector3(.98f,.28f,.98f),.15f,.045f,dark);
            b.Box(new Vector3(0,.72f,0),new Vector3(.78f,1.05f,.76f),.15f,.08f,white);
            foreach(float x in new[]{-.35f,.35f})
            {
                b.Box(new Vector3(x,.7f,-.39f),new Vector3(.12f,.82f,.05f),.025f,.009f,orange);
                b.Box(new Vector3(x,1.14f,-.41f),new Vector3(.11f,.08f,.06f),.02f,.01f,red);
            }
            b.Box(new Vector3(0,.52f,-.40f),new Vector3(.42f,.35f,.04f),.04f,.008f,ink);
            for(int i=0;i<4;i++)b.Box(new Vector3(0,.40f+i*.08f,-.43f),new Vector3(.34f,.026f,.025f),.004f,.003f,metal);
            var body=Module("Security Tower Base",b);
            b=new ArtMeshBuilder();b.Box(Vector3.zero,new Vector3(.90f,.52f,.72f),.13f,.07f,white);
            foreach(float x in new[]{-.40f,.40f})b.Box(new Vector3(x,0,0),new Vector3(.12f,.42f,.72f),.06f,.025f,dark);
            b.Annulus(.19f,.12f,.28f,.83f,16,dark);b.Annulus(.20f,.13f,.70f,.78f,16,metal);
            b.Box(new Vector3(-.23f,.08f,.39f),new Vector3(.18f,.09f,.06f),.03f,.01f,red);
            var head=Module("Security Tower Head",b);
            string path="Assets/Prefabs/Combat/TriggerTower.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            if(root.transform.Find("Station Tower Body")==null)
            {
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())renderer.enabled=false;
                Place(body,root.transform,Vector3.zero,Quaternion.identity,Vector3.one).name="Station Tower Body";
                Place(head,root.transform.Find("Aim Pivot"),Vector3.zero,Quaternion.identity,Vector3.one).name="Station Tower Head";
            }
            foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.isStatic=false;
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            b=new ArtMeshBuilder();b.Box(new Vector3(0,.75f,0),new Vector3(.72f,1.18f,.65f),.16f,.08f,dark);
            b.Box(new Vector3(0,1.48f,0),new Vector3(.78f,.50f,.70f),.14f,.07f,white);
            b.Box(new Vector3(0,1.50f,.36f),new Vector3(.60f,.22f,.06f),.055f,.012f,ink);
            b.Box(new Vector3(0,1.51f,.40f),new Vector3(.40f,.055f,.03f),.016f,.006f,red);
            foreach(float side in new[]{-1f,1f})
            {
                b.Box(new Vector3(side*.31f,.76f,0),new Vector3(.16f,.95f,.72f),.075f,.035f,white);
                b.Box(new Vector3(side*.30f,1.03f,.38f),new Vector3(.12f,.35f,.035f),.025f,.008f,orange);
                b.Box(new Vector3(side*.22f,.16f,0),new Vector3(.24f,.25f,.75f),.065f,.035f,metal);
            }
            b.Box(new Vector3(0,.83f,.35f),new Vector3(.35f,.5f,.045f),.07f,.012f,orange);
            var robot=Module("Maintenance Pursuer Shell",b);
            path="Assets/Prefabs/Combat/MeleeEnemy.prefab";root=PrefabUtility.LoadPrefabContents(path);
            if(root.transform.Find("Station Pursuer Shell")==null)
            {
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())renderer.enabled=false;
                Place(robot,root.transform,Vector3.zero,Quaternion.identity,Vector3.one).name="Station Pursuer Shell";
            }
            foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.isStatic=false;
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        static void ImproveInterface()
        {
            string path="Assets/Prefabs/Campaign/CampaignInterface.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            var ui=root.GetComponent<CampaignUI>();
            if(root.GetComponent<PlacardStyled>()!=null){PrefabUtility.UnloadPrefabContents(root);return;}
            foreach(var slider in root.GetComponentsInChildren<Slider>(true))
            {
                slider.fillRect.sizeDelta=Vector2.zero;slider.fillRect.anchoredPosition=Vector2.zero;
                slider.fillRect.anchorMin=Vector2.zero;slider.fillRect.anchorMax=new Vector2(slider.normalizedValue,1);
            }
            foreach(var button in root.GetComponentsInChildren<Button>(true))
            {
                // Already styled (later front-end passes refine these); re-running must not darken
                // the amber primary buttons, which made their dark labels unreadable.
                if(button.transform.Find("Amber Edge")!=null)continue;
                var image=button.GetComponent<Image>();if(image!=null)image.color=new Color(.10f,.15f,.19f,.98f);
                var colors=button.colors;colors.highlightedColor=new Color(1,.70f,.28f);colors.selectedColor=new Color(.84f,.92f,1);button.colors=colors;
                if(button.transform.Find("Amber Edge")==null)
                {
                    var edge=new GameObject("Amber Edge",typeof(RectTransform),typeof(Image));edge.transform.SetParent(button.transform,false);
                    var rt=(RectTransform)edge.transform;rt.anchorMin=new Vector2(0,0);rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,.5f);rt.sizeDelta=new Vector2(4,-16);rt.anchoredPosition=new Vector2(8,0);
                    edge.GetComponent<Image>().color=new Color(.93f,.49f,.15f);edge.GetComponent<Image>().raycastTarget=false;
                }
            }
            foreach(var image in root.GetComponentsInChildren<Image>(true))
                if(image.name=="Left Reading Panel")image.color=new Color(.015f,.03f,.045f,.94f);
            var title=root.transform.Find("Home/Title").GetComponent<Text>();title.supportRichText=true;title.text="SPACE\n<color=#F0AE55>RUNNER</color>";
            foreach(var text in root.GetComponentsInChildren<Text>(true))
            {text.text=text.text.Replace("R / ESC     WATCH MENU","ESC     WATCH MENU").Replace("R  WATCH","ESC  WATCH");}
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        public static void FinishReview()
        {
            font=StationTypography.DisplayFont;MakeKit();ImproveInterface();DetailExteriorPrefabs();
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");var names=catalog.stages.Select(s=>s.sceneName).ToArray();
            for(int i=1;i<names.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/"+names[i]+".unity");
                var colliders=Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).ToDictionary(c=>c,Signature);
                var root=GameObject.Find("Station Art Refinement");Require(root!=null,"Run initial art pass first");
                foreach(var text in root.GetComponentsInChildren<TextMesh>())
                {
                    if(text.text.StartsWith("SECTOR ")){text.transform.SetPositionAndRotation(new Vector3(11.9f,6,16),Quaternion.Euler(0,90,0));text.characterSize=.14f;}
                    else if(text.text==catalogTitle(i)){text.transform.SetPositionAndRotation(new Vector3(-11.9f,5,12),Quaternion.Euler(0,-90,0));text.characterSize=.07f;}
                }
                // Existing deck inlays sit above the new plates to avoid coincident surfaces.
                foreach(var filter in Object.FindObjectsByType<MeshFilter>())
                    if(filter.sharedMesh!=null&&(filter.sharedMesh.name=="Deck Service Hatch 2m"||filter.sharedMesh.name=="Neutral Direction Inlay"))
                    {
                        // The scene name marks this editor-only migration; no gameplay component is added.
                        if(filter.name.EndsWith(" - Raised above deck plate"))continue;
                        filter.transform.position+=Vector3.up*.035f;filter.name+=" - Raised above deck plate";
                        PrefabUtility.RecordPrefabInstancePropertyModifications(filter.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(filter.gameObject);
                    }
                foreach(var pair in colliders)Require(pair.Key!=null&&Signature(pair.Key)==pair.Value,"Refinement moved collision");
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();CorrectEnemyClearance();
            Debug.Log("ART_FINISH_REVIEW_COMPLETE");
        }
        static void DetailExteriorPrefabs()
        {
            var b=new ArtMeshBuilder();
            for(int x=0;x<6;x++)
            {
                float at=-5+x*2;b.Box(new Vector3(at,0,0),new Vector3(1.8f,7.5f,.09f),.12f,.018f,metal);
                for(int y=0;y<7;y++)b.Box(new Vector3(at,-3.15f+y*1.05f,.065f),new Vector3(1.62f,.70f,.05f),.06f,.009f,ink);
            }
            foreach(float y in new[]{-3.65f,3.65f})b.Box(new Vector3(0,y,.08f),new Vector3(11.6f,.14f,.06f),.025f,.009f,orange);
            // The radiator wing is now thin, double-sided panels (ExteriorDetailPass); the old rear board would float behind it.
            Module("Radiator Rear Cooling Cells",b);
            b=new ArtMeshBuilder();b.Annulus(3.68f,3.38f,-.08f,.08f,24,orange);b.Annulus(3.2f,2.9f,-.09f,.10f,24,dark);
            b.Box(Vector3.zero,new Vector3(3.4f,4.2f,.20f),.65f,.055f,dark);
            foreach(float x in new[]{-.82f,.82f})b.Box(new Vector3(x,0,.14f),new Vector3(1.5f,3.8f,.08f),.35f,.018f,metal);
            b.Box(new Vector3(0,.9f,.20f),new Vector3(2.4f,.15f,.06f),.025f,.01f,lamp);
            var cap=Module("Pressure Hatch Endcap",b);
            Attach("Exterior Habitat 18m","Forward pressure hatch",cap,new Vector3(0,0,9.08f),Quaternion.identity);
            Attach("Exterior Habitat 18m","Rear pressure hatch",cap,new Vector3(0,0,-9.08f),Quaternion.Euler(0,180,0));
            Attach("Exterior Docking Hub 12m","Forward docking hatch",cap,new Vector3(0,0,6.1f),Quaternion.identity);
            Attach("Exterior Docking Hub 12m","Rear docking hatch",cap,new Vector3(0,0,-6.2f),Quaternion.Euler(0,180,0));
        }
        static void Attach(string prefabName,string childName,GameObject module,Vector3 pos,Quaternion rotation)
        {
            string path=Kit+prefabName+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            if(root.transform.Find(childName)==null)Place(module,root.transform,pos,rotation,Vector3.one).name=childName;
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        public static void CaptureChallengeViews()
        {
            Directory.CreateDirectory(Log);
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");var names=catalog.stages.Select(s=>s.sceneName).ToArray();
            for(int i=1;i<names.Length;i++)
            {
                EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/"+names[i]+".unity");
                var player=Object.FindAnyObjectByType<FirstPersonController>();var body=player.GetComponent<Renderer>();if(body!=null)body.forceRenderingOff=true;
                Vector3 from=new Vector3(7,3,38),to=new Vector3(0,4,68);
                if(i==2||i==3)to=new Vector3(-9,4,58);
                if(i==4){from=new Vector3(7,6,40);to=new Vector3(-3,13,75);}
                CameraShot(Log+"/"+names[i]+"-challenge.png",from,to);
                if(i==5||i==6)
                {
                    var actor=Object.FindObjectsByType<EnemyActor>(FindObjectsInactive.Include).OrderBy(t=>t.transform.position.z).First();
                    var point=actor.transform.position;
                    CameraShot(Log+"/"+(i==5?"security-tower":"maintenance-pursuer")+".png",point+new Vector3(-2.2f,2,3.2f),point+Vector3.up*.9f);
                }
            }
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
        }
        public static void CorrectEnemyClearance()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");var names=catalog.stages.Select(s=>s.sceneName).ToArray();var fixes=new List<string>();
            for(int i=1;i<names.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/"+names[i]+".unity");Physics.SyncTransforms();bool changed=false;
                foreach(var enemy in Object.FindObjectsByType<MeleeEnemy>())
                {
                    var p=enemy.transform.position;
                    if(Physics.OverlapCapsule(p+Vector3.up*.46f,p+Vector3.up*1.54f,.44f,(1<<6)|(1<<7),QueryTriggerInteraction.Ignore).Length==0)continue;
                    Vector3 safe=new Vector3(Mathf.Sign(p.x)*12,p.y,p.z);
                    Require(Physics.OverlapCapsule(safe+Vector3.up*.46f,safe+Vector3.up*1.54f,.44f,(1<<6)|(1<<7),QueryTriggerInteraction.Ignore).Length==0,"No clear enemy spawn near "+p);
                    enemy.transform.position=safe;PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);changed=true;
                    fixes.Add(scene.name+" / "+enemy.name+": "+p+" -> "+safe);
                }
                if(changed){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
            }
            File.WriteAllLines(Log+"/enemy-clearance-fixes.txt",fixes);CampaignAuthoring.Audit();CampaignAuthoring.CapturePreviews();CaptureReview();CaptureChallengeViews();
        }
        public static void CaptureReview()
        {
            Directory.CreateDirectory(Log);
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");var names=catalog.stages.Select(s=>s.sceneName).ToArray();
            for(int i=0;i<names.Length;i++)
            {
                EditorSceneManager.OpenScene(i==0?"Assets/_Scenes/TutorialGreybox.unity":"Assets/_Scenes/Campaign/"+names[i]+".unity");
                var level=Object.FindAnyObjectByType<CampaignLevel>();var body=level.Player.GetComponent<Renderer>();if(body!=null)body.forceRenderingOff=true;
                CameraShot(Log+"/"+names[i]+"-entry.png",i==0?new Vector3(0,2,-5):new Vector3(0,2,9),i==0?new Vector3(0,3,28):new Vector3(0,3,60));
                if(i>0)
                {
                    var checkpoint=level.portals[0].transform.position;
                    CameraShot(Log+"/"+names[i]+"-relay.png",checkpoint+new Vector3(8,0,-18),checkpoint+new Vector3(0,0,20));
                }
            }
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
            catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            var root=(GameObject)PrefabUtility.InstantiatePrefab(catalog.interfacePrefab.gameObject);var ui=root.GetComponent<CampaignUI>();ui.background.sprite=catalog.menuBackground!=null?catalog.menuBackground:catalog.stages[0].preview;
            var camera=Object.FindAnyObjectByType<Camera>();camera.allowMSAA=true;var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            foreach(string page in new[]{"home","selection","settings"})
            {
                ui.home.SetActive(page=="home");ui.selection.SetActive(page=="selection");ui.settingsPanel.SetActive(page=="settings");
                if(page=="selection"){ui.levelPreview.sprite=catalog.stages[4].preview;ui.stageTitle.text=catalog.stages[4].title;ui.stageDescription.text=catalog.stages[4].description;ui.stageBest.text="PERSONAL BEST  02:16.42";}
                Canvas.ForceUpdateCanvases();SaveCamera(camera,Log+"/menu-"+page+".png",1920,1080);
            }
            Object.DestroyImmediate(root);
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
        }
        static void CameraShot(string path,Vector3 from,Vector3 to)
        {
            var camera=new GameObject("Art Review Camera").AddComponent<Camera>();camera.transform.position=from;camera.transform.LookAt(to);camera.fieldOfView=70;camera.nearClipPlane=.06f;camera.farClipPlane=1000;camera.allowMSAA=true;
            SaveCamera(camera,path,1600,900);Object.DestroyImmediate(camera.gameObject);
        }
        static void SaveCamera(Camera camera,string path,int width,int height)
        {
            StationLightingPolish.Capture(camera,path,width,height);
        }
        static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Mats+name+".mat");
        static Material ColorMaterial(string name,Color color,float metallic,float smooth)
        {
            var m=Mat(name);if(m!=null)return m;m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);AssetDatabase.CreateAsset(m,Mats+name+".mat");return m;
        }
        static Material Emissive(string name,Color color,float strength)
        {
            var m=ColorMaterial(name,color,0,.25f);m.SetColor("_EmissionColor",color*strength);m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;EditorUtility.SetDirty(m);return m;
        }
        static GameObject Module(string name,ArtMeshBuilder builder)
        {
            string path=Kit+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var mesh=builder.Make(name);AssetDatabase.CreateAsset(mesh,Meshes+name+".asset");var go=new GameObject(name){layer=2};go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=builder.Materials.ToArray();
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);Object.DestroyImmediate(go);return prefab;
        }
        static GameObject Place(GameObject prefab,Transform parent,Vector3 pos,Quaternion rotation,Vector3 scale)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.transform.localPosition=pos;go.transform.localRotation=rotation;go.transform.localScale=scale;go.isStatic=true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);return go;
        }
        static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        static void Label(string text,Transform parent,Vector3 pos,Quaternion rotation,float size,Color color)
        {
            var go=new GameObject(text){layer=2};go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=rotation;
            var label=go.AddComponent<TextMesh>();label.font=font;label.fontSize=80;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.text=text;label.color=color;
            var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=font.material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static string Signature(Collider c)=>EditorJsonUtility.ToJson(c)+c.transform.localToWorldMatrix.ToString("R")+c.gameObject.layer;
        static void Require(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
    }
}
