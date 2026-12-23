using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using RailGame;
using RailGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Runs the real game code against UnityStub: presses the buttons, drives the whole line on Auto,
/// and fails on any exception, NaN or malformed mesh. Pass a folder to also dump the screens as SVG.
/// </summary>
public static class Smoke
{
    public static string ProjectRoot = ".";
    private static GameRoot _game;
    private static string _dump;

    private static T Field<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(o);
    private static string State => Field<object>(_game, "_state").ToString();
    private static GameSession Session => Field<GameSession>(_game, "_session");

    private static void Frames(int n, float dt = 1f / 60f, bool settle = false)
    {
        Time.deltaTime = dt;
        for (int i = 0; i < n; i++)
        {
            Time.time += dt;
            foreach (MonoBehaviour m in UnityEngine.Object.All.OfType<MonoBehaviour>().ToArray()) if (m.gameObject.activeInHierarchy) m.Send("Update");
            if (settle) Thread.Sleep(2);
        }
    }

    private static void Press(string text)
    {
        Tap b = UnityEngine.Object.All.OfType<Tap>().FirstOrDefault(t => t.gameObject.activeInHierarchy && t.Label.text.StartsWith(text));
        if (b is null) throw new Exception("No visible button: " + text);
        var e = new PointerEventData();
        b.OnPointerDown(e);
        b.OnPointerUp(e);
        b.OnPointerClick(e);
    }

    private static void Expect(bool ok, string what) { if (!ok) throw new Exception("Expected: " + what + " (state " + State + ")"); }

    public static int Main(string[] args)
    {
        ProjectRoot = args.Length > 0 ? args[0] : "../..";
        _dump = args.Length > 1 ? args[1] : null;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try { Run(); }
        catch (Exception e)
        {
            while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            Console.WriteLine("FAIL " + e);
            return 1;
        }
        Console.WriteLine("Game loop OK");
        return 0;
    }

    private static void Run()
    {
        typeof(GameRoot).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        _game = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
        Expect(State == "Loading", "starts loading");
        for (int i = 0; i < 400 && State == "Loading"; i++) Frames(1, 1f / 60f, true);
        Expect(State == "Menu", "reaches the menu");
        Frames(30);
        Svg("menu");

        foreach (string row in new[] { ">", ">" }) Press(row);
        for (int i = 0; i < 6; i++)
        {
            foreach (Tap t in UnityEngine.Object.All.OfType<Tap>().Where(t => t.gameObject.activeInHierarchy && t.Label.text == ">").ToArray()) { t.OnTap(); Frames(2); }
        }
        // Back to a known set-up
        GameOptions o = Field<GameOptions>(_game, "_options");
        o.Loco = LocoKind.Electric; o.Coach = CoachKind.Lhb; o.Coaches = 10; o.Rain = true; o.Time = TimeOfDay.Night;
        Press("START JOURNEY");
        Expect(State == "Playing", "starts driving");
        Frames(60);

        // Drive by hand: release the brake, pull the power lever, sound the horn, look around
        Frames(420);
        Expect(Session.Phase == Phase.Driving, "doors close");
        Hud hud = Field<Hud>(_game, "_hud");
        hud.Brake.OnMove(0f);
        hud.Power.OnMove(1f);
        Frames(1000);
        Expect(Session.Train.Kmh > 10, "train moves under manual control, " + Session.Train.Kmh);
        Svg("hud");
        foreach (string v in new[] { "VIEW", "VIEW", "VIEW", "VIEW" }) { Press(v); Frames(90); }
        UnityEngine.Object.FindAnyObjectByType<LookArea>().OnDrag(new PointerEventData { delta = new Vector2(120, -40) });
        Press("LIGHTS"); Press("LIGHTS");
        Press("II");
        Expect(State == "Paused", "pauses");
        Svg("pause");
        float at = Session.Train.Front;
        Frames(60);
        Expect(Session.Train.Front == at, "nothing moves while paused");
        Press("RESUME");
        Press("EMERGENCY");
        Frames(60 * 40);
        Expect(Session.Train.Stopped, "emergency brake stops the train");
        Press("FORWARD");
        Frames(2);
        Expect(Session.Train.Reverser == -1, "reverser changes when stopped");
        Press("REVERSE");

        // Then hand over to Auto for the rest of the line, changing the view as we go
        Press("AUTO");
        int frames = 0, maxChunks = 0, meshes0 = UnityEngine.Object.All.OfType<Mesh>().Count(), oncoming = 0;
        while (State == "Playing" && frames < 60 * 60 * 30)
        {
            Frames(1, 1f / 30f);
            if (++frames % 300 == 0) { Press("VIEW"); Thread.Sleep(3); }
            if (frames % 60 == 0) Thread.Sleep(1);     // let the background builder keep up with this sped-up clock
            maxChunks = Math.Max(maxChunks, UnityEngine.Object.All.OfType<GameObject>().Count(g => g.name.StartsWith("Chunk")));
            if (Field<object>(_game, "_oncoming") != null) oncoming++;
            Vector3 cam = Field<CameraRig>(_game, "_camera").Camera.transform.position;
            if (float.IsNaN(cam.x + cam.y + cam.z)) throw new Exception("camera is NaN");
        }
        Expect(State == "Done", "finishes at Pune");
        Svg("done");
        Console.WriteLine("Finished: score {0}, stops {1}, penalties {2}, {3:0.0} min; most chunks {4}, meshes {5} -> {6}, oncoming seen {7}",
            Session.Score, Session.StopsMade, Session.Penalties, Session.Clock / 60, maxChunks, meshes0, UnityEngine.Object.All.OfType<Mesh>().Count(), oncoming > 0);
        Expect(Session.StopsMade == 3, "all stops made");
        Expect(oncoming > 0, "an oncoming train appears");
        Expect(maxChunks <= 12, "old scenery is unloaded");
        Press("DRIVE AGAIN");
        Expect(State == "Playing" && Session.Clock == 0, "restarts");
        Frames(30);
        Press("II");
        Press("MAIN MENU");
        Expect(State == "Menu", "returns to the menu");
    }

