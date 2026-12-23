using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailGame.Core
{
    public sealed partial class WorldBuilder
    {
        private const float PlatformY = 0.9f;
        private const float LeftEdge = -1.78f, LeftBack = -9.8f, RightEdge = 6.78f, RightBack = 14.8f;

        private static float ShedStart(Station st) { return st.Center - 120f; }
        private static float ShedEnd(Station st) { return st.Center + 90f; }

        private static bool Roofed(Station st, float s)
        {
            if (st.Style == StationStyle.Terminus) return s > ShedStart(st) && s < ShedEnd(st);
            return s > st.Center - 80f && s < st.Center + 80f;
        }

        // ------------------------------------------------------------------ stations

        private void StationPart(ChunkMesh ch, Station st, float s0, float s1)
        {
            if (st.End + 20f < s0 || st.Start - 20f >= s1) return;
            MeshData m = ch.Solid;
            for (float s = (float)Math.Floor(st.Start / 10f) * 10f; s < st.End; s += 10f)
            {
                if (s < s0 || s >= s1) continue;
                PlatformCell(m, ch.Ground, st, s);
            }
            if (st.Center >= s0 && st.Center < s1)
            {
                Frame back = At(st.Center).Upright();
                if (st.Style == StationStyle.Terminus) TerminusBuilding(ch, st, back); else CountryBuilding(m, st, back);
            }
            float fob = st.Center - 105f;
            if (st.Style != StationStyle.Terminus && fob >= s0 && fob < s1) FootBridge(m, fob);
            if (st.StopBoard >= s0 && st.StopBoard < s1)
            {
                m.Frame = At(st.StopBoard);
                m.Color = Rgba.Hex(0x3b3c3e);
                m.Bar(new Vector3(-2.75f, PlatformY, 0), new Vector3(-2.75f, 3.1f, 0), 0.07f);
                m.Color = new Rgba(0.75f, 0.1f, 0.08f, 0.45f);
                m.BoxAt(-2.75f, 2.7f, 0, 1.15f, 0.55f, 0.06f, true);
                m.Color = Rgba.Hex(0xf6f3ea).WithGlow(0.5f);
                m.Text("STOP", new Vector3(-2.75f, 2.975f, -0.07f), Vector3.UnitX, 0.34f);
                m.BoxAt(-2.35f, PlatformY + 0.005f, 0, 1.1f, 0.01f, 0.25f);
            }
            Reset(m);
        }

        private void PlatformCell(MeshData m, MeshData ground, Station st, float s)
        {
            Frame a = At(s), b = At(s + 10f);
            bool roof = Roofed(st, s + 5f);
            Rng r = new Rng((int)s * 7 + 3);
            m.Lamp = roof ? 0.85f : 0.55f;
            m.Sky = !roof ? 1f : st.Style == StationStyle.Terminus ? 0.85f : 0.7f;
            foreach (int side in new[] { -1, 1 })
            {
                float e = side < 0 ? LeftEdge : RightEdge, k = side < 0 ? LeftBack : RightBack;
                m.Frame = Frame.Identity;
                m.Gloss = 0.12f;
                // Edge band, tactile strip, paving, faces
                m.Color = Rgba.Hex(0xe9e4d6);
                Strip(m, a, b, e, PlatformY, e + side * 0.35f, PlatformY, Vector3.UnitY);
                m.Color = Rgba.Hex(0xd3a625);
                Strip(m, a, b, e + side * 0.35f, PlatformY, e + side * 0.75f, PlatformY, Vector3.UnitY);
                ground.Lamp = m.Lamp;
                ground.Sky = m.Sky;
                ground.Color = Rgba.Hex(0x9a9084).Scale(0.94f + 0.1f * r.Next());
                Strip(ground, a, b, e + side * 0.75f, PlatformY, k, PlatformY, Vector3.UnitY);
                Reset(ground);
                m.Gloss = 0;
                m.Color = Rgba.Hex(0x6f675d);
                Strip(m, a, b, e, -0.9f, e, PlatformY, new Vector3(-side, 0, 0));
                Strip(m, a, b, k, -1.2f, k, PlatformY, new Vector3(side, 0, 0));
                // Ramps at each end
                foreach (int end in new[] { -1, 1 })
                {
                    if (end < 0 ? s > st.Start - 0.1f && s - 10f >= st.Start - 10f && Math.Abs(s - (float)Math.Floor(st.Start / 10f) * 10f) > 0.1f : s + 10f < st.End) continue;
                    m.Frame = end < 0 ? a : b;
                    float z = end * 7f;
                    m.Color = Rgba.Hex(0x7f766b);
                    Vector3 p = new Vector3(e, PlatformY, 0), q = new Vector3(k, PlatformY, 0), p2 = new Vector3(e, -0.8f, z), q2 = new Vector3(k, -0.8f, z);
                    m.Quad(p, q, q2, p2, Vector3.Normalize(new Vector3(0, 7f, end * 1.7f)));
                    foreach (float x in new[] { e, k })
                    {
                        Vector3 n = new Vector3(x == e ? -side : side, 0, 0);
                        int i = m.Add(new Vector3(x, PlatformY, 0), n);
                        m.Add(new Vector3(x, -0.8f, z), n);
                        m.Add(new Vector3(x, -0.8f, 0), n);
                        m.Tri(i, i + 1, i + 2);
                    }
                }
                m.Frame = a;
                bool main = side < 0;

                // Canopy
                if (roof && st.Style != StationStyle.Terminus)
                {
                    float cx = (e + k) / 2 + side * 0.4f;
                    m.Color = Rgba.Hex(0x3f6a55);
                    m.Cylinder(new Vector3(cx, PlatformY, 5), new Vector3(cx, 4.7f, 5), 0.11f, 0.09f, 8, false);
                    foreach (int d in new[] { -1, 1 }) m.Bar(new Vector3(cx, 3.9f, 5), new Vector3(cx + d * 2.6f, 5.0f, 5), 0.08f);
                    m.Sky = 1f;
                    m.Color = Rgba.Hex(0x8d6250);
                    Vector3 mid0 = new Vector3(cx, 4.7f, 0), mid1 = new Vector3(cx, 4.7f, 10.05f);
                    foreach (int d in new[] { -1, 1 })
                    {
                        Vector3 o0 = new Vector3(cx + d * 3.55f, 5.2f, 0), o1 = new Vector3(cx + d * 3.55f, 5.2f, 10.05f);
                        Vector3 up = Vector3.Normalize(new Vector3(-d * 0.14f, 1, 0));
                        m.Quad(mid0, o0, o1, mid1, up);
                        m.Sky = 0.45f;
                        m.Color = Rgba.Hex(0xb8b3a4);
                        m.Quad(mid0 - up * 0.08f, o0 - up * 0.08f, o1 - up * 0.08f, mid1 - up * 0.08f, -up);
                        m.Sky = 1f;
                        m.Color = Rgba.Hex(0xd9d2bd);
                        m.Quad(o0, o1, o1 - up * 0.32f, o0 - up * 0.32f, new Vector3(d, 0, 0));
                        m.Color = Rgba.Hex(0x8d6250);
                    }
                    m.Sky = 0.7f;
                    m.Color = new Rgba(0.95f, 0.97f, 1f, 0.5f);
                    m.BoxAt(cx - 1.7f, 4.72f, 5, 0.12f, 0.08f, 1.4f, true);
                    m.BoxAt(cx + 1.7f, 4.72f, 5, 0.12f, 0.08f, 1.4f, true);
                }
                else if (!roof && r.Chance(0.55f))
                {
                    Props.Lamp(m, k - side * 1.2f, PlatformY, 5, 4.6f, -side * 1.5f);
                }

                // Seats, bins, stalls
                m.Gloss = 0.1f;
                float bx = (e + k) / 2 + side * 0.4f;
                if (r.Chance(0.5f))
                {
                    m.Color = r.Chance(0.5f) ? Rgba.Hex(0x5f7f95) : Rgba.Hex(0x9b5a3c);
                    m.BoxAt(bx + side * 0.7f, PlatformY + 0.42f, 7.5f, 0.45f, 0.06f, 2.2f, true);
                    m.BoxAt(bx + side * 0.95f, PlatformY + 0.5f, 7.5f, 0.05f, 0.4f, 2.2f, true);
                    m.Color = Rgba.Hex(0x3b3c3e);
                    foreach (int d in new[] { -1, 1 }) m.BoxAt(bx + side * 0.7f, PlatformY, 7.5f + d * 0.9f, 0.4f, 0.42f, 0.07f);
                }
                if (r.Chance(roof ? 0.24f : 0.05f)) Stall(m, bx + side * 1.6f, 2.5f, side, r);

                // Passengers: a crowd on your side, a few across the tracks
                int people = (int)(r.Range(1.2f, 4.6f) * (main ? 1.7f : 0.8f) * (st.Style == StationStyle.Terminus ? 1.35f : 1f));
                for (int i = 0; i < people; i++)
                {
                    float near = main && r.Chance(0.35f) ? 1.0f : r.Range(1.2f, 6.4f);
                    Props.Person(m, e + side * near, PlatformY, r.Range(0.3f, 9.7f), r);
                }
            }

            // Name boards: facing the driver at each end, and side-on along the platform
            m.Sky = 1f;
            float rel = s - (float)Math.Floor(st.Start / 10f) * 10f;
            bool nearEnd = rel == 10f || Math.Abs(s + 10f - st.End) < 10f && s + 10f < st.End;
            if (nearEnd) NameBoard(m, a, st.Name, -7.4f, true);
            if (rel == 60f || rel == 160f || rel == 260f) NameBoard(m, a, st.Name, -9.2f, false);

            if (st.Style == StationStyle.Terminus && roof) TrainShed(m, a, b, s, st);
            Reset(m);
        }

        private static void NameBoard(MeshData m, Frame a, string name, float x, bool across)
        {
            float h = 0.62f, w = MeshData.TextWidth(name, h) + 0.9f, y = PlatformY + 1.5f;
            m.Frame = across ? a.At(x, 0, 5f) : a.At(x, 0, 5f, -(float)Math.PI / 2);
            m.Gloss = 0.1f;
            foreach (int k in new[] { -1, 1 })
            {
                m.Color = Rgba.Hex(0x4a4d4e);
                m.BoxAt(k * (w / 2 - 0.25f), PlatformY, 0.02f, 0.12f, 1.55f, 0.12f);
            }
            m.Color = Rgba.Hex(0x1a1a1a);
            m.BoxAt(0, y - 0.05f, 0, w + 0.1f, 1.2f, 0.07f, true);
            m.Color = Rgba.Hex(0xf0c419).WithGlow(0.2f);
            m.BoxAt(0, y, 0, w, 1.1f, 0.12f, true);
            m.Color = Rgba.Hex(0x141414);
            m.Text(name, new Vector3(0, y + 0.55f, -0.1f), Vector3.UnitX, h);
            m.Text(name, new Vector3(0, y + 0.55f, 0.1f), -Vector3.UnitX, h);
        }

        private static void Stall(MeshData m, float x, float z, int side, Rng r)
        {
            Rgba paint = r.Pick(new[] { Rgba.Hex(0xb8472f), Rgba.Hex(0x2f6f8f), Rgba.Hex(0x3f7d4f), Rgba.Hex(0xc28a2a) });
            m.Color = paint;
            m.Box(x - 1.1f, x + 1.1f, PlatformY, PlatformY + 1.0f, z - 1.6f, z + 1.6f);
            m.Color = Rgba.Hex(0x3a342c).WithGlow(0.25f);
            m.Box(x - 0.9f, x + 0.9f, PlatformY + 1f, PlatformY + 2.1f, z - 1.4f, z + 1.4f);
            m.Color = paint.Scale(1.15f);
            m.Box(x - 1.45f, x + 1.45f, PlatformY + 2.1f, PlatformY + 2.6f, z - 1.8f, z + 1.8f, true);
            m.Color = Rgba.Hex(0xf6f0dc).WithGlow(0.5f);
            m.Text("CHAI", new Vector3(x - side * 1.5f, PlatformY + 2.35f, z), new Vector3(0, 0, side), 0.34f);
            m.Text("CHAI", new Vector3(x, PlatformY + 2.35f, z - 1.85f), Vector3.UnitX, 0.34f);
            for (int i = 0; i < 8; i++)
            {
                m.Color = r.Pick(Props.Walls).Scale(r.Range(0.5f, 1f));
                m.BoxAt(x - side * 0.98f, PlatformY + 1.02f + (i % 2) * 0.42f, z - 1.2f + i * 0.33f, 0.12f, 0.3f, 0.22f);
            }
        }

        private static readonly float ShedCentre = 2.5f, ShedRadius = 15.2f;

        private void TrainShed(MeshData m, Frame a, Frame b, float s, Station st)
        {
            const int seg = 14;
            m.Frame = Frame.Identity;
            m.Lamp = 0.5f;
            Func<int, float, Vector2> arc = (i, grow) =>
            {
                double t = Math.PI - Math.PI * i / seg;
                return new Vector2(ShedCentre + (float)Math.Cos(t) * (ShedRadius + grow), 6.4f + (float)Math.Sin(t) * (7.6f + grow));
            };
            for (int i = 0; i < seg; i++)
            {
                Vector2 p = arc(i, 0), q = arc(i + 1, 0);
                Vector2 mid = (p + q) * 0.5f - new Vector2(ShedCentre, 6.4f);
                Vector3 n = Vector3.Normalize(new Vector3(mid.X * 0.5f, mid.Y, 0));
                bool skylight = i == 5 || i == 8;
                m.Gloss = 0.1f;
                m.Sky = 1f;
                m.Color = skylight ? Rgba.Hex(0xaebfc6) : Rgba.Hex(0x8b7f73);
                m.Quad(a.Point(new Vector3(p, 0)), a.Point(new Vector3(q, 0)), b.Point(new Vector3(q, 0)), b.Point(new Vector3(p, 0)), a.Dir(n));
                m.Sky = skylight ? 1f : 0.7f;
                m.Color = skylight ? new Rgba(0.80f, 0.88f, 0.92f, 0.62f) : Rgba.Hex(0xa39a8a);
                m.Quad(a.Point(new Vector3(p, 0)), a.Point(new Vector3(q, 0)), b.Point(new Vector3(q, 0)), b.Point(new Vector3(p, 0)), -a.Dir(n));
                // Rib
                m.Sky = 0.6f;
                m.Color = Rgba.Hex(0x3f6a55);
                m.Bar(a.Point(new Vector3(arc(i, -0.25f), 0.1f)), a.Point(new Vector3(arc(i + 1, -0.25f), 0.1f)), 0.2f);
            }
            m.Frame = a;
            foreach (int k in new[] { -1, 1 })
            {
                float x = ShedCentre + k * (ShedRadius - 0.25f);
                m.Color = Rgba.Hex(0x3f6a55);
                m.Cylinder(new Vector3(x, -0.9f, 0.1f), new Vector3(x, 6.5f, 0.1f), 0.24f, 0.18f, 10, false);
                m.Color = Rgba.Hex(0xb9a98a);
                m.Box(Math.Min(x + k * 0.25f, x + k * 0.55f), Math.Max(x + k * 0.25f, x + k * 0.55f), -1.2f, 6.5f, 0, 10.02f);
            }
            m.Color = new Rgba(1f, 0.95f, 0.82f, 0.5f);
            foreach (float x in new[] { -6f, 11f })
            {
                m.Bar(new Vector3(x, 8f, 5), new Vector3(x, 11.4f, 5), 0.03f);
                m.BoxAt(x, 7.7f, 5, 0.7f, 0.3f, 0.7f, true);
            }
            // Glazed screen closing each end above the trains
            bool first = s <= ShedStart(st) + 5f, last = s + 10f >= ShedEnd(st) - 5f;
            if (!first && !last) return;
            m.Frame = first ? a : b;
            for (int i = 0; i < seg; i++)
            {
                Vector2 p = arc(i, 0), q = arc(i + 1, 0);
                float y = 8.2f;
                if (p.Y < y && q.Y < y) continue;
                m.Sky = 1f;
                m.Color = i % 2 == 0 ? Rgba.Hex(0x9fb2ba).WithGlow(0.22f) : Rgba.Hex(0x879aa3).WithGlow(0.18f);
                m.Sheet(new Vector3(p.X, y, 0), new Vector3(q.X, y, 0), new Vector3(q.X, Math.Max(y, q.Y), 0), new Vector3(p.X, Math.Max(y, p.Y), 0));
                m.Color = Rgba.Hex(0x3f6a55);
                m.Bar(new Vector3(p.X, y, 0), new Vector3(p.X, Math.Max(y + 0.01f, p.Y), 0), 0.12f);
            }
            m.Bar(new Vector3(ShedCentre - ShedRadius, 8.2f, 0), new Vector3(ShedCentre + ShedRadius, 8.2f, 0), 0.25f);
            float w = MeshData.TextWidth(st.Name, 1.3f);
            float zf = first ? -0.3f : 0.3f;
            m.Color = Rgba.Hex(0xf0c419).WithGlow(0.3f);
            m.BoxAt(ShedCentre, 9.0f, 0, w + 1.4f, 2.0f, 0.4f, true);
            m.Color = Rgba.Hex(0x141414);
            m.Text(st.Name, new Vector3(ShedCentre, 10.0f, zf), first ? Vector3.UnitX : -Vector3.UnitX, 1.3f);
        }

        /// <summary>Big city station front: an original design in the Indo-Gothic manner, not a copy of a real one.</summary>
        private void TerminusBuilding(ChunkMesh ch, Station st, Frame f)
        {
            MeshData m = ch.Solid;
            bool gothic = st.Name == "MUMBAI";
            Rgba stone = gothic ? Rgba.Hex(0xb99c73) : Rgba.Hex(0xc8b79a), trim = gothic ? Rgba.Hex(0xe0d2b0) : Rgba.Hex(0xece4d0), roof = gothic ? Rgba.Hex(0x6d7f78) : Rgba.Hex(0x8f4a34);
            const float x0 = -32f, x1 = -16f, len = 62f;
            float g = GroundShape.Formation;
            m.Frame = f;
            m.Lamp = 0.45f;
            m.Gloss = 0;
            m.Color = stone;
            m.Box(x0, x1, g, 13f, -len, len);
            foreach (float y in new[] { 4.6f, 8.8f, 12.8f })
            {
                m.Color = trim;
                m.Box(x0 - 0.3f, x1 + 0.3f, y, y + 0.4f, -len - 0.3f, len + 0.3f, true);
            }
            for (int floor = 0; floor < 3; floor++)
                for (float z = -len + 2.6f; z < len - 1f; z += 4.2f)
                    foreach (int k in new[] { -1, 1 })
                        ArchWindow(m, k < 0 ? x0 : x1, k, z, g + 0.7f + floor * 4.2f, floor == 0 ? 2.6f : 2.2f, 3.0f, trim);
            m.Frame = f.At((x0 + x1) / 2, 0, 0, (float)Math.PI / 2);
            Props.GableRoof(m, len * 2 + 0.6f, x1 - x0 + 1.2f, 13.1f, 17.6f, roof);
            m.Frame = f;
            // Corner and mid towers with small spires, and a central dome
            foreach (float z in new[] { -len, -22f, 22f, len })
                foreach (float x in new[] { x0, x1 })
                {
                    m.Color = stone.Scale(1.06f);
                    m.BoxAt(x, g, z, 3.6f, 18.6f, 3.6f);
                    m.Color = trim;
                    m.BoxAt(x, 17.4f, z, 4.2f, 0.5f, 4.2f, true);
                    m.Color = roof;
                    m.Cylinder(new Vector3(x, 17.9f, z), new Vector3(x, gothic ? 24f : 21f, z), 1.9f, 0.05f, 8, false);
                    ArchWindow(m, x + (x < -24f ? -1.8f : 1.8f), x < -24f ? -1 : 1, z, 13.2f, 1.4f, 2.8f, trim);
                }
            float cx = (x0 + x1) / 2;
            m.Color = stone;
            m.BoxAt(cx, g, 0, 13f, 21.5f, 13f);
            m.Color = trim;
            m.BoxAt(cx, 20.4f, 0, 14f, 0.7f, 14f, true);
            m.Color = stone.Scale(1.05f);
            m.Cylinder(new Vector3(cx, 21f, 0), new Vector3(cx, 25f, 0), 5.4f, 5.4f, 16);
            Props.Dome(m, cx, 25f, 0, 5.8f, 1.15f, roof);
            // Clock on both faces
            foreach (int k in new[] { -1, 1 })
            {
                float x = cx + k * 6.55f;
                m.Color = trim;
                m.Cylinder(new Vector3(x, 17.4f, 0), new Vector3(x + k * 0.2f, 17.4f, 0), 1.8f, 1.8f, 20);
                m.Color = new Rgba(0.97f, 0.95f, 0.86f, 0.5f);
                m.Cylinder(new Vector3(x + k * 0.2f, 17.4f, 0), new Vector3(x + k * 0.25f, 17.4f, 0), 1.55f, 1.55f, 20);
                m.Color = Rgba.Hex(0x141414);
                m.Bar(new Vector3(x + k * 0.3f, 17.4f, 0), new Vector3(x + k * 0.3f, 18.6f, 0.3f), 0.12f);
                m.Bar(new Vector3(x + k * 0.3f, 17.4f, 0), new Vector3(x + k * 0.3f, 17.7f, -0.8f), 0.14f);
            }
            Reset(m);
        }

        private static void ArchWindow(MeshData m, float x, int face, float z, float y, float w, float h, Rgba trim)
        {
            Vector3 n = new Vector3(face, 0, 0);
            const int seg = 6;
            float spring = y + h - w * 0.55f;
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? 0.25f : 0f, px = x + face * (pass == 0 ? 0.05f : 0.08f);
                bool lit = MathUtil.Hash01((int)(z * 10), (int)(y * 10), 2) < 0.7f;
                m.Color = pass == 0 ? trim : lit ? new Rgba(0.30f, 0.26f, 0.20f, 0.5f) : Rgba.Hex(0x2c2a28);
                float hw = w / 2 + grow;
                m.Quad(new Vector3(px, y - grow, z - hw), new Vector3(px, y - grow, z + hw), new Vector3(px, spring, z + hw), new Vector3(px, spring, z - hw), n);
                int c = m.Add(new Vector3(px, spring, z), n);
                for (int i = 0; i <= seg; i++)
                {
                    // Pointed arch
                    float t = -1f + 2f * i / seg, up = (1f - (float)Math.Pow(Math.Abs(t), 1.6)) * (w * 0.62f + grow);
                    m.Add(new Vector3(px, spring + up, z + t * hw), n);
                }
                for (int i = 0; i < seg; i++) m.Tri(c, c + 1 + i, c + 2 + i);
            }
        }

        private void CountryBuilding(MeshData m, Station st, Frame f)
        {
            bool hill = st.Style == StationStyle.Hill;
            Rgba wall = hill ? Rgba.Hex(0x8f8577) : Rgba.Hex(0xd9c48f), roof = Rgba.Hex(0x9a4630), trim = Rgba.Hex(0xf0e8d2);
            m.Lamp = 0.5f;
            foreach (float zc in new[] { -26f, 0f, 27f })
            {
                bool mid = zc == 0f;
                float len = mid ? 26f : 16f, h = mid ? 6.6f : 4.6f;
                m.Frame = f.At(-15.5f, 0, zc, (float)Math.PI / 2);     // X runs along the platform
                m.Gloss = 0;
                m.Color = wall;
                m.Box(-len / 2, len / 2, -0.9f, h, -4f, 4f);
                m.Color = hill ? wall.Scale(0.7f) : Rgba.Hex(0x8a3f2c);
                m.Box(-len / 2 - 0.05f, len / 2 + 0.05f, -0.9f, 1.8f, -4.05f, 4.05f);
                Props.GableRoof(m, len + 1.8f, 10f, h - 0.1f, h + 3.2f, roof);
                for (float x = -len / 2 + 2f; x < len / 2 - 1f; x += 3.1f)
                    foreach (int k in new[] { -1, 1 })
                    {
                        m.Color = trim;
                        m.BoxAt(x, 1.0f, k * 4.02f, 1.5f, 2.3f, 0.1f);
                        m.Color = new Rgba(0.33f, 0.27f, 0.18f, 0.5f);
                        m.BoxAt(x, 1.15f, k * 4.06f, 1.15f, 2.0f, 0.1f);
                    }
            }
            m.Frame = f.At(-11.4f, 0, 0, -(float)Math.PI / 2);
            m.Color = Rgba.Hex(0xf0c419).WithGlow(0.25f);
            m.BoxAt(0, 4.7f, 0, MeshData.TextWidth(st.Name, 0.8f) + 1.2f, 1.3f, 0.12f, true);
            m.Color = Rgba.Hex(0x141414);
            m.Text(st.Name, new Vector3(0, 5.35f, 0.11f), -Vector3.UnitX, 0.8f);
            Reset(m);
        }

        private void FootBridge(MeshData m, float s)
        {
            m.Frame = At(s).Upright();
            m.Lamp = 0.5f;
            Rgba steel = Rgba.Hex(0x3f6a55), deck = Rgba.Hex(0x8a857b), sheet = Rgba.Hex(0x9da6a8);
            const float y = 7.6f, l = -8.6f, r = 13.6f;
            m.Color = deck;
            m.Box(l - 1.5f, r + 1.5f, y - 0.35f, y, -1.6f, 1.6f, true);
            m.Color = sheet;
            m.Box(l - 1.5f, r + 1.5f, y + 2.6f, y + 2.75f, -2f, 2f, true);
            foreach (int k in new[] { -1, 1 })
            {
                m.Color = steel;
                m.Bar(new Vector3(l - 1.5f, y + 1.1f, k * 1.55f), new Vector3(r + 1.5f, y + 1.1f, k * 1.55f), 0.09f);
                for (float x = l - 1.5f; x <= r + 1.51f; x += 1.68f)
                {
                    m.Bar(new Vector3(x, y, k * 1.55f), new Vector3(x, y + 2.6f, k * 1.55f), 0.07f);
                    if (x < r + 1f) m.Bar(new Vector3(x, y, k * 1.55f), new Vector3(x + 1.68f, y + 1.1f, k * 1.55f), 0.045f);
                }
                foreach (float x in new[] { l, r }) m.Bar(new Vector3(x, -0.8f, k * 1.4f), new Vector3(x, y, k * 1.4f), 0.28f);
            }
            // Stairs down to each platform
            foreach (float x in new[] { l, r })
                for (int i = 0; i < 22; i++)
                {
                    float t = i / 22f;
                    m.Color = deck.Scale(i % 2 == 0 ? 1f : 0.88f);
                    m.BoxAt(x, MathUtil.Lerp(y - 0.3f, PlatformY - 0.2f, t), 1.9f + i * 0.5f, 2.4f, 0.3f, 0.52f, true);
                }
            m.Color = steel;
            foreach (float x in new[] { l, r })
                foreach (int k in new[] { -1, 1 })
                    m.Bar(new Vector3(x + k * 1.25f, y + 1f, 1.6f), new Vector3(x + k * 1.25f, PlatformY + 1f, 12.9f), 0.07f);
            Reset(m);
        }

        // ------------------------------------------------------------------ scenery

        /// <summary>Distance from the corridor centre that must stay clear on one side.</summary>
        private float Clear(float s, int side)
        {
            float c = 10.5f;
            Station st = _r.StationNear(s, 25f);
            if (st != null) c = side > 0 ? 15f : Math.Abs(s - st.Center) < 78f ? 40f : 15f;
            foreach (float x in _r.LevelCrossings) if (Math.Abs(x - s) < 16f) c = Math.Max(c, 74f);
            if (_r.OnViaduct(s)) c = Math.Max(c, 12f);
            return c;
        }

        private float Lat(float rel, int side) { return Route.CorridorCentre + side * rel; }

        private void Scenery(ChunkMesh ch, float s0, float s1)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Buildings(ch, s0, s1, side);
                LineSideHomes(ch.Solid, s0, s1, side);
                Plants(ch.Solid, s0, s1, side);
            }
            Reset(ch.Solid);
        }

        private void Buildings(ChunkMesh ch, float s0, float s1, int side)
        {
            float[] rows = { 27f, 56f, 92f, 135f, 190f, 270f, 370f };
            for (int row = 0; row < rows.Length; row++)
            {
                float s = s0 + 4f;
                int k = 0;
                while (s < s1 - 6f)
                {
                    Rng r = new Rng((int)(s0 * 3) + row * 131 + (side < 0 ? 7000 : 0) + k++ * 17);
                    float w = r.Range(13f, 27f) * (row > 3 ? 1.25f : 1f), at = s + w / 2;
                    s += w + r.Range(3f, 9f) * (row == 0 ? 1.2f : 1f);
                    if (at + w / 2 > s1 + 2f) break;
                    Zone z = _r.ZoneAt(at);
                    if (z == Zone.Ghat || z == Zone.Country) continue;
                    if (_r.Creek.Overlaps(at - 100, at + 100)) continue;
                    if (r.Chance(z == Zone.City ? 0.08f : row < 2 ? 0.55f : 0.68f)) continue;
                    float d = r.Range(12f, 18f), rel = rows[row] + r.Range(0f, 7f) + d / 2;
                    if (rel - d / 2 < Clear(at, side) + 1f) continue;
                    int floors = z == Zone.City ? r.Int(3, 8) : r.Int(2, 5);
                    if (z == Zone.City && row >= 2 && r.Chance(0.3f)) floors = r.Int(10, 24);
                    if (z == Zone.City && row >= 4 && r.Chance(0.3f)) floors = r.Int(18, 34);
                    Frame f = OnGround(at, Lat(rel, side), side < 0 ? (float)Math.PI / 2 : -(float)Math.PI / 2);
                    Props.Building(ch.Walls, ch.Solid, f, w, d, floors, r.Int(0, 100000), row < 2 && r.Chance(0.6f));
                }
            }
            ch.Walls.Frame = Frame.Identity;
        }

        private void LineSideHomes(MeshData m, float s0, float s1, int side)
        {
            Rng r = new Rng((int)s0 + side * 99 + 5);
            for (float s = s0 + 2f; s < s1 - 4f; s += 5.6f)
            {
                Zone z = _r.ZoneAt(s);
                float clear = Clear(s, side);
                bool blocked = _r.StationNear(s, 25f) != null || _r.OnViaduct(s) || _r.InTunnel(s) || clear > 11f;
                if (z == Zone.City && !blocked)
                {
                    // Painted boundary wall, then a row of small homes
                    m.Frame = OnGround(s, Lat(11.2f, side));
                    m.Gloss = 0;
                    m.Color = r.Chance(0.25f) ? r.Pick(Props.Walls) : Rgba.Hex(0xa39a8c).Scale(r.Range(0.85f, 1.05f));
                    m.Box(-0.12f, 0.12f, -0.6f, 1.9f, -2.82f, 2.82f);
                    if (MathUtil.Noise(s / 90f, side * 3f, 12) > 0.42f)
                        for (int k = 0; k < 2; k++)
                        {
                            if (r.Chance(0.15f)) continue;
                            m.Frame = OnGround(s, Lat(14.6f + k * 5.2f, side), r.Range(-0.08f, 0.08f));
                            Props.Shed(m, r.Range(4f, 4.9f), r.Range(4.4f, 5.4f), r);
                        }
                }
                else if (!blocked && z != Zone.Ghat && r.Chance(z == Zone.Suburb ? 0.12f : 0.045f) && !_r.Creek.Overlaps(s - 80, s + 80))
                {
                    m.Frame = OnGround(s, Lat(r.Range(18f, 46f), side), r.Range(0f, 6f));
                    Props.Hut(m, r);
                }
            }
        }

        private void Plants(MeshData m, float s0, float s1, int side)
        {
            Rng r = new Rng((int)s0 * 5 + side * 41 + 77);
            float mid = (s0 + s1) / 2;
            Zone z0 = _r.ZoneAt(mid);
            int count = z0 == Zone.Ghat ? 235 : z0 == Zone.Country ? 52 : z0 == Zone.Suburb ? 40 : 18;
            for (int i = 0; i < count; i++)
            {
                float s = r.Range(s0, s1), u = r.Next();
                Zone z = _r.ZoneAt(s);
                float reach = z == Zone.Ghat ? 240f : z == Zone.City ? 40f : 260f;
                float rel = 12f + u * u * reach;
                float roll = r.Next();
                int seed = r.Int(0, 1000000);
                float size = r.Range(0.75f, 1.35f);
                if (rel < Clear(s, side) + 1.5f) continue;
                Station near0 = _r.StationNear(s, 25f);
                if (near0 != null && side < 0 && rel < 42f && Math.Abs(s - near0.Center) < 78f) continue;
                if (_r.InTunnel(s) && rel < 14f) continue;
                if (z == Zone.City && rel > 24f) rel = r.Range(22f, 26f);
                if (_r.Creek.Overlaps(s - 45, s + 45)) continue;
                m.Frame = OnGround(s, Lat(rel, side), r.Range(0f, 6.28f));
                bool near = rel < (z == Zone.Ghat ? 45f : 80f);
                bool coast = s < 5200f;
                if (roll < (coast ? 0.42f : z == Zone.Ghat ? 0.05f : 0.14f)) Props.Palm(m, size, seed);
                else if (roll < 0.82f || !near) Props.BroadTree(m, size, seed, near);
                else Props.Bush(m, size * 1.4f, seed);
            }
            if (z0 == Zone.City) return;
            // Low scrub right beside the line, which gives the sense of speed
            for (int i = 0; i < 46; i++)
            {
                float s = r.Range(s0, s1), rel = r.Range(8.6f, 14f);
                int seed = r.Int(0, 1000000);
                float size = r.Range(0.3f, 0.75f);
                if (rel < Clear(s, side) - 2f || _r.InTunnel(s) || _r.OnViaduct(s) || _r.StationNear(s, 12f) != null) continue;
                m.Frame = OnGround(s, Lat(rel, side));
                Props.Bush(m, size, seed);
            }
        }
    }
}
