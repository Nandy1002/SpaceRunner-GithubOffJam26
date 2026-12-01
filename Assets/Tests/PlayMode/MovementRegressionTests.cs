using System.Collections;
using NUnit.Framework;
using SpaceRunner.Demo;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpaceRunner.Tests
{
    public sealed class MovementRegressionTests
    {
        WatchPrototypeBootstrap prototype;
        Keyboard keyboard;
        GameObject beam;
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode inputBehavior;
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            background=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            inputBehavior=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return SceneManager.LoadSceneAsync("WatchPrototype");yield return null;
            prototype=Object.FindAnyObjectByType<WatchPrototypeBootstrap>();keyboard=InputSystem.AddDevice<Keyboard>();
            prototype.Session.StartRun();prototype.Combat.Encounter.gameObject.SetActive(false);
            prototype.Player.ResetForRun(new Vector3(0,1.6f,-6),Quaternion.identity);yield return new WaitForSecondsRealtime(.35f);
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            if(beam!=null)Object.Destroy(beam);if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            yield return SceneManager.LoadSceneAsync("SampleScene");yield return null;
            InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=inputBehavior;
#endif
        }
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        [UnityTest] public IEnumerator RestartAfterCrouchingRestoresStandingSpeed()
        {
            prototype.Player.enableCrouch=true;
            float speed=prototype.Player.walkSpeed;
            Keys(Key.C);yield return new WaitForSecondsRealtime(.15f);
            Assert.That(prototype.Player.walkSpeed,Is.LessThan(speed));
            prototype.Session.ReturnToMenu();Keys();yield return null;prototype.Session.StartRun();
            Assert.That(prototype.Player.walkSpeed,Is.EqualTo(speed));
        }
        [UnityTest] public IEnumerator RestartClearsThePreviousDashCooldown()
        {
            Keys(Key.W,Key.LeftShift);yield return new WaitForSecondsRealtime(.08f);Keys();
            var dash=prototype.Player.GetComponent<DashAbility>();Assert.That(dash.CooldownRemaining,Is.GreaterThan(0));
            prototype.Session.ReturnToMenu();prototype.Session.StartRun();
            Assert.That(dash.CooldownRemaining,Is.Zero);Assert.That(dash.IsReady,Is.True);
        }
        [UnityTest] public IEnumerator JumpIsStillAcceptedJustAfterLeavingALedge()
        {
            beam=GameObject.CreatePrimitive(PrimitiveType.Cube);beam.name="Coyote ledge";
            beam.transform.position=new Vector3(300,49.5f,0);beam.transform.localScale=new Vector3(6,1,6);Physics.SyncTransforms();
            var body=prototype.Player.GetComponent<Rigidbody>();
            prototype.Player.ResetForRun(new Vector3(300,52,0),Quaternion.identity);
            yield return new WaitForSeconds(.6f);
            Assert.That(prototype.Player.GetComponent<PlayerState>().GetCurrentState(),Is.Not.EqualTo(PlayerStateEnum.OnAir),"The player must land on the ledge first.");
            Object.Destroy(beam);beam=null;
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Assert.That(prototype.Player.GetComponent<PlayerState>().GetCurrentState(),Is.EqualTo(PlayerStateEnum.OnAir));
            Keys(Key.Space);yield return null;yield return new WaitForFixedUpdate();Keys(Key.Space);
            Assert.That(body.linearVelocity.y,Is.GreaterThan(3f),"A jump pressed a few physics steps after leaving the ledge should still fire.");
            Keys();
        }
        [UnityTest] public IEnumerator AirborneMomentumIsKeptWithoutInput()
        {
            var body=prototype.Player.GetComponent<Rigidbody>();
            prototype.Player.ResetForRun(new Vector3(300,120,0),Quaternion.identity);
            yield return new WaitForFixedUpdate();
            body.linearVelocity=new Vector3(0,0,12);
            yield return new WaitForSeconds(.25f);
            Assert.That(new Vector3(body.linearVelocity.x,0,body.linearVelocity.z).magnitude,Is.GreaterThan(10f),"Releasing the keys mid-air must not stop the player dead.");
        }
        [UnityTest] public IEnumerator PushingIntoAWallMidAirDoesNotStick()
        {
            beam=GameObject.CreatePrimitive(PrimitiveType.Cube);beam.name="Sticky wall";
            beam.transform.position=new Vector3(302,100,0);beam.transform.localScale=new Vector3(1,60,10);Physics.SyncTransforms();
            var body=prototype.Player.GetComponent<Rigidbody>();
            prototype.Player.ResetForRun(new Vector3(300.6f,110,0),Quaternion.identity);
            Keys(Key.D);yield return new WaitForSeconds(.6f);
            Assert.That(body.linearVelocity.y,Is.LessThan(-4f),"Holding into a wall must not cancel gravity through friction.");
            Keys();
        }
        [UnityTest] public IEnumerator DashSweepIncludesTheScaledCapsuleUpperBody()
        {
            Assert.That(prototype.Player.transform.lossyScale.y,Is.EqualTo(1.5f));
            beam=GameObject.CreatePrimitive(PrimitiveType.Cube);beam.name="Upper-body dash regression obstacle";beam.layer=6;
            beam.transform.position=new Vector3(0,2.85f,-1);beam.transform.localScale=new Vector3(4,.18f,.06f);Physics.SyncTransforms();
            Keys(Key.W,Key.LeftShift);yield return new WaitForSecondsRealtime(.3f);Keys();
            Assert.That(prototype.Player.transform.position.z,Is.LessThan(-1.4f),"The head-height obstacle must stop a dash before the scaled capsule crosses it.");
        }
    }
}
