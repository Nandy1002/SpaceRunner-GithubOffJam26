using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpaceRunner.Audio;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceRunner.Tests
{
    public sealed class CampaignIntegrationTests
    {
        static readonly string[] Scenes={"Level01_DockingApproach","Level02_ServiceSpine","Level03_GravityFoundry","Level04_OverheadTransit","Level05_SecurityCrossfire","Level06_MaintenancePursuit","Level07_ArrayTraversal","Level08_ReactorRelay","Level09_LastDeparture"};
        readonly Dictionary<string,string> preferences=new();
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode inputBehavior;
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            background=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            inputBehavior=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard=InputSystem.AddDevice<Keyboard>();
            foreach(var suffix in new[]{"Unlocked","Continue"})
            {string key="SpaceRunner.Campaign.v1."+suffix;preferences[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key).ToString():null;}
            for(int i=0;i<10;i++)
            {string key="SpaceRunner.Campaign.v1.Best."+i;preferences[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetFloat(key).ToString(System.Globalization.CultureInfo.InvariantCulture):null;}
            yield return null;
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            yield return SceneManager.LoadSceneAsync("SampleScene");yield return null;
            if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var pair in preferences)
            {
                if(pair.Value==null)PlayerPrefs.DeleteKey(pair.Key);
                else if(pair.Key.Contains("Best."))PlayerPrefs.SetFloat(pair.Key,float.Parse(pair.Value,System.Globalization.CultureInfo.InvariantCulture));
                else PlayerPrefs.SetInt(pair.Key,int.Parse(pair.Value));
            }
            preferences.Clear();PlayerPrefs.Save();Time.timeScale=1;Time.fixedDeltaTime=.02f;AudioListener.pause=false;
            Physics.gravity=Vector3.down*9.81f;InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=inputBehavior;
#endif
        }
        [UnityTest] public IEnumerator EveryStageSpawnsSupportsRetryAndCompletesThroughItsActualTriggers()
        {
            foreach(string scene in Scenes)
            {
                yield return SceneManager.LoadSceneAsync(scene);yield return null;yield return new WaitForSecondsRealtime(.5f);
                var level=Object.FindAnyObjectByType<CampaignLevel>();
                Assert.That(level,Is.Not.Null,scene);Assert.That(level.Session.IsPlaying,Is.True,scene);
                Assert.That(level.Player.transform.position.y,Is.InRange(1.4f,1.7f),scene+" spawn floor");
                Assert.That(level.catalog.stages.Length,Is.EqualTo(10));
                Assert.That(level.catalog.stages[level.stageIndex].preview,Is.Not.Null);
                Assert.That(GameAudio.Instance.music.clip,Is.Not.Null);Assert.That(GameAudio.Instance.gravitySwitch,Is.Not.Null);
                Assert.That(GameAudio.Instance.music.ignoreListenerPause,Is.True);
                var actorCount=level.prototype.Combat.Encounter.GetComponentsInChildren<EnemyActor>().Length;
                // The final trigger cannot skip mandatory relay checkpoints.
                yield return Teleport(level,level.portals.Last().transform.position);
                Assert.That(level.Session.IsPlaying,Is.True,"Out-of-order extraction must not clear "+scene);
                yield return Teleport(level,level.portals[0].respawn.position-Vector3.forward*3);
                Assert.That(level.CheckpointsReached,Is.EqualTo(1),scene);
                double time=level.Session.Timer.ElapsedSeconds;
                level.prototype.Combat.PlayerHealth.Kill();yield return null;
                Assert.That(level.Interface.result.activeSelf,Is.True);
                Assert.That(Time.timeScale,Is.Zero);
                level.Interface.retryButton.onClick.Invoke();yield return null;
                Assert.That(level.Deaths,Is.EqualTo(1));
                Assert.That(Vector3.Distance(level.Player.transform.position,level.portals[0].respawn.position),Is.LessThan(.2f));
                Assert.That(level.Session.Timer.ElapsedSeconds,Is.GreaterThanOrEqualTo(time));
                Assert.That(level.prototype.Combat.PlayerHealth.Current,Is.EqualTo(100));
                Assert.That(level.prototype.Combat.Encounter.GetComponentsInChildren<EnemyActor>().Length,Is.EqualTo(actorCount));
                for(int i=1;i<level.portals.Length;i++)yield return Teleport(level,level.portals[i].respawn.position-Vector3.forward*3);
                Assert.That(level.Session.LastEndReason,Is.EqualTo(RunEndReason.Completed),scene);
                Assert.That(level.Interface.nextButton.gameObject.activeSelf,Is.True);
                Assert.That(CampaignProgress.BestTime(level.stageIndex),Is.GreaterThan(0));
                if(level.stageIndex<9)Assert.That(CampaignProgress.IsUnlocked(level.stageIndex+1),Is.True);
                level.Interface.restartButton.onClick.Invoke();yield return null;
                Assert.That(level.Deaths,Is.Zero);Assert.That(level.CheckpointsReached,Is.Zero);
                Assert.That(level.Player.transform.position.z,Is.EqualTo(4).Within(.1f));
                Assert.That(level.Session.Timer.ElapsedSeconds,Is.LessThan(.2f));
            }
        }
        [UnityTest] public IEnumerator MainMenuControlsLoadTrainingAndWatchReturnsToMainMenu()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;yield return null;
            var ui=Object.FindAnyObjectByType<CampaignUI>();Assert.That(ui.home.activeSelf,Is.True);
            // Primary actions have dark labels on an amber tint over a white image; a dark image hides the label.
            foreach(var primary in new[]{ui.continueButton,ui.launchButton})
                Assert.That(((Image)primary.targetGraphic).color.grayscale,Is.GreaterThan(.9f),primary.name+" label would be unreadable");
            var presentation=Object.FindAnyObjectByType<StationFrontEndMotion>();
            Assert.That(presentation,Is.Not.Null,"Main menu should have its authored 3D station.");
            Assert.That(ui.background.enabled,Is.False,"A still image must not cover the live home scene.");
            var ring=presentation.GetComponentsInChildren<Transform>().Single(t=>t.name=="Orbital Ring");
            var startRotation=ring.localRotation;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Quaternion.Angle(startRotation,ring.localRotation),Is.GreaterThan(.1f),"The ring must actually rotate.");
            ui.levelsButton.onClick.Invoke();Assert.That(ui.selection.activeSelf,Is.True);
            Assert.That(presentation.gameObject.activeSelf,Is.False,"Hide the 3D presentation behind selection.");
            Assert.That(ui.background.enabled,Is.True);
            ui.stageButtons[1].onClick.Invoke();Assert.That(ui.launchButton.interactable,Is.True);
            Assert.That(ui.levelPreview.sprite,Is.Not.Null);ui.selectionBack.onClick.Invoke();
            Assert.That(presentation.gameObject.activeSelf,Is.True);
            Assert.That(ui.background.enabled,Is.False);
            ui.settingsButton.onClick.Invoke();Assert.That(ui.settingsPanel.activeSelf,Is.True);
            foreach(var slider in new[]{ui.master,ui.music,ui.effects,ui.sensitivity})
            {
                float previous=slider.value;
                foreach(float fraction in new[]{0f,.5f,1f})
                {
                    slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue,slider.maxValue,fraction));Canvas.ForceUpdateCanvases();
                    var corners=new Vector3[4];slider.fillRect.GetWorldCorners(corners);var track=(RectTransform)slider.transform;
                    foreach(var corner in corners)
                    {
                        var local=track.InverseTransformPoint(corner);
                        Assert.That(local.x,Is.InRange(track.rect.xMin-.1f,track.rect.xMax+.1f),slider.name+" fill exceeds its track");
                        Assert.That(local.y,Is.InRange(track.rect.yMin-.1f,track.rect.yMax+.1f));
                    }
                }
                slider.SetValueWithoutNotify(previous);
            }
            ui.settingsBack.onClick.Invoke();
            ui.quitButton.onClick.Invoke();Assert.That(ui.confirmation.activeSelf,Is.True);ui.cancelQuit.onClick.Invoke();
            ui.tutorialButton.onClick.Invoke();yield return null;
            float deadline=Time.realtimeSinceStartup+15;
            while(SceneManager.GetActiveScene().name!="TutorialGreybox"&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;yield return null;
            var level=Object.FindAnyObjectByType<CampaignLevel>();Assert.That(level.Session.IsPlaying,Is.True);
            level.Session.ReturnToMenu();deadline=Time.realtimeSinceStartup+15;
            while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(Time.timeScale,Is.EqualTo(1));
            Assert.That(Cursor.visible,Is.True);
        }
        [UnityTest] public IEnumerator LeavingThePlayAreaEndsTheRunAndRetryRestoresControls()
        {
            yield return SceneManager.LoadSceneAsync(Scenes[0]);yield return null;yield return null;
            var level=Object.FindAnyObjectByType<CampaignLevel>();
            level.Player.ResetForRun(new Vector3(0,-100,20),Quaternion.identity);yield return null;yield return null;
            Assert.That(level.Session.LastEndReason,Is.EqualTo(RunEndReason.PlayerDied));
            level.Retry(false);yield return new WaitForSecondsRealtime(.2f);
            Assert.That(level.Session.CanControlPlayer,Is.True);Assert.That(InputManager.Instance.GameplayInputBlocked,Is.False);
        }
        static IEnumerator Teleport(CampaignLevel level,Vector3 position)
        {
            Physics.gravity=Vector3.down*9.81f;level.Player.ResetForRun(position,Quaternion.identity);Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(.08f);
        }
    }
}
