using System;
using System.IO;
using System.Linq;
using SpaceRunner.Audio;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using SpaceRunner.Demo;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Editor-only authoring. Output is ordinary scenes, linked prefabs and editable UI.
    // Existing campaign scenes are never regenerated, preserving later hand edits.
    public static partial class CampaignAuthoring
    {
        const string SceneFolder = "Assets/_Scenes/Campaign";
        const string DataPath = "Assets/Settings/Campaign.asset";
        const string Art = "Assets/Prefabs/Environment/Station/";
        const string Materials = "Assets/Graphics/Materials/Environment/Station/";
        const string PreviewFolder = "Assets/Graphics/Interface/Backgrounds";
        static Font font;
        static Material deck, hull, frame, accent, blue;
        static Transform geometry, scenery, enemies;
        static Transform segmentGeometry, segmentScenery;
        static CampaignLevel current;
        static float z;
        static int segmentNumber;
        static readonly string[] Names = { "TutorialGreybox", "Level01_DockingApproach", "Level02_ServiceSpine", "Level03_GravityFoundry", "Level04_OverheadTransit", "Level05_SecurityCrossfire", "Level06_MaintenancePursuit", "Level07_ArrayTraversal", "Level08_ReactorRelay", "Level09_LastDeparture" };
        static readonly string[] Titles = { "00 / Orientation", "01 / Docking Approach", "02 / Service Spine", "03 / Gravity Foundry", "04 / Overhead Transit", "05 / Security Crossfire", "06 / Maintenance Pursuit", "07 / Array Traversal", "08 / Reactor Relay", "09 / Last Departure" };
        static readonly string[] Descriptions = {
            "Learn movement, wall running and gravity control. Follow the station training route to extraction.",
            "Cross the exposed docking platforms. Build momentum, jump the breaks and use Shift to dash across the long transfer gap.",
            "Alternate between marked wall-run surfaces in the service spine. Blue strips identify wall-run routes.",
            "Transfer gravity onto the side walls to traverse the foundry. Return to floor gravity on the landing decks.",
            "The floor route is broken. Use the ceiling to cross each chamber, then drop to the marked exit platform.",
            "Three security yards create overlapping fire. Watch the straight projectiles and move between the cover islands.",
            "Maintenance units pursue you slowly but contact is lethal. Use the machinery aisles, jump gaps and wall route to escape.",
            "An exposed relay array combines offset jumps, wall running and gravity transfers. Recover at the sheltered relay deck.",
            "Cross the reactor through gravity chambers and security positions. Choose your timing before leaving cover.",
            "The final route combines every movement tool with crossfire and pursuit. Reach the departure gate to clear the station."
        };

        [MenuItem("Space Runner/Campaign/Create Missing Campaign Assets")]
        public static void CreateMissing()
        {
            Directory.CreateDirectory(SceneFolder); Directory.CreateDirectory("Assets/Prefabs/Campaign");
            Directory.CreateDirectory(PreviewFolder); AssetDatabase.Refresh();
            font = StationTypography.DisplayFont;
            deck = Mat("Station Deck"); hull = Mat("Station Powder Coat"); frame = Mat("Graphite Frame"); accent = Mat("Warm Wayfinding");
            const string bluePath = "Assets/Graphics/Materials/Environment/Station/Wall Run Identification.mat";
            blue = AssetDatabase.LoadAssetAtPath<Material>(bluePath);
            if (blue == null)
            {
                blue = new Material(hull) { name = "Wall Run Identification" };
                blue.SetColor("_BaseColor", new Color(.08f,.58f,.7f)); blue.SetTexture("_BaseMap", null);
                AssetDatabase.CreateAsset(blue, bluePath);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(DataPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CampaignCatalog>();
                catalog.stages = Enumerable.Range(0, Names.Length).Select(i => new CampaignStage { sceneName=Names[i], title=Titles[i], description=Descriptions[i] }).ToArray();
                AssetDatabase.CreateAsset(catalog, DataPath);
            }
            catalog.audioPrefab = MakeAudio(); catalog.interfacePrefab = MakeInterface();
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            for (int i = 0; i < Names.Length; i++)
                if (!File.Exists(ScenePathFor(i))) MakeLevel(catalog, i);
            AddTutorialCampaign(catalog);
            MakeMainMenu(catalog);
            AssetDatabase.SaveAssets();
            SetBuildScenes();
            CapturePreviews();
            Debug.Log("CAMPAIGN_AUTHORING_COMPLETE: tutorial + nine saved levels, menu, audio and interface.");
        }

        static GameAudio MakeAudio()
        {
            const string path = "Assets/Prefabs/Campaign/GameAudio.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<GameAudio>();
            var root = new GameObject("Game Audio"); var service = root.AddComponent<GameAudio>();
            service.music = root.AddComponent<AudioSource>(); service.music.playOnAwake = false;
            service.music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/GameOff2026_Demo1.mp3");
            service.gravitySwitch = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/gravity_switching.mp3");
            service.footsteps = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/running_on_mushy.mp3");
            foreach (var clip in new[] {service.music.clip, service.gravitySwitch, service.footsteps})
            {
                if (clip == null) throw new InvalidOperationException("Missing supplied audio clip.");
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                var config = importer.defaultSampleSettings;
                config.loadType = clip == service.music.clip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                config.quality = .8f; importer.defaultSampleSettings = config; importer.SaveAndReimport();
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,path); Object.DestroyImmediate(root);
            return prefab.GetComponent<GameAudio>();
        }

        static CampaignUI MakeInterface()
        {
            const string path = "Assets/Prefabs/Campaign/CampaignInterface.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<CampaignUI>();
            var root = new GameObject("Campaign Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; root.GetComponent<Canvas>().sortingOrder = 20;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var ui=root.AddComponent<CampaignUI>();
            ui.backdrop=Page("Background",root.transform); ui.background=Image("Game Capture",ui.backdrop.transform,Vector2.zero,new Vector2(1920,1080),Color.white);
            Image("Darken",ui.backdrop.transform,Vector2.zero,new Vector2(1920,1080),new Color(.015f,.025f,.035f,.48f));
            Image("Left Reading Panel",ui.backdrop.transform,new Vector2(-520,0),new Vector2(880,1080),new Color(.025f,.045f,.06f,.86f));
            ui.home=Page("Home",root.transform);
            Label("Masthead",ui.home.transform,"ORBITAL TRANSIT AUTHORITY     /     09 SECTORS",new Vector2(-510,400),new Vector2(720,40),19,new Color(.9f,.67f,.32f));
            var title=Label("Title",ui.home.transform,"SPACE\nRUNNER",new Vector2(-510,240),new Vector2(720,290),100,Color.white);
            title.fontStyle=FontStyle.Bold;title.verticalOverflow=VerticalWrapMode.Overflow;
            Label("Subtitle",ui.home.transform,"CHANGE YOUR GRAVITY. FIND YOUR WAY OUT.",new Vector2(-510,75),new Vector2(720,45),20,new Color(.7f,.76f,.8f));
            ui.continueButton=Button("Continue",ui.home.transform,"CONTINUE",-510,-40,650);
            ui.tutorialButton=Button("Tutorial",ui.home.transform,"START TRAINING",-510,-125,650);
            ui.levelsButton=Button("Level Select",ui.home.transform,"SECTOR SELECT",-510,-210,650);
            ui.settingsButton=Button("Settings",ui.home.transform,"SETTINGS & CONTROLS",-510,-295,650);
            ui.quitButton=Button("Quit",ui.home.transform,"QUIT GAME",-510,-380,650);
            Label("Footer",ui.home.transform,"A SINGLE-PLAYER MOVEMENT CHALLENGE",new Vector2(-510,-478),new Vector2(720,30),16,new Color(.65f,.7f,.72f));
            ui.selection=Page("Sector Selection",root.transform);
            Label("Heading",ui.selection.transform,"SECTOR SELECT",new Vector2(-450,435),new Vector2(850,80),48,Color.white);
            ui.stageButtons=new Button[10]; ui.stageLabels=new Text[10];
            for(int i=0;i<10;i++)
            {
                var button=Button("Stage "+i,ui.selection.transform,Titles[i],-485,330-i*72,720,58,21);
                ui.stageButtons[i]=button; ui.stageLabels[i]=button.GetComponentInChildren<Text>();
            }
            ui.selectionBack=Button("Back",ui.selection.transform,"BACK",-485,-450,720,60);
            ui.levelPreview=Image("Level Capture",ui.selection.transform,new Vector2(415,190),new Vector2(760,430),Color.white);
            ui.stageTitle=Label("Stage Title",ui.selection.transform,"",new Vector2(415,-80),new Vector2(760,70),35,Color.white);
            ui.stageDescription=Label("Briefing",ui.selection.transform,"",new Vector2(415,-190),new Vector2(760,150),25,new Color(.83f,.87f,.9f));
            ui.stageBest=Label("Best",ui.selection.transform,"",new Vector2(415,-315),new Vector2(760,40),21,new Color(.95f,.71f,.37f));
            ui.launchButton=Button("Launch",ui.selection.transform,"ENTER SECTOR",415,-425,760);
            ui.settingsPanel=Page("Settings",root.transform);
            Image("Settings Reading Panel",ui.settingsPanel.transform,new Vector2(0,0),new Vector2(1750,950),new Color(.025f,.045f,.06f,.94f));
            Label("Heading",ui.settingsPanel.transform,"SETTINGS & CONTROLS",new Vector2(-270,380),new Vector2(1120,90),52,Color.white);
            ui.master=Slider("MASTER VOLUME",ui.settingsPanel.transform,-470,190,0,1);
            ui.music=Slider("MUSIC",ui.settingsPanel.transform,-470,50,0,1);
            ui.effects=Slider("SOUND EFFECTS",ui.settingsPanel.transform,-470,-90,0,1);
            ui.sensitivity=Slider("MOUSE SENSITIVITY",ui.settingsPanel.transform,-470,-230,.03f,.4f);
            Label("Controls",ui.settingsPanel.transform,"W A S D     MOVE\nMOUSE     LOOK\nHOLD W     BUILD INTO SPRINT\nSPACE     JUMP / WALL JUMP\nSHIFT     DASH\nC     SLIDE\nHOLD TAB     SELECT GRAVITY\nESC     WATCH MENU\n\nBlue strips mark wall-run surfaces.\nAmber gates mark checkpoints.\nGreen gate marks extraction.",new Vector2(400,-25),new Vector2(680,620),26,new Color(.86f,.9f,.92f));
            ui.settingsBack=Button("Save and Back",ui.settingsPanel.transform,"SAVE & BACK",-470,-400,620);
            ui.result=Page("Run Result",root.transform);
            ui.resultTitle=Label("Result Title",ui.result.transform,"",new Vector2(-475,335),new Vector2(780,160),64,Color.white);
            ui.resultDetails=Label("Details",ui.result.transform,"",new Vector2(-475,110),new Vector2(780,245),28,new Color(.85f,.89f,.92f));
            ui.nextButton=Button("Next Sector",ui.result.transform,"NEXT SECTOR",-475,-100,710);
            ui.retryButton=Button("Retry Checkpoint",ui.result.transform,"RETRY CHECKPOINT",-475,-100,710);
            ui.restartButton=Button("Restart Level",ui.result.transform,"RESTART SECTOR",-475,-190,710);
            ui.resultSettings=Button("Result Settings",ui.result.transform,"SETTINGS",-475,-280,710);
            ui.menuButton=Button("Main Menu",ui.result.transform,"MAIN MENU",-475,-370,710);
            ui.hud=Page("Gameplay HUD",root.transform); ui.hud.AddComponent<CanvasGroup>();
            ui.hudTitle=Label("Sector",ui.hud.transform,"",new Vector2(-585,470),new Vector2(650,40),23,Color.white);
            ui.hudTime=Label("Time",ui.hud.transform,"",new Vector2(720,470),new Vector2(330,50),33,Color.white);
            ui.toast=Label("Notification",ui.hud.transform,"",new Vector2(0,350),new Vector2(1000,45),26,new Color(.97f,.76f,.43f)); ui.toast.alignment=TextAnchor.MiddleCenter;
            var cross=Label("Reticle",ui.hud.transform,"+",Vector2.zero,new Vector2(28,28),20,Color.white); cross.alignment=TextAnchor.MiddleCenter;
            var hint=Label("Controls",ui.hud.transform,"ESC  WATCH     /     TAB  GRAVITY     /     SHIFT  DASH",new Vector2(0,-490),new Vector2(1100,40),21,new Color(.85f,.88f,.9f)); hint.alignment=TextAnchor.MiddleCenter;
            ui.confirmation=Page("Quit Confirmation",root.transform);
            Image("Shade",ui.confirmation.transform,Vector2.zero,new Vector2(1920,1080),new Color(0,0,0,.88f)).raycastTarget=true;
            var qt=Label("Question",ui.confirmation.transform,"QUIT SPACE RUNNER?",new Vector2(0,100),new Vector2(1000,100),48,Color.white); qt.alignment=TextAnchor.MiddleCenter;
            ui.cancelQuit=Button("Cancel",ui.confirmation.transform,"CANCEL",-235,-70,420);
            ui.confirmQuit=Button("Confirm",ui.confirmation.transform,"QUIT GAME",235,-70,420);
            ui.loading=Page("Loading",root.transform); Image("Shade",ui.loading.transform,Vector2.zero,new Vector2(1920,1080),new Color(.025f,.04f,.06f,1)).raycastTarget=true;
            var lt=Label("Loading Label",ui.loading.transform,"CONNECTING TO SECTOR...",Vector2.zero,new Vector2(1000,80),36,Color.white); lt.alignment=TextAnchor.MiddleCenter;
            foreach(var page in new[]{ui.selection,ui.settingsPanel,ui.result,ui.hud,ui.confirmation,ui.loading})page.SetActive(false);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path); Object.DestroyImmediate(root); return prefab.GetComponent<CampaignUI>();
        }

        static void MakeMainMenu(CampaignCatalog catalog)
        {
            string path=SceneFolder+"/MainMenu.unity"; if(File.Exists(path))return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var go=new GameObject("Campaign Front End"); go.AddComponent<CampaignFrontEnd>().catalog=catalog;
            new GameObject("Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var cam=new GameObject("Menu Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.02f,.035f,.05f);
            EditorSceneManager.SaveScene(scene,path);
        }
        static void AddTutorialCampaign(CampaignCatalog catalog)
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Scenes/TutorialGreybox.unity");
            if(Object.FindAnyObjectByType<CampaignLevel>()!=null)return;
            var bootstrap=Object.FindAnyObjectByType<WatchPrototypeBootstrap>();
            var level=new GameObject("Campaign Flow").AddComponent<CampaignLevel>(); level.catalog=catalog; level.stageIndex=0; level.prototype=bootstrap;
            Bind(bootstrap.System,"screenUIPrefab",null);
            level.playBounds=new Bounds(new Vector3(0,15,248),new Vector3(160,100,600));
            current=level; geometry=new GameObject("Tutorial Campaign Gates").transform; scenery=geometry;
            segmentGeometry=segmentScenery=null;
            Portal(130,0,false,0); Portal(224,0,false,1); Portal(340,8,false,2); Portal(440,8,false,3); Portal(498,8,true,4);
            level.portals=geometry.GetComponentsInChildren<CampaignPortal>();
            EditorSceneManager.SaveScene(scene);
        }

        static void MakeLevel(CampaignCatalog catalog,int index)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject(Titles[index]); var bootstrap=root.AddComponent<WatchPrototypeBootstrap>();
            var player=InstantiatePrefab("Assets/Prefabs/Player.prefab",root.transform,new Vector3(0,2,4),Quaternion.identity).GetComponent<FirstPersonController>();
            player.playerCamera.nearClipPlane=.03f; PrefabUtility.RecordPrefabInstancePropertyModifications(player.playerCamera);
            var watch=InstantiatePrefab("Assets/Prefabs/Watch/WatchSystem.prefab",root.transform,Vector3.zero,Quaternion.identity).GetComponent<WatchSystem>();
            Bind(watch,"player",player); Bind(watch,"screenUIPrefab",null);
            var combatGo=new GameObject("Combat System"); combatGo.transform.SetParent(root.transform);
            var combat=combatGo.AddComponent<CombatSystem>(); var nav=combatGo.AddComponent<GroundNavigationRegion>();
            enemies=Group("Enemy Layout - Editable",root.transform);
            Bind(combat,"sceneEnemyLayout",enemies); Bind(combat,"navigationRegion",nav);
            Bind(combat,"hudPrefab",AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/HealthHUD.prefab").GetComponent<HealthHudView>());
            Bind(bootstrap,"scenePlayer",player); Bind(bootstrap,"watchSystem",watch); Bind(bootstrap,"combatSystem",combat);
            current=root.AddComponent<CampaignLevel>(); current.catalog=catalog; current.stageIndex=index; current.prototype=bootstrap;
            geometry=Group("Gameplay Geometry - Editable",root.transform); scenery=Group("Station Art - Editable",root.transform);
            segmentGeometry=segmentScenery=null;
            z=24; segmentNumber=0; BeginHints(index);
            // No free-standing title here: the art refinement mounts the sector title on the wall,
            // and a second floating copy read mirrored once the player had passed it.
            Deck(0,-8,24,28); Interior(0,-8,24,28);
            BuildLayout(index);
            Deck(0,z,z+26,28); Interior(0,z,z+26,28); Portal(z+18,0,true,geometry.GetComponentsInChildren<CampaignPortal>().Length); z+=26;
            current.portals=geometry.GetComponentsInChildren<CampaignPortal>().OrderBy(p=>p.order).ToArray();
            current.playBounds=new Bounds(new Vector3(0,10,z/2),new Vector3(150,95,z+90));
            Set(nav,"center",new Vector3(0,10,z/2)); Set(nav,"size",new Vector3(65,45,z+32));
            Environment(index);
            EditorSceneManager.SaveScene(scene,ScenePathFor(index));
        }

        static void Jump(float gap,float offset)
        {
            float start=z; Section("TRANSFER / JUMP");
            Deck(0,z,z+18,24); Deck(offset,z+18+gap,z+44+gap,20); z+=44+gap;
            Sign("SPACE  JUMP  /  KEEP MOVING",new Vector3(-9,3,start+10));
            Exterior(start+20); Edge(start+17.5f,0,20); Edge(start+18+gap+.4f,0,18);
        }
        static void DashGap()
        {
            float start=z; Section("LONG TRANSFER / DASH");
            Deck(0,z,z+24,24); Deck(0,z+38,z+64,24); z+=64;
            Sign("SPACE + SHIFT  /  JUMP THEN DASH",new Vector3(-9,3,start+14));
            Edge(start+23.5f,0,22); Edge(start+38.5f,0,22); Exterior(start+30);
        }
        static void WallRun(int side)
        {
            float start=z; Section("WALL-RUN SPINE");
            Deck(0,z,z+20,26); Deck(0,z+40,z+60,26);
            // Top wall stops at deck level (a sinking run drops into the gap rather than under the
            // landing deck); a separate underside wall serves the route beneath the decks.
            var wall=Box("Wall-run Surface",new Vector3(side*12.8f,5,z+30),new Vector3(1,10,30),hull,7);
            Box("Wall-run Surface (Underside)",new Vector3(side*12.8f,-5.5f,z+30),new Vector3(1,9,30),hull,7);
            Box("Blue Wall-run Identification",new Vector3(side*12.27f,2.6f,z+30),new Vector3(.025f,.18f,29),blue,2,false);
            Box("Blue Wall-run Identification (Underside)",new Vector3(side*12.27f,-3.6f,z+30),new Vector3(.025f,.18f,29),blue,2,false);
            for(int i=0;i<3;i++) Kit("Flush Hull Perimeter 8x12m",new Vector3(side*12.25f,5,z+20+i*10),Quaternion.Euler(0,-side*90,0),new Vector3(1.2f,.82f,1));
            Sign("BLUE WALL  /  RUN + JUMP ALONG IT",new Vector3(side*7,3,z+12));
            z+=60; Exterior(start+30);
        }
        static void GravityWall(int side)
        {
            Section("GRAVITY TRANSFER"); float start=z;
            Deck(0,z,z+20,26); Deck(0,z+52,z+76,26);
            Box("Gravity Transfer Wall",new Vector3(side*13.5f,7,z+36),new Vector3(1,14,50),hull,6);
            for(int i=0;i<5;i++)
            {
                Kit("Flush Hull Perimeter 8x12m",new Vector3(side*12.98f,7,z+16+i*10),Quaternion.Euler(0,-side*90,0),new Vector3(1.2f,1.15f,1));
                Kit("Recessed Strip 4m",new Vector3(side*12.93f,11,z+16+i*10),Quaternion.Euler(0,-side*90,0),Vector3.one);
            }
            Sign("HOLD TAB  /  TRANSFER TO THE "+(side<0?"LEFT":"RIGHT")+" WALL",new Vector3(-9,3,z+10));
            Sign("LANDING AHEAD  /  RETURN TO FLOOR",new Vector3(-8,3,z+64));
            z+=76; Exterior(start+40);
        }
        static void Ceiling()
        {
            Section("OVERHEAD TRANSIT"); float start=z;
            Deck(0,z,z+20,28); Deck(0,z+50,z+70,28,8);
            Box("Continuous Ceiling Route",new Vector3(0,16.5f,z+36),new Vector3(28,1,72),hull,6);
            // Sealed chamber: full-length side walls and hanging caps, so a flipped player cannot
            // walk off the ceiling into open space or onto the outside of the station.
            Box("Left Chamber Wall",new Vector3(-14.5f,7.5f,z+36),new Vector3(1,19,72),hull,6);
            Box("Right Chamber Wall",new Vector3(14.5f,7.5f,z+36),new Vector3(1,19,72),hull,6);
            Box("Ceiling Entry Cap",new Vector3(0,14.5f,z),new Vector3(28,5,1),hull,6);
            Box("Ceiling Exit Cap",new Vector3(0,14.5f,z+72),new Vector3(28,5,1),hull,6);
            for(int i=0;i<6;i++)
            {
                float along=z+6+i*11;
                Kit("Flush Ceiling Rib 8m",new Vector3(0,15.98f,along),Quaternion.LookRotation(Vector3.down,Vector3.forward),new Vector3(3.4f,1,1));
                Kit("Recessed Strip 4m",new Vector3(-10,15.92f,along),Quaternion.LookRotation(Vector3.down,Vector3.forward),Vector3.one);
                Kit("Recessed Strip 4m",new Vector3(10,15.92f,along),Quaternion.LookRotation(Vector3.down,Vector3.forward),Vector3.one);
            }
            Light(new Vector3(0,9,z+18)); Light(new Vector3(0,11,z+55));
            // Tangent surface joins both decks without a vertical lip.
            var ramp=Box("Return Ramp - 18 Degrees",new Vector3(0,3.76283f,z+81.92094f),new Vector3(24,.5f,25.29822f),deck,6);
            ramp.transform.rotation=Quaternion.Euler(18.43495f,0,0);
            Deck(0,z+94,z+110,28); Sign("TAB  UP  /  WALK THE CEILING",new Vector3(-10,3,z+10));
            Sign("DROP TO THE UPPER DECK",new Vector3(-10,11,z+60));
            z+=110; Exterior(start+45);
        }
        static void Crossfire(int count)
        {
            Section("SECURITY YARD / KEEP MOVING"); float start=z; float length=38+count*18;
            Deck(0,z,z+length,32);
            for(int i=0;i<count;i++)
            {
                float along=z+26+i*18; int side=i%2==0?1:-1;
                Tower(new Vector3(side*12,0,along));
                Cover(new Vector3(-side*5,0,along-7));
            }
            Sign("LASERS LOCK ON  /  CHANGE DIRECTION OR TAKE COVER",new Vector3(-12,3,z+10));
            for(float along=z+6;along<z+length;along+=24)Kit("Open Bulkhead 28m",new Vector3(0,0,along),Quaternion.identity,new Vector3(1.2f,1.25f,.25f),false);
            z+=length; Exterior(start+length*.5f);
        }
        static void Pursuit(int count)
        {
            Section("MAINTENANCE / CONTACT IS LETHAL"); float start=z; float length=76+count*8;
            Deck(0,z,z+length,30); Interior(0,z,z+length,30);
            for(int i=0;i<5;i++)Cover(new Vector3(i%2==0?-6:6,0,z+22+i*12));
            for(int i=0;i<count;i++)
            {
                var actor=InstantiatePrefab("Assets/Prefabs/Combat/MeleeEnemy.prefab",enemies,new Vector3(i%2==0?12:-12,0,z+33+i*18),Quaternion.identity);
                actor.name="Pursuer "+i; actor.GetComponent<NavMeshAgent>().enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor.GetComponent<NavMeshAgent>());
            }
            Sign("PURSUERS LUNGE  /  SPRINT AND JUMP THE GAPS",new Vector3(-11,3,start+10)); z+=length;
        }
        static void Rest()
        {
            Section("RELAY / CHECKPOINT"); Deck(0,z,z+30,28); Interior(0,z,z+30,28);
            Portal(z+14,0,false,geometry.GetComponentsInChildren<CampaignPortal>().Length); z+=30;
        }
        static void Portal(float at,float height,bool finish,int order)
        {
            var go=new GameObject(finish?"Extraction Gate":"Checkpoint "+(order+1)); go.transform.SetParent(geometry,false); go.transform.position=new Vector3(0,height+5,at);
            // Tall enough to catch a player running on the deck underside as well as on top.
            var trigger=go.AddComponent<BoxCollider>(); trigger.isTrigger=true; trigger.size=new Vector3(28,24,4); trigger.center=new Vector3(0,-2,0);
            var portal=go.AddComponent<CampaignPortal>(); portal.level=current; portal.order=order; portal.isFinish=finish;
            var spawn=Group("Respawn Pose",go.transform); spawn.position=new Vector3(0,height+2,at+3); portal.respawn=spawn;
            Kit("Open Bulkhead 28m",new Vector3(0,height,at),Quaternion.identity,Vector3.one,false);
            var marker=Box(finish?"Extraction Threshold":"Checkpoint Threshold",new Vector3(0,height+.012f,at),new Vector3(24,.02f,.25f),accent,2,false);
            if(finish)
            {
                var green=AssetDatabase.LoadAssetAtPath<Material>(Materials+"Extraction Green.mat");
                if(green==null){green=new Material(accent); green.SetColor("_BaseColor",new Color(.26f,.9f,.6f)); AssetDatabase.CreateAsset(green,Materials+"Extraction Green.mat");}
                marker.GetComponent<MeshRenderer>().sharedMaterial=green;
            }
            Sign(finish?"EXTRACTION":"CHECKPOINT",new Vector3(-10,height+4,at));
        }
        static void Section(string name)
        {
            string label=(++segmentNumber).ToString("00")+" "+name;
            segmentGeometry=Group(label,geometry);segmentGeometry.position=new Vector3(0,0,z);
            segmentScenery=Group(label,scenery);segmentScenery.position=new Vector3(0,0,z);
        }
        static void Deck(float x,float from,float to,float width,float height=0)
        {
            Box("Deck",new Vector3(x,height-.5f,(from+to)/2),new Vector3(width,1,to-from),deck,6);
            for(float along=from+5;along<to;along+=10)
            {
                Kit("Deck Service Hatch 2m",new Vector3(x+width*.3f,height+.014f,along),Quaternion.LookRotation(Vector3.up,Vector3.forward),Vector3.one);
                Kit("Neutral Direction Inlay",new Vector3(x,height+.018f,along),Quaternion.LookRotation(Vector3.up,Vector3.forward),Vector3.one);
                foreach(float side in new[]{-1f,1f})Kit("Deck Skirt 8m",new Vector3(x+side*width/2,height-.5f,along),Quaternion.Euler(0,side*90,0),new Vector3(1.25f,1,1));
            }
        }
        static void Edge(float at,float height,float width) => Kit("Deck Caution Inlay 6m",new Vector3(0,height+.022f,at),Quaternion.LookRotation(Vector3.up,Vector3.forward),new Vector3(width/6,1,1));
        static void Interior(float x,float from,float to,float width)
        {
            Box("Ceiling",new Vector3(x,12.5f,(from+to)/2),new Vector3(width,1,to-from),hull,6);
            foreach(int side in new[]{-1,1})
            {
                Box("Hull Backing",new Vector3(x+side*(width/2+.5f),6,(from+to)/2),new Vector3(1,12,to-from),hull,6);
                int bays=Mathf.CeilToInt((to-from)/8.5f); float spacing=(to-from)/bays;
                for(int i=0;i<bays;i++)
                {
                    float along=from+(i+.5f)*spacing;
                    Kit("Hull Bay 8.5m",new Vector3(x+side*width/2,0,along),Quaternion.Euler(0,-side*90,0),new Vector3(spacing/8.5f,1,1),false);
                    Kit("Recessed Strip 4m",new Vector3(x+side*(width/2-.12f),9,along),Quaternion.Euler(0,-side*90,0),Vector3.one);
                }
            }
            for(float at=from+8;at<to;at+=18)
            {
                Kit("Open Bulkhead 28m",new Vector3(x,0,at),Quaternion.identity,new Vector3(width/28,1,.25f),false);
                Kit("Recessed Strip 4m",new Vector3(x,11.9f,at),Quaternion.LookRotation(Vector3.down,Vector3.forward),new Vector3(2,2,1));
                Light(new Vector3(x,7,at));
                Kit("Flush Service Cabinet 2m",new Vector3(x-width/2+.1f,2,at+3),Quaternion.Euler(0,90,0),Vector3.one);
            }
        }
        static void Cover(Vector3 pos)
        {
            Box("Cover Machinery",pos+Vector3.up*1.7f,new Vector3(6,3.4f,4),hull,6);
            Kit("Equipment Cover Face 6m",pos+new Vector3(0,1.7f,-2.025f),Quaternion.Euler(0,180,0),Vector3.one);
            Kit("Equipment Cover Face 6m",pos+new Vector3(0,1.7f,2.025f),Quaternion.identity,Vector3.one);
        }
        static void Tower(Vector3 pos)
        {
            var actor=InstantiatePrefab("Assets/Prefabs/Combat/TriggerTower.prefab",enemies,pos,Quaternion.identity);
            var serialized=new SerializedObject(actor.GetComponent<TriggerTower>()); serialized.FindProperty("attackRange").floatValue=TowerRange;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Kit("Tower Pedestal Collar 4m",pos+Vector3.up*.025f,Quaternion.LookRotation(Vector3.up,Vector3.forward),Vector3.one);
        }
        static void Exterior(float at)
        {
            int side=segmentNumber%2==0?-1:1;
            Kit("Exterior Habitat 18m",new Vector3(side*58,-5,at),Quaternion.Euler(0,30*side,0),new Vector3(1.4f,1.4f,2));
            Kit("Exterior Radiator Wing 12m",new Vector3(-side*48,9,at+14),Quaternion.Euler(0,side*25,18),new Vector3(1.7f,1.7f,1));
            Kit("Exterior Docking Hub 12m",new Vector3(side*65,14,at+32),Quaternion.Euler(0,90,0),Vector3.one);
        }
        static void Environment(int index)
        {
            RenderSettings.skybox=Mat("Station Star Sky"); RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.42f,.47f,.55f); RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.045f,.065f,.10f); RenderSettings.fogDensity=.0018f;
            var sun=new GameObject("Station Key Light").AddComponent<Light>(); sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(42,-28+index*7,0); sun.intensity=1.25f; sun.color=new Color(.84f,.9f,1); sun.shadows=LightShadows.Soft;
        }
        static void Light(Vector3 pos)
        {
            var go=new GameObject("Warm Interior Fill"); go.transform.SetParent(scenery,false); go.transform.position=pos;
            var light=go.AddComponent<Light>(); light.type=LightType.Point; light.range=22; light.intensity=10; light.color=new Color(1,.9f,.76f); light.shadows=LightShadows.None;
        }
        static void Sign(string text,Vector3 pos)
        {
            if(TryHint(text,pos))return;
            var go=new GameObject(text); go.transform.SetParent(segmentScenery!=null?segmentScenery:scenery,false); go.transform.position=pos; go.transform.rotation=Quaternion.identity; go.layer=2;
            var mesh=go.AddComponent<TextMesh>(); mesh.text=text; mesh.font=font; mesh.fontSize=80; mesh.characterSize=.07f; mesh.anchor=TextAnchor.MiddleCenter; mesh.color=new Color(.96f,.78f,.49f);
            go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        static GameObject Box(string name,Vector3 pos,Vector3 size,Material mat,int layer,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.layer=layer; go.transform.SetParent(collision?(segmentGeometry!=null?segmentGeometry:geometry):(segmentScenery!=null?segmentScenery:scenery),false);
            go.transform.position=pos; go.transform.localScale=size; go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>()); go.isStatic=true; return go;
        }
        static GameObject Kit(string name,Vector3 pos,Quaternion rotation,Vector3 scale,bool keepCollider=false)
        {
            var instance=InstantiatePrefab(Art+name+".prefab",segmentScenery!=null?segmentScenery:scenery,pos,rotation); instance.transform.localScale=scale;
            if(!keepCollider)foreach(var c in instance.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            foreach(var t in instance.GetComponentsInChildren<Transform>()){t.gameObject.layer=2;t.gameObject.isStatic=true;}
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform); return instance;
        }
        static GameObject InstantiatePrefab(string path,Transform parent,Vector3 pos,Quaternion rotation)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path); if(prefab==null)throw new InvalidOperationException("Missing prefab: "+path);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab); instance.transform.SetParent(parent,false); instance.transform.SetPositionAndRotation(pos,rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform); return instance;
        }
        static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Materials+name+".mat");
        static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        static void Bind(Object target,string field,Object value){var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        static void Set(Object target,string field,Vector3 value){var s=new SerializedObject(target);s.FindProperty(field).vector3Value=value;s.ApplyModifiedPropertiesWithoutUndo();}
        static GameObject Page(string name,Transform parent)
        {
            var rect=Rect(name,parent,Vector2.zero,new Vector2(1920,1080)); return rect.gameObject;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=t.anchorMax=t.pivot=Vector2.one*.5f;t.anchoredPosition=pos;t.sizeDelta=size;return t;
        }
        static Image Image(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var image=Rect(name,parent,pos,size).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;
        }
        static Text Label(string name,Transform parent,string text,Vector2 pos,Vector2 size,int pixels,Color color)
        {
            var label=Rect(name,parent,pos,size).gameObject.AddComponent<Text>();label.font=font;label.text=text;label.fontSize=pixels;label.color=color;label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;return label;
        }
        static Button Button(string name,Transform parent,string text,float x,float y,float width,float height=70,int pixels=25)
        {
            var image=Image(name,parent,new Vector2(x,y),new Vector2(width,height),new Color(.13f,.19f,.23f,.95f));image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(.98f,.78f,.43f);colors.pressedColor=new Color(.73f,.57f,.3f);colors.selectedColor=new Color(.72f,.82f,.88f);button.colors=colors;
            Label("Label",image.transform,text,new Vector2(12,0),new Vector2(width-48,height),pixels,Color.white);return button;
        }
        static Slider Slider(string name,Transform parent,float x,float y,float min,float max)
        {
            Label(name+" Label",parent,name,new Vector2(x,y+45),new Vector2(620,40),22,Color.white);
            var track=Image(name,parent,new Vector2(x,y),new Vector2(620,20),new Color(.20f,.28f,.33f));track.raycastTarget=true;
            var slider=track.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;
            var fill=Image("Fill",track.transform,Vector2.zero,Vector2.zero,new Color(.92f,.68f,.32f));
            fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;slider.fillRect=fill.rectTransform;
            var handle=Image("Handle",track.transform,Vector2.zero,new Vector2(24,36),Color.white);handle.raycastTarget=true;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            return slider;
        }
        static void SetBuildScenes()
        {
            var scenes=new[]{SceneFolder+"/MainMenu.unity","Assets/_Scenes/TutorialGreybox.unity"}.Concat(Names.Skip(1).Select(n=>SceneFolder+"/"+n+".unity"));
            EditorBuildSettings.scenes=scenes.Concat(new[]{"Assets/_Scenes/WatchPrototype.unity","Assets/_Scenes/PrototypeScene.unity","Assets/_Scenes/SampleScene.unity"}).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        }
        [MenuItem("Space Runner/Campaign/Build Windows Game")]
        public static void BuildWindows()
        {
            var scenes=new[]{SceneFolder+"/MainMenu.unity","Assets/_Scenes/TutorialGreybox.unity"}.Concat(Names.Skip(1).Select(n=>SceneFolder+"/"+n+".unity")).ToArray();
            if(scenes.Any(p=>!File.Exists(p)))throw new BuildFailedException("Author all campaign scenes before building.");
            var output=System.Environment.GetEnvironmentVariable("SPACE_RUNNER_BUILD_PATH")??"Builds/SpaceRunner/SpaceRunner.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
            Debug.Log("CAMPAIGN_BUILD_SUCCEEDED "+report.summary.totalSize);
        }
    }
}
