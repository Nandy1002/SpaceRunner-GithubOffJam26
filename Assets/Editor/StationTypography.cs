using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    // Offline authoring only. Fonts remain ordinary replaceable project assets.
    // This pass deliberately preserves every Transform, RectTransform and event reference.
    public static class StationTypography
    {
        public const string FontFolder = "Assets/Graphics/Fonts/";
        const string InterfacePath = "Assets/Prefabs/Campaign/CampaignInterface.prefab";
        const string ReportPath = "Logs/ArtPolish/typography-audit.txt";
        const string NoticeFolder = "Assets/StreamingAssets/ThirdPartyNotices/Fonts/";
        static readonly string[] FontFiles = { "Rajdhani-Bold.ttf", "Rajdhani-SemiBold.ttf", "Barlow-Medium.ttf", "StationBarlow-Tabular.ttf" };
        static readonly Color Amber = new Color(.94f, .64f, .27f, 1);
        static readonly Color Ink = new Color(.065f, .085f, .11f, 1);

        public static Font HeadingFont => LoadFont(FontFiles[0]);
        public static Font DisplayFont => LoadFont(FontFiles[1]);
        public static Font BodyFont => LoadFont(FontFiles[2]);
        public static Font TimerFont => LoadFont(FontFiles[3]);

        static Font LoadFont(string file)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + file);
            if (font == null) throw new InvalidOperationException("Missing station font: " + FontFolder + file);
            return font;
        }

        [MenuItem("Space Runner/Art/Apply Station Typography")]
        public static void ApplyAll()
        {
            RequireCleanScenes();
            ImportFonts();
            var sceneSetup = EditorSceneManager.GetSceneManagerSetup();
            int uiCount = 0, worldCount = 0;
            try
            {
                foreach (string path in PrefabPaths())
                {
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        // The station-placard pass owns these prefabs' type and colour.
                        if (root.GetComponent<SpaceRunner.Campaign.PlacardStyled>() != null) continue;
                        var labels = root.GetComponentsInChildren<Text>(true);
                        var meshes = root.GetComponentsInChildren<TextMesh>(true);
                        if (labels.Length == 0 && meshes.Length == 0) continue;
                        var positions = CaptureLayout(root);
                        foreach (var label in labels) ApplyLabel(label, path);
                        foreach (var mesh in meshes) ApplyWorldLabel(mesh);
                        if (path == InterfacePath) StyleCampaignActions(root);
                        AssertLayout(positions);
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        uiCount += labels.Length;
                        worldCount += meshes.Length;
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                foreach (string path in ScenePaths())
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        var positions = CaptureLayout(root);
                        foreach (var label in root.GetComponentsInChildren<Text>(true))
                        {
                            // Prefab values already migrated above; retain authored scene layout overrides.
                            ApplyLabel(label, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(label) ?? path);
                            uiCount++;
                        }
                        foreach (var mesh in root.GetComponentsInChildren<TextMesh>(true))
                        {
                            ApplyWorldLabel(mesh);
                            worldCount++;
                        }
                        AssertLayout(positions);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
            }
            finally { RestoreScenes(sceneSetup); }
            Debug.Log($"STATION_TYPOGRAPHY_APPLIED: {uiCount} UI labels, {worldCount} world labels. Layout and gameplay references retained.");
            Validate();
        }

        static void ImportFonts()
        {
            foreach (string file in FontFiles)
            {
                string path = FontFolder + file;
                Require(File.Exists(path), "Missing downloaded font: " + path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                Require(importer != null, "Cannot import font: " + path);
                if (importer.fontTextureCase != FontTextureCase.Dynamic || !importer.includeFontData)
                {
                    importer.fontTextureCase = FontTextureCase.Dynamic;
                    importer.includeFontData = true;
                    importer.SaveAndReimport();
                }
            }
            Require(File.Exists(NoticeFolder + "Rajdhani-OFL.txt"), "Missing Rajdhani distribution notice.");
            Require(File.Exists(NoticeFolder + "Barlow-OFL.txt"), "Missing Barlow distribution notice.");
        }

        static Font FontFor(Text text)
        {
            string name = text.name;
            if (name == "Run Time" || name == "Time") return TimerFont;
            if (name == "Title" || name == "Heading" || name == "Result Title" || name == "Stage Title" ||
                name == "Question" || name == "Confirm Title") return HeadingFont;
            if (text.GetComponentInParent<Button>(true) != null ||
                name == "Page Title" || name == "Status" || name == "Sector" || name == "Loading Label") return DisplayFont;
            return BodyFont;
        }

        static void ApplyLabel(Text text, string assetPath)
        {
            text.font = FontFor(text);
            text.fontStyle = FontStyle.Normal;
            // The front-end layout pass owns the redesigned Home spacing and sizes.
            // Keep subsequent global typography runs from reverting that authored layout.
            var frontEnd = text.GetComponentInParent<CampaignUI>(true);
            if (frontEnd != null && frontEnd.home != null &&
                frontEnd.home.transform.Find("Home Reading Gradient") != null &&
                text.transform.IsChildOf(frontEnd.home.transform))
            {
                EditorUtility.SetDirty(text);
                RecordOverride(text);
                return;
            }
            // Named, absolute values make repeated authoring passes idempotent.
            if (assetPath == InterfacePath)
            {
                if (text.name == "Title" && text.transform.parent.name == "Home")
                {
                    text.fontSize = 116;
                    text.lineSpacing = .91f;
                }
                else if (text.GetComponentInParent<Button>(true) != null)
                    text.fontSize = text.transform.parent.name.StartsWith("Stage ", StringComparison.Ordinal) ? 25 : 30;
                else if (text.name == "Heading") text.fontSize = 58;
                else if (text.name == "Stage Title") text.fontSize = 39;
                else if (text.name == "Result Title") text.fontSize = 70;
                else if (text.name == "Masthead") text.fontSize = 20;
                else if (text.name == "Subtitle") text.fontSize = 21;
                else if (text.name == "Footer") text.fontSize = 18;
                else if (text.name == "Time") text.fontSize = 38;
                else if (text.name == "Sector") text.fontSize = 27;
            }
            else if (assetPath.EndsWith("/WatchMenu.prefab", StringComparison.Ordinal))
            {
                if (text.name == "Run Time") text.fontSize = 86;
                else if (text.name == "Page Title") text.fontSize = 36;
                else if (text.name == "Status") text.fontSize = 28;
                else if (text.name == "Close Hint") text.fontSize = 20;
                else if (text.GetComponentInParent<Button>(true) != null) text.fontSize = 29;
            }
            EditorUtility.SetDirty(text);
            RecordOverride(text);
        }

        static Font FontFor(TextMesh text)
        {
            string content = PlainText(text.text);
            return content.Contains("\n") || content.Length > 55 ? BodyFont : DisplayFont;
        }

        static void ApplyWorldLabel(TextMesh text)
        {
            text.font = FontFor(text);
            text.fontStyle = FontStyle.Normal;
            var renderer = text.GetComponent<MeshRenderer>();
            Require(renderer != null, "World label has no renderer: " + text.name);
            renderer.sharedMaterial = text.font.material;
            EditorUtility.SetDirty(text);
            EditorUtility.SetDirty(renderer);
            RecordOverride(text);
            RecordOverride(renderer);
        }

        static void StyleCampaignActions(GameObject root)
        {
            var ui = root.GetComponent<CampaignUI>();
            Require(ui != null, "Missing CampaignUI on interface prefab.");
            if (ui.home.transform.Find("Home Reading Gradient") != null) return;
            // Keep the existing Continue callback; START RUN enters the player's current stage.
            ui.continueButton.GetComponentInChildren<Text>(true).text = "START RUN";
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                bool primary = button == ui.continueButton || button == ui.launchButton || button == ui.nextButton;
                var image = button.targetGraphic as Image;
                if (image == null) continue;
                image.color = Color.white;
                var colors = button.colors;
                colors.normalColor = primary ? Amber : new Color(.075f, .11f, .145f, .60f);
                colors.highlightedColor = primary ? new Color(1, .77f, .43f, 1) : new Color(.19f, .25f, .31f, .94f);
                colors.selectedColor = primary ? new Color(1, .73f, .36f, 1) : new Color(.16f, .22f, .28f, .94f);
                colors.pressedColor = primary ? new Color(.77f, .46f, .16f, 1) : new Color(.1f, .15f, .20f, 1);
                colors.disabledColor = new Color(.10f, .13f, .16f, .38f);
                colors.colorMultiplier = 1;
                colors.fadeDuration = .12f;
                button.colors = colors;
                foreach (var text in button.GetComponentsInChildren<Text>(true))
                    text.color = primary ? Ink : new Color(.88f, .92f, .95f, 1);
                var edge = button.transform.Find("Amber Edge");
                if (edge != null && edge.TryGetComponent<Image>(out var accent))
                    accent.color = primary ? new Color(1, .84f, .58f, 1) : new Color(.60f, .70f, .76f, .50f);
                EditorUtility.SetDirty(button);
                EditorUtility.SetDirty(image);
            }
        }

        [MenuItem("Space Runner/Art/Validate Station Typography")]
        public static void Validate()
        {
            RequireCleanScenes();
            var lines = new List<string>();
            var sceneSetup = EditorSceneManager.GetSceneManagerSetup();
            int uiCount = 0, worldCount = 0;
            try
            {
                foreach (var font in new[] { HeadingFont, DisplayFont, BodyFont, TimerFont })
                {
                    string alphabet = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray());
                    font.RequestCharactersInTexture(alphabet, 32, FontStyle.Normal);
                    foreach (char c in alphabet) Require(font.HasCharacter(c), font.name + " missing English UI character: " + c);
                    lines.Add(font.name + ": printable English ASCII coverage PASS; bundled dynamic font.");
                }
                foreach (string path in PrefabPaths())
                {
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try { ValidateRoot(root, path, lines, ref uiCount, ref worldCount); }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                foreach (string path in ScenePaths())
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var root in scene.GetRootGameObjects()) ValidateRoot(root, path, lines, ref uiCount, ref worldCount);
                }
            }
            finally { RestoreScenes(sceneSetup); }
            Require(File.Exists(NoticeFolder + "Rajdhani-OFL.txt") && File.Exists(NoticeFolder + "Barlow-OFL.txt"), "Missing bundled font license.");
            lines.Add($"PASS: {uiCount} UI labels, {worldCount} world labels; all ten campaign stages; font and material coverage complete.");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllLines(ReportPath, lines);
            Debug.Log("STATION_TYPOGRAPHY_VALIDATED: " + ReportPath);
        }

        static void ValidateRoot(GameObject root, string path, List<string> report, ref int uiCount, ref int worldCount)
        {
            // Placard-styled prefabs choose their own fonts (PlacardInterface); validate world text only.
            bool placard = root.GetComponent<SpaceRunner.Campaign.PlacardStyled>() != null;
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                if (placard) { CheckGlyphs(text.font, text.text, path + "/" + text.name); uiCount++; continue; }
            
                Require(text.font == FontFor(text), path + ": wrong UI font on " + text.name);
                Require(text.fontStyle == FontStyle.Normal, path + ": synthetic font weight on " + text.name);
                CheckGlyphs(text.font, text.text, path + "/" + text.name);
                if (text.name == "Run Time" || text.name == "Time") ValidateTimer(text, path, report);
                uiCount++;
            }
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
            {
                Require(text.font == FontFor(text), path + ": wrong world font on " + text.name);
                Require(text.fontStyle == FontStyle.Normal, path + ": synthetic world font weight on " + text.name);
                Require(text.GetComponent<MeshRenderer>().sharedMaterial == text.font.material, path + ": stale font material on " + text.name);
                CheckGlyphs(text.font, text.text, path + "/" + text.name);
                worldCount++;
            }
        }

        static void ValidateTimer(Text text, string path, List<string> report)
        {
            string[] samples = { "00:00.00", "11:11.11", "88:88.88", "888:88.88" };
            var settings = text.GetGenerationSettings(Vector2.zero);
            settings.fontSize = text.fontSize;
            settings.resizeTextForBestFit = false;
            settings.scaleFactor = 1;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float available = text.rectTransform.rect.width;
            using (var generator = new TextGenerator())
            {
                var widths = samples.Select(sample => generator.GetPreferredWidth(sample, settings)).ToArray();
                for (int i = 0; i < samples.Length; i++)
                    Require(widths[i] > 0 && widths[i] <= available, path + ": timer does not fit " + samples[i] + " (" + widths[i] + "/" + available + ")");
                report.Add(path + "/" + text.name + ": " + string.Join(", ", samples.Select((sample, i) => sample + "=" + widths[i].ToString("F1"))) + " px; available=" + available.ToString("F1") + "; fit PASS.");
                Require(Mathf.Abs(widths[0] - widths[1]) < .01f && Mathf.Abs(widths[0] - widths[2]) < .01f,
                    path + ": timer digit widths are not tabular; 00/11/88 would shift during play.");
                report.Add("  Tabular digit advances PASS: 00/11/88 occupy equal width without a runtime layout workaround.");
            }
        }

        static void CheckGlyphs(Font font, string content, string context)
        {
            foreach (char c in PlainText(content))
                if (!char.IsWhiteSpace(c)) Require(font.HasCharacter(c), context + ": missing glyph U+" + ((int)c).ToString("X4"));
        }

        static string PlainText(string content) => Regex.Replace(content ?? "", "<[^>]*>", "");

        static IEnumerable<string> PrefabPaths() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal);

        static string[] ScenePaths()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/Settings/Campaign.asset");
            Require(catalog != null && catalog.stages.Length == 10, "Expected tutorial plus nine campaign stages.");
            return catalog.stages.Select(stage => stage.sceneName == "TutorialGreybox" ? "Assets/_Scenes/TutorialGreybox.unity" :
                "Assets/_Scenes/Campaign/" + stage.sceneName + ".unity").ToArray();
        }

        static Dictionary<Transform, string> CaptureLayout(GameObject root) => root.GetComponentsInChildren<Transform>(true)
            .ToDictionary(transform => transform, LayoutSignature);

        static string LayoutSignature(Transform transform)
        {
            string value = transform.localPosition.ToString("R") + transform.localRotation.ToString("R") + transform.localScale.ToString("R");
            if (transform is RectTransform rect)
                value += rect.anchoredPosition.ToString("R") + rect.sizeDelta.ToString("R") + rect.anchorMin.ToString("R") + rect.anchorMax.ToString("R") + rect.pivot.ToString("R");
            return value;
        }

        static void AssertLayout(Dictionary<Transform, string> snapshot)
        {
            foreach (var pair in snapshot) Require(pair.Key != null && LayoutSignature(pair.Key) == pair.Value, "Typography altered authored layout: " + pair.Key);
        }

        static void RecordOverride(UnityEngine.Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        static void RequireCleanScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Require(!SceneManager.GetSceneAt(i).isDirty, "Save edited scenes before applying station typography.");
        }

        static void RestoreScenes(SceneSetup[] setup)
        {
            if (setup.Length > 0 && setup.All(scene => !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
