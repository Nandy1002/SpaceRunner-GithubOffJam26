using System.Collections;
using System.Linq;
using NUnit.Framework;
using SpaceRunner.Campaign;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpaceRunner.Tests
{
    public sealed class CampaignTraversalTests
    {
        Keyboard keyboard;
        CampaignLevel level;
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            background=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard=InputSystem.AddDevice<Keyboard>();yield return null;
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            InputSystem.RemoveDevice(keyboard);yield return SceneManager.LoadSceneAsync("SampleScene");yield return null;
            if(Audio.GameAudio.Instance!=null)Object.Destroy(Audio.GameAudio.Instance.gameObject);
            Time.timeScale=1;Physics.gravity=Vector3.down*9.81f;InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
#endif
        }
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);yield return null;yield return null;
            level=Object.FindAnyObjectByType<CampaignLevel>();
            Assert.That(level.Session.IsPlaying,Is.True);
            level.prototype.Combat.Encounter.gameObject.SetActive(false);
        }
        IEnumerator Place(Vector3 position)
        {
            Keys();Physics.gravity=Vector3.down*9.81f;
            foreach(var ability in level.Player.GetComponents<MonoBehaviour>())if(ability is IAbility){ability.enabled=false;ability.enabled=true;}
            level.Player.ResetForRun(position,Quaternion.identity);Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(.3f);
        }
        Transform[] Segments(string contains)=>level.transform.Find("Gameplay Geometry - Editable").Cast<Transform>().Where(t=>t.name.Contains(contains)).ToArray();
        IEnumerator ReachZ(float target,float seconds)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(level.Player.transform.position.z<target&&Time.realtimeSinceStartup<until&&level.Session.IsPlaying)yield return null;
            Assert.That(level.Player.transform.position.z,Is.GreaterThanOrEqualTo(target),SceneManager.GetActiveScene().name+" target z="+target+" from "+level.Player.transform.position);
        }
        IEnumerator Land(float height,string label)
        {
            Keys();float deadline=Time.realtimeSinceStartup+3;
            while(Time.realtimeSinceStartup<deadline && Mathf.Abs(level.Player.transform.position.y-(height+1.5f))>.12f)yield return null;
            Assert.That(level.Player.transform.position.y,Is.InRange(height+1.35f,height+1.8f),label+" at "+level.Player.transform.position);
        }
        [UnityTest] public IEnumerator JumpAndDashTransfersCanBeCrossedWithCurrentController()
        {
            yield return Load("Level01_DockingApproach");
            foreach(var segment in Segments("TRANSFER"))
            {
                var floors=segment.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Deck").OrderBy(c=>c.bounds.center.z).ToArray();
                Assert.That(floors.Length,Is.GreaterThanOrEqualTo(2));
                float edge=floors[0].bounds.max.z;float landing=floors[1].bounds.min.z;
                yield return Place(new Vector3(0,1.6f,edge-7));Keys(Key.W);
                yield return ReachZ(edge-1.6f,2);
                Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.08f);
                Keys(Key.W);
                if(segment.name.Contains("DASH"))
                {
                    yield return new WaitForSecondsRealtime(.08f);Keys(Key.W,Key.LeftShift);
                    yield return new WaitForSecondsRealtime(.06f);
                    Assert.That(level.Player.GetComponent<DashAbility>().IsActive,Is.True,"Shift must activate dash");Keys(Key.W);
                }
                yield return ReachZ(landing+3,3);yield return Land(0,segment.name+" landing");
            }
        }
        [UnityTest] public IEnumerator BothWallRunSidesReachTheirExitDecks()
        {
            yield return Load("Level02_ServiceSpine");
            foreach(var segment in Segments("WALL-RUN"))
            {
                var wall=segment.GetComponentsInChildren<BoxCollider>().Single(c=>c.gameObject.layer==7&&!c.name.EndsWith("(Underside)"));
                float side=Mathf.Sign(wall.transform.position.x);float start=segment.position.z;
                yield return Place(new Vector3(side*11.6f,1.6f,start+15));Keys(Key.W);
                yield return ReachZ(start+18.4f,1.5f);
                Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.06f);Keys(Key.W);
                bool active=false;float deadline=Time.realtimeSinceStartup+3;
                while(level.Player.transform.position.z<start+43&&Time.realtimeSinceStartup<deadline)
                {active|=level.Player.GetComponent<WallRunAbility>().IsActive;yield return null;}
                Assert.That(active,Is.True,"Wall-run must activate");
                Assert.That(level.Player.transform.position.z,Is.GreaterThan(start+42));
                yield return Land(0,segment.name+" landing");
            }
        }
        [UnityTest] public IEnumerator GravityWallsAndCeilingsHaveUsableLandingsAndRamps()
        {
            yield return Load("Level03_GravityFoundry");
            var flips=Segments("GRAVITY FLIP");
            Assert.That(flips.Count(),Is.GreaterThan(0));
            foreach(var segment in flips)
            {
                float start=segment.position.z;
                // Floor -> ceiling over the first pit.
                yield return Place(new Vector3(0,1.6f,start+12));SetGravity(Vector3.up);
                yield return new WaitForSecondsRealtime(1.6f);
                Assert.That(level.Player.transform.position.y,Is.InRange(10.1f,10.8f),segment.name+" ceiling");
                Keys(Key.W);yield return ReachZ(start+52,6);Keys();
                // Ceiling -> floor before the hanging bulkhead.
                SetGravity(Vector3.down);yield return new WaitForSecondsRealtime(1.6f);
                Assert.That(level.Player.transform.position.y,Is.InRange(1.35f,1.8f),segment.name+" middle deck");
                Keys(Key.W);yield return ReachZ(start+70,4);Keys();
                // Floor -> ceiling over the second pit, then down onto the exit deck.
                SetGravity(Vector3.up);yield return new WaitForSecondsRealtime(1.6f);
                Keys(Key.W);yield return ReachZ(start+108,6);Keys();
                SetGravity(Vector3.down);yield return new WaitForSecondsRealtime(1.6f);
                Assert.That(level.Player.transform.position.y,Is.InRange(1.35f,1.8f),segment.name+" exit deck");
                Assert.That(level.Player.transform.position.z,Is.LessThan(start+124),segment.name+" sealed end");
            }
            yield return Load("Level04_OverheadTransit");
            foreach(var segment in Segments("OVERHEAD"))
            {
                float start=segment.position.z;
                yield return Place(new Vector3(0,1.6f,start+12));SetGravity(Vector3.up);
                yield return new WaitForSecondsRealtime(1.6f);Keys(Key.W);
                yield return ReachZ(start+58,6);Keys();
                Assert.That(level.Player.transform.position.y,Is.InRange(14.2f,14.8f),"Ceiling walking");
                SetGravity(Vector3.down);yield return new WaitForSecondsRealtime(1.1f);
                Assert.That(level.Player.transform.position.y,Is.InRange(9.35f,9.8f),"Raised landing");
                Keys(Key.W);yield return ReachZ(start+99,6);Keys();yield return new WaitForSecondsRealtime(.3f);
                Assert.That(level.Player.transform.position.y,Is.InRange(1.35f,1.8f),"Ramp must reconnect to floor");
            }
        }
        // Every consecutive pair of decks in the new segment types must be jumpable with the
        // real controller: straight for aligned decks, on the diagonal for offset islands.
        [UnityTest] public IEnumerator IslandHopsSecurityGapsAndGuardedJumpsCanBeCrossed()
        {
            foreach(var (scene,kind) in new[]{("Level01_DockingApproach","ISLAND HOPS"),("Level05_SecurityCrossfire","SECURITY GAP"),("Level05_SecurityCrossfire","GUARDED JUMP")})
            {
                yield return Load(scene);
                var segments=Segments(kind);
                Assert.That(segments.Length,Is.GreaterThan(0),scene+" has no "+kind);
                foreach(var segment in segments)
                {
                    var decks=segment.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Deck").OrderBy(c=>c.bounds.center.z).ToArray();
                    for(int i=0;i+1<decks.Length;i++)
                    {
                        Bounds from=decks[i].bounds,to=decks[i+1].bounds;
                        // Face the next deck like a player aiming with the mouse, then run straight at it.
                        var takeoff=new Vector3(from.center.x,1.6f,from.max.z-1.2f);
                        var target=new Vector3(to.center.x,1.6f,to.min.z+3);
                        var heading=Quaternion.LookRotation(target-takeoff);
                        yield return Place(takeoff-heading*Vector3.forward*2.5f);
                        level.Player.ResetForRun(level.Player.transform.position,heading);
                        Key[] run={Key.W};Keys(run);
                        yield return ReachZ(takeoff.z,2);
                        Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.08f);Keys(run);
                        float deadline=Time.realtimeSinceStartup+3;
                        while(Time.realtimeSinceStartup<deadline&&level.Player.transform.position.z<to.min.z+1)yield return null;
                        yield return Land(0,segment.name+" deck "+(i+1));
                        var p=level.Player.transform.position;
                        Assert.That(p.x,Is.InRange(to.min.x,to.max.x),segment.name+" landed beside deck "+(i+1));
                        Assert.That(p.z,Is.InRange(to.min.z,to.max.z),segment.name+" overshot deck "+(i+1));
                    }
                }
            }
        }
        [UnityTest] public IEnumerator WallChainSlideGateAndSprintJumpCanBeCleared()
        {
            yield return Load("Level02_ServiceSpine");
            var wallRun=level.Player.GetComponent<WallRunAbility>();
            foreach(var segment in Segments("WALL CHAIN"))
            {
                var walls=segment.GetComponentsInChildren<BoxCollider>().Where(c=>c.gameObject.layer==7&&!c.name.EndsWith("(Underside)")).OrderBy(c=>c.bounds.center.z).ToArray();
                Assert.That(walls.Length,Is.EqualTo(2),segment.name);
                float first=Mathf.Sign(walls[0].transform.position.x),start=segment.position.z;
                yield return Place(new Vector3(first*3.6f,1.6f,start+6));Keys(Key.W);
                yield return ReachZ(start+13,2);
                Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.06f);Keys(Key.W);
                float deadline=Time.realtimeSinceStartup+1.5f;
                while(!wallRun.IsActive&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(wallRun.IsActive,Is.True,segment.name+": first wall run");
                yield return ReachZ(start+34,2);
                Key toward=first<0?Key.D:Key.A;
                Keys(Key.W,toward,Key.Space);yield return new WaitForSecondsRealtime(.06f);Keys(Key.W,toward);
                deadline=Time.realtimeSinceStartup+1.5f;bool second=false;
                while(Time.realtimeSinceStartup<deadline&&!second)
                {second=wallRun.IsActive&&Mathf.Sign(level.Player.transform.position.x)!=first;yield return null;}
                Assert.That(second,Is.True,segment.name+": second wall run from "+level.Player.transform.position);
                Keys(Key.W);
                yield return ReachZ(start+73,3);
                yield return Land(0,segment.name+" exit deck");
            }
            foreach(var segment in Segments("SLIDE GATE"))
            {
                float start=segment.position.z;
                yield return Place(new Vector3(0,1.6f,start+4));Keys(Key.W);
                yield return ReachZ(start+18,3);
                Keys(Key.W,Key.C);yield return new WaitForSecondsRealtime(.06f);Keys(Key.W);
                Assert.That(level.Player.GetComponent<PlayerState>().GetCurrentState(),Is.EqualTo(PlayerStateEnum.Slide),"C must start a slide");
                yield return ReachZ(start+30,2);
                yield return ReachZ(start+42.6f,2);
                Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.08f);Keys(Key.W);
                yield return ReachZ(start+54,3);
                yield return Land(0,segment.name+" landing");
            }
            foreach(var segment in Segments("SPRINT JUMP"))
            {
                float start=segment.position.z;
                yield return Place(new Vector3(0,1.6f,start+3));Keys(Key.W);
                yield return ReachZ(start+42.6f,4);
                Keys(Key.W,Key.Space);yield return new WaitForSecondsRealtime(.08f);Keys(Key.W);
                yield return ReachZ(start+62,3);
                yield return Land(0,segment.name+" landing");
            }
        }
        void SetGravity(Vector3 direction)
        {
            Physics.gravity=direction*9.81f;level.Player.AlignToGravity(Physics.gravity,level.Player.GetSnappedPlayerYaw());
        }
    }
}
