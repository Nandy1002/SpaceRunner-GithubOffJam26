using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    public static partial class PlacardInterface
    {
        const string HealthHudPath = "Assets/Prefabs/UI/HealthHUD.prefab";
        const string WatchMenuPath = "Assets/Prefabs/UI/WatchMenu.prefab";

        static T Find<T>(GameObject root, string name) where T : Component =>
            root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).Select(t => t.GetComponent<T>()).FirstOrDefault(c => c != null);

        // Health number + caption, ceramic bar, and a caution-yellow dash ring (no third accent colour).
        static void RestyleHealthHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HealthHudPath);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (root.GetComponent<PlacardStyled>() == null) root.AddComponent<PlacardStyled>();
            var label = Find<Text>(root, "Label");
            if (label != null) { label.font = heading; label.fontSize = 40; label.color = Light; label.supportRichText = true; label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow; label.text = "100  <size=22><color=#B8C3C9>health</color></size>"; }
            var fill = Find<Image>(root, "Fill - Replace Sprite"); if (fill != null) fill.color = Ceramic;
            var bar = Find<Slider>(root, "Bar");
            if (bar != null)
                foreach (var image in bar.GetComponentsInChildren<Image>(true))
                    if (image != fill) image.color = new Color(Ceramic.r, Ceramic.g, Ceramic.b, .25f);
            var dashBg = Find<Image>(root, "DashBG"); if (dashBg != null) dashBg.color = new Color(Graphite.r, Graphite.g, Graphite.b, .55f);
            var dashFill = Find<Image>(root, "DashCooldownFill"); if (dashFill != null) dashFill.color = new Color(0, 0, 0, .55f);
            var dashLabel = Find<Text>(root, "DashLabel"); if (dashLabel != null) { dashLabel.font = heading; dashLabel.color = Light; dashLabel.text = "Shift"; }
            var dash = root.GetComponentInChildren<DashCooldownUI>(true);
            if (dash != null)
            {
                var s = new SerializedObject(dash);
                s.FindProperty("readyColor").colorValue = Caution;
                s.FindProperty("coolingColor").colorValue = new Color(.45f, .5f, .53f, .6f);
                s.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, HealthHudPath); PrefabUtility.UnloadPrefabContents(root);
        }

        // Watch face: ceramic dial, graphite bezel, placard buttons, sentence-case labels.
        static void RestyleWatchMenu()
        {
            var root = PrefabUtility.LoadPrefabContents(WatchMenuPath);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (root.GetComponent<PlacardStyled>() == null) root.AddComponent<PlacardStyled>();
            var background = Find<Image>(root, "Background"); if (background != null) background.color = Ceramic;
            var outline = Find<Image>(root, "Dial Outline"); if (outline != null) outline.color = Graphite;
            var dialog = Find<Image>(root, "Dialog Background"); if (dialog != null) dialog.color = Ceramic;
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                text.font = text.name == "Run Time" ? tabular : text.name.EndsWith("Body") || text.name.EndsWith("Value") ? body : heading;
                text.color = Graphite;
                text.text = text.text switch
                {
                    "RESUME" => "Resume", "SETTINGS" => "Settings", "'END RUN" => "End run", "END RUN" => "End run",
                    "QUIT GAME" => "Quit game", "BACK" => "Back", "CANCEL" => "Cancel", "CONFIRM" => "Confirm",
                    "RUN TIME" => "Run time", "PAUSED" => "Paused", "END THIS RUN?" => "End this run?",
                    "LOOK SENSITIVITY" => "Look sensitivity", "MASTER VOLUME" => "Master volume",
                    "ESC  CLOSE WATCH / BACK" => "Esc closes the watch", _ => text.text
                };
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (!(button.targetGraphic is Image image)) continue;
                bool primary = button.name == "Resume" || button.name == "Confirm";
                image.color = Color.white;
                var colors = button.colors;
                colors.normalColor = primary ? Caution : Ceramic; colors.highlightedColor = primary ? Hex(0xFFD24F) : Hover;
                colors.selectedColor = colors.highlightedColor; colors.pressedColor = primary ? Hex(0xD8A81C) : Hex(0xBFC6CA);
                button.colors = colors;
            }
            foreach (var slider in root.GetComponentsInChildren<Slider>(true))
            {
                if (slider.fillRect != null && slider.fillRect.TryGetComponent<Image>(out var f)) f.color = Graphite;
                if (slider.handleRect != null && slider.handleRect.TryGetComponent<Image>(out var h)) h.color = Caution;
                var track = slider.transform.Find("Track"); if (track != null && track.TryGetComponent<Image>(out var tr)) tr.color = Ceramic2;
            }
            var status = Find<Text>(root, "Status");
            if (status != null && status.transform.parent.Find("Status Tag") == null)
            {
                // Sibling drawn before the text, so the caution tag sits behind "Paused".
                var tag = Img(status.transform.parent, "Status Tag", Caution);
                tag.transform.SetSiblingIndex(status.transform.GetSiblingIndex());
                var src = status.rectTransform; var dst = tag.rectTransform;
                dst.anchorMin = src.anchorMin; dst.anchorMax = src.anchorMax; dst.pivot = src.pivot;
                dst.anchoredPosition = src.anchoredPosition; dst.localRotation = src.localRotation;
                dst.sizeDelta = new Vector2(status.preferredWidth + 28, status.fontSize + 14);
                status.alignment = TextAnchor.MiddleCenter;
            }
            PrefabUtility.SaveAsPrefabAsset(root, WatchMenuPath); PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
