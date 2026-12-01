using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpaceRunner.Editor
{
    // Offline layout authoring. The result is an ordinary editable prefab and sprite.
    // Run after StationTypography.ApplyAll; this pass owns the new front-end spacing.
    public static class StationFrontEndLayout
    {
        const string PrefabPath = "Assets/Prefabs/Campaign/CampaignInterface.prefab";
        const string FadePath = "Assets/Graphics/Interface/FrontEnd/Home Reading Gradient.png";
        const string LogFolder = "Logs/FrontEndReview";
        static readonly Color White = new Color(.94f, .96f, .98f, 1);
        static readonly Color Amber = new Color(.96f, .65f, .29f, 1);
        static readonly Color Ink = new Color(.055f, .075f, .095f, 1);

        [MenuItem("Space Runner/Art/Apply Front End Layout")]
        public static void Apply()
        {
            var fade = CreateReadingGradient();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root.GetComponent<PlacardStyled>() != null) { PrefabUtility.UnloadPrefabContents(root); Debug.Log("Placard interface present; front-end layout pass skipped."); return; }
            try
            {
                var ui = root.GetComponent<CampaignUI>();
                Require(ui != null, "Campaign UI prefab is missing its controller.");
                var references = ReferenceSignature(ui);
                var callbacks = root.GetComponentsInChildren<Button>(true).ToDictionary(button => button, CallbackSignature);
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                // The logical viewport never falls below the authored size, including 4:3.
                // Content also keeps a 112-unit inset and left/top anchors on wider displays.
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

                var home = ui.home.GetComponent<RectTransform>();
                Stretch(home);
                var gradient = Image(home, "Home Reading Gradient");
                Stretch(gradient.rectTransform);
                gradient.sprite = fade;
                gradient.type = UnityEngine.UI.Image.Type.Simple;
                gradient.color = new Color(1, 1, 1, .74f);
                gradient.raycastTarget = false;
                gradient.transform.SetAsFirstSibling();

                // These legacy shared reading panels are retained for selection/settings.
                // CampaignUI enables them outside the live Home presentation only.
                var darken = ui.backdrop.transform.Find("Darken").GetComponent<Graphic>();
                var leftPanel = ui.backdrop.transform.Find("Left Reading Panel").GetComponent<Graphic>();
                var serialized = new SerializedObject(ui);
                var overlays = serialized.FindProperty("staticBackdropOverlays");
                Require(overlays != null, "CampaignUI.staticBackdropOverlays must be added before applying the layout.");
                overlays.arraySize = 2;
                overlays.GetArrayElementAtIndex(0).objectReferenceValue = darken;
                overlays.GetArrayElementAtIndex(1).objectReferenceValue = leftPanel;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // The Home page contains only the title and five useful actions.
                // Keep earlier editable decoration in the prefab, disabled, for reversibility.
                foreach (string name in new[] { "Masthead", "Subtitle", "Sector", "Sector Label", "Trial Label",
                    "Station Identity", "Footer", "Data Divider" })
                {
                    var decoration = home.Find(name);
                    if (decoration != null) decoration.gameObject.SetActive(false);
                }
                var title = ExistingText(home, "Title");
                title.gameObject.SetActive(true);
                SetText(title, "SPACE\n<color=#F5B35F>RUNNER</color>", StationTypography.HeadingFont, 128, White);
                TopLeft(title.rectTransform, 112, 174, 560, 300);
                title.alignment = TextAnchor.UpperLeft;
                title.lineSpacing = .62f;
                title.supportRichText = true;
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                title.verticalOverflow = VerticalWrapMode.Overflow;
                var accent = Image(home, "Title Accent");
                accent.gameObject.SetActive(true);
                TopLeft(accent.rectTransform, 112, 151, 48, 3);
                accent.color = Amber;

                HomeButton(ui.continueButton, 112, 526, 420, 72, "START RUN", true, 32);
                HomeButton(ui.tutorialButton, 112, 630, 420, 54, "START TRAINING", false, 28);
                HomeButton(ui.levelsButton, 112, 691, 420, 54, "SECTOR SELECT", false, 28);
                HomeButton(ui.settingsButton, 112, 752, 420, 54, "SETTINGS & CONTROLS", false, 28);
                HomeButton(ui.quitButton, 112, 845, 420, 48, "QUIT GAME", false, 24);
                ValidateHomeText(title);
                foreach (var button in new[] { ui.continueButton, ui.tutorialButton, ui.levelsButton, ui.settingsButton, ui.quitButton })
                    ValidateHomeText(button.GetComponentInChildren<Text>(true));

                // Retain the established selection/settings arrangement and control bindings.
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    if (!button.transform.IsChildOf(home))
                        RestyleAction(button, button == ui.launchButton || button == ui.nextButton);
                var settingsReading = ui.settingsPanel.transform.Find("Settings Reading Panel").GetComponent<Image>();
                settingsReading.color = new Color(.025f, .044f, .063f, .96f);
                var briefingReading = Image(ui.selection.transform, "Briefing Reading Panel");
                TopLeft(briefingReading.rectTransform, 975, 115, 800, 905);
                briefingReading.color = new Color(.022f, .037f, .055f, .98f);
                briefingReading.transform.SetAsFirstSibling();
                var briefingDivider = Image(ui.selection.transform, "Briefing Divider");
                TopLeft(briefingDivider.rectTransform, 995, 584, 760, 1);
                briefingDivider.color = new Color(.52f, .65f, .74f, .22f);

                Require(ReferenceSignature(ui) == references, "Front-end layout changed existing CampaignUI references.");
                foreach (var pair in callbacks)
                    Require(pair.Key != null && CallbackSignature(pair.Key) == pair.Value, "Front-end layout changed a button callback.");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(LogFolder);
            File.WriteAllText(LogFolder + "/layout-notes.txt",
                "1920x1080 reference; CanvasScaler Expand; Home full stretch, 112-unit safe content inset.\n" +
                "Home: original stacked white SPACE / amber RUNNER, 128px, at 112,174 / 560x300.\n" +
                "Original START RUN / START TRAINING / SECTOR SELECT / SETTINGS & CONTROLS / QUIT GAME layout.\n" +
                "Home slogans, statistics, footer and station identifier disabled; button dividers and arrows retained.\n" +
                "Selection right-column reading card 975,115 / 800x905; underlying bright station cannot compete with briefing text.\n" +
                "Home-only fade: Home/Home Reading Gradient. Static overlays: Background/Darken, Background/Left Reading Panel.\n" +
                "All original CampaignUI object references and persistent button callbacks preserved.\n" +
                "No watch, tutorial, gameplay scene or runtime script was edited by this pass.\n");
            Debug.Log("STATION_FRONT_END_LAYOUT_APPLIED");
        }

        static void HomeButton(Button button, float x, float y, float width, float height, string caption, bool primary, int pixels)
        {
            button.gameObject.SetActive(true);
            TopLeft((RectTransform)button.transform, x, y, width, height);
            var text = button.GetComponentInChildren<Text>(true);
            text.gameObject.SetActive(true);
            SetText(text, caption, StationTypography.DisplayFont, pixels, primary ? Ink : White);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(primary ? 26 : 0, 0);
            text.rectTransform.offsetMax = new Vector2(-46, 0);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var image = button.targetGraphic as Image;
            Require(image != null, "Home action needs its existing Image target: " + button.name);
            image.color = Color.white;
            image.raycastTarget = true;
            var colors = button.colors;
            colors.normalColor = primary ? Amber : Color.clear;
            colors.highlightedColor = primary ? new Color(1, .77f, .43f) : new Color(.14f, .21f, .27f, .75f);
            colors.selectedColor = primary ? new Color(1, .74f, .39f) : new Color(.12f, .19f, .25f, .74f);
            colors.pressedColor = primary ? new Color(.78f, .47f, .18f) : new Color(.19f, .27f, .33f, .86f);
            colors.disabledColor = new Color(.42f, .45f, .44f, .08f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var arrow = Text(button.transform, "Arrow");
            SetText(arrow, ">", StationTypography.DisplayFont, 28, primary ? Ink : new Color(.55f,.66f,.74f));
            TopLeft(arrow.rectTransform, width - 36, 0, 28, height);
            arrow.gameObject.SetActive(caption != "QUIT GAME");
            var divider = Image(button.transform, "Row Divider");
            TopLeft(divider.rectTransform, 0, height-1, width, 1);
            divider.color = new Color(.55f,.66f,.74f,.40f);
            divider.gameObject.SetActive(!primary && caption != "QUIT GAME");
            var edge = button.transform.Find("Amber Edge");
            if (edge != null) edge.gameObject.SetActive(false);
        }

        static void ValidateHomeText(Text text)
        {
            Require(text.preferredWidth <= text.rectTransform.rect.width + 1,
                "Minimal home label exceeds its width: " + text.text);
            Require(text.preferredHeight <= text.rectTransform.rect.height + 1,
                "Minimal home label exceeds its line height: " + text.text);
        }

        static void RestyleAction(Button button, bool primary)
        {
            var image = button.targetGraphic as Image;
            if (image == null) return;
            image.color = Color.white;
            image.raycastTarget = true;
            var colors = button.colors;
            colors.normalColor = primary ? Amber : new Color(.045f, .075f, .10f, .05f);
            colors.highlightedColor = primary ? new Color(1, .77f, .43f, 1) : new Color(.14f, .21f, .27f, .75f);
            colors.selectedColor = primary ? new Color(1, .74f, .39f, 1) : new Color(.12f, .19f, .25f, .74f);
            colors.pressedColor = primary ? new Color(.78f, .47f, .18f, 1) : new Color(.19f, .27f, .33f, .86f);
            colors.disabledColor = new Color(.05f, .07f, .09f, .32f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .13f;
            button.colors = colors;
            foreach (var label in button.GetComponentsInChildren<Text>(true)) label.color = primary ? Ink : White;
            var edge = button.transform.Find("Amber Edge");
            if (edge != null) edge.gameObject.SetActive(false);
            var divider = Image(button.transform, "Row Divider");
            divider.rectTransform.anchorMin = new Vector2(0, 0);
            divider.rectTransform.anchorMax = new Vector2(1, 0);
            divider.rectTransform.pivot = new Vector2(.5f, 0);
            divider.rectTransform.anchoredPosition = Vector2.zero;
            divider.rectTransform.sizeDelta = new Vector2(0, 1);
            divider.color = new Color(.55f, .66f, .74f, .20f);
            divider.gameObject.SetActive(!primary);
        }

        static Sprite CreateReadingGradient()
        {
            // Leave an artist's replacement untouched on subsequent runs.
            if (!File.Exists(FadePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FadePath));
                var texture = new Texture2D(512, 4, TextureFormat.RGBA32, false);
                for (int x = 0; x < texture.width; x++)
                {
                    float u = x / (float)(texture.width - 1);
                    float a = .94f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.21f, .70f, u)));
                    for (int y = 0; y < texture.height; y++) texture.SetPixel(x, y, new Color(.018f, .032f, .052f, a));
                }
                texture.Apply();
                File.WriteAllBytes(FadePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(FadePath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(FadePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var spriteSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(spriteSettings);
                spriteSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(spriteSettings);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FadePath);
            Require(sprite != null, "The home reading gradient must be imported as a Sprite.");
            return sprite;
        }

        public static GameObject CreateReviewInterface(Camera camera, string page = "home")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var ui = root.GetComponent<CampaignUI>();
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1;
            ui.home.SetActive(page == "home");
            ui.selection.SetActive(page == "selection");
            ui.settingsPanel.SetActive(page == "settings");
            ui.result.SetActive(false);
            ui.hud.SetActive(false);
            ui.confirmation.SetActive(false);
            ui.loading.SetActive(false);
            ui.backdrop.SetActive(true);
            ui.background.enabled = page != "home";
            foreach (string name in new[] { "Darken", "Left Reading Panel" })
                ui.backdrop.transform.Find(name).GetComponent<Graphic>().enabled = page != "home";
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            ui.background.sprite = catalog.menuBackground != null ? catalog.menuBackground : catalog.stages[0].preview;
            if (page == "selection")
            {
                ui.levelPreview.sprite = catalog.stages[4].preview;
                ui.stageTitle.text = catalog.stages[4].title;
                ui.stageDescription.text = catalog.stages[4].description;
                ui.stageBest.text = "PERSONAL BEST  02:16.42";
            }
            return root;
        }

        [MenuItem("Space Runner/Art/Capture Front End Layout")]
        public static void CaptureReview()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Require(!SceneManager.GetSceneAt(i).isDirty, "Save edited scenes before capturing the front end.");
            Directory.CreateDirectory(LogFolder);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
                var camera = Object.FindAnyObjectByType<Camera>();
                Require(camera != null, "The main menu scene needs its presentation camera.");
                foreach (string page in new[] { "home", "selection", "settings" })
                {
                    var root = CreateReviewInterface(camera, page);
                    try { StationLightingPolish.Capture(camera, LogFolder + "/menu-" + page + ".png", 1920, 1080, false); }
                    finally { Object.DestroyImmediate(root); }
                }
            }
            finally
            {
                if (setup.Length > 0 && setup.All(scene => !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        static Text ExistingText(Transform parent, string name) => parent.Find(name).GetComponent<Text>();
        static Text Text(Transform parent, string name) => Child(parent, name).GetComponent<Text>() ?? Child(parent, name).gameObject.AddComponent<Text>();
        static Image Image(Transform parent, string name)
        {
            var child = Child(parent, name);
            var image = child.GetComponent<Image>() ?? child.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
        static RectTransform Child(Transform parent, string name)
        {
            var child = parent.Find(name) as RectTransform;
            if (child != null) return child;
            child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            return child;
        }
        static void SetText(Text text, string value, Font font, int size, Color color)
        {
            text.text = value;
            text.font = font;
            text.fontStyle = FontStyle.Normal;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = true;
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
        }
        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * .5f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        static void TopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
        static void BottomLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
        static string ReferenceSignature(CampaignUI ui)
        {
            var serialized = new SerializedObject(ui);
            var iterator = serialized.GetIterator();
            var references = new List<string>();
            while (iterator.Next(true))
                if (!iterator.propertyPath.StartsWith("staticBackdropOverlays", StringComparison.Ordinal) && iterator.propertyType == SerializedPropertyType.ObjectReference)
                    references.Add(iterator.propertyPath + "=" + (iterator.objectReferenceValue != null ? iterator.objectReferenceValue.GetHashCode().ToString() : "null"));
            return string.Join("|", references);
        }
        static string CallbackSignature(Button button) => string.Join("|", Enumerable.Range(0, button.onClick.GetPersistentEventCount())
            .Select(i => button.onClick.GetPersistentTarget(i) + ":" + button.onClick.GetPersistentMethodName(i)));
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
