using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    public static partial class PlacardInterface
    {
        const string CaptureFolder = "Logs/UIPreview/";

        public static void BuildAndCapture() { BuildAll(); CapturePages(); }

        // Renders each page of the built prefab with sample data, for review.
        [MenuItem("Space Runner/Interface/Capture Placard Pages")]
        public static void CapturePages()
        {
            Directory.CreateDirectory(CaptureFolder);
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(catalog.interfacePrefab.gameObject);
            var ui = root.GetComponent<CampaignUI>();
            var camera = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.isActiveAndEnabled);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            ui.confirmation.SetActive(false); ui.loading.SetActive(false);
            var stage = catalog.stages[5];

            void Page(string name, GameObject page, bool still)
            {
                foreach (var p in new[] { ui.home, ui.selection, ui.settingsPanel, ui.result, ui.hud }) p.SetActive(p == page);
                ui.backdrop.SetActive(page != ui.hud);
                ui.background.enabled = still; foreach (var o in ui.staticBackdropOverlays) o.enabled = still;
                Canvas.ForceUpdateCanvases();
                StationLightingPolish.Capture(camera, CaptureFolder + "built-" + name + ".png", 1920, 1080, false);
            }

            ui.continueCode.text = "05"; ui.continueDetail.text = "Security Crossfire, best 2:16.42";
            Page("home", ui.home, false);

            for (int i = 0; i < 10; i++)
            {
                var s = catalog.stages[i];
                int slash = s.title.IndexOf('/');
                ui.stageLabels[i].text = slash > 0 ? s.title.Substring(slash + 1).Trim() : s.title;
                ui.stageCodes[i].text = i.ToString("00");
                bool open = i <= 5;
                ui.stageTimes[i].text = i < 5 ? "2:" + (10 + i * 7) + ".42" : i == 5 ? "2:16.42" : i == 6 ? "Locked" : "";
                ui.stageDots[i].sprite = open ? ui.dotFilled : ui.dotRing;
                ui.stageDots[i].color = i == 5 ? Caution : open ? Light : MutedDark;
                ui.stageLabels[i].color = open ? Light : MutedDark;
                ui.stageButtons[i].targetGraphic.color = i == 5 ? new Color(Caution.r, Caution.g, Caution.b, .10f) : new Color(1, 1, 1, 0);
            }
            ui.levelPreview.sprite = stage.preview; ui.stageTitle.text = "Security Crossfire"; ui.stageDescription.text = stage.description;
            ui.factRoute.text = "921 m"; ui.factCheckpoints.text = "3"; ui.factHazards.text = "21"; ui.stageBest.text = "2:16.42";
            ui.background.sprite = catalog.menuBackground;
            Page("selection", ui.selection, true);

            ui.master.value = .8f; ui.music.value = .55f; ui.effects.value = .7f; ui.sensitivity.value = .15f;
            ui.settingsPanel.SetActive(true);
            foreach (var label in root.GetComponentsInChildren<SliderValueLabel>(true)) label.SendMessage("Update");
            Page("settings", ui.settingsPanel, true);

            ui.background.sprite = stage.preview;
            ui.resultTitle.text = "Signal lost"; ui.resultCause.text = "Hit by turret fire. Checkpoint progress is kept for this attempt.";
            ui.statTime.text = "0:25.63"; ui.statDeaths.text = "2"; ui.statCheckpoints.text = "1 of 3";
            ui.nextButton.gameObject.SetActive(false); ui.retryButton.gameObject.SetActive(true);
            Page("result", ui.result, true);
            ui.resultTitle.text = "Sector complete"; ui.resultCause.text = "Extraction reached. Best 00:31.04.";
            ui.statTime.text = "02:16.42"; ui.statDeaths.text = "12"; ui.statCheckpoints.text = "4 of 4";
            ui.nextButton.gameObject.SetActive(true); ui.retryButton.gameObject.SetActive(false); ui.resultTile.color = Go;
            Page("result-complete", ui.result, true);
            ui.resultTitle.text = "Station cleared"; ui.resultCause.text = "Caught by a pursuer. Checkpoint progress is kept for this attempt, and your best times are saved.";
            Page("result-long", ui.result, true);

            ui.hudTitle.text = "05  Security Crossfire"; ui.hudTime.text = "0:12.61";
            ui.toastRoot.SetActive(true); ui.toast.text = "Checkpoint saved"; ui.toastTile.text = "2"; ui.toastCode.text = "2 of 3";
            var panel = ui.hint.transform.Find("Panel"); panel.gameObject.SetActive(true);
            panel.Find("Title").GetComponent<Text>().text = "Turrets lock on, then fire";
            panel.Find("Body").GetComponent<Text>().text = "A thin beam means it's charging. When it blinks, change direction or get behind cover.";
            panel.Find("Code").GetComponent<Text>().text = "S05-01";
            panel.Find("Key Tile").GetComponent<Image>().color = Signal;
            var key = panel.Find("Key Tile/Keycap/Key").GetComponent<Text>(); key.text = "Laser"; key.fontSize = 40; key.color = Color.white;
            panel.Find("Key Tile/Keycap").GetComponent<Image>().color = Color.white;
            panel.Find("Key Tile/Hold").gameObject.SetActive(false);
            panel.Find("Timer").GetComponent<Image>().fillAmount = .6f;
            Page("hud", ui.hud, false);

            ui.confirmation.SetActive(true); Page("quit", ui.home, false);
            Object.DestroyImmediate(root);
            Debug.Log("PLACARD_PAGES_CAPTURED");
        }
    }
}
