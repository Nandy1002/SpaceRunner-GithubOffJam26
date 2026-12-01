using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SpaceRunner.Editor
{
    public static partial class CampaignAuthoring
    {
        public static void FinalizeInterface()
        {
            const string path="Assets/Prefabs/Campaign/CampaignInterface.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            if(root.GetComponent<PlacardStyled>()!=null){PrefabUtility.UnloadPrefabContents(root);root=null;}
            if(root!=null){
            var heading=root.transform.Find("Home/Title").GetComponent<Text>();
            heading.fontSize=100;heading.fontStyle=FontStyle.Bold;
            heading.rectTransform.sizeDelta=new Vector2(720,290);
            heading.verticalOverflow=VerticalWrapMode.Overflow;
            foreach(var label in root.GetComponentsInChildren<Text>(true))
                label.text=label.text.Replace("SHIFT     SPRINT","HOLD W     BUILD INTO SPRINT").Replace("E     DASH","SHIFT     DASH").Replace("C     CROUCH / SLIDE","C     SLIDE").Replace("E  DASH","SHIFT  DASH");
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            }
            foreach(string name in Names.Skip(1))
            {
                var scene=EditorSceneManager.OpenScene(SceneFolder+"/"+name+".unity");bool changed=false;
                foreach(var text in Object.FindObjectsByType<TextMesh>())
                    if(text.text.Contains("SPACE + E")){text.text=text.text.Replace("SPACE + E","SPACE + SHIFT");text.name=text.text;changed=true;}
                if(changed)EditorSceneManager.SaveScene(scene);
            }
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
            catalog.stages[1].description=catalog.stages[1].description.Replace("use E to dash","use Shift to dash");
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            Audit();CapturePreviews();
        }
        [MenuItem("Space Runner/Campaign/Audit Saved Campaign")]
        public static void Audit()
        {
            Directory.CreateDirectory("Logs/Campaign");var report=new List<string>();
            foreach(string name in Names)
            {
                string path=name==Names[0]?"Assets/_Scenes/TutorialGreybox.unity":SceneFolder+"/"+name+".unity";
                var scene=EditorSceneManager.OpenScene(path);Physics.SyncTransforms();
                var level=Object.FindAnyObjectByType<CampaignLevel>();Require(level!=null,name+" missing level flow");
                Require(level.catalog!=null && level.catalog.interfacePrefab!=null && level.catalog.audioPrefab!=null,name+" missing services");
                Require(level.prototype!=null && level.Player!=null,name+" missing player");
                Require(level.portals.Length>=2,name+" missing checkpoints");
                for(int i=0;i<level.portals.Length;i++)
                {
                    var portal=level.portals[i];Require(portal.order==i,name+" portal order");
                    Require(portal.level==level && portal.respawn!=null,name+" portal references");
                    Require(portal.GetComponent<BoxCollider>().isTrigger,name+" portal must be a trigger");
                    Require(portal.isFinish==(i==level.portals.Length-1),name+" final portal");
                    Require(level.playBounds.Contains(portal.respawn.position),name+" checkpoint outside play area");
                    Require(Physics.Raycast(portal.respawn.position,Vector3.down,5,1<<6),name+" checkpoint has no floor: "+i);
                    Require(Physics.OverlapCapsule(portal.respawn.position-Vector3.up,portal.respawn.position+Vector3.up,.48f,(1<<6)|(1<<7),QueryTriggerInteraction.Ignore).Length==0,name+" checkpoint intersects solid geometry: "+i);
                }
                Require(Physics.Raycast(level.Player.transform.position,Vector3.down,5,1<<6),name+" spawn has no floor");
                foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,name+" missing script: "+t.name);
                    var mesh=t.GetComponent<MeshFilter>();if(mesh!=null)Require(mesh.sharedMesh!=null,name+" missing mesh: "+t.name);
                    var renderer=t.GetComponent<MeshRenderer>();if(renderer!=null)Require(renderer.sharedMaterials.All(m=>m!=null && m.shader!=null),name+" missing material: "+t.name);
                }
                var towers=Object.FindObjectsByType<TriggerTower>();
                foreach(var tower in towers)
                {
                    var data=new SerializedObject(tower);var muzzle=(Transform)data.FindProperty("muzzle").objectReferenceValue;
                    bool clear=false;
                    foreach(float x in new[]{-4f,0,4f})foreach(float offset in new[]{-10f,-4f,4f,10f})
                    {
                        Vector3 point=new Vector3(x,tower.transform.position.y+2,tower.transform.position.z+offset);
                        Vector3 ray=point-muzzle.position;
                        clear|=!Physics.Raycast(muzzle.position,ray.normalized,ray.magnitude,(1<<6)|(1<<7),QueryTriggerInteraction.Ignore);
                    }
                    Require(clear,name+" tower has no clear firing lane: "+tower.name);
                }
                int walls=Object.FindObjectsByType<BoxCollider>().Count(c=>c.gameObject.layer==7);
                foreach(var enemy in Object.FindObjectsByType<MeleeEnemy>())
                {
                    var p=enemy.transform.position;
                    Require(Physics.OverlapCapsule(p+Vector3.up*.46f,p+Vector3.up*1.54f,.44f,(1<<6)|(1<<7),QueryTriggerInteraction.Ignore).Length==0,name+" pursuer starts inside a solid obstacle: "+enemy.name);
                    Require(Physics.Raycast(p+Vector3.up,Vector3.down,2,1<<6),name+" pursuer has no floor");
                }
                if(name!=Names[0])
                {
                    int stripes=Object.FindObjectsByType<MeshRenderer>().Count(r=>r.sharedMaterial!=null&&r.sharedMaterial.name=="Wall Run Identification");
                    Require(walls==stripes,name+" blue markers do not match wall-run surfaces");
                    foreach(var c in Object.FindObjectsByType<Collider>())Require(c.gameObject.layer!=2,name+" decorative art has collision: "+c.name);
                }
                report.Add($"{name}: {level.portals.Length-1} checkpoints, {towers.Length} towers, {Object.FindObjectsByType<MeleeEnemy>().Length} pursuers, {walls} wall-run surfaces. References, spawn/respawn clearance, portal order and firing lanes PASS.");
            }
            File.WriteAllLines("Logs/Campaign/content-audit.txt",report);
            Debug.Log("CAMPAIGN_CONTENT_AUDIT_PASSED "+report.Count+" scenes");
        }
        static void Require(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
    }
}
