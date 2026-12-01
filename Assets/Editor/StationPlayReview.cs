using System;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Batch-only visual smoke check using the actual player and watch cameras.
    [InitializeOnLoad]
    public static class StationPlayReview
    {
        const string Active="SpaceRunner.StationPlayReview.Active";
        const string Phase="SpaceRunner.StationPlayReview.Phase";
        static double readyAt;
        static StationPlayReview()
        {
            EditorApplication.playModeStateChanged+=Changed;
            EditorApplication.update+=Tick;
            readyAt=EditorApplication.timeSinceStartup+3;
        }
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Use this capture entry point in a separate batch validation project.");
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/Level06_MaintenancePursuit.unity");
            SessionState.SetInt(Phase,0);SessionState.SetBool(Active,true);EditorApplication.EnterPlaymode();
        }
        static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Active,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)readyAt=EditorApplication.timeSinceStartup+3;
            if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetInt(Phase,0)>=2)
            {
                SessionState.SetBool(Active,false);Debug.Log("STATION_RUNTIME_VISUAL_REVIEW_COMPLETE");EditorApplication.Exit(0);
            }
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<readyAt)return;
            try
            {
                var level=Object.FindAnyObjectByType<CampaignLevel>();if(level==null||level.Session==null||!level.Session.IsPlaying)return;
                int phase=SessionState.GetInt(Phase,0);
                if(phase==0)
                {
                    StationLightingPolish.Capture(level.Player.playerCamera,"Logs/ArtPolish/runtime-player.png",1600,900);
                    level.prototype.Watch.Toggle();SessionState.SetInt(Phase,1);readyAt=EditorApplication.timeSinceStartup+1.2;
                }
                else if(phase==1)
                {
                    if(!level.prototype.System.Rig.Focus.IsExpanded){EditorApplication.QueuePlayerLoopUpdate();return;}
                    Debug.Log("WATCH_RENDER_CHECK expanded="+level.prototype.System.Rig.Focus.IsExpanded+" camera="+level.Player.playerCamera.cameraType+" stack="+level.Player.playerCamera.GetUniversalAdditionalCameraData().cameraStack.Count);
                    // Capture the watch surface independently: editor render requests can omit overlay-camera output.
                    var watchCamera=level.prototype.System.Rig.Focus.Camera;
                    var watchData=watchCamera.GetUniversalAdditionalCameraData();var renderType=watchData.renderType;var flags=watchCamera.clearFlags;
                    try
                    {
                        watchData.renderType=CameraRenderType.Base;watchCamera.clearFlags=CameraClearFlags.SolidColor;
                        StationLightingPolish.Capture(watchCamera,"Logs/ArtPolish/runtime-watch.png",1600,900,false);
                    }
                    finally{watchData.renderType=renderType;watchCamera.clearFlags=flags;}
                    SessionState.SetInt(Phase,2);EditorApplication.ExitPlaymode();
                }
            }
            catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
