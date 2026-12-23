using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailGame.Core
{
    public enum Zone { City, Suburb, Country, Ghat }

    public enum StationStyle { Terminus, Junction, Hill }

    public sealed class Station
    {
        public string Name;
        public float Center;
        public float HalfLength = 170f;
        public StationStyle Style;

        public float Start { get { return Center - HalfLength; } }
        public float End { get { return Center + HalfLength; } }

        /// <summary>Where the front of the train should stop.</summary>
        public float StopBoard { get { return End - 12f; } }
    }

    public struct Interval
    {
        public float A, B;
        public Interval(float a, float b) { A = a; B = b; }
        public bool Contains(float s) { return s >= A && s < B; }
        public bool Overlaps(float a, float b) { return a < B && b > A; }
    }

    public struct TrackPoint
    {
        public Vector3 Position;   // centre of the player's track, at rail top
        public Vector3 Forward;    // includes gradient
        public Vector3 Right;      // horizontal
        public float Grade;        // rise per metre
        public float Curvature;    // 1/m, positive turns right

        public Frame Frame
        {
            get { return new Frame { Origin = Position, Right = Right, Forward = Forward, Up = Vector3.Cross(Forward, Right) }; }
        }
    }

    /// <summary>
    /// Mumbai to Pune, compressed to about 14 km. Inspired by the real line, not surveyed from it.
    /// Indian trains keep left, so the player's track is on the left and oncoming traffic is on the right.
    /// </summary>
    public sealed class Route
    {
        public const float Step = 2f;
        public const float SecondTrack = 5.0f;      // offset of the oncoming track
        public const float CorridorCentre = 2.5f;   // midway between the two tracks

        public readonly float Length = 14100f;
        public readonly List<Station> Stations = new List<Station>();
        public readonly List<Interval> Tunnels = new List<Interval>();
        public readonly List<Interval> Viaducts = new List<Interval>();
        public readonly List<float> LevelCrossings = new List<float>();
        public readonly Interval Creek = new Interval(4230f, 4530f);
        public readonly List<float> SignalPositions = new List<float>();
        public readonly HashSet<int> HeldSignals = new HashSet<int>();   // kept red until the train gets close

        private readonly Vector3[] _pos;
        private readonly float[] _heading, _grade, _curv;

        private struct Seg { public float A, B, V; public Seg(float a, float b, float v) { A = a; B = b; V = v; } }

        private static readonly Seg[] Curves =
        {
            new Seg(900, 1500, 1f / 900), new Seg(1900, 2500, -1f / 1000), new Seg(3100, 3700, 1f / 1100),
            new Seg(4700, 5300, -1f / 1200), new Seg(5650, 6100, 1f / 1100), new Seg(7050, 7450, -1f / 700),
            new Seg(7850, 8430, 1f / 700), new Seg(8960, 9300, -1f / 700), new Seg(9580, 10100, 1f / 700),
            new Seg(11100, 11650, -1f / 1000), new Seg(12050, 12600, 1f / 1000), new Seg(12900, 13300, -1f / 1200)
        };

        private static readonly Seg[] Grades =
        {
            new Seg(3700, 4150, 0.006f), new Seg(4650, 5200, -0.005f), new Seg(6950, 10250, 1f / 45f),
            new Seg(11050, 11700, 0.005f), new Seg(12050, 12700, -0.006f)
        };

        // start position, km/h
        private static readonly float[,] Limits =
        {
            { 0, 40 }, { 800, 60 }, { 2600, 100 }, { 5950, 60 }, { 6950, 65 }, { 10250, 50 },
            { 11000, 110 }, { 12750, 60 }, { 13400, 40 }
        };

        public Route()
        {
            Stations.Add(new Station { Name = "MUMBAI", Center = 330, Style = StationStyle.Terminus });
            Stations.Add(new Station { Name = "KARJAT", Center = 6500, Style = StationStyle.Junction });
            Stations.Add(new Station { Name = "LONAVALA", Center = 10650, Style = StationStyle.Hill });
            Stations.Add(new Station { Name = "PUNE", Center = 13800, Style = StationStyle.Terminus });

            Tunnels.Add(new Interval(7500, 7760));
            Tunnels.Add(new Interval(8500, 8900));
            Tunnels.Add(new Interval(9350, 9540));

            Viaducts.Add(new Interval(4200, 4560));
            Viaducts.Add(new Interval(7950, 8250));

            LevelCrossings.Add(5480);
            LevelCrossings.Add(11850);

            SignalPositions.AddRange(new float[]
            {
                525, 1400, 2300, 3200, 4100, 5000, 5750, 6250, 6695, 7400, 8350, 9250, 9900, 10400, 10845, 11700, 12600, 13450
            });
            HeldSignals.Add(3);
            HeldSignals.Add(16);

            int n = (int)(Length / Step) + 2;
            _pos = new Vector3[n];
            _heading = new float[n];
            _grade = new float[n];
            _curv = new float[n];

            double x = 0, y = 6, z = 0, h = 0.25;
            for (int i = 0; i < n; i++)
            {
                float s = i * Step;
                _curv[i] = Eval(Curves, s, 60f);
                _grade[i] = Eval(Grades, s, 80f);
                _pos[i] = new Vector3((float)x, (float)y, (float)z);
                _heading[i] = (float)h;
                double hm = h + _curv[i] * Step * 0.5;
                x += Math.Sin(hm) * Step;
                z += Math.Cos(hm) * Step;
                y += _grade[i] * Step;
                h += _curv[i] * Step;
            }

            // Centre the route on the origin: keeps coordinates small so floats stay precise.
            Vector3 lo = _pos[0], hi = _pos[0];
            foreach (Vector3 p in _pos) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            Vector3 mid = new Vector3((lo.X + hi.X) * 0.5f, 0, (lo.Z + hi.Z) * 0.5f);
            for (int i = 0; i < n; i++) _pos[i] -= mid;
        }

        private static float Eval(Seg[] segs, float s, float ramp)
        {
            foreach (Seg g in segs)
                if (s > g.A && s < g.B)
                    return g.V * MathUtil.Smooth(g.A, g.A + ramp, s) * (1f - MathUtil.Smooth(g.B - ramp, g.B, s));
            return 0f;
        }

        public TrackPoint Sample(float s)
        {
            float c = MathUtil.Clamp(s, 0f, Length);
            float f = c / Step;
            int i = Math.Min((int)f, _pos.Length - 2);
            f -= i;
            float heading = MathUtil.Lerp(_heading[i], _heading[i + 1], f);
            float grade = MathUtil.Lerp(_grade[i], _grade[i + 1], f);
            Vector3 flat = new Vector3((float)Math.Sin(heading), 0, (float)Math.Cos(heading));
            Vector3 fwd = Vector3.Normalize(new Vector3(flat.X, grade, flat.Z));
            Vector3 p = Vector3.Lerp(_pos[i], _pos[i + 1], f);
            p += new Vector3(flat.X, grade, flat.Z) * (s - c);   // straight extrapolation past either end
            return new TrackPoint
            {
                Position = p,
                Forward = fwd,
                Right = new Vector3(flat.Z, 0, -flat.X),
                Grade = grade,
                Curvature = MathUtil.Lerp(_curv[i], _curv[i + 1], f)
            };
        }

        public float SpeedLimit(float s)
        {
            float v = Limits[0, 1];
            for (int i = 0; i < Limits.GetLength(0) && Limits[i, 0] <= s; i++) v = Limits[i, 1];
            return v;
        }

        /// <summary>The next change of limit after s. Returns false when there is none.</summary>
        public bool NextLimit(float s, out float at, out float kmh)
        {
            for (int i = 0; i < Limits.GetLength(0); i++)
                if (Limits[i, 0] > s) { at = Limits[i, 0]; kmh = Limits[i, 1]; return true; }
            at = Length; kmh = 0;
            return false;
        }

        public IEnumerable<float> LimitBoards()
        {
            for (int i = 1; i < Limits.GetLength(0); i++) yield return Limits[i, 0];
        }

        public Zone ZoneAt(float s)
        {
            if (s < 2600 || s > 13250) return Zone.City;
            if (s < 4100 || s > 12600 || (s > 6150 && s < 6850) || (s > 10350 && s < 11050)) return Zone.Suburb;
            if (s > 6950 && s < 10350) return Zone.Ghat;
            return Zone.Country;
        }

        public float GhatWeight(float s) { return MathUtil.Window(s, 7150, 10150, 260f); }

        /// <summary>How far the ground falls away below the line (creek and valley crossings).</summary>
        public float Depth(float s)
        {
            float d = 0;
            d = Math.Max(d, 6.5f * MathUtil.Window(s, Creek.A + 30, Creek.B - 30, 60f));
            d = Math.Max(d, 34f * MathUtil.Window(s, 8060, 8140, 110f));
            return d;
        }

        public bool InTunnel(float s) { foreach (Interval t in Tunnels) if (t.Contains(s)) return true; return false; }
        public bool OnViaduct(float s) { foreach (Interval t in Viaducts) if (t.Contains(s)) return true; return false; }

        public Station StationNear(float s, float margin)
        {
            foreach (Station st in Stations) if (s > st.Start - margin && s < st.End + margin) return st;
            return null;
        }
    }
}
