using System.Collections;
using SpaceRunner.Demo;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceRunner.Campaign
{
    public sealed class CampaignLevel : MonoBehaviour
    {
        public CampaignCatalog catalog;
        public int stageIndex;
        public WatchPrototypeBootstrap prototype;
        public CampaignPortal[] portals;
        public Bounds playBounds = new(new Vector3(0, 10, 150), new Vector3(160, 120, 380));
        public FirstPersonController Player => prototype.Player;
        public GameSession Session => prototype.Session;
        public int CheckpointsReached { get; private set; }
        public int Deaths { get; private set; }
        public CampaignUI Interface { get; private set; }
        // The sector currently being played (hint zones and other scene props report to it).
        public static CampaignLevel Active { get; private set; }
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private NandyPlayerBridge bridge;
        private bool leaving;

        private void Awake() => Active = this;
        private IEnumerator Start()
        {
            originalPosition = Player.transform.position;
            originalRotation = Player.transform.rotation;
            bridge = prototype.System.GetComponent<NandyPlayerBridge>();
            Audio.GameAudio.Ensure(catalog.audioPrefab);
            Interface = Instantiate(catalog.interfacePrefab);
            Interface.Initialize(catalog, this);
            Session.RunChanged += OnRunChanged;
            var sound = Player.gameObject.AddComponent<Audio.PlayerAudio>();
            sound.Initialize(Session, Player);
            yield return null;
            Session.StartRun();
        }
        private void Update()
        {
            if (prototype != null && Session != null && Session.CanControlPlayer && !playBounds.Contains(Player.transform.position))
                prototype.Combat.PlayerHealth.Kill("Fell off the route.");
        }
        public void Reach(CampaignPortal portal)
        {
            if (!Session.IsPlaying || portal.order != CheckpointsReached) return;
            if (portal.isFinish)
            {
                CampaignProgress.Complete(stageIndex, Session.Timer.ElapsedSeconds, catalog.stages.Length);
                Session.EndRun(RunEndReason.Completed);
                return;
            }
            CheckpointsReached++;
            if (portal.respawn != null) bridge.SetRespawnPose(portal.respawn.position, portal.respawn.rotation);
            Interface.NotifyCheckpoint(CheckpointsReached, portals.Length - 1);
        }
        private void OnRunChanged(bool playing)
        {
            if (playing) { Interface.ShowGameplay(); return; }
            if (Session.LastEndReason == RunEndReason.ReturnedToMenu) { GoToMenu(); return; }
            if (Session.LastEndReason == RunEndReason.PlayerDied) Deaths++;
            Interface.ShowResult(Session.LastEndReason == RunEndReason.Completed);
        }
        public void Retry(bool fromStart)
        {
            if (Session.IsPlaying || leaving) return;
            double elapsed = Session.Timer.ElapsedSeconds;
            if (fromStart)
            {
                CheckpointsReached = Deaths = 0;
                elapsed = 0;
                bridge.SetRespawnPose(originalPosition, originalRotation);
            }
            Session.StartRunAt(elapsed);
        }
        public void Next()
        {
            if (stageIndex + 1 < catalog.stages.Length) Load(catalog.stages[stageIndex + 1].sceneName);
            else GoToMenu();
        }
        public void GoToMenu() => Load(catalog.menuScene);
        private void Load(string scene)
        {
            if (leaving) return;
            leaving = true;
            Interface.ShowLoading();
            SceneManager.LoadSceneAsync(scene);
        }
        private void OnDestroy()
        {
            if (Active == this) Active = null;
            if (prototype != null && Session != null) Session.RunChanged -= OnRunChanged;
            if (Interface != null) Destroy(Interface.gameObject);
        }
    }
}
