using System;
using RailGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RailGame
{
    /// <summary>Driving controls and instruments. Laid out for a 1600 x 900 landscape canvas.</summary>
    public sealed class Hud
    {
        private const float DialMax = 160f;

        public readonly GameObject Root;
        public readonly Lever Power, Brake;
        public readonly Tap Horn;
        public Action OnPause, OnCamera, OnLights, OnAuto, OnEmergency, OnReverser;

        private readonly RectTransform _needle, _limitMark;
        private readonly Text _speed, _limit, _next, _stopDistance, _eta, _score, _clock, _signal, _message, _powerText, _brakeText, _hint;
        private readonly Image[] _lamps = new Image[4];
        private readonly Image _messageBox, _limitRing, _hintBox, _progress;
        private readonly RectTransform _progressArea;
        private readonly Tap _lights, _auto, _reverser, _emergency, _camera;
        private float _messageLeft;

        private static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), TR = new Vector2(1, 1), BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0), Mid = new Vector2(0.5f, 0.5f);

        public Hud(Transform parent)
        {
            Root = new GameObject("HUD");
            RectTransform root = UiKit.Place(Root, parent, Mid, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            // Score and clock
            Image left = UiKit.Box(root, "Score", TL, new Vector2(24, -24), new Vector2(250, 92), UiKit.Ink);
            UiKit.Label(left.transform, "SCORE", TL, new Vector2(20, -12), new Vector2(100, 24), 18, UiKit.Muted, TextAnchor.MiddleLeft);
            _score = UiKit.Label(left.transform, "0", TL, new Vector2(20, -38), new Vector2(120, 42), 38, UiKit.Cream, TextAnchor.MiddleLeft, true);
            UiKit.Label(left.transform, "TIME", TL, new Vector2(140, -12), new Vector2(90, 24), 18, UiKit.Muted, TextAnchor.MiddleLeft);
            _clock = UiKit.Label(left.transform, "00:00", TL, new Vector2(140, -38), new Vector2(100, 42), 30, UiKit.Cream, TextAnchor.MiddleLeft);

            // Next stop
            Image top = UiKit.Box(root, "Next stop", TC, new Vector2(0, -24), new Vector2(560, 92), UiKit.Ink);
            UiKit.Label(top.transform, "NEXT STOP", TL, new Vector2(24, -12), new Vector2(160, 24), 18, UiKit.Muted, TextAnchor.MiddleLeft);
            _next = UiKit.Label(top.transform, "", TL, new Vector2(24, -36), new Vector2(260, 40), 34, UiKit.Amber, TextAnchor.MiddleLeft, true);
            _stopDistance = UiKit.Label(top.transform, "", TR, new Vector2(-24, -12), new Vector2(240, 38), 32, UiKit.Cream, TextAnchor.MiddleRight, true);
            _eta = UiKit.Label(top.transform, "", TR, new Vector2(-24, -50), new Vector2(240, 26), 19, UiKit.Muted, TextAnchor.MiddleRight);
            Image bar = UiKit.Box(top.transform, "Route", BL, new Vector2(12, 5), new Vector2(536, 6), new Color(1, 1, 1, 0.14f));
            _progress = UiKit.Box(bar.transform, "Done", BL, Vector2.zero, new Vector2(6, 6), UiKit.Amber);
            _progressArea = bar.rectTransform;

            // System buttons
            UiKit.Button(root, "II", TR, new Vector2(-24, -24), new Vector2(84, 84), UiKit.Ink, 32, () => OnPause());
            _camera = UiKit.Button(root, "VIEW\nCab", TR, new Vector2(-120, -24), new Vector2(110, 84), UiKit.Ink, 21, () => OnCamera());
            _lights = UiKit.Button(root, "LIGHTS\nOn", TR, new Vector2(-242, -24), new Vector2(110, 84), UiKit.Ink, 21, () => OnLights());
            _auto = UiKit.Button(root, "AUTO\nOff", TR, new Vector2(-364, -24), new Vector2(110, 84), UiKit.Ink, 21, () => OnAuto());

            // Levers
            Vector2 lever = new Vector2(128, 430);
            Power = Lever.Create(root, "Power", BL, new Vector2(36, 78), lever, UiKit.Green, TrainPhysics.MaxNotch);
            UiKit.Label(root, "POWER", BL, new Vector2(36, 512), new Vector2(128, 30), 22, UiKit.Cream, TextAnchor.MiddleCenter, true);
            _powerText = UiKit.Label(root, "0", BL, new Vector2(36, 34), new Vector2(128, 40), 30, UiKit.Cream, TextAnchor.MiddleCenter, true);
            Brake = Lever.Create(root, "Brake", BR, new Vector2(-36, 78), lever, UiKit.Red, 10);
            UiKit.Label(root, "BRAKE", BR, new Vector2(-36, 512), new Vector2(128, 30), 22, UiKit.Cream, TextAnchor.MiddleCenter, true);
            _brakeText = UiKit.Label(root, "0%", BR, new Vector2(-36, 34), new Vector2(128, 40), 30, UiKit.Cream, TextAnchor.MiddleCenter, true);

            _reverser = UiKit.Button(root, "FORWARD", BL, new Vector2(184, 78), new Vector2(140, 76), UiKit.Ink, 20, () => OnReverser());
            Horn = UiKit.Button(root, "HORN", BR, new Vector2(-186, 190), new Vector2(150, 150), new Color(0.16f, 0.36f, 0.56f, 0.92f), 26, null, UiKit.Circle);
            _emergency = UiKit.Button(root, "EMERGENCY", BR, new Vector2(-184, 78), new Vector2(154, 76), new Color(0.62f, 0.11f, 0.09f, 0.95f), 20, () => OnEmergency());

            // Speedometer
            Image dial = UiKit.Box(root, "Dial", BC, new Vector2(0, 20), new Vector2(264, 264), new Color(0.05f, 0.07f, 0.08f, 0.90f), UiKit.Circle);
            UiKit.Box(dial.transform, "Rim", Mid, Vector2.zero, new Vector2(264, 264), new Color(1, 1, 1, 0.22f), UiKit.Ring);
            for (int v = 0; v <= 160; v += 20)
            {
                float a = Angle(v) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
                UiKit.Label(dial.transform, v.ToString(), Mid, d * 90f, new Vector2(50, 26), 19, UiKit.Muted);
                RectTransform tick = UiKit.Box(dial.transform, "Tick", Mid, d * 113f, new Vector2(4, 13), UiKit.Muted).rectTransform;
                tick.localEulerAngles = new Vector3(0, 0, Angle(v));
            }
            _limitMark = UiKit.Box(dial.transform, "Limit mark", Mid, Vector2.zero, new Vector2(10, 24), UiKit.Red).rectTransform;
            Image needle = UiKit.Box(dial.transform, "Needle", Mid, Vector2.zero, new Vector2(12, 84), UiKit.Amber, UiKit.Needle);
            _needle = needle.rectTransform;
            _needle.pivot = new Vector2(0.5f, 0f);
            UiKit.Box(dial.transform, "Hub", Mid, Vector2.zero, new Vector2(30, 30), UiKit.Cream, UiKit.Circle);
            _speed = UiKit.Label(dial.transform, "0", BC, new Vector2(0, 44), new Vector2(140, 48), 44, UiKit.Cream, TextAnchor.MiddleCenter, true);
            UiKit.Label(dial.transform, "km/h", BC, new Vector2(0, 22), new Vector2(100, 24), 18, UiKit.Muted);

            // Limit board and signal either side of the dial
            Image limit = UiKit.Box(root, "Limit", BC, new Vector2(-196, 74), new Vector2(112, 112), UiKit.Cream, UiKit.Circle);
            _limitRing = UiKit.Box(limit.transform, "Ring", Mid, Vector2.zero, new Vector2(112, 112), UiKit.Red, UiKit.Ring);
            _limit = UiKit.Label(limit.transform, "40", Mid, Vector2.zero, new Vector2(100, 60), 42, new Color(0.08f, 0.09f, 0.1f), TextAnchor.MiddleCenter, true);
            UiKit.Label(root, "LIMIT", BC, new Vector2(-196, 40), new Vector2(120, 26), 18, UiKit.Cream, TextAnchor.MiddleCenter, true);

            Image signal = UiKit.Box(root, "Signal", BC, new Vector2(196, 66), new Vector2(58, 168), new Color(0.04f, 0.05f, 0.055f, 0.95f));
            for (int i = 0; i < 4; i++) _lamps[i] = UiKit.Box(signal.transform, "Lamp", TC, new Vector2(0, -10 - i * 38), new Vector2(34, 34), Color.black, UiKit.Circle);
            _signal = UiKit.Label(root, "", BC, new Vector2(196, 36), new Vector2(150, 28), 20, UiKit.Cream, TextAnchor.MiddleCenter, true);

            // Messages
            _messageBox = UiKit.Box(root, "Message", TC, new Vector2(0, -136), new Vector2(640, 62), UiKit.InkSoft);
            _message = UiKit.Label(_messageBox.transform, "", Mid, Vector2.zero, new Vector2(620, 60), 26, UiKit.Cream, TextAnchor.MiddleCenter, true);
            _messageBox.gameObject.SetActive(false);
            _hintBox = UiKit.Box(root, "Hint", BC, new Vector2(0, 304), new Vector2(620, 50), new Color(0.05f, 0.07f, 0.08f, 0.7f));
            _hint = UiKit.Label(_hintBox.transform, "", Mid, Vector2.zero, new Vector2(600, 48), 22, UiKit.Cream);
        }

        private static float Angle(float kmh) { return 128f - Mathf.Clamp01(kmh / DialMax) * 256f; }

        public void Say(string text, Color c, float seconds)
        {
            _message.text = text;
            _message.color = c;
            _messageLeft = seconds;
            _messageBox.gameObject.SetActive(true);
        }

        public static string Distance(float m)
        {
            if (m < 0f) return "0 m";
            return m >= 1000f ? (m / 1000f).ToString("0.0") + " km" : (Mathf.Round(m / 5f) * 5f).ToString("0") + " m";
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, (int)seconds);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        public void Update(GameSession g, View view, bool lights, bool auto, float dt)
        {
            TrainPhysics t = g.Train;
            float kmh = t.Kmh, limit = g.Route.SpeedLimit(t.Front);
            _needle.localEulerAngles = new Vector3(0, 0, Angle(kmh));
            _speed.text = Mathf.RoundToInt(kmh).ToString();
            bool over = kmh > limit + 2f;
            _speed.color = over ? new Color(1f, 0.42f, 0.36f) : UiKit.Cream;
            _limit.text = limit.ToString("0");
            _limitRing.color = over && Mathf.Repeat(Time.unscaledTime * 3f, 1f) > 0.5f ? UiKit.Amber : UiKit.Red;
            float la = Angle(limit) * Mathf.Deg2Rad;
            _limitMark.anchoredPosition = new Vector2(-Mathf.Sin(la), Mathf.Cos(la)) * 119f;
            _limitMark.localEulerAngles = new Vector3(0, 0, Angle(limit));

            _score.text = g.Score.ToString();
            _clock.text = Clock(g.Clock);
            Station st = g.NextStation;
            _next.text = st.Name;
            if (g.Phase == Phase.Boarding)
            {
                _stopDistance.text = "Boarding";
                _eta.text = "Doors close in " + Mathf.CeilToInt(g.BoardingLeft) + " s";
            }
            else
            {
                _stopDistance.text = Distance(g.DistanceToStop);
                float left = g.ArrivalPlan[g.StationIndex] - g.Clock;
                _eta.text = left >= 0 ? "Due in " + Clock(left) : "Late by " + Clock(-left);
            }
            float w = _progressArea.sizeDelta.x, first = g.Route.Stations[0].StopBoard, last = g.Route.Stations[g.Route.Stations.Count - 1].StopBoard;
            _progress.rectTransform.sizeDelta = new Vector2(Mathf.Clamp01((t.Front - first) / (last - first)) * w + 6f, 6f);

            int sig = g.NextSignal;
            Aspect a = sig >= 0 ? g.AspectOf(sig) : Aspect.Red;
            for (int i = 0; i < 4; i++)
            {
                bool on = a == Aspect.Red ? i == 3 : a == Aspect.Yellow ? i == 2 : a == Aspect.Green ? i == 1 : i == 0 || i == 2;
                Color c = i == 3 ? new Color(1f, 0.2f, 0.15f) : i == 1 ? new Color(0.2f, 0.95f, 0.45f) : new Color(1f, 0.75f, 0.1f);
                _lamps[i].color = on ? c : new Color(0.13f, 0.14f, 0.15f);
            }
            _signal.text = sig >= 0 ? Distance(g.Route.SignalPositions[sig] - t.Front) : "End";

            if (!Power.Held) Power.Set(t.Notch / (float)TrainPhysics.MaxNotch);
            if (!Brake.Held) Brake.Set(t.Emergency ? 1f : t.Brake);
            _powerText.text = t.Notch.ToString();
            _brakeText.text = Mathf.RoundToInt(Mathf.Clamp01(t.Emergency ? 1f : t.Brake) * 100f) + "%";
            _camera.Label.text = "VIEW\n" + (view == View.Trackside ? "Side" : view.ToString());
            _lights.Label.text = lights ? "LIGHTS\nOn" : "LIGHTS\nOff";
            _auto.Label.text = auto ? "AUTO\nOn" : "AUTO\nOff";
            _auto.SetColor(auto ? new Color(0.13f, 0.42f, 0.27f, 0.95f) : UiKit.Ink);
            _reverser.Label.text = t.Reverser > 0 ? "FORWARD" : t.Reverser < 0 ? "REVERSE" : "NEUTRAL";
            _reverser.SetColor(t.Reverser > 0 ? UiKit.Ink : new Color(0.5f, 0.33f, 0.05f, 0.95f));
            _emergency.SetColor(t.Emergency ? new Color(0.95f, 0.25f, 0.18f, 1f) : new Color(0.62f, 0.11f, 0.09f, 0.95f));

            string hint = Hint(g, auto);
            _hintBox.gameObject.SetActive(hint.Length > 0);
            _hint.text = hint;

            _messageLeft -= dt;
            if (_messageLeft <= 0f && _messageBox.gameObject.activeSelf) _messageBox.gameObject.SetActive(false);
        }

        private static string Hint(GameSession g, bool auto)
        {
            TrainPhysics t = g.Train;
            if (auto) return "Automatic driver is on. Touch a lever to take over.";
            if (t.Emergency) return "Emergency brake: wait for the train to stop.";
            if (g.Phase != Phase.Driving) return "";
            if (t.Notch > 0 && t.Cylinder > 0.15f && t.Brake < 0.05f) return "Brakes releasing...";
            if (t.Notch > 0 && t.Brake > 0.1f) return "Move the BRAKE lever down to release the brakes.";
            if (t.Slipping) return "Wheels slipping: reduce power.";
            if (t.Speed < -0.2f && t.Reverser > 0) return "Rolling back! Apply the brake or add power.";

            float stop = g.DistanceToStop, need = t.StoppingDistance(0.55f);
            int sig = g.NextSignal;
            float red = sig >= 0 && g.AspectOf(sig) == Aspect.Red ? g.Route.SignalPositions[sig] - t.Front : float.MaxValue;
            if (red < need + 180f && t.Speed > 1f) return "Red signal ahead: brake now.";
            if (red < 200f) return "Wait here for the signal to clear.";
            if (stop > 0f && stop < need + 60f && t.Speed > 1f) return "Brake now to stop at the red STOP board.";
            if (stop > 75f && stop < 600f && t.Stopped) return "Pull up to the STOP board.";
            float at, kmh;
            if (g.Route.NextLimit(t.Front, out at, out kmh) && kmh < t.Kmh && at - t.Front < need) return "Slow down: limit " + kmh.ToString("0") + " ahead.";
            if (t.Stopped && t.Notch == 0) return t.Brake > 0.05f ? "Lower the BRAKE, then raise POWER to start." : "Raise POWER to start.";
            foreach (float x in g.Route.LevelCrossings) if (x > t.Front && x - t.Front < 620f) return "Level crossing: sound the horn.";
            return "";
        }
    }
}
