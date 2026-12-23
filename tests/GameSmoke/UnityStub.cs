// A tiny stand-in for the parts of Unity this game uses, so the game loop can run in a plain console test.
// It does no rendering. It is not Unity code; it only mirrors the public names the game calls.
#pragma warning disable CS0649, CS0067, CS0414, CS0660, CS0661
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float magnitude => Mathf.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this * (1f / m) : zero; } }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator /(Vector3 a, float k) => a * (1f / k);
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height;
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
    }

    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) : this(r, g, b, 1f) { }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color Lerp(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
    }

    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        private static Quaternion Axis(Vector3 a, float deg) { float h = deg * Mathf.Deg2Rad / 2, s = Mathf.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => Axis(Vector3.up, y) * Axis(new Vector3(1, 0, 0), x) * Axis(Vector3.forward, z);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            Vector3 u = new Vector3(q.x, q.y, q.z), t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            Vector3 r = Vector3.Cross(up, f).normalized, u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z, t = m00 + m11 + m22;
            if (t > 0) { float s = Mathf.Sqrt(t + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, s / 4); }
            if (m00 > m11 && m00 > m22) { float s = Mathf.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(s / 4, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = Mathf.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, s / 4, (m12 + m21) / s, (m02 - m20) / s); }
            else { float s = Mathf.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, s / 4, (m10 - m01) / s); }
        }
    }

    public static class Mathf
    {
        public const float Deg2Rad = (float)Math.PI / 180f, PI = (float)Math.PI;
        public static float Sin(float v) => (float)Math.Sin(v); public static float Cos(float v) => (float)Math.Cos(v);
        public static float Sqrt(float v) => (float)Math.Sqrt(v); public static float Exp(float v) => (float)Math.Exp(v);
        public static float Abs(float v) => Math.Abs(v); public static float Round(float v) => (float)Math.Round(v);
        public static int RoundToInt(float v) => (int)Math.Round(v); public static int FloorToInt(float v) => (int)Math.Floor(v); public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static float Min(float a, float b) => Math.Min(a, b); public static float Max(float a, float b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float Repeat(float t, float len) => Clamp(t - (float)Math.Floor(t / len) * len, 0f, len);
    }

    public class Object
    {
        public string name = "";
        internal bool Dead;
        public static readonly List<Object> All = new List<Object>();
        public Object() { All.Add(this); }
        public static bool operator ==(Object a, Object b)
        {
            bool na = a is null || a.Dead, nb = b is null || b.Dead;
            return na || nb ? na == nb : ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static void Destroy(Object o)
        {
            if (o == null) return;
            o.Dead = true;
            All.Remove(o);
            if (!(o is GameObject g)) return;
            g.transform.SetParent(null, false);
            foreach (Component c in g.Parts) { c.Dead = true; All.Remove(c); }
            foreach (Transform t in g.transform.Children.ToArray()) Destroy(t.gameObject);
        }
        public static T FindAnyObjectByType<T>() where T : Object => All.OfType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => All.OfType<T>().ToArray();
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }

    public class Behaviour : Component { public bool enabled = true; }

    public class MonoBehaviour : Behaviour
    {
        internal void Send(string m, params object[] a)
        {
            MethodInfo f = GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.Invoke(this, a);
        }
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        public Transform transform { get; private set; }
        public string tag;
        public bool activeSelf { get; private set; } = true;
        public GameObject(string name) { this.name = name; transform = Attach(new Transform()); }
        private T Attach<T>(T c) where T : Component { c.gameObject = this; Parts.Add(c); return c; }
        public T GetComponent<T>() where T : Component => Parts.OfType<T>().FirstOrDefault();
        public T AddComponent<T>() where T : Component, new()
        {
            T c = new T();
            if (c is RectTransform r)
            {
                // Replaces the plain Transform, as Unity does.
                r.Children.AddRange(transform.Children);
                foreach (Transform t in r.Children) t.parentInternal = r;
                Transform old = transform;
                Transform p = old.parentInternal;
                Parts.Remove(old);
                Object.All.Remove(old);
                old.SetParent(null, false);
                Attach(c);
                transform = r;
                if (p != null) r.SetParent(p, false);
                return c;
            }
            if ((c is UI.Graphic || c is Canvas) && !(transform is RectTransform)) AddComponent<RectTransform>();
            Attach(c);
            if (c is MonoBehaviour m) m.Send("Awake");
            return c;
        }
        public void SetActive(bool on)
        {
            if (activeSelf == on) return;
            activeSelf = on;
            if (!on) foreach (MonoBehaviour m in Tree(this)) m.Send("OnDisable");
        }
        private static IEnumerable<MonoBehaviour> Tree(GameObject g) => g.Parts.OfType<MonoBehaviour>().Concat(g.transform.Children.SelectMany(t => Tree(t.gameObject))).ToList();
        public bool activeInHierarchy { get { for (Transform t = transform; t != null; t = t.parentInternal) if (!t.gameObject.activeSelf) return false; return true; } }
    }

    public class Transform : Component
    {
        internal Transform parentInternal;
        internal readonly List<Transform> Children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localEulerAngles { set { localRotation = Quaternion.Euler(value.x, value.y, value.z); Euler = value; } }
        internal Vector3 Euler;
        public Transform parent => parentInternal;
        public void SetParent(Transform p, bool worldStays) { parentInternal?.Children.Remove(this); parentInternal = p; if (!(p is null)) p.Children.Add(this); }
        public Quaternion rotation { get => parentInternal is null ? localRotation : parentInternal.rotation * localRotation; set => localRotation = parentInternal is null ? value : Quaternion.Inverse(parentInternal.rotation) * value; }
        public Vector3 position { get => parentInternal is null ? localPosition : parentInternal.TransformPoint(localPosition); set => localPosition = parentInternal is null ? value : Quaternion.Inverse(parentInternal.rotation) * (value - parentInternal.position); }
        public Vector3 TransformPoint(Vector3 p) => position + rotation * p;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 up => rotation * Vector3.up;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { rotation = r; position = p; }
    }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(0.5f, 0.5f), anchorMax = new Vector2(0.5f, 0.5f), pivot = new Vector2(0.5f, 0.5f), anchoredPosition, sizeDelta = new Vector2(100, 100);
        // Setting offsets on a stretched element: size becomes offsetMax - offsetMin.
        public Vector2 offsetMin { get => anchoredPosition; set { sizeDelta = Vector2.zero; anchoredPosition = value; } }
        public Vector2 offsetMax { get => anchoredPosition; set { sizeDelta = Vector2.zero; anchoredPosition = value; } }
    }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector2 local) { local = p; return true; }
    }

    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public sealed class Camera : Behaviour { public float nearClipPlane, farClipPlane, fieldOfView = 60; public CameraClearFlags clearFlags; public bool allowHDR, useOcclusionCulling; }
    public sealed class AudioListener : Behaviour { }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public sealed class Light : Behaviour { public LightType type; public LightShadows shadows; public float shadowBias, shadowNormalBias, shadowStrength, intensity; public Color color; }

    public sealed class Mesh : Object
    {
        public Rendering.IndexFormat indexFormat; public Bounds bounds; internal int Verts, Tris;
        public void SetVertices(Vector3[] v) { Verts = v.Length; foreach (Vector3 p in v) if (float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z)) throw new Exception("bad vertex in " + name); }
        public void SetNormals(Vector3[] v) { Same(v.Length); foreach (Vector3 p in v) if (float.IsNaN(p.x + p.y + p.z)) throw new Exception("bad normal in " + name); }
        public void SetColors(Color32[] v) { Same(v.Length); }
        public void SetUVs(int c, Vector2[] v) { Same(v.Length); }
        public void SetTriangles(int[] t, int sub, bool calculateBounds = true)
        {
            foreach (int i in t) if (i < 0 || i >= Verts) throw new Exception("bad index in " + name);
            if (indexFormat == Rendering.IndexFormat.UInt16 && Verts > 65535) throw new Exception("too many vertices in " + name);
            Tris = t.Length / 3;
        }
        public void UploadMeshData(bool noLongerReadable) { }
        private void Same(int n) { if (n != Verts) throw new Exception("array length mismatch in " + name); }
    }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public Material sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows; public void SetPropertyBlock(MaterialPropertyBlock b) { } }
    public sealed class MeshRenderer : Renderer { }
    public sealed class MaterialPropertyBlock { public void SetFloat(int id, float v) { } }
    public sealed class Shader : Object
    {
        private static readonly Dictionary<string, int> Ids = new Dictionary<string, int>();
        public static readonly Dictionary<int, Vector4> Globals = new Dictionary<int, Vector4>();
        public static int PropertyToID(string n) { if (!Ids.TryGetValue(n, out int i)) Ids[n] = i = Ids.Count + 1; return i; }
        public static void SetGlobalVector(int id, Vector4 v) { if (float.IsNaN(v.x + v.y + v.z + v.w)) throw new Exception("NaN global " + Ids.First(p => p.Value == id).Key); Globals[id] = v; }
    }
    public sealed class Material : Object { public Material(Shader s) { if (s == null) throw new ArgumentNullException("shader"); } public void SetTexture(string n, Texture t) { } public void SetFloat(string n, float v) { } }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; public int anisoLevel; }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureFormat { RGBA32 = 4 }
    public sealed class Texture2D : Texture
    {
        private readonly int _w, _h;
        public Texture2D(int w, int h, TextureFormat f, bool mip) { _w = w; _h = h; }
        public Texture2D(int w, int h, TextureFormat f, bool mip, bool linear) : this(w, h, f, mip) { }
        public void SetPixelData<T>(T[] d, int mip, int start = 0) { if (d.Length != _w * _h * 4) throw new Exception("texture size"); }
        public void SetPixels32(Color32[] d) { if (d.Length != _w * _h) throw new Exception("texture size"); }
        public void Apply(bool mips, bool noLongerReadable) { }
    }
    public enum SpriteMeshType { FullRect, Tight }
    public sealed class Sprite : Object { public static Sprite Create(Texture2D t, Rect r, Vector2 p, float ppu, uint extrude, SpriteMeshType m, Vector4 border) => new Sprite(); }
    public sealed class Font : Object { }
    public enum FontStyle { Normal, Bold }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object, new()
        {
            string f = System.IO.Path.Combine(Smoke.ProjectRoot, "Assets/RailGame/Resources", path + ".shader");
            if (!System.IO.File.Exists(f)) throw new Exception("Resource not found: " + f);
            return new T { name = path };
        }
        public static T GetBuiltinResource<T>(string path) where T : Object, new() => path == "LegacyRuntime.ttf" ? new T() : throw new Exception("unknown builtin " + path);
    }

    public static class RenderSettings { public static Light sun; public static Material skybox; public static bool fog; public static Rendering.AmbientMode ambientMode; public static Color ambientLight; }
    public enum ShadowQuality { Disable, HardOnly, All }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    public static class QualitySettings { public static int vSyncCount, shadowCascades, antiAliasing; public static ShadowQuality shadows; public static float shadowDistance; public static ShadowResolution shadowResolution; public static AnisotropicFiltering anisotropicFiltering; }
    public static class Application { public static int targetFrameRate; public static bool isMobilePlatform => true; }
    public static class SleepTimeout { public const int NeverSleep = -1; }
    public static class Screen { public static int width = 2560, height = 1600, sleepTimeout; public static Rect safeArea => new Rect(0, 0, width, height); public static void SetResolution(int w, int h, bool full) { width = w; height = h; } }
    public static class Time { public static float time, deltaTime = 1f / 60f; public static float unscaledTime => time; }
    public static class Random { private static readonly System.Random R = new System.Random(5); public static float Range(float a, float b) => a + (float)R.NextDouble() * (b - a); }
    public static class PlayerPrefs { private static readonly Dictionary<string, int> D = new Dictionary<string, int>(); public static int GetInt(string k, int d) => D.TryGetValue(k, out int v) ? v : d; public static void SetInt(string k, int v) => D[k] = v; public static void Save() { } }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogError(object o) => throw new Exception("LogError: " + o); public static void LogException(Exception e) => throw e; }
    public enum KeyCode { Escape, W, S, A, D, C, L, H }
    public static class Input { public static bool GetKeyDown(KeyCode k) => false; public static bool GetKey(KeyCode k) => false; }

    public sealed class AudioClip : Object
    {
        private int _n;
        public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip { name = name, _n = samples };
        public bool SetData(float[] d, int offset) { if (d.Length != _n) throw new Exception("clip length"); foreach (float v in d) if (float.IsNaN(v) || Math.Abs(v) > 1.0001f) throw new Exception("bad sample in " + name); return true; }
    }
    public sealed class AudioSource : Behaviour { public bool playOnAwake, loop; public float spatialBlend, volume, pitch = 1; public AudioClip clip; public bool isPlaying { get; private set; } public void Play() { isPlaying = true; } public void PlayOneShot(AudioClip c, float v) { if (c == null) throw new Exception("null clip"); } }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RenderMode { ScreenSpaceOverlay }
    public sealed class Canvas : Behaviour { public RenderMode renderMode; }
}

namespace UnityEngine.Scripting { [AttributeUsage(AttributeTargets.Assembly)] public sealed class AlwaysLinkAssemblyAttribute : Attribute { } }

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum ShadowCastingMode { Off, On }
    public enum AmbientMode { Skybox, Trilight, Flat = 3 }
}

namespace UnityEngine.EventSystems
{
    public class PointerEventData { public Vector2 position, delta; public Camera pressEventCamera; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); }
    public interface IDragHandler { void OnDrag(PointerEventData e); }
    public sealed class EventSystem : Behaviour { }
    public sealed class StandaloneInputModule : Behaviour { }
}

namespace UnityEngine.UI
{
    public class Graphic : Behaviour { public Color color = Color.white; public bool raycastTarget = true; public RectTransform rectTransform => (RectTransform)transform; }
    public sealed class Image : Graphic { public enum Type { Simple, Sliced } public Sprite sprite; public Type type; }
    public sealed class Text : Graphic { public Font font; public string text = ""; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; }
    public sealed class CanvasScaler : Behaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink } public ScaleMode uiScaleMode; public ScreenMatchMode screenMatchMode; public Vector2 referenceResolution; }
    public sealed class GraphicRaycaster : Behaviour { }
}