    // ---- interface snapshot -------------------------------------------------

    private static void Svg(string name)
    {
        if (_dump == null) return;
        Directory.CreateDirectory(_dump);
        // Expand mode on a 16:10 tablet
        float w = 1600, h = 1000;
        var sb = new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{w}' height='{h}' font-family='Arial'><rect width='100%' height='100%' fill='#5d7f9a'/>");
        GameObject canvas = UnityEngine.Object.All.OfType<Canvas>().First().gameObject;
        foreach (Transform t in Children(canvas.transform)) Draw(sb, t, 0, 0, w, h);
        File.WriteAllText(Path.Combine(_dump, name + ".svg"), sb.Append("</svg>").ToString());
    }

    private static List<Transform> Children(Transform t) => Field2(t);
    private static List<Transform> Field2(Transform t) => (List<Transform>)typeof(Transform).GetField("Children", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(t);

    private static void Draw(StringBuilder sb, Transform t, float px, float py, float pw, float ph)
    {
        if (!t.gameObject.activeSelf || !(t is RectTransform r)) return;
        // Coordinates with Y up, relative to the parent's lower left
        float ax = px + pw * r.anchorMin.x, ay = py + ph * r.anchorMin.y, w = pw * (r.anchorMax.x - r.anchorMin.x) + r.sizeDelta.x, h = ph * (r.anchorMax.y - r.anchorMin.y) + r.sizeDelta.y;
        bool stretch = r.anchorMin.x != r.anchorMax.x;
        float x = stretch ? ax : ax + r.anchoredPosition.x - w * r.pivot.x, y = stretch ? ay : ay + r.anchoredPosition.y - h * r.pivot.y;
        const float H = 1000;
        var euler = (Vector3)typeof(Transform).GetField("Euler", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(t);
        string rot = euler.z != 0 ? $" transform='rotate({-euler.z} {x + w * r.pivot.x} {H - y - h * r.pivot.y})'" : "";
        sb.Append($"<g{rot}>");
        Image i = t.GetComponent<Image>();
        if (i != null && i.color.a > 0)
        {
            string c = $"fill='rgb({(int)(i.color.r * 255)},{(int)(i.color.g * 255)},{(int)(i.color.b * 255)})' fill-opacity='{i.color.a}'";
            float top = H - y - h;
            if (ReferenceEquals(i.sprite, UiKit.Circle)) sb.Append($"<circle cx='{x + w / 2}' cy='{top + h / 2}' r='{w / 2}' {c}/>");
            else if (ReferenceEquals(i.sprite, UiKit.Ring)) sb.Append($"<circle cx='{x + w / 2}' cy='{top + h / 2}' r='{w * 0.469f}' stroke-width='{w * 0.0625f}' {c.Replace("fill-", "stroke-").Replace("fill=", "stroke=")} fill='none'/>");
            else if (ReferenceEquals(i.sprite, UiKit.Needle)) sb.Append($"<polygon points='{x},{top + h} {x + w},{top + h} {x + w * .58f},{top} {x + w * .42f},{top}' {c}/>");
            else sb.Append($"<rect x='{x}' y='{top}' width='{w}' height='{h}' rx='{(i.sprite is null ? 0 : Math.Min(14, Math.Min(w, h) / 2))}' {c}/>");
        }
        Text s = t.GetComponent<Text>();
        if (s != null && s.text.Length > 0)
        {
            string a = s.alignment.ToString();
            float tx = a.EndsWith("Left") ? x : a.EndsWith("Right") ? x + w : x + w / 2;
            string[] lines = s.text.Split('\n');
            for (int k = 0; k < lines.Length; k++)
                sb.Append($"<text x='{tx}' y='{H - y - h / 2 + s.fontSize * 0.35f + (k - (lines.Length - 1) / 2f) * s.fontSize * 1.15f}' font-size='{s.fontSize}' font-weight='{(s.fontStyle == FontStyle.Bold ? "bold" : "normal")}' text-anchor='{(a.EndsWith("Left") ? "start" : a.EndsWith("Right") ? "end" : "middle")}' fill='rgb({(int)(s.color.r * 255)},{(int)(s.color.g * 255)},{(int)(s.color.b * 255)})'>{System.Security.SecurityElement.Escape(lines[k])}</text>");
        }
        foreach (Transform c in Children(t)) Draw(sb, c, x, y, w, h);
        sb.Append("</g>");
    }
}
