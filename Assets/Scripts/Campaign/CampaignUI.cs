using SpaceRunner.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpaceRunner.Campaign
{
    public sealed class CampaignUI : MonoBehaviour
    {
        public GameObject backdrop, home, selection, settingsPanel, result, hud, confirmation, loading;
        public Image background, levelPreview;
        public Graphic[] staticBackdropOverlays = System.Array.Empty<Graphic>();
        public Text stageTitle, stageDescription, stageBest, resultTitle, resultDetails, hudTitle, hudTime, toast;
        public Button continueButton, tutorialButton, levelsButton, settingsButton, quitButton;
        public Button selectionBack, launchButton, settingsBack, nextButton, retryButton, restartButton, menuButton, resultSettings;
        public Button cancelQuit, confirmQuit;
        public Button[] stageButtons;
        public Text[] stageLabels;
        public Slider master, music, effects, sensitivity;

        [Header("Station placard interface (optional)")]
        public Text continueCode, continueDetail;
        public Text[] stageCodes, stageTimes;
        public Image[] stageDots;
        public Sprite dotFilled, dotRing;
        public Text factRoute, factCheckpoints, factHazards, factHazardsLabel;
        public Text launchLabel;
        public Text resultCause, statTime, statDeaths, statCheckpoints;
        public Image resultTile;
        public GameObject toastRoot;
        public Text toastCode, toastTile;
        public HintPlacard hint;
        public Button resetHints;
        public Text resetHintsLabel;

        static readonly Color Caution = new(.949f, .761f, .188f), Signal = new(.784f, .224f, .169f), Go = new(.247f, .659f, .42f);
        static readonly Color Ceramic = new(.86f, .89f, .9f), Muted = new(.37f, .42f, .45f);

        private CampaignCatalog catalog;
        private CampaignLevel level;
        private PlayerSettings preferences;
        private int selected;
        private float toastUntil;
        private bool busy;
        private GameObject menuPresentation;

        public void SetMenuPresentation(GameObject presentation)
        {
            menuPresentation = presentation;
            RefreshMenuPresentation();
        }

        private void RefreshMenuPresentation()
        {
            bool live = level == null && home.activeSelf && menuPresentation != null;
            if (menuPresentation != null) menuPresentation.SetActive(live);
            background.enabled = !live;
            foreach (var overlay in staticBackdropOverlays)
                if (overlay != null) overlay.enabled = !live;
        }

        public void Initialize(CampaignCatalog data, CampaignLevel currentLevel)
        {
            catalog = data; level = currentLevel;
            preferences = level != null ? level.prototype.System.GetComponent<PlayerSettings>() : gameObject.AddComponent<PlayerSettings>();
            continueButton.onClick.AddListener(() => Launch(CampaignProgress.ContinueStage(catalog.stages.Length)));
            tutorialButton.onClick.AddListener(() => Launch(0));
            levelsButton.onClick.AddListener(ShowSelection);
            settingsButton.onClick.AddListener(ShowSettings);
            resultSettings.onClick.AddListener(ShowSettings);
            settingsBack.onClick.AddListener(() => { preferences.Save(); if (level == null) ShowHome(); else ShowResult(level.Session.LastEndReason == RunEndReason.Completed); });
            selectionBack.onClick.AddListener(ShowHome);
            quitButton.onClick.AddListener(() => confirmation.SetActive(true));
            cancelQuit.onClick.AddListener(() => confirmation.SetActive(false));
            confirmQuit.onClick.AddListener(Quit);
            launchButton.onClick.AddListener(() => Launch(selected));
            nextButton.onClick.AddListener(() => level.Next());
            retryButton.onClick.AddListener(() => level.Retry(false));
            restartButton.onClick.AddListener(() => level.Retry(true));
            menuButton.onClick.AddListener(() => level.GoToMenu());
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int index = i;
                stageButtons[i].onClick.AddListener(() => Select(index));
            }
            master.SetValueWithoutNotify(preferences.MasterVolume);
            sensitivity.SetValueWithoutNotify(preferences.LookSensitivity);
            music.SetValueWithoutNotify(GameAudio.Instance.MusicVolume);
            effects.SetValueWithoutNotify(GameAudio.Instance.EffectsVolume);
            master.onValueChanged.AddListener(preferences.SetVolume);
            sensitivity.onValueChanged.AddListener(preferences.SetSensitivity);
            music.onValueChanged.AddListener(GameAudio.Instance.SetMusic);
            effects.onValueChanged.AddListener(GameAudio.Instance.SetEffects);
            if (resetHints != null) resetHints.onClick.AddListener(() => { HintMemory.ResetAll(); if (resetHintsLabel != null) resetHintsLabel.text = "Tips will show again"; });
            confirmation.SetActive(false); loading.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);
            background.sprite = catalog.menuBackground != null ? catalog.menuBackground : catalog.stages[0].preview;
            if (level == null) ShowHome(); else ShowGameplay();
        }

        // "05 / Security Crossfire" -> code "05", name "Security Crossfire".
        static string Code(CampaignStage stage, int index)
        {
            int slash = stage.title.IndexOf('/');
            return slash > 0 ? stage.title.Substring(0, slash).Trim() : index.ToString("00");
        }
        static string Name(CampaignStage stage)
        {
            int slash = stage.title.IndexOf('/');
            return slash > 0 ? stage.title.Substring(slash + 1).Trim() : stage.title;
        }

        private void Panels(GameObject active)
        {
            home.SetActive(active == home); selection.SetActive(active == selection);
            settingsPanel.SetActive(active == settingsPanel); result.SetActive(active == result);
            hud.SetActive(active == hud); backdrop.SetActive(active != hud);
            RefreshMenuPresentation();
        }
        public void ShowHome()
        {
            Panels(home);
            int next = CampaignProgress.ContinueStage(catalog.stages.Length);
            var stage = catalog.stages[next];
            if (continueCode != null) continueCode.text = Code(stage, next);
            if (continueDetail != null)
            {
                float best = CampaignProgress.BestTime(next);
                continueDetail.text = Name(stage) + (best > 0 ? ", best " + CampaignProgress.FormatTime(best) : "");
            }
        }
        public void ShowGameplay()
        {
            Panels(hud);
            var stage = catalog.stages[level.stageIndex];
            hudTitle.text = Code(stage, level.stageIndex) + "  " + Name(stage);
            if (toastRoot != null) toastRoot.SetActive(false);
        }
        private void ShowSelection()
        {
            Panels(selection);
            int current = CampaignProgress.ContinueStage(catalog.stages.Length);
            for (int i = 0; i < stageButtons.Length; i++)
            {
                bool exists = i < catalog.stages.Length;
                stageButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                var stage = catalog.stages[i];
                bool unlocked = CampaignProgress.IsUnlocked(i);
                float best = CampaignProgress.BestTime(i);
                stageLabels[i].text = Name(stage);
                stageLabels[i].color = unlocked ? Ceramic : Muted;
                if (stageCodes != null && i < stageCodes.Length) stageCodes[i].text = Code(stage, i);
                if (stageTimes != null && i < stageTimes.Length)
                    stageTimes[i].text = !unlocked ? "Locked" : best > 0 ? CampaignProgress.FormatTime(best) : "";
                if (stageDots != null && i < stageDots.Length)
                {
                    stageDots[i].sprite = unlocked ? dotFilled : dotRing;
                    stageDots[i].color = i == current ? Caution : unlocked ? Ceramic : Muted;
                }
            }
            Select(current);
        }
        private void Select(int index)
        {
            selected = index;
            var stage = catalog.stages[index];
            stageTitle.text = Name(stage);
            stageDescription.text = stage.description;
            levelPreview.sprite = stage.preview;
            bool unlocked = CampaignProgress.IsUnlocked(index);
            launchButton.interactable = unlocked;
            if (launchLabel != null) launchLabel.text = unlocked ? "Enter sector" : "Locked: clear the previous sector first";
            float best = CampaignProgress.BestTime(index);
            stageBest.text = best > 0 ? CampaignProgress.FormatTime(best) : "None yet";
            if (factRoute != null) factRoute.text = stage.routeLength > 0 ? Mathf.RoundToInt(stage.routeLength) + " m" : "-";
            if (factCheckpoints != null) factCheckpoints.text = stage.checkpoints.ToString();
            if (factHazards != null)
            {
                bool towers = stage.turrets > 0 || stage.pursuers == 0;
                factHazards.text = (towers ? stage.turrets : stage.pursuers).ToString();
                if (factHazardsLabel != null) factHazardsLabel.text = towers ? "turrets" : "pursuers";
            }
            for (int i = 0; i < stageButtons.Length; i++)
                if (stageButtons[i].targetGraphic != null)
                    stageButtons[i].targetGraphic.color = i == index ? new Color(Caution.r, Caution.g, Caution.b, .10f) : new Color(1, 1, 1, 0);
        }
        private void ShowSettings()
        {
            master.SetValueWithoutNotify(preferences.MasterVolume);
            sensitivity.SetValueWithoutNotify(preferences.LookSensitivity);
            music.SetValueWithoutNotify(GameAudio.Instance.MusicVolume);
            effects.SetValueWithoutNotify(GameAudio.Instance.EffectsVolume);
            if (resetHintsLabel != null) resetHintsLabel.text = "Show all tips again";
            Panels(settingsPanel);
        }
        public void ShowResult(bool complete)
        {
            Panels(result);
            background.sprite = catalog.stages[level.stageIndex].preview;
            bool last = level.stageIndex == catalog.stages.Length - 1;
            resultTitle.text = complete ? last ? "Station cleared" : "Sector complete" : "Signal lost";
            resultDetails.text = catalog.stages[level.stageIndex].title;
            string cause = level.prototype.Combat.PlayerHealth.LastCause;
            if (resultCause != null)
                resultCause.text = complete
                    ? "Extraction reached. Best " + CampaignProgress.FormatTime(CampaignProgress.BestTime(level.stageIndex)) + "."
                    : (cause ?? "Signal lost.") + " Checkpoint progress is kept for this attempt.";
            if (statTime != null) statTime.text = level.Session.Timer.DisplayTime;
            if (statDeaths != null) statDeaths.text = level.Deaths.ToString();
            if (statCheckpoints != null) statCheckpoints.text = level.CheckpointsReached + " of " + (level.portals.Length - 1);
            if (resultTile != null) resultTile.color = complete ? Go : Signal;
            nextButton.gameObject.SetActive(complete);
            nextButton.GetComponentInChildren<Text>().text = last ? "Return to main menu" : "Next sector";
            retryButton.gameObject.SetActive(!complete);
            restartButton.gameObject.SetActive(true);
        }
        public void Notify(string message)
        {
            toast.text = message;
            if (toastTile != null) toastTile.text = "";
            if (toastCode != null) toastCode.text = "";
            toastUntil = Time.unscaledTime + 3;
        }
        public void NotifyCheckpoint(int reached, int total)
        {
            Notify("Checkpoint saved");
            if (toastTile != null) toastTile.text = reached.ToString();
            if (toastCode != null) toastCode.text = reached + " of " + total;
        }
        private void Update()
        {
            if (level == null || level.Session == null) return;
            hudTime.text = level.Session.Timer.DisplayTime;
            hud.GetComponent<CanvasGroup>().alpha = level.Session.CanControlPlayer && !level.Session.PointerRequests.IsPaused ? 1 : 0;
            bool showToast = Time.unscaledTime <= toastUntil && !string.IsNullOrEmpty(toast.text);
            if (toastRoot != null) { if (toastRoot.activeSelf != showToast) toastRoot.SetActive(showToast); }
            else if (!showToast) toast.text = "";
        }
        private void Launch(int index)
        {
            if (busy || !CampaignProgress.IsUnlocked(index)) return;
            ShowLoading(); SceneManager.LoadSceneAsync(catalog.stages[index].sceneName);
        }
        public void ShowLoading() { busy = true; loading.SetActive(true); }
        private void Quit()
        {
            preferences.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
