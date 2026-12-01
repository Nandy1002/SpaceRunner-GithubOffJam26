using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Combat
{
    // Screen-space threat ring around the crosshair. Markers point (in the camera's own frame,
    // so it works under any gravity) at turrets that are charging or locked and pursuers that
    // are winding up, including ones behind the player. Damage adds a directional marker and
    // a red edge flash. Built at runtime by CombatSystem; no scene setup needed.
    public sealed class ThreatIndicatorHud : MonoBehaviour
    {
        private const float Radius = 210f;
        private const float HitMarkerSeconds = 1.1f;
        private static readonly Color Tracking = new(1f, 0.55f, 0.2f);
        private static readonly Color Locked = new(1f, 0.12f, 0.08f);
        private GameSession session;
        private CombatTarget target;
        private Camera view;
        private Canvas canvas;
        private RectTransform ring;
        private Image flash;
        private AudioSource hitSound;
        private Sprite wedge;
        private readonly List<Image> markers = new();
        private readonly List<(Image image, Vector3 source, float age)> hits = new();
        private float flashAlpha;

        public int VisibleMarkers { get; private set; }

        public void Initialize(GameSession gameSession, CombatTarget combatTarget, Camera playerCamera)
        {
            session = gameSession; target = combatTarget; view = playerCamera;
            target.HitFrom += OnHit;
            var go = new GameObject("Threat Indicator HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            flash = MakeImage("Damage Flash", go.transform, null);
            var flashRect = flash.rectTransform;
            flashRect.anchorMin = Vector2.zero; flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;
            flash.sprite = MakeVignette();
            flash.color = new Color(0.85f, 0.05f, 0.03f, 0);
            ring = new GameObject("Threat Ring", typeof(RectTransform)).GetComponent<RectTransform>();
            ring.SetParent(go.transform, false);
            wedge = MakeWedge();
            hitSound = gameObject.AddComponent<AudioSource>();
            hitSound.playOnAwake = false; hitSound.spatialBlend = 0;
        }

        private void OnDestroy() { if (target != null) target.HitFrom -= OnHit; }

        private void OnHit(Vector3 source)
        {
            flashAlpha = 0.55f;
            var image = MakeImage("Hit Direction", ring, wedge);
            image.rectTransform.sizeDelta = new Vector2(90, 46);
            hits.Add((image, source, 0));
            CombatAudio.Play(hitSound, CombatAudio.Hit, 0.8f);
        }

        private void LateUpdate()
        {
            if (canvas == null) return;
            bool show = session != null && session.CanControlPlayer && view != null;
            canvas.enabled = show || flashAlpha > 0;
            int used = 0;
            if (show)
            {
                foreach (var tower in TriggerTower.Active)
                {
                    float threat = tower.Threat;
                    if (threat <= 0) continue;
                    bool locked = tower.Phase == LaserPhase.Locked;
                    bool blink = locked && Mathf.Repeat(Time.unscaledTime, 0.12f) < 0.06f;
                    var color = locked ? Locked : Tracking;
                    color.a = locked ? (blink ? 1f : 0.65f) : Mathf.Lerp(0.2f, 0.75f, threat);
                    Place(Marker(used++), tower.Position, color, locked ? 1.15f : Mathf.Lerp(0.7f, 1f, threat));
                }
                foreach (var pursuer in MeleeEnemy.Active)
                {
                    float threat = pursuer.Threat;
                    if (threat <= 0) continue;
                    var color = Locked; color.a = Mathf.Lerp(0.5f, 1f, threat);
                    Place(Marker(used++), pursuer.Position, color, 1.3f);
                }
            }
            for (int i = used; i < markers.Count; i++) markers[i].enabled = false;
            VisibleMarkers = used;

            float dt = Time.unscaledDeltaTime;
            for (int i = hits.Count - 1; i >= 0; i--)
            {
                var (image, source, age) = hits[i];
                age += session != null && session.CanControlPlayer ? Time.deltaTime : 0;
                if (age >= HitMarkerSeconds) { Destroy(image.gameObject); hits.RemoveAt(i); continue; }
                hits[i] = (image, source, age);
                var color = Locked; color.a = 1 - age / HitMarkerSeconds;
                if (show) Place(image, source, color, 1.4f); else image.enabled = false;
            }
            flashAlpha = Mathf.Max(0, flashAlpha - dt * 1.6f);
            var c = flash.color; c.a = flashAlpha; flash.color = c;
        }

        private Image Marker(int index)
        {
            while (markers.Count <= index)
            {
                var image = MakeImage("Threat Marker", ring, wedge);
                image.rectTransform.sizeDelta = new Vector2(70, 34);
                markers.Add(image);
            }
            return markers[index];
        }

        private void Place(Image image, Vector3 world, Color color, float scale)
        {
            Vector3 local = view.transform.InverseTransformPoint(world);
            float angle = Mathf.Atan2(local.x, local.z);
            var rect = image.rectTransform;
            rect.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Radius;
            rect.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
            rect.localScale = Vector3.one * scale;
            image.color = color;
            image.enabled = true;
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            return image;
        }

        // Upward-pointing chevron with a soft edge.
        private static Sprite MakeWedge()
        {
            const int w = 64, h = 32;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Threat Wedge" };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs(x + 0.5f - w / 2f) / (w / 2f), v = (y + 0.5f) / h;
                    float outer = 1 - u - v, inner = 0.62f - u - v;
                    float a = Mathf.Clamp01(outer * 12) * (1 - Mathf.Clamp01(inner * 12));
                    texture.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        // Transparent centre fading to opaque edges.
        private static Sprite MakeVignette()
        {
            const int s = 64;
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Damage Vignette" };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2 - 1, dy = (y + 0.5f) / s * 2 - 1;
                    float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (d - 0.55f) / 0.45f)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
