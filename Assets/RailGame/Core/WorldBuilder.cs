using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailGame.Core
{
    public sealed class ChunkMesh
    {
        public int Index;
        public Vector3 Origin;
        public readonly MeshData Ground = new MeshData();   // terrain
        public readonly MeshData Solid = new MeshData();    // everything with plain vertex colours
        public readonly MeshData Walls = new MeshData();    // buildings using the facade texture
    }

    /// <summary>Builds the world in 200 m pieces along the line. Safe to call from a background thread.</summary>
    public sealed partial class WorldBuilder
    {
        public const float ChunkLength = 200f;

        private readonly Route _r;
        private readonly GroundShape _t;

        // GroundShape columns, measured from the corridor centre.
        private static readonly float[] Cols =
        {
            -1300, -1000, -760, -560, -420, -320, -240, -180, -135, -100, -76, -58, -45, -35, -27, -20, -15, -11.5f, -9, -5.6f, 0,
            5.6f, 9, 11.5f, 15, 20, 27, 35, 45, 58, 76, 100, 135, 180, 240, 320, 420, 560, 760, 1000, 1300
        };

        public WorldBuilder(Route route) { _r = route; _t = new GroundShape(route); }

        public int ChunkCount { get { return (int)Math.Ceiling(_r.Length / ChunkLength) + 6; } }

        /// <summary>Chunks -3 and up: a few are built beyond each end so the world never stops short.</summary>
        public ChunkMesh Build(int index)
        {
            float s0 = index * ChunkLength, s1 = s0 + ChunkLength;
            ChunkMesh c = new ChunkMesh { Index = index, Origin = _r.Sample(s0 + ChunkLength / 2).Position };
            Ground(c.Ground, s0, s1);
            Portals(c, s0, s1);
            Ballast(c.Ground, s0, s1);
            Track(c.Solid, s0, s1);
            Overhead(c.Solid, s0, s1);
            Bridges(c.Solid, s0, s1);
            TunnelLining(c.Solid, s0, s1);
            LineSide(c.Solid, s0, s1);
            foreach (Station st in _r.Stations) StationPart(c, st, s0, s1);
            foreach (float x in _r.LevelCrossings) if (x >= s0 && x < s1) { LevelCrossing(c.Solid, x); Road(c.Ground, x); }
            Scenery(c, s0, s1);
            foreach (MeshData m in new[] { c.Ground, c.Solid, c.Walls }) Localise(m, c.Origin);
            return c;
        }

        private static void Localise(MeshData m, Vector3 origin)
        {
            for (int i = 0; i < m.Positions.Count; i++) m.Positions[i] -= origin;
        }

        private Frame At(float s) { return _r.Sample(s).Frame; }

        /// <summary>An upright frame standing on the ground at (s, lat), with Z along the track.</summary>
        private Frame OnGround(float s, float lat, float yaw = 0f)
        {
            float h;
            Vector3 p = _t.Point(s, lat, _r.InTunnel(s), out h);
            Frame f = At(s).Upright();
            f.Origin = p;
            return f.At(0, 0, 0, yaw);
        }

        // ------------------------------------------------------------------ ground

        private void Ground(MeshData m, float s0, float s1)
        {
            const float step = 10f;
            int n = (int)Math.Round((s1 - s0) / step), i = 0;
            while (i < n)
            {
                bool covered = _r.InTunnel(s0 + (i + 0.5f) * step);
                int j = i;
                while (j < n && _r.InTunnel(s0 + (j + 0.5f) * step) == covered) j++;
                GroundRun(m, s0 + i * step, j - i, step, covered);
                i = j;
            }
        }

        private void GroundRun(MeshData m, float s, int cells, float step, bool covered)
        {
            int rows = cells + 3, cols = Cols.Length;
            Vector3[,] p = new Vector3[rows, cols];
            float[,] h = new float[rows, cols];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    p[r, c] = _t.Point(s + (r - 1) * step, Cols[c] + Route.CorridorCentre, covered, out h[r, c]);

            int start = m.VertexCount;
            for (int r = 1; r <= cells + 1; r++)
                for (int c = 0; c < cols; c++)
                {
                    Vector3 dc = p[r, Math.Min(c + 1, cols - 1)] - p[r, Math.Max(c - 1, 0)];
                    Vector3 nrm = Vector3.Cross(p[r + 1, c] - p[r - 1, c], dc);
                    nrm = nrm.LengthSquared() < 1e-6f ? Vector3.UnitY : Vector3.Normalize(nrm);
                    if (nrm.Y < 0) nrm = -nrm;
                    float at = s + (r - 1) * step, lat = Cols[c] + Route.CorridorCentre;
                    m.Color = _t.Colour(at, lat, p[r, c], nrm, h[r, c]);
                    m.Add(p[r, c], nrm);
                }
            for (int r = 0; r < cells; r++)
                for (int c = 0; c < cols - 1; c++)
                {
                    int k = start + r * cols + c;
                    if (Vector3.DistanceSquared(m.Positions[k], m.Positions[k + 1]) < 1e-4f) continue;
                    m.Tri(k, k + 1, k + cols + 1);
                    m.Tri(k, k + cols + 1, k + cols);
                }
        }

        // ------------------------------------------------------------------ tunnels

        private const float BoreHalf = 5.5f, BoreSpring = 2.6f, WallHalf = 9f, WallTop = 10.4f;

        private static Vector2[] BoreOutline(int seg)
        {
            Vector2[] o = new Vector2[seg + 3];
            o[0] = new Vector2(Route.CorridorCentre - BoreHalf, -0.8f);
            for (int i = 0; i <= seg; i++)
            {
                double a = Math.PI - Math.PI * i / seg;
                o[i + 1] = new Vector2(Route.CorridorCentre + (float)Math.Cos(a) * BoreHalf, BoreSpring + (float)Math.Sin(a) * BoreHalf);
            }
            o[seg + 2] = new Vector2(Route.CorridorCentre + BoreHalf, -0.8f);
            return o;
        }

        private void Portals(ChunkMesh c, float s0, float s1)
        {
            foreach (Interval t in _r.Tunnels)
                foreach (int side in new[] { -1, 1 })
                {
                    float s = side < 0 ? t.A : t.B;
                    if (s < s0 || s >= s1) continue;
                    Portal(c, s, side);
                }
        }

        private void Portal(ChunkMesh ch, float s, int side)
        {
            TrackPoint tp = _r.Sample(s);
            Vector3 face = Vector3.Normalize(new Vector3(tp.Forward.X, 0, tp.Forward.Z)) * side;   // towards open air
            MeshData g = ch.Ground;
            float h;
            for (int c = 0; c < Cols.Length - 1; c++)
            {
                float a = Cols[c], b = Cols[c + 1];
                if (Math.Abs(a) > 420 || Math.Abs(b) > 420) continue;
                Vector3 la = _t.Point(s, a + Route.CorridorCentre, false, out h), lb = _t.Point(s, b + Route.CorridorCentre, false, out h);
                Vector3 ha = _t.Point(s, a + Route.CorridorCentre, true, out h), hb = _t.Point(s, b + Route.CorridorCentre, true, out h);
                if (Math.Abs(a) <= WallHalf && Math.Abs(b) <= WallHalf)
                {
                    la.Y = Math.Max(la.Y, tp.Position.Y + WallTop - 0.6f);
                    lb.Y = Math.Max(lb.Y, tp.Position.Y + WallTop - 0.6f);
                }
                if (ha.Y - la.Y < 0.05f && hb.Y - lb.Y < 0.05f) continue;
                Rgba rock = Rgba.Lerp(Rgba.Hex(0x675c50), Rgba.Hex(0x4f4a40), MathUtil.Hash01(c, (int)s));
                int i = g.VertexCount;
                g.Color = rock.Scale(0.8f);
                g.Add(la, face); g.Add(lb, face);
                g.Color = Rgba.Lerp(rock, Rgba.Hex(0x4d6330), 0.5f);
                g.Add(hb, face); g.Add(ha, face);
                g.Tri(i, i + 1, i + 2);
                g.Tri(i, i + 2, i + 3);
            }

            // Dressed stone headwall with an arch cut through it
            MeshData m = ch.Solid;
            Frame f = At(s);
            m.Frame = f;
            m.Gloss = 0;
            Rgba stone = Rgba.Hex(0x9a8f7e);
            Vector2[] bore = BoreOutline(14);
            float z = side * 0.6f, cx = Route.CorridorCentre;
            Vector3 n = new Vector3(0, 0, side);
            m.Color = stone;
            m.Quad(new Vector3(cx - WallHalf, -0.8f, z), new Vector3(cx - BoreHalf, -0.8f, z), new Vector3(cx - BoreHalf, WallTop, z), new Vector3(cx - WallHalf, WallTop, z), n);
            m.Quad(new Vector3(cx + BoreHalf, -0.8f, z), new Vector3(cx + WallHalf, -0.8f, z), new Vector3(cx + WallHalf, WallTop, z), new Vector3(cx + BoreHalf, WallTop, z), n);
            for (int i = 1; i < bore.Length - 2; i++)
            {
                Vector2 a = bore[i], b = bore[i + 1];
                m.Color = stone;
                m.Quad(new Vector3(a, z), new Vector3(b, z), new Vector3(b.X, WallTop, z), new Vector3(a.X, WallTop, z), n);
                // Thickness of the arch, joining the wall face to the lining behind it
                m.Color = stone.Scale(0.7f);
                m.Quad(new Vector3(a, z), new Vector3(b, z), new Vector3(b, -side * 0.3f), new Vector3(a, -side * 0.3f), new Vector3(Vector2.Normalize(new Vector2(cx, BoreSpring) - (a + b) * 0.5f), 0));
                // Voussoirs around the arch
                Vector2 mid = new Vector2(cx, BoreSpring), oa = mid + (a - mid) * 1.13f, ob = mid + (b - mid) * 1.13f;
                m.Color = stone.Scale(i % 2 == 0 ? 1.18f : 0.86f);
                m.Quad(new Vector3(a, z + side * 0.12f), new Vector3(b, z + side * 0.12f), new Vector3(ob, z + side * 0.12f), new Vector3(oa, z + side * 0.12f), n);
            }
            foreach (int k in new[] { -1, 1 })
            {
                float x = cx + k * BoreHalf;
                m.Color = stone.Scale(0.7f);
                m.Quad(new Vector3(x, -0.8f, z), new Vector3(x, BoreSpring, z), new Vector3(x, BoreSpring, -side * 0.3f), new Vector3(x, -0.8f, -side * 0.3f), new Vector3(-k, 0, 0));
            }
            m.Color = stone.Scale(1.12f);
            m.Box(cx - WallHalf - 0.3f, cx + WallHalf + 0.3f, WallTop, WallTop + 0.6f, side < 0 ? -1.0f : -0.4f, side < 0 ? 0.4f : 1.0f, true);
            foreach (int k in new[] { -1, 1 })
            {
                m.Color = stone.Scale(0.92f);
                m.BoxAt(cx + k * (WallHalf - 0.5f), -0.8f, z + side * 0.3f, 1.3f, WallTop + 0.8f, 0.9f);
            }
            m.Color = stone.Scale(0.7f);     // soot above the arch
            m.Quad(new Vector3(cx - 1.6f, BoreSpring + BoreHalf * 1.16f, z + side * 0.02f), new Vector3(cx + 1.6f, BoreSpring + BoreHalf * 1.16f, z + side * 0.02f),
                   new Vector3(cx + 0.9f, WallTop - 0.2f, z + side * 0.02f), new Vector3(cx - 0.9f, WallTop - 0.2f, z + side * 0.02f), n);
        }

        private void TunnelLining(MeshData m, float s0, float s1)
        {
            Vector2[] bore = BoreOutline(14);
            for (float s = s0; s < s1; s += 10f)
            {
                if (!_r.InTunnel(s + 5f)) continue;
                Frame a = At(s), b = At(s + 10f);
                m.Frame = Frame.Identity;
                m.Gloss = 0.05f;
                m.Lamp = 0.35f;
                foreach (Interval t in _r.Tunnels)
                    if (t.Contains(s + 5f))
                    {
                        float near = Math.Min(s + 5f - t.A, t.B - s - 5f);
                        m.Sky = 0.04f + 0.5f * (float)Math.Exp(-near / 14f);
                    }
                for (int i = 0; i < bore.Length - 1; i++)
                {
                    m.Color = Rgba.Hex(0x6d675d).Scale(0.75f + 0.35f * MathUtil.Hash01((int)s, i, 4));
                    Vector2 mid = (bore[i] + bore[i + 1]) * 0.5f - new Vector2(Route.CorridorCentre, BoreSpring);
                    Vector2 e = bore[i + 1] - bore[i], q = Vector2.Normalize(new Vector2(-e.Y, e.X));
                    if (Vector2.Dot(q, mid) > 0) q = -q;
                    m.Quad(a.Point(new Vector3(bore[i], 0)), a.Point(new Vector3(bore[i + 1], 0)), b.Point(new Vector3(bore[i + 1], 0)), b.Point(new Vector3(bore[i], 0)), a.Dir(new Vector3(q, 0)));
                }
                if ((int)Math.Round(s / 10f) % 3 == 0)
                {
                    m.Frame = a;
                    m.Color = new Rgba(1f, 0.86f, 0.58f, 0.9f);
                    m.BoxAt(Route.CorridorCentre - BoreHalf + 0.12f, 3.4f, 5f, 0.16f, 0.22f, 0.9f, true);
                }
            }
            Reset(m);
        }

        private static void Reset(MeshData m)
        {
            m.Frame = Frame.Identity;
            m.Gloss = 0;
            m.Lamp = 0;
            m.Sky = 1;
        }

        // ------------------------------------------------------------------ track and wires

        /// <summary>How much sky the trackbed sees: dark in tunnels, dimmer under station roofs.</summary>
        private float TrackSky(float s)
        {
            foreach (Interval t in _r.Tunnels)
                if (t.Contains(s)) return 0.05f + 0.6f * (float)Math.Exp(-Math.Min(s - t.A, t.B - s) / 14f);
            foreach (Station st in _r.Stations)
                if (st.Style == StationStyle.Terminus && s > ShedStart(st) && s < ShedEnd(st)) return 0.75f;
            return 1f;
        }

        private void Ballast(MeshData m, float s0, float s1)
        {
            for (float s = s0; s < s1; s += 5f)
            {
                Frame a = At(s), b = At(s + 5f);
                m.Sky = TrackSky(s + 2.5f);
                m.Lamp = _r.StationNear(s, 0) != null ? 0.5f : 0f;
                bool deck = _r.OnViaduct(s + 2.5f);
                Rgba stone = Rgba.Hex(0x7d746b).Scale(0.94f + 0.12f * MathUtil.Hash01((int)s, 1));
                float l0 = deck ? -2.9f : -3.4f, l1 = -1.95f, r1 = 6.95f, r0 = deck ? 7.9f : 8.4f, low = deck ? -0.3f : -0.82f;
                // Rust-stained under each track, greyer between them
                Rgba rust = Rgba.Lerp(stone, Rgba.Hex(0x6b4f3d), 0.45f);
                m.Color = stone;
                Strip(m, a, b, l1, -0.24f, -1.1f, -0.24f, Vector3.UnitY);
                Strip(m, a, b, 1.1f, -0.24f, 3.9f, -0.24f, Vector3.UnitY);
                Strip(m, a, b, 6.1f, -0.24f, r1, -0.24f, Vector3.UnitY);
                m.Color = rust;
                Strip(m, a, b, -1.1f, -0.24f, 1.1f, -0.24f, Vector3.UnitY);
                Strip(m, a, b, 3.9f, -0.24f, 6.1f, -0.24f, Vector3.UnitY);
                m.Color = stone.Scale(0.88f);
                Strip(m, a, b, l0, low, l1, -0.24f, Vector3.Normalize(new Vector3(-0.4f, 1, 0)));
                Strip(m, a, b, r1, -0.24f, r0, low, Vector3.Normalize(new Vector3(0.4f, 1, 0)));
            }
            Reset(m);
        }

        private void Track(MeshData m, float s0, float s1)
        {
            float end = _r.Length - 38f;
            for (float s = s0; s < s1; s += 5f)
            {
                Frame a = At(s), b = At(s + 5f);
                m.Frame = Frame.Identity;
                m.Sky = TrackSky(s + 2.5f);
                m.Lamp = _r.StationNear(s, 0) != null ? 0.5f : 0f;
                foreach (float c in new[] { 0f, Route.SecondTrack })
                {
                    if (s > end) continue;
                    foreach (int k in new[] { -1, 1 })
                    {
                        float x = c + k * 0.873f;
                        m.Color = Rgba.Hex(0x6b4a37);
                        m.Gloss = 0.1f;
                        Strip(m, a, b, x - 0.036f, -0.17f, x - 0.036f, 0f, -Vector3.UnitX);
                        Strip(m, a, b, x + 0.036f, 0f, x + 0.036f, -0.17f, Vector3.UnitX);
                        m.Color = Rgba.Hex(0xb4b8bb);
                        m.Gloss = 0.9f;
                        Strip(m, a, b, x - 0.036f, 0f, x + 0.036f, 0f, Vector3.UnitY);
                    }
                }
            }

            // Concrete sleepers
            m.Gloss = 0;
            int first = (int)Math.Ceiling(s0 / 0.66f), last = (int)Math.Ceiling(Math.Min(s1, end) / 0.66f);
            for (int i = first; i < last; i++)
            {
                float s = i * 0.66f;
                m.Frame = At(s);
                m.Sky = TrackSky(s);
                foreach (float c in new[] { 0f, Route.SecondTrack })
                {
                    m.Color = Rgba.Hex(0x9d978b).Scale(0.85f + 0.2f * MathUtil.Hash01(i, (int)c, 8));
                    Vector3 p = new Vector3(c - 1.37f, -0.165f, -0.12f), w = new Vector3(2.74f, 0, 0), d = new Vector3(0, 0, 0.24f), h = new Vector3(0, 0.1f, 0);
                    m.Quad(p, p + w, p + w + d, p + d, Vector3.UnitY);
                    m.Quad(p - h, p + w - h, p + w, p, -Vector3.UnitZ);
                    m.Quad(p + d - h, p + w + d - h, p + w + d, p + d, Vector3.UnitZ);
                }
            }

            if (end >= s0 && end < s1) BufferStops(m, end);
            Reset(m);
        }

        private void BufferStops(MeshData m, float s)
        {
            m.Frame = At(s);
            foreach (float c in new[] { 0f, Route.SecondTrack })
            {
                m.Color = Rgba.Hex(0xb3261f);
                m.BoxAt(c, -0.2f, 0.4f, 2.9f, 1.5f, 0.5f);
                m.Color = Rgba.Hex(0xf1efe6);
                m.BoxAt(c, 0.55f, 0.13f, 2.9f, 0.3f, 0.05f);
                m.Color = new Rgba(0.9f, 0.08f, 0.05f, 1f);
                m.BoxAt(c, 1.4f, 0.3f, 0.35f, 0.35f, 0.2f);
                m.Color = Rgba.Hex(0x7a7067);
                m.BoxAt(c, -0.4f, 3f, 4f, 0.9f, 4.4f);
            }
        }

        private static void Strip(MeshData m, Frame a, Frame b, float x0, float y0, float x1, float y1, Vector3 n)
        {
            m.Quad(a.Point(new Vector3(x0, y0, 0)), a.Point(new Vector3(x1, y1, 0)), b.Point(new Vector3(x1, y1, 0)), b.Point(new Vector3(x0, y0, 0)), a.Dir(n));
        }

        private const float ContactY = 5.6f;

        private static float Stagger(float s) { return 0.2f * (float)Math.Sin(s * Math.PI / 50f); }

        private void Overhead(MeshData m, float s0, float s1)
        {
            float end = _r.Length - 40f;
            Rgba wire = Rgba.Hex(0x3c3630), mast = Rgba.Hex(0x8b9092);
            for (float s = s0; s < s1 && s < end; s += 10f)
            {
                bool tunnel = _r.InTunnel(s + 5f);
                m.Frame = Frame.Identity;
                m.Color = wire;
                Frame a = At(s), b = At(s + 10f);
                foreach (float c in new[] { 0f, Route.SecondTrack })
                {
                    m.Bar(a.Point(new Vector3(c + Stagger(s), ContactY, 0)), b.Point(new Vector3(c + Stagger(s + 10f), ContactY, 0)), 0.03f);
                    if (tunnel) continue;
                    float ya = Catenary(s), yb = Catenary(s + 10f);
                    m.Bar(a.Point(new Vector3(c, ya, 0)), b.Point(new Vector3(c, yb, 0)), 0.03f);
                    m.Bar(a.Point(new Vector3(c, ya, 0)), a.Point(new Vector3(c + Stagger(s), ContactY, 0)), 0.018f);
                }
            }
            for (float s = (float)Math.Ceiling((s0 - 25f) / 50f) * 50f + 25f; s < s1; s += 50f)
            {
                if (s >= end || _r.InTunnel(s)) continue;
                Station st = _r.StationNear(s, 5f);
                if (st != null && st.Style == StationStyle.Terminus && s > ShedStart(st) && s < ShedEnd(st)) continue;
                m.Frame = At(s);
                m.Color = mast;
                m.Gloss = 0.25f;
                if (st != null)
                {
                    // Portal spanning the platforms
                    foreach (float x in new[] { -10.4f, 15.4f }) Lattice(m, x, -0.8f, 7.9f);
                    m.Bar(new Vector3(-10.4f, 7.9f, 0), new Vector3(15.4f, 7.9f, 0), 0.14f);
                    m.Bar(new Vector3(-10.4f, 7.3f, 0), new Vector3(15.4f, 7.3f, 0), 0.14f);
                    for (int i = 0; i < 13; i++) m.Bar(new Vector3(-10.4f + i * 1.985f, 7.3f, 0), new Vector3(-8.4f + i * 1.985f, 7.9f, 0), 0.06f);
                    foreach (float c in new[] { 0f, Route.SecondTrack }) Insulator(m, new Vector3(c, 7.3f, 0), new Vector3(c, 6.9f, 0));
                    continue;
                }
                bool deck = _r.OnViaduct(s);
                foreach (int k in new[] { -1, 1 })
                {
                    float c = k < 0 ? 0f : Route.SecondTrack, x = c + k * (deck ? 3.0f : 3.25f);
                    m.Color = mast;
                    Lattice(m, x, deck ? -0.3f : -1.2f, 7.6f);
                    m.Color = Rgba.Hex(0x9aa0a2);
                    m.Bar(new Vector3(x, 7.0f, 0), new Vector3(c, 6.95f, 0), 0.055f);
                    m.Bar(new Vector3(x, 5.75f, 0), new Vector3(c, 6.95f, 0), 0.06f);
                    m.Bar(new Vector3(c + k * 1.6f, 6.05f, 0), new Vector3(c + Stagger(s), ContactY + 0.08f, 0), 0.04f);
                    Insulator(m, new Vector3(x, 7.0f, 0), new Vector3(x - k * 0.5f, 6.99f, 0));
                    Insulator(m, new Vector3(x, 5.75f, 0), new Vector3(x - k * 0.45f, 5.92f, 0));
                }
            }
            Reset(m);
        }

        private static float Catenary(float s)
        {
            float t = (s - 25f) / 50f;
            t -= (float)Math.Floor(t);
            float k = 2f * t - 1f;
            return 6.05f + 0.88f * k * k;
        }

        private static void Insulator(MeshData m, Vector3 a, Vector3 b)
        {
            m.Color = Rgba.Hex(0x5b2e1f);
            m.Cylinder(a, b, 0.09f, 0.09f, 6);
        }

        private static void Lattice(MeshData m, float x, float y0, float y1)
        {
            foreach (int k in new[] { -1, 1 }) m.Bar(new Vector3(x, y0, k * 0.16f), new Vector3(x, y1, k * 0.16f), 0.075f);
            for (float y = Math.Max(y0, 0f); y < y1 - 0.8f; y += 1.6f)
            {
                m.Bar(new Vector3(x, y, -0.16f), new Vector3(x, y + 0.8f, 0.16f), 0.035f);
                m.Bar(new Vector3(x, y + 0.8f, 0.16f), new Vector3(x, y + 1.6f, -0.16f), 0.035f);
            }
        }

        // ------------------------------------------------------------------ bridges

        private void Bridges(MeshData m, float s0, float s1)
        {
            Interval creek = new Interval(_r.Creek.A - 60, _r.Creek.B + 60);
            for (float s = s0; s < s1; s += 10f)
            {
                Frame a = At(s), b = At(s + 10f);
                if (creek.Contains(s + 5f))
                {
                    m.Frame = Frame.Identity;
                    m.Gloss = 1f;
                    Vector3 pa = a.Origin - Vector3.UnitY * 5.5f, pb = b.Origin - Vector3.UnitY * 5.5f;
                    float w = 1300f;
                    for (int i = -4; i < 4; i++)
                    {
                        m.Color = Rgba.Lerp(Rgba.Hex(0x53645f), Rgba.Hex(0x6f7a6c), MathUtil.Hash01(i, 3) * 0.5f);
                        m.Quad(pa + a.Right * (i * w / 4), pa + a.Right * ((i + 1) * w / 4), pb + b.Right * ((i + 1) * w / 4), pb + b.Right * (i * w / 4), Vector3.UnitY);
                    }
                }
                if (!_r.OnViaduct(s + 5f)) continue;
                m.Frame = Frame.Identity;
                m.Gloss = 0;
                bool stone = !_r.Creek.Overlaps(s - 80, s + 80);
                Rgba c = stone ? Rgba.Hex(0x8d8270) : Rgba.Hex(0x9aa09c);
                m.Color = c;
                Strip(m, a, b, -3.5f, -1.7f, -3.5f, -0.05f, -Vector3.UnitX);
                Strip(m, a, b, 8.5f, -1.7f, 8.5f, -0.05f, Vector3.UnitX);
                m.Color = c.Scale(1.1f);
                Strip(m, a, b, -3.5f, -0.05f, -2.9f, -0.05f, Vector3.UnitY);
                Strip(m, a, b, 7.9f, -0.05f, 8.5f, -0.05f, Vector3.UnitY);
                m.Color = c.Scale(0.6f);
                Strip(m, a, b, -3.5f, -1.7f, 8.5f, -1.7f, -Vector3.UnitY);
                // Railings
                m.Frame = a;
                m.Color = Rgba.Hex(0x6d7472);
                foreach (float x in new[] { -3.35f, 8.35f })
                {
                    m.Bar(new Vector3(x, 0, 0), new Vector3(x, 1.0f, 0), 0.06f);
                    m.Bar(new Vector3(x, 0, 5), new Vector3(x, 1.0f, 5), 0.06f);
                    foreach (float y in new[] { 0.5f, 1.0f }) m.Bar(new Vector3(x, y, 0), new Vector3(x, y, 10.05f), 0.045f);
                }
                if (((int)Math.Round(s / 10f)) % 3 != 0) continue;

                // Piers down to the valley floor, with arches between them on the ghat viaduct
                float depth = _r.Depth(s) + 1.2f;
                if (depth < 2.5f) continue;
                m.Frame = a.Upright();
                m.Color = c.Scale(0.95f);
                float cx = Route.CorridorCentre;
                Vector2 top = new Vector2(5.2f, 1.3f), bot = new Vector2(5.2f + depth * 0.035f, 1.3f + depth * 0.03f);
                Taper(m, cx, -1.7f, -depth - 6f, top, bot);
                m.Color = c.Scale(1.1f);
                m.BoxAt(cx, -2.2f, 0, 11.6f, 0.5f, 3.3f, true);
                if (!stone) continue;
                for (int k = 0; k < 10; k++)
                {
                    // Spandrel arch between this pier and the next: 30 m span
                    double t0 = Math.PI * k / 10, t1 = Math.PI * (k + 1) / 10;
                    float z0 = 15f - (float)Math.Cos(t0) * 13.6f, z1 = 15f - (float)Math.Cos(t1) * 13.6f;
                    float y0 = -14f + (float)Math.Sin(t0) * 11.2f, y1 = -14f + (float)Math.Sin(t1) * 11.2f;
                    if (!_r.OnViaduct(s + 29f) || _r.Depth(s + 30f) + 1.2f < 2.5f) break;
                    foreach (int e in new[] { -1, 1 })
                    {
                        float x = cx + e * 5.4f;
                        m.Color = c;
                        m.Quad(new Vector3(x, y0, z0), new Vector3(x, y1, z1), new Vector3(x, -1.7f, z1), new Vector3(x, -1.7f, z0), new Vector3(e, 0, 0));
                    }
                    m.Color = c.Scale(0.62f);
                    Vector3 nrm = Vector3.Normalize(new Vector3(0, -(float)Math.Sin((t0 + t1) / 2), (float)Math.Cos((t0 + t1) / 2)));
                    m.Quad(new Vector3(cx - 5.4f, y0, z0), new Vector3(cx + 5.4f, y0, z0), new Vector3(cx + 5.4f, y1, z1), new Vector3(cx - 5.4f, y1, z1), nrm);
                }
            }
            Reset(m);
        }

        private static void Taper(MeshData m, float cx, float y1, float y0, Vector2 top, Vector2 bot)
        {
            Vector3[] t = { new Vector3(cx - top.X, y1, -top.Y), new Vector3(cx + top.X, y1, -top.Y), new Vector3(cx + top.X, y1, top.Y), new Vector3(cx - top.X, y1, top.Y) };
            Vector3[] b = { new Vector3(cx - bot.X, y0, -bot.Y), new Vector3(cx + bot.X, y0, -bot.Y), new Vector3(cx + bot.X, y0, bot.Y), new Vector3(cx - bot.X, y0, bot.Y) };
            Vector3[] n = { -Vector3.UnitZ, Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitX };
            for (int i = 0; i < 4; i++) m.Quad(b[i], b[(i + 1) % 4], t[(i + 1) % 4], t[i], n[i]);
        }

        // ------------------------------------------------------------------ signs, signals, crossings

        /// <summary>Lamp centres on the signal head, relative to the track frame: yellow, green, yellow, red.</summary>
        public static readonly Vector3[] SignalLamps =
        {
            new Vector3(-3.3f, 5.35f, -0.2f), new Vector3(-3.3f, 4.97f, -0.2f), new Vector3(-3.3f, 4.59f, -0.2f), new Vector3(-3.3f, 4.21f, -0.2f)
        };

        private void LineSide(MeshData m, float s0, float s1)
        {
            foreach (float s in _r.SignalPositions)
            {
                if (s < s0 || s >= s1) continue;
                m.Frame = At(s);
                bool deck = _r.OnViaduct(s);
                m.Color = Rgba.Hex(0xc9ccca);
                m.Gloss = 0.2f;
                m.Cylinder(new Vector3(-3.3f, deck ? -0.1f : -0.9f, 0), new Vector3(-3.3f, 4f, 0), 0.08f, 0.07f, 8);
                m.Color = Rgba.Hex(0x111214);
                m.BoxAt(-3.3f, 3.95f, 0, 0.5f, 1.68f, 0.26f, true);
                foreach (Vector3 l in SignalLamps) m.BoxAt(l.X, l.Y + 0.11f, -0.27f, 0.3f, 0.035f, 0.26f, true);   // hoods
                m.Color = Rgba.Hex(0xf1efe6);
                m.BoxAt(-3.3f, 3.2f, -0.1f, 0.5f, 0.36f, 0.04f);
                m.Color = Rgba.Hex(0x151515);
                m.Text("S" + (_r.SignalPositions.IndexOf(s) + 1), new Vector3(-3.3f, 3.38f, -0.16f), Vector3.UnitX, 0.2f);
                m.Color = Rgba.Hex(0x8a8f90);
                m.Bar(new Vector3(-3.55f, -0.6f, 0.12f), new Vector3(-3.55f, 4f, 0.12f), 0.03f);
                m.Bar(new Vector3(-3.05f, -0.6f, 0.12f), new Vector3(-3.05f, 4f, 0.12f), 0.03f);
            }
            foreach (float s in _r.LimitBoards())
            {
                if (s < s0 || s >= s1) continue;
                Board(m, s, ((int)_r.SpeedLimit(s + 1)).ToString(), Rgba.Hex(0xe2b41f), 1.1f, 0.85f, 0.5f);
            }
            foreach (float x in _r.LevelCrossings)
            {
                float s = x - 600f;
                if (s >= s0 && s < s1) Board(m, s, "W/L", Rgba.Hex(0xe2b41f), 1.1f, 0.85f, 0.42f);
            }
            for (float s = (float)Math.Ceiling(s0 / 500f) * 500f; s < s1; s += 500f)
            {
                if (s < 500 || _r.InTunnel(s) || _r.StationNear(s, 20) != null) continue;
                m.Frame = At(s);
                m.Color = Rgba.Hex(0xe8e4d8);
                m.BoxAt(-3.9f, -1.2f, 0, 0.45f, 1.6f, 0.16f);
                m.Color = Rgba.Hex(0x151515);
                m.Text(((int)(s / 1000)).ToString(), new Vector3(-3.9f, 0.1f, -0.12f), Vector3.UnitX, 0.25f);
            }
            Reset(m);
        }

        private void Board(MeshData m, float s, string text, Rgba c, float w, float h, float size)
        {
            m.Frame = At(s);
            m.Color = Rgba.Hex(0x4a4d4e);
            m.Bar(new Vector3(-3.4f, -0.9f, 0), new Vector3(-3.4f, 2f, 0), 0.08f);
            m.Color = Rgba.Hex(0x151515);
            m.BoxAt(-3.4f, 2f, 0, w + 0.08f, h + 0.08f, 0.05f, true);
            m.Color = c.WithGlow(0.12f);
            m.BoxAt(-3.4f, 2.04f, -0.03f, w, h, 0.03f, true);
            m.Color = Rgba.Hex(0x151515);
            m.Text(text, new Vector3(-3.4f, 2.04f + h / 2, -0.085f), Vector3.UnitX, size);
        }

        private void Road(MeshData m, float s)
        {
            m.Frame = At(s).Upright();
            float g = GroundShape.Formation + 0.04f;
            m.Color = Rgba.Hex(0x55524e);
            foreach (int k in new[] { -1, 1 })
            {
                float a = k < 0 ? -3.4f : 8.4f, b = k < 0 ? -58f : 63f;
                m.Quad(new Vector3(a, -0.05f, -3.6f), new Vector3(a, -0.05f, 3.6f), new Vector3(a + k * 6f, g, 3.6f), new Vector3(a + k * 6f, g, -3.6f), Vector3.UnitY);
                m.Quad(new Vector3(a + k * 6f, g, -3.6f), new Vector3(a + k * 6f, g, 3.6f), new Vector3(b, g, 3.6f), new Vector3(b, g, -3.6f), Vector3.UnitY);
            }
            m.Quad(new Vector3(-3.4f, -0.05f, -3.6f), new Vector3(-0.96f, -0.05f, -3.6f), new Vector3(-0.96f, -0.05f, 3.6f), new Vector3(-3.4f, -0.05f, 3.6f), Vector3.UnitY);
            m.Quad(new Vector3(-0.76f, -0.05f, -3.6f), new Vector3(0.76f, -0.05f, -3.6f), new Vector3(0.76f, -0.05f, 3.6f), new Vector3(-0.76f, -0.05f, 3.6f), Vector3.UnitY);
            m.Quad(new Vector3(0.96f, -0.05f, -3.6f), new Vector3(4.04f, -0.05f, -3.6f), new Vector3(4.04f, -0.05f, 3.6f), new Vector3(0.96f, -0.05f, 3.6f), Vector3.UnitY);
            m.Quad(new Vector3(5.96f, -0.05f, -3.6f), new Vector3(8.4f, -0.05f, -3.6f), new Vector3(8.4f, -0.05f, 3.6f), new Vector3(5.96f, -0.05f, 3.6f), Vector3.UnitY);
            Reset(m);
        }

        private void LevelCrossing(MeshData m, float s)
        {
            Frame f = At(s).Upright();
            m.Frame = f;
            m.Gloss = 0.05f;
            float g = GroundShape.Formation + 0.04f;
            // Closed gates
            foreach (int k in new[] { -1, 1 })
            {
                float x = k < 0 ? -7.2f : 12.2f;
                for (int i = 0; i < 9; i++)
                {
                    m.Color = i % 2 == 0 ? Rgba.Hex(0xc4281f) : Rgba.Hex(0xf0ece0);
                    m.BoxAt(x, 0.35f, -4f + i, 0.12f, 0.14f, 1f, true);
                }
                m.Color = Rgba.Hex(0xd9d5c8);
                m.BoxAt(x, -0.9f, -4.9f, 0.4f, 1.9f, 0.6f);
                m.Color = new Rgba(0.95f, 0.1f, 0.06f, 0.8f);
                m.BoxAt(x + k * 0.05f, 0.6f, 0, 0.12f, 0.25f, 0.25f, true);
            }
            // Gatekeeper's hut
            m.Frame = f.At(-11f, g, 9f);
            Props.Hut(m, new Rng((int)s));
            // Traffic waiting
            Rng r = new Rng((int)s + 1);
            foreach (int k in new[] { -1, 1 })
            {
                float x = k < 0 ? -9.5f : 14.5f;
                m.Frame = f.At(x + k * 1.6f, g, k * 1.7f, k < 0 ? (float)Math.PI / 2 : -(float)Math.PI / 2);
                Props.AutoRickshaw(m);
                m.Frame = f.At(x + k * 6.5f, g, k * 1.7f, k < 0 ? (float)Math.PI / 2 : -(float)Math.PI / 2);
                Props.Truck(m, (int)s + k);
                m.Frame = f.At(x + k * 12f, g, k * 1.7f, k < 0 ? (float)Math.PI / 2 : -(float)Math.PI / 2);
                Props.AutoRickshaw(m);
                m.Frame = f;
                for (int i = 0; i < 5; i++) Props.Person(m, x + k * r.Range(0f, 2f), g, -k * r.Range(0.6f, 3.2f), r);
            }
            Reset(m);
        }
    }
}
