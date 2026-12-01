using System.Collections.Generic;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    public static partial class PlacardInterface
    {
        static void BuildInterface()
        {
            var root = new GameObject("Campaign Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = 5;
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<PlacardStyled>();
            var ui = root.AddComponent<CampaignUI>();
            var t = root.transform;

            // Backdrop: still image + veil, both hidden while the live 3D station is on the home page.
            var backdrop = Fill(Node("Backdrop", t)); ui.backdrop = backdrop.gameObject;
            ui.background = Img(backdrop, "Background", Color.white); Fill(ui.background.rectTransform);
            ui.background.preserveAspect = false;
            var veil = Img(backdrop, "Veil", new Color(.024f, .035f, .047f, .66f)); Fill(veil.rectTransform);
            ui.staticBackdropOverlays = new Graphic[] { veil };

            BuildHome(ui, t);
            BuildSelection(ui, t);
            BuildSettings(ui, t);
            BuildResult(ui, t);
            BuildHud(ui, t);
            BuildLoading(ui, t);
            BuildConfirmation(ui, t);

            ui.dotFilled = dot; ui.dotRing = ring;
            PrefabUtility.SaveAsPrefabAsset(root, InterfacePath);
            Object.DestroyImmediate(root);
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            catalog.interfacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InterfacePath).GetComponent<CampaignUI>();
            EditorUtility.SetDirty(catalog);
        }

        static void BuildHome(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Home", parent)); ui.home = page.gameObject;
            var card = At(Node("Home Placard", page), 96, 96, 630, 888); Placard(page, card);
            var title = Txt(card, "Title", "Space\nRunner", heading, 112, Graphite); At(title.rectTransform, 58, 52, 540, 250);
            title.lineSpacing = .82f;

            ui.continueButton = PrimaryButton(card, "Continue", "", 0, 402, 630, 118, out var unused);
            Object.DestroyImmediate(unused.gameObject);
            var colors = ui.continueButton.colors;
            colors.normalColor = Graphite; colors.highlightedColor = Hex(0x252E35); colors.selectedColor = Hex(0x252E35); colors.pressedColor = Hex(0x0E1316);
            ui.continueButton.colors = colors;
            var tile = Img(ui.continueButton.transform, "Code Tile", Caution, stripes); At(tile.rectTransform, 0, 0, 138, 118);
            ui.continueCode = Txt(tile.transform, "Code", "05", heading, 62, Graphite, TextAnchor.MiddleCenter); Fill(ui.continueCode.rectTransform);
            At(Txt(ui.continueButton.transform, "Title", "Continue", heading, 44, Light).rectTransform, 164, 14, 440, 54);
            ui.continueDetail = Txt(ui.continueButton.transform, "Detail", "Security Crossfire, best 2:16.42", body, 23, Hex(0xAAB6BD));
            At(ui.continueDetail.rectTransform, 166, 70, 440, 34);

            ui.tutorialButton = RowButton(card, "Training", "Training", 0, 547, 630, 84, 36, Graphite);
            ui.levelsButton = RowButton(card, "Sectors", "Sectors", 0, 631, 630, 84, 36, Graphite);
            ui.settingsButton = RowButton(card, "Settings", "Settings and controls", 0, 715, 630, 84, 36, Graphite);
            At(Img(card, "Rule", Rule).rectTransform, 0, 799, 630, 1.5f);
            ui.quitButton = RowButton(card, "Quit", "Quit game", 0, 806, 630, 66, 30, Ink2, false);
        }

        static void BuildSelection(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Sector Select", parent)); ui.selection = page.gameObject;
            Fill(Img(page, "Route Board", Hex(0x0D1216, .97f)).rectTransform);
            At(Txt(page, "Title", "Sectors", heading, 66, Light).rectTransform, 96, 76, 600, 80);
            const float top = 176, step = 76;
            At(Img(page, "Route Line", Hex(0x4C575E)).rectTransform, 96 + 28, top + step / 2, 4, step * 9);
            var buttons = new List<Button>(); var labels = new List<Text>(); var codes = new List<Text>(); var times = new List<Text>(); var dots = new List<Image>();
            for (int i = 0; i < 10; i++)
            {
                var rt = At(Node("Stop " + i.ToString("00"), page), 96, top + i * step, 705, step);
                var image = rt.gameObject.AddComponent<Image>(); image.color = new Color(1, 1, 1, 0);
                var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = Color.white; colors.selectedColor = Color.white;
                colors.pressedColor = new Color(.85f, .85f, .85f); button.colors = colors;
                var edge = Img(rt, "Hover Edge", Caution); At(edge.rectTransform, 0, 0, 6, step); edge.enabled = false;
                Set(rt.gameObject.AddComponent<PlacardRowEdge>(), "edge", edge);
                var d = Img(rt, "Stop", Light, dot); At(d.rectTransform, 15, step / 2 - 15, 30, 30);
                var code = Txt(rt, "Code", i.ToString("00"), heading, 27, MutedDark, TextAnchor.MiddleLeft); At(code.rectTransform, 66, 0, 50, step);
                var label = Txt(rt, "Name", "Sector", body, 28, Light, TextAnchor.MiddleLeft); At(label.rectTransform, 117, 0, 400, step);
                var time = Txt(rt, "Best", "", tabular, 24, MutedDark, TextAnchor.MiddleRight); At(time.rectTransform, 705 - 205, 0, 185, step);
                buttons.Add(button); labels.Add(label); codes.Add(code); times.Add(time); dots.Add(d);
            }
            ui.stageButtons = buttons.ToArray(); ui.stageLabels = labels.ToArray(); ui.stageCodes = codes.ToArray(); ui.stageTimes = times.ToArray(); ui.stageDots = dots.ToArray();
            ui.selectionBack = RowButton(page, "Back", "Back", 96, 966, 300, 66, 33, Light, false, 24);
            ui.selectionBack.targetGraphic.color = Hex(0x1C252B);

            var card = At(Node("Sector Placard", page), 984, 76, 840, 928); Placard(page, card, false);
            ui.levelPreview = Img(card, "Preview", Color.white); At(ui.levelPreview.rectTransform, 30, 30, 780, 438);
            ui.stageTitle = Txt(card, "Name", "Security Crossfire", heading, 62, Graphite); At(ui.stageTitle.rectTransform, 30, 488, 780, 72);
            ui.stageDescription = Txt(card, "Brief", "", body, 27, Body); At(ui.stageDescription.rectTransform, 30, 566, 780, 96);
            ui.stageDescription.lineSpacing = 1.05f;
            Text Fact(string label, float x, out Text caption)
            {
                var value = Txt(card, "Fact " + label, "", heading, 40, Graphite); At(value.rectTransform, x, 680, 200, 48);
                caption = Txt(card, "Fact Label " + label, label, body, 22, Ink2); At(caption.rectTransform, x, 728, 200, 30);
                return value;
            }
            ui.factRoute = Fact("route", 30, out _);
            ui.factCheckpoints = Fact("checkpoints", 230, out _);
            ui.factHazards = Fact("turrets", 430, out ui.factHazardsLabel);
            ui.stageBest = Fact("your best", 610, out _);
            ui.launchButton = PrimaryButton(card, "Enter Sector", "Enter sector", 30, 814, 780, 84, out ui.launchLabel);
        }

        static void BuildSettings(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Settings", parent)); ui.settingsPanel = page.gameObject;
            var left = At(Node("Settings Placard", page), 96, 84, 780, 912); Placard(page, left);
            At(Txt(left, "Title", "Settings", heading, 62, Graphite).rectTransform, 54, 44, 600, 76);
            ui.master = SliderRow(left, "Master volume", 168, 0, 1, true);
            ui.music = SliderRow(left, "Music", 276, 0, 1, true);
            ui.effects = SliderRow(left, "Sound effects", 384, 0, 1, true);
            ui.sensitivity = SliderRow(left, "Mouse sensitivity", 492, .03f, .4f, false);
            ui.resetHints = RowButton(left, "Reset Tips", "Show all tips again", 54, 610, 672, 66, 30, Graphite, true, 0);
            ui.resetHintsLabel = ui.resetHints.transform.Find("Label").GetComponent<Text>();
            ui.settingsBack = PrimaryButton(left, "Save And Back", "Save and back", 54, 912 - 42 - 84, 672, 84, out _);

            var right = At(Node("Controls Placard", page), 984, 84, 840, 912); Placard(page, right);
            At(Txt(right, "Title", "Controls", heading, 62, Graphite).rectTransform, 54, 44, 600, 76);
            var rows = new (string[] keys, string prefix, string action)[]
            {
                (new[]{"W","A","S","D"}, "", "Move"), (new string[0], "Mouse", "Look"), (new[]{"W"}, "Hold", "Build into a sprint"),
                (new[]{"Space"}, "", "Jump, and jump off walls"), (new[]{"Shift"}, "", "Dash"), (new[]{"C"}, "", "Slide while running"),
                (new[]{"Tab"}, "", "Flip gravity: floor and ceiling"), (new[]{"Esc"}, "", "Open the watch"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 150 + i * 63, x = 54;
                if (rows[i].prefix != "")
                {
                    var p = Txt(right, "Prefix", rows[i].prefix, body, 22, Ink2, TextAnchor.MiddleLeft); At(p.rectTransform, x, y, 80, 42);
                    x += rows[i].prefix == "Mouse" ? 0 : 58;
                }
                foreach (var key in rows[i].keys) x += Keycap(right, key, x, y, Graphite).sizeDelta.x + 6;
                At(Txt(right, "Action", rows[i].action, body, 27, Graphite, TextAnchor.MiddleLeft).rectTransform, 279, y, 520, 42);
            }
            At(Img(right, "Rule", Rule).rectTransform, 54, 676, 732, 1.5f);
            var legend = new (Color c, string text)[] { (WallRun, "Blue strip: you can wall-run here"), (Gate, "Amber gate: checkpoint"), (Go, "Green gate: extraction") };
            for (int i = 0; i < legend.Length; i++)
            {
                At(Img(right, "Swatch", legend[i].c).rectTransform, 54, 700 + i * 46, 27, 27);
                At(Txt(right, "Legend", legend[i].text, body, 25, Graphite, TextAnchor.MiddleLeft).rectTransform, 96, 696 + i * 46, 640, 36);
            }
        }

        static Slider SliderRow(Transform parent, string label, float y, float min, float max, bool percent)
        {
            At(Txt(parent, label + " Label", label, body, 27, Graphite, TextAnchor.MiddleLeft).rectTransform, 54, y, 480, 38);
            var value = Txt(parent, label + " Value", "", tabular, 24, Ink2, TextAnchor.MiddleRight); At(value.rectTransform, 576, y, 150, 38);
            var rt = At(Node(label + " Slider", parent), 54, y + 46, 672, 33);
            var track = Img(rt, "Track", Ceramic2); track.rectTransform.anchorMin = new Vector2(0, .5f); track.rectTransform.anchorMax = new Vector2(1, .5f);
            track.rectTransform.sizeDelta = new Vector2(0, 15); track.gameObject.AddComponent<Outline>().effectColor = Rule;
            var area = Node("Fill Area", rt); area.anchorMin = new Vector2(0, .5f); area.anchorMax = new Vector2(1, .5f); area.sizeDelta = new Vector2(0, 15);
            var fill = Img(area, "Fill", Graphite); fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Node("Handle Slide Area", rt); Fill(handleArea);
            var handle = Img(handleArea, "Handle", Caution); handle.raycastTarget = true;
            handle.rectTransform.anchorMin = new Vector2(0, 0); handle.rectTransform.anchorMax = new Vector2(0, 1); handle.rectTransform.sizeDelta = new Vector2(21, 0);
            var edge = handle.gameObject.AddComponent<Outline>(); edge.effectColor = Graphite; edge.effectDistance = new Vector2(2, -2);
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.minValue = min; slider.maxValue = max; slider.direction = Slider.Direction.LeftToRight;
            var colors = slider.colors; colors.highlightedColor = Hex(0xFFE08A); slider.colors = colors;
            var shown = rt.gameObject.AddComponent<SliderValueLabel>(); Set(shown, "label", value); SetBool(shown, "percent", percent);
            return slider;
        }

        static void BuildResult(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Result", parent)); ui.result = page.gameObject;
            var card = At(Node("Result Placard", page), 96, 186, 900, 708); Placard(page, card, false);
            ui.resultTile = Img(card, "State Tile", Signal, stripes); At(ui.resultTile.rectTransform, 0, 0, 180, 708);
            At(Img(card, "Rivet", Rivet, dot).rectTransform, 868, 12, 10, 10);
            // Titles and causes vary in length; shrink to fit their box instead of spilling into the stats.
            ui.resultTitle = Txt(card, "Title", "Signal lost", heading, 104, Graphite); At(ui.resultTitle.rectTransform, 222, 30, 660, 112);
            FitInBox(ui.resultTitle, 56, 104, TextAnchor.MiddleLeft);
            ui.resultCause = Txt(card, "Cause", "", body, 26, Body); At(ui.resultCause.rectTransform, 224, 148, 640, 72);
            FitInBox(ui.resultCause, 18, 26, TextAnchor.UpperLeft);
            ui.resultDetails = Txt(card, "Sector", "", body, 20, Ink2); At(ui.resultDetails.rectTransform, 224, 0, 10, 10);
            ui.resultDetails.gameObject.SetActive(false);
            Text Stat(string label, float x)
            {
                var value = Txt(card, "Stat " + label, "", tabular, 48, Graphite); At(value.rectTransform, x, 232, 230, 56);
                At(Txt(card, "Stat Label " + label, label, body, 22, Ink2).rectTransform, x, 290, 230, 30);
                return value;
            }
            ui.statTime = Stat("run time", 224); ui.statDeaths = Stat("deaths", 456); ui.statCheckpoints = Stat("checkpoints", 620);
            var stack = At(Node("Actions", card), 180, 372, 720, 336);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = false; layout.childControlWidth = true; layout.childForceExpandHeight = false; layout.spacing = 0;
            ui.nextButton = PrimaryButton(stack, "Next", "Next sector", 0, 0, 720, 84, out var n); n.rectTransform.offsetMin = new Vector2(45, 0);
            ui.retryButton = PrimaryButton(stack, "Retry", "Retry from checkpoint", 0, 0, 720, 84, out var r); r.rectTransform.offsetMin = new Vector2(45, 0);
            ui.restartButton = RowButton(stack, "Restart", "Restart sector", 0, 0, 720, 84, 36, Graphite, true, 45);
            ui.resultSettings = RowButton(stack, "Settings", "Settings", 0, 0, 720, 84, 36, Graphite, true, 45);
            ui.menuButton = RowButton(stack, "Menu", "Main menu", 0, 0, 720, 84, 36, Graphite, true, 45);
        }

        static void FitInBox(Text text, int min, int max, TextAnchor align)
        {
            text.resizeTextForBestFit = true; text.resizeTextMinSize = min; text.resizeTextMaxSize = max;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = align;
        }

        static void BuildHud(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Gameplay HUD", parent)); ui.hud = page.gameObject;
            page.gameObject.AddComponent<CanvasGroup>().interactable = false;
            page.GetComponent<CanvasGroup>().blocksRaycasts = false;
            ui.hudTitle = Txt(page, "Sector", "05  Security Crossfire", heading, 33, Light); At(ui.hudTitle.rectTransform, 54, 44, 800, 44);
            ui.hudTime = Txt(page, "Run Time", "0:00.00", tabular, 57, Light, TextAnchor.UpperRight);
            ui.hudTime.rectTransform.anchorMin = ui.hudTime.rectTransform.anchorMax = ui.hudTime.rectTransform.pivot = new Vector2(1, 1);
            ui.hudTime.rectTransform.anchoredPosition = new Vector2(-60, -36); ui.hudTime.rectTransform.sizeDelta = new Vector2(420, 72);
            ui.hudTime.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .5f);

            // Key hints along the bottom edge.
            var hints = Node("Key Hints", page);
            hints.anchorMin = hints.anchorMax = new Vector2(.5f, 0); hints.pivot = new Vector2(.5f, 0);
            hints.anchoredPosition = new Vector2(0, 36); hints.sizeDelta = new Vector2(560, 44);
            float x = 0;
            foreach (var (key, action) in new[] { ("Esc", "Watch"), ("Tab", "Gravity"), ("Shift", "Dash") })
            {
                var cap = Keycap(hints, key, x, 0, Light); x += cap.sizeDelta.x + 10;
                var label = Txt(hints, action, action, body, 24, Light, TextAnchor.MiddleLeft); At(label.rectTransform, x, 0, 120, 42);
                x += action.Length * 13 + 40;
            }

            // Checkpoint toast: a small placard below the hint area.
            var toast = Node("Checkpoint Toast", page); ui.toastRoot = toast.gameObject;
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(.5f, 1); toast.anchoredPosition = new Vector2(0, -312); toast.sizeDelta = new Vector2(520, 66);
            toast.localRotation = Quaternion.Euler(0, 0, .6f);
            Img(toast, "Shadow", new Color(0, 0, 0, .35f)).rectTransform.anchoredPosition = Vector2.zero;
            var toastBody = Img(toast, "Body", Ceramic); Fill(toastBody.rectTransform);
            var toastTile = Img(toast, "Tile", Caution, stripes); At(toastTile.rectTransform, 0, 0, 87, 66);
            ui.toastTile = Txt(toastTile.transform, "Number", "", heading, 39, Graphite, TextAnchor.MiddleCenter); Fill(ui.toastTile.rectTransform);
            ui.toast = Txt(toast, "Message", "", body, 28, Graphite, TextAnchor.MiddleLeft); At(ui.toast.rectTransform, 112, 0, 300, 66);
            ui.toastCode = Txt(toast, "Code", "", heading, 22, Ink2, TextAnchor.MiddleRight); At(ui.toastCode.rectTransform, 380, 0, 120, 66);
            Object.DestroyImmediate(toast.Find("Shadow").gameObject);

            BuildHint(ui, page);
        }

        static void BuildHint(CampaignUI ui, Transform parent)
        {
            var holder = Node("Hint Placard", parent);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(.5f, 1); holder.anchoredPosition = Vector2.zero; holder.sizeDelta = Vector2.zero;
            var hint = holder.gameObject.AddComponent<HintPlacard>(); ui.hint = hint;
            var panel = Node("Panel", holder);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1); panel.anchoredPosition = new Vector2(0, -81); panel.sizeDelta = new Vector2(1080, 196);
            panel.localRotation = Quaternion.Euler(0, 0, .6f);
            var shadow = Img(panel, "Shadow", new Color(0, 0, 0, .35f)); Fill(shadow.rectTransform); shadow.rectTransform.offsetMin = new Vector2(9, -13); shadow.rectTransform.offsetMax = new Vector2(-9, -13);
            var face = Img(panel, "Face", Ceramic); Fill(face.rectTransform);
            var tile = Img(panel, "Key Tile", Caution, stripes); At(tile.rectTransform, 0, 0, 225, 196);
            var cap = Img(tile.transform, "Keycap", Graphite, keycap); At(cap.rectTransform, 52, 30, 120, 100);
            var key = Txt(cap.transform, "Key", "W", heading, 62, Graphite, TextAnchor.MiddleCenter); Fill(key.rectTransform); key.rectTransform.offsetMin = new Vector2(0, 8);
            var hold = Txt(tile.transform, "Hold", "Hold", heading, 27, Graphite, TextAnchor.MiddleCenter); At(hold.rectTransform, 0, 136, 225, 40);
            var title = Txt(panel, "Title", "Sprint", heading, 57, Graphite); At(title.rectTransform, 260, 26, 790, 64);
            var sentence = Txt(panel, "Body", "", body, 31, Graphite); At(sentence.rectTransform, 262, 94, 760, 84);
            sentence.lineSpacing = 1.05f;
            var code = Txt(panel, "Code", "TRN-03", heading, 24, Ink2, TextAnchor.LowerRight); At(code.rectTransform, 780, 150, 280, 34);
            At(Img(panel, "Rivet", Rivet, dot).rectTransform, 1058, 12, 10, 10);
            var track = Img(panel, "Timer Track", Ceramic2); At(track.rectTransform, 225, 190, 855, 6);
            var progress = Img(panel, "Timer", Graphite); At(progress.rectTransform, 225, 190, 855, 6);
            progress.type = Image.Type.Filled; progress.fillMethod = Image.FillMethod.Horizontal; progress.sprite = null;
            Set(hint, "panel", panel); Set(hint, "tile", tile); Set(hint, "progress", progress);
            Set(hint, "key", key); Set(hint, "hold", hold); Set(hint, "title", title); Set(hint, "body", sentence); Set(hint, "code", code);
        }

        static void BuildLoading(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Loading", parent)); ui.loading = page.gameObject;
            Fill(Img(page, "Veil", new Color(.024f, .035f, .047f, .9f)).rectTransform).GetComponent<Image>().raycastTarget = true;
            var card = Node("Loading Placard", page);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f); card.sizeDelta = new Vector2(560, 132);
            card.gameObject.AddComponent<Image>().color = Ceramic;
            var tile = Img(card, "Tile", Caution, stripes); At(tile.rectTransform, 0, 0, 96, 132);
            At(Txt(card, "Message", "Loading sector", heading, 46, Graphite, TextAnchor.MiddleLeft).rectTransform, 130, 0, 420, 132);
        }

        static void BuildConfirmation(CampaignUI ui, Transform parent)
        {
            var page = Fill(Node("Quit Confirmation", parent)); ui.confirmation = page.gameObject;
            Fill(Img(page, "Veil", new Color(.024f, .035f, .047f, .78f)).rectTransform).GetComponent<Image>().raycastTarget = true;
            var card = Node("Quit Placard", page);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f); card.sizeDelta = new Vector2(720, 330);
            card.gameObject.AddComponent<Image>().color = Ceramic;
            At(Txt(card, "Title", "Quit the game?", heading, 60, Graphite).rectTransform, 48, 36, 620, 72);
            At(Txt(card, "Body", "Your progress and best times are saved.", body, 26, Body).rectTransform, 50, 112, 620, 40);
            ui.confirmQuit = PrimaryButton(card, "Confirm", "Quit game", 0, 330 - 168, 720, 84, out _);
            ui.cancelQuit = RowButton(card, "Cancel", "Cancel", 0, 330 - 84, 720, 84, 36, Graphite, true, 33);
        }
    }
}
