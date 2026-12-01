using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    // Station-placard interface: menus, sector route board, settings, results and the in-run HUD
    // look like the station's own printed placards. Rebuilds CampaignInterface.prefab in place
    // (same asset GUID, same CampaignUI fields) and restyles the health HUD and the watch menu.
    public static partial class PlacardInterface
    {
        const string InterfacePath = "Assets/Prefabs/Campaign/CampaignInterface.prefab";
        const string SpriteFolder = "Assets/Graphics/Interface/Placard/";
        public static readonly Color Ceramic = Hex(0xD8DDDF), Ceramic2 = Hex(0xC9CFD2), Hover = Hex(0xCDD3D6), Graphite = Hex(0x161C21),
            Ink2 = Hex(0x4C575E), Body = Hex(0x2A3238), Caution = Hex(0xF2C230), Signal = Hex(0xC8392B), WallRun = Hex(0x2D8FA8),
            Go = Hex(0x3FA86B), Rule = Hex(0xAEB6BA), Light = Hex(0xEEF2F4), MutedDark = Hex(0x8D9AA2), Rivet = Hex(0x9AA4A9), Gate = Hex(0xE89A3C);
        static Font heading, display, body, tabular;
        static Sprite stripes, keycap, dot, ring;

        static Color Hex(int rgb, float a = 1) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        [MenuItem("Space Runner/Interface/Build Station Placard Interface")]
        public static void BuildAll()
        {
            PrepareAssets();
            BuildInterface();
            RestyleHealthHud();
            RestyleWatchMenu();
            AssetDatabase.SaveAssets();
            Debug.Log("PLACARD_INTERFACE_BUILT");
        }

        // ---------------- Shared assets ----------------
        static void PrepareAssets()
        {
            heading = StationTypography.HeadingFont; display = StationTypography.DisplayFont;
            body = StationTypography.BodyFont; tabular = StationTypography.TimerFont;
            Directory.CreateDirectory(SpriteFolder);
            stripes = MakeSprite("Caution Stripes", 64, 64, (x, y) =>
            {
                float d = Mathf.Repeat(x + y, 32f);
                return d < 16 ? Color.white : new Color(.86f, .86f, .86f, 1);
            }, Vector4.zero, TextureWrapMode.Repeat);
            keycap = MakeSprite("Keycap", 48, 48, (x, y) =>
            {
                // Rounded outline with a heavier bottom edge, so it reads as a physical key.
                float qx = Mathf.Abs(x + .5f - 24) - 16, qy = Mathf.Abs(y + .5f - 24) - 16;
                float dist = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - 8;
                float alpha = Mathf.Clamp01(.5f - dist);
                bool border = dist > -3 || y < 7;
                return new Color(1, 1, 1, alpha * (border ? 1 : .08f));
            }, new Vector4(12, 12, 12, 12), TextureWrapMode.Clamp);
            dot = MakeSprite("Dot", 64, 64, (x, y) => Circle(x, y, 31, 32), Vector4.zero, TextureWrapMode.Clamp);
            ring = MakeSprite("Ring", 64, 64, (x, y) => { var o = Circle(x, y, 31, 32); var i = Circle(x, y, 22, 32); return new Color(1, 1, 1, Mathf.Clamp01(o.a - i.a)); }, Vector4.zero, TextureWrapMode.Clamp);
        }
        static Color Circle(int x, int y, float r, float c)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(c, c));
            return new Color(1, 1, 1, Mathf.Clamp01(r - d + .5f));
        }
        static Sprite MakeSprite(string name, int w, int h, System.Func<int, int, Color> pixel, Vector4 border, TextureWrapMode wrap)
        {
            string path = SpriteFolder + name + ".png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.wrapMode = wrap;
            importer.spriteBorder = border; importer.filterMode = FilterMode.Bilinear;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------- Layout helpers (1920 x 1080 reference, top-left origin, y down) ----------------
        static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            go.layer = 5; return (RectTransform)go.transform;
        }
        static RectTransform At(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h); return rt;
        }
        static RectTransform Fill(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(.5f, .5f); return rt; }
        static Image Img(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = color; image.sprite = sprite; image.raycastTarget = false;
            if (sprite == stripes && sprite != null) { image.type = Image.Type.Tiled; image.pixelsPerUnitMultiplier = 1.2f; }
            if (sprite == keycap && sprite != null) image.type = Image.Type.Sliced;
            return image;
        }
        static Text Txt(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Node(name, parent).gameObject.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = false;
            return t;
        }
        static void Placard(Transform parent, RectTransform rt, bool rivets = true)
        {
            var shadow = Img(parent, rt.name + " Shadow", new Color(0, 0, 0, .35f));
            At(shadow.rectTransform, rt.anchoredPosition.x + 9, -rt.anchoredPosition.y + 13, rt.sizeDelta.x - 18, rt.sizeDelta.y);
            shadow.transform.SetSiblingIndex(rt.GetSiblingIndex());
            var image = rt.gameObject.AddComponent<Image>(); image.color = Ceramic; image.raycastTarget = true;
            if (!rivets) return;
            foreach (var (x, y) in new[] { (12f, 12f), (rt.sizeDelta.x - 22, 12f), (12f, rt.sizeDelta.y - 22), (rt.sizeDelta.x - 22, rt.sizeDelta.y - 22) })
                At(Img(rt, "Rivet", Rivet, dot).rectTransform, x, y, 10, 10);
        }
        static Button PrimaryButton(Transform parent, string name, string label, float x, float y, float w, float h, out Text text)
        {
            var rt = At(Node(name, parent), x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>(); image.color = Color.white;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Caution; colors.highlightedColor = Hex(0xFFD24F); colors.selectedColor = Hex(0xFFD24F);
            colors.pressedColor = Hex(0xD8A81C); colors.disabledColor = Hex(0xA9B0B4); colors.colorMultiplier = 1; colors.fadeDuration = .08f;
            button.colors = colors;
            text = Txt(rt, "Label", label, heading, 36, Graphite, TextAnchor.MiddleLeft);
            Fill(text.rectTransform); text.rectTransform.offsetMin = new Vector2(33, 0);
            return button;
        }
        // Plain placard row: no fill at rest, a darker ceramic on hover, a caution edge on hover/selection.
        static Button RowButton(Transform parent, string name, string label, float x, float y, float w, float h, int size, Color ink, bool rule = true, float indent = 60)
        {
            var rt = At(Node(name, parent), x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>(); image.color = Hover;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(1, 1, 1, 0); colors.highlightedColor = Color.white; colors.selectedColor = Color.white;
            colors.pressedColor = Hex(0xBFC6CA); colors.disabledColor = new Color(1, 1, 1, 0); colors.fadeDuration = .06f;
            button.colors = colors;
            if (rule) At(Img(rt, "Rule", Rule).rectTransform, 0, 0, w, 1.5f);
            var edge = Img(rt, "Hover Edge", Caution); At(edge.rectTransform, 0, 0, 9, h); edge.enabled = false;
            var hover = rt.gameObject.AddComponent<PlacardRowEdge>(); Set(hover, "edge", edge);
            var text = Txt(rt, "Label", label, heading, size, ink, TextAnchor.MiddleLeft);
            Fill(text.rectTransform); text.rectTransform.offsetMin = new Vector2(indent, 0);
            return button;
        }
        static RectTransform Keycap(Transform parent, string label, float x, float y, Color color, int size = 22)
        {
            float w = Mathf.Max(42, label.Length * size * .55f + 22);
            var cap = Img(parent, "Key " + label, color, keycap); At(cap.rectTransform, x, y, w, 42);
            var t = Txt(cap.transform, "Label", label, heading, size, color, TextAnchor.MiddleCenter); Fill(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(0, 4);
            return cap.rectTransform;
        }
        static void Set(Object target, string field, Object value)
        {
            var s = new SerializedObject(target); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo();
        }
        static void SetBool(Object target, string field, bool value)
        {
            var s = new SerializedObject(target); s.FindProperty(field).boolValue = value; s.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
