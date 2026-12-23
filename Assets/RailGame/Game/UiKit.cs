using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RailGame
{
    /// <summary>Small helpers for building the interface in code, including its shapes.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.055f, 0.075f, 0.085f, 0.82f);
        public static readonly Color InkSoft = new Color(0.12f, 0.16f, 0.18f, 0.88f);
        public static readonly Color Cream = new Color(0.96f, 0.94f, 0.87f, 1f);
        public static readonly Color Muted = new Color(0.72f, 0.75f, 0.73f, 1f);
        public static readonly Color Amber = new Color(0.98f, 0.75f, 0.14f, 1f);
        public static readonly Color Red = new Color(0.84f, 0.20f, 0.16f, 1f);
        public static readonly Color Green = new Color(0.22f, 0.70f, 0.42f, 1f);

        private static Font _font;
        private static Sprite _round, _circle, _ring, _needle;

        public static Font Font { get { return _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")); } }
        public static Sprite Round { get { return _round != null ? _round : (_round = Shape(48, 16, (x, y) => Rounded(x, y, 48, 14))); } }
        public static Sprite Circle { get { return _circle != null ? _circle : (_circle = Shape(256, 0, (x, y) => 127f - Dist(x, y, 128))); } }
        public static Sprite Ring { get { return _ring != null ? _ring : (_ring = Shape(256, 0, (x, y) => Mathf.Min(127f - Dist(x, y, 128), Dist(x, y, 128) - 112f))); } }
        public static Sprite Needle { get { return _needle != null ? _needle : (_needle = Shape(64, 0, (x, y) => (1f - y / 64f) * 26f + 5f - Mathf.Abs(x - 32f))); } }

        private static float Dist(float x, float y, float c) { return Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)); }

        private static float Rounded(float x, float y, float size, float r)
        {
            float dx = Mathf.Max(Mathf.Abs(x - size / 2) - (size / 2 - 1 - r), 0f), dy = Mathf.Max(Mathf.Abs(y - size / 2) - (size / 2 - 1 - r), 0f);
            return r - Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Builds an antialiased white sprite from a signed distance (positive inside).</summary>
        private static Sprite Shape(int size, int border, Func<float, float, float> inside)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside(x + 0.5f, y + 0.5f) + 0.5f) * 255f));
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        /// <summary>Anchor is a point on the parent (0..1); pivot is the same point on the element.</summary>
        public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform r = go.GetComponent<RectTransform>();
            if (r == null) r = go.AddComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Sprite sprite = null)
        {
            GameObject go = new GameObject(name);
            Place(go, parent, anchor, pos, size);
            Image i = go.AddComponent<Image>();
            i.sprite = sprite != null ? sprite : Round;
            i.type = i.sprite == Round ? Image.Type.Sliced : Image.Type.Simple;
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        public static Text Label(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            GameObject go = new GameObject("Text");
            Place(go, parent, anchor, pos, size);
            Text t = go.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Tap Button(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color c, int fontSize, Action onTap, Sprite sprite = null)
        {
            Image i = Box(parent, text, anchor, pos, size, c, sprite);
            i.raycastTarget = true;
            Tap b = i.gameObject.AddComponent<Tap>();
            b.Image = i;
            b.Normal = c;
            b.OnTap = onTap;
            b.Label = Label(i.transform, text, new Vector2(0.5f, 0.5f), Vector2.zero, size, fontSize, Cream, TextAnchor.MiddleCenter, true);
            return b;
        }
    }

    /// <summary>A button that also reports being held, which the horn needs.</summary>
    public sealed class Tap : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Image Image;
        public Text Label;
        public Color Normal;
        public Action OnTap;
        public bool Held { get; private set; }

        public void SetColor(Color c)
        {
            Normal = c;
            if (!Held) Image.color = c;
        }

        public void OnPointerDown(PointerEventData e) { Held = true; Image.color = Color.Lerp(Normal, Color.white, 0.3f); }
        public void OnPointerUp(PointerEventData e) { Held = false; Image.color = Normal; }
        public void OnPointerClick(PointerEventData e) { if (OnTap != null) OnTap(); }
        private void OnDisable() { Held = false; if (Image != null) Image.color = Normal; }
    }

    /// <summary>A vertical lever. Each finger drives its own lever, so power and brake work together.</summary>
    public sealed class Lever : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Track, Knob, Fill;
        public int Steps;
        public Action<float> OnMove;
        public float Value { get; private set; }
        public bool Held { get; private set; }

        public static Lever Create(Transform parent, string title, Vector2 anchor, Vector2 pos, Vector2 size, Color accent, int steps)
        {
            Image track = UiKit.Box(parent, title, anchor, pos, size, UiKit.Ink);
            track.raycastTarget = true;
            Lever l = track.gameObject.AddComponent<Lever>();
            l.Track = track.rectTransform;
            l.Steps = steps;
            Vector2 bottom = new Vector2(0.5f, 0f);
            UiKit.Box(track.transform, "Slot", bottom, new Vector2(0f, 26f), new Vector2(18f, size.y - 52f), new Color(0f, 0f, 0f, 0.55f));
            Image fill = UiKit.Box(track.transform, "Fill", bottom, new Vector2(0f, 26f), new Vector2(18f, 20f), accent);
            l.Fill = fill.rectTransform;
            for (int i = 0; i <= 8; i++)
                UiKit.Box(track.transform, "Mark", bottom, new Vector2(size.x * 0.33f, Pos(i / 8f, size.y) - 1.5f), new Vector2(i % 4 == 0 ? 20f : 12f, 3f), new Color(1f, 1f, 1f, 0.35f));
            Image knob = UiKit.Box(track.transform, "Knob", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(size.x - 14f, 58f), UiKit.Cream);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            l.Knob = knob.rectTransform;
            UiKit.Box(knob.transform, "Grip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 50f, 10f), accent);
            l.Set(0f);
            return l;
        }

        private static float Pos(float v, float height) { return 40f + v * (height - 80f); }

        public void Set(float v)
        {
            Value = Mathf.Clamp01(v);
            float y = Pos(Value, Track.sizeDelta.y);
            Knob.anchoredPosition = new Vector2(0f, y);
            Fill.sizeDelta = new Vector2(18f, Mathf.Max(18f, y - 26f));
        }

        public void OnPointerDown(PointerEventData e) { Held = true; Move(e); }
        public void OnDrag(PointerEventData e) { Move(e); }
        public void OnPointerUp(PointerEventData e) { Held = false; }
        private void OnDisable() { Held = false; }

        private void Move(PointerEventData e)
        {
            Vector2 p;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Track, e.position, e.pressEventCamera, out p)) return;
            float h = Track.sizeDelta.y;
            float v = Mathf.Clamp01((p.y + Track.pivot.y * h - 40f) / (h - 80f));
            if (Steps > 0) v = Mathf.Round(v * Steps) / Steps;
            Set(v);
            if (OnMove != null) OnMove(Value);
        }
    }

    /// <summary>Invisible full-screen area behind the controls that turns drags into camera movement.</summary>
    public sealed class LookArea : MonoBehaviour, IDragHandler
    {
        public Action<Vector2> OnLook;
        public void OnDrag(PointerEventData e) { if (OnLook != null) OnLook(e.delta); }
    }

    /// <summary>Keeps controls clear of camera cut-outs and rounded corners.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect _last;

        private void Update()
        {
            Rect s = Screen.safeArea;
            if (s == _last || Screen.width <= 0 || Screen.height <= 0) return;
            _last = s;
            RectTransform r = (RectTransform)transform;
            r.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            r.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
