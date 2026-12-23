using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailGame.Core
{
    /// <summary>
    /// Original train models, built in code. Proportions follow Indian broad gauge stock;
    /// liveries are generic and carry no railway logos.
    /// Local space: Z forward, Y up from rail top, centred on the vehicle.
    /// </summary>
    public static class VehicleModels
    {
        private const float Side = 1.62f;       // half width of a coach body
        private static readonly Rgba Steel = Rgba.Hex(0x3b3c3e), Dark = Rgba.Hex(0x232425), Bright = Rgba.Hex(0xa9adb0);
        private static readonly Rgba Glass = Rgba.Hex(0x1b262c), Black = Rgba.Hex(0x151515), White = Rgba.Hex(0xf1efe6);
        private static readonly Rgba LitGlass = new Rgba(0.30f, 0.27f, 0.20f, 0.5f);

        private static Vector2 V(float x, float y) { return new Vector2(x, y); }

        private static Vector2[] Mirror(params Vector2[] half)
        {
            // "half" runs from the left sill up to the roof centre.
            List<Vector2> all = new List<Vector2>();
            foreach (Vector2 p in half) all.Add(new Vector2(-p.X, p.Y));
            for (int i = half.Length - 1; i >= 0; i--) if (half[i].X > 0.001f) all.Add(half[i]);
            return all.ToArray();
        }

        private static Rgba[] MirrorColors(params Rgba[] half)
        {
            List<Rgba> all = new List<Rgba>(half);
            for (int i = half.Length - 1; i >= 0; i--) all.Add(half[i]);
            return all.ToArray();
        }

        // ------------------------------------------------------------------ running gear

        private static void Wheelset(MeshData m, float z, float r)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.838f;
                m.Color = Steel;
                m.Gloss = 0.3f;
                m.Cylinder(new Vector3(x - s * 0.07f, r, z), new Vector3(x + s * 0.07f, r, z), r, r * 0.97f, 14);
                m.Color = Bright.Scale(0.75f);
                m.Cylinder(new Vector3(x + s * 0.07f, r, z), new Vector3(x + s * 0.10f, r, z), r * 0.34f, r * 0.3f, 8);
            }
            m.Color = Dark;
            m.Cylinder(new Vector3(-0.8f, r, z), new Vector3(0.8f, r, z), 0.09f, 0.09f, 6, false);
        }

        private static void Bogie(MeshData m, float z, float r, float[] axles, bool coilSprings)
        {
            float reach = axles[axles.Length - 1] + 0.55f;
            m.Sky = 0.55f;
            foreach (float a in axles) Wheelset(m, z + a, r);
            m.Gloss = 0.1f;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 1.12f;
                m.Color = Steel.Scale(0.85f);
                m.BoxAt(x, r + 0.02f, z, 0.16f, 0.2f, reach * 2f, true);
                m.BoxAt(x, r - 0.14f, z, 0.18f, 0.34f, 0.9f, true);
                foreach (float a in axles)
                {
                    m.Color = Dark;
                    m.BoxAt(x + s * 0.08f, r - 0.15f, z + a, 0.2f, 0.3f, 0.34f, true);
                    m.Color = Rgba.Hex(0x8a8a3a);
                    m.Cylinder(new Vector3(x + s * 0.18f, r, z + a), new Vector3(x + s * 0.21f, r, z + a), 0.1f, 0.1f, 8);
                    if (!coilSprings) continue;
                    m.Color = Bright.Scale(0.55f);
                    foreach (int e in new[] { -1, 1 })
                        m.Cylinder(new Vector3(x + s * 0.04f, r + 0.02f, z + a + e * 0.32f), new Vector3(x + s * 0.04f, r + 0.4f, z + a + e * 0.32f), 0.085f, 0.085f, 7, false);
                }
                m.Color = Bright.Scale(0.5f);
                m.Cylinder(new Vector3(x + s * 0.02f, r + 0.2f, z - 0.22f), new Vector3(x + s * 0.02f, r + 0.62f, z - 0.22f), 0.13f, 0.13f, 8, false);
                m.Cylinder(new Vector3(x + s * 0.02f, r + 0.2f, z + 0.22f), new Vector3(x + s * 0.02f, r + 0.62f, z + 0.22f), 0.13f, 0.13f, 8, false);
            }
            m.Color = Dark;
            m.BoxAt(0, r - 0.05f, z, 2.1f, 0.3f, 0.7f, true);
            m.Sky = 1f;
        }

        private static void Buffers(MeshData m, float z, int dir)
        {
            m.Gloss = 0.25f;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.98f;
                m.Color = Dark;
                m.Cylinder(new Vector3(x, 1.105f, z - dir * 0.6f), new Vector3(x, 1.105f, z - dir * 0.12f), 0.13f, 0.11f, 10, false);
                m.Color = Bright.Scale(0.6f);
                m.Cylinder(new Vector3(x, 1.105f, z - dir * 0.12f), new Vector3(x, 1.105f, z - dir * 0.04f), 0.23f, 0.23f, 12, true, true);
            }
            m.Color = Dark;
            m.BoxAt(0, 0.98f, z - dir * 0.3f, 0.24f, 0.24f, 0.5f, true);
        }

        // ------------------------------------------------------------------ coaches

        public static MeshData Coach(CoachSpec spec)
        {
            bool lhb = spec.Kind == CoachKind.Lhb;
            MeshData m = new MeshData();
            float half = spec.Length / 2f - 0.28f;

            Rgba body, band, line, roof, end;
            if (lhb)
            {
                body = Rgba.Hex(0xa8242a); band = Rgba.Hex(0xc9c7be); line = Rgba.Hex(0xe8dfc4);
                roof = Rgba.Hex(0x8b8e90); end = Rgba.Hex(0x6b6d6f);
            }
            else
            {
                body = Rgba.Hex(0x1c4a86); band = Rgba.Hex(0x7fb2d9); line = Rgba.Hex(0xe9e6d6);
                roof = Rgba.Hex(0x7c7f80); end = Rgba.Hex(0x1a3f70);
            }

            m.Gloss = 0.45f;
            Vector2[] outline = Mirror(
                V(1.52f, 1.02f), V(Side, 1.22f), V(Side, 1.72f), V(Side, 1.79f), V(Side, 2.78f), V(Side, 2.85f),
                V(1.57f, 3.12f), V(1.40f, 3.48f), V(1.08f, 3.76f), V(0.6f, 3.95f), V(0, 4.02f));
            Rgba[] paint = MirrorColors(body.Scale(0.75f), body, line, band, line, body, body, roof.Scale(0.92f), roof, roof);
            m.Extrude(outline, paint, -half, half, true, true, true, end);

            // Corrugated roof ribs (ICF) or smooth roof with AC housings (LHB)
            m.Gloss = 0.1f;
            if (lhb)
            {
                m.Color = roof.Scale(0.85f);
                foreach (int s in new[] { -1, 1 }) m.BoxAt(0, 3.9f, s * (half - 2.6f), 1.7f, 0.27f, 2.9f);
                m.Color = Dark;
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 2; i++)
                        m.Cylinder(new Vector3(0, 4.17f, s * (half - 1.95f - i * 1.3f)), new Vector3(0, 4.2f, s * (half - 1.95f - i * 1.3f)), 0.45f, 0.45f, 12);
            }
            else
            {
                m.Color = roof.Scale(0.8f);
                for (int i = 0; i < 9; i++)
                    foreach (int s in new[] { -1, 1 })
                        m.Cylinder(new Vector3(s * 0.55f, 3.9f, -half + 2f + i * (half * 2 - 4f) / 8f), new Vector3(s * 0.55f, 4.12f, -half + 2f + i * (half * 2 - 4f) / 8f), 0.16f, 0.2f, 8);
            }

            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (Side + 0.012f);
                Vector3 n = new Vector3(s, 0, 0);
                // Doors at both ends
                foreach (int e in new[] { -1, 1 })
                {
                    float zc = e * (half - 0.95f);
                    m.Gloss = 0.3f;
                    m.Color = lhb ? body.Scale(0.82f) : body.Scale(0.8f);
                    Panel(m, x, n, zc - 0.42f, zc + 0.42f, 1.2f, 3.05f);
                    m.Color = Dark;
                    foreach (int k in new[] { -1, 1 }) Panel(m, x + s * 0.004f, n, zc + k * 0.43f - 0.02f, zc + k * 0.43f + 0.02f, 1.2f, 3.05f);
                    m.Gloss = 0.9f;
                    m.Color = LitGlass;
                    Panel(m, x + s * 0.006f, n, zc - 0.22f, zc + 0.22f, 2.1f, 2.75f);
                    // Grab rails and steps
                    m.Gloss = 0.5f;
                    m.Color = Rgba.Hex(0xd9c23a);
                    foreach (int k in new[] { -1, 1 })
                        m.Bar(new Vector3(x + s * 0.06f, 1.35f, zc + k * 0.55f), new Vector3(x + s * 0.06f, 2.5f, zc + k * 0.55f), 0.035f);
                    m.Color = Steel;
                    for (int k = 0; k < 2; k++) m.BoxAt(s * (Side - 0.12f), 0.5f + k * 0.3f, zc, 0.28f, 0.04f, 0.8f, true);
                }

                // Windows
                float usable = half - 1.9f;
                int count = lhb ? 11 : 18;
                float pitch = usable * 2 / count, w = lhb ? 1.18f : 0.74f;
                float y0 = lhb ? 1.95f : 1.98f, y1 = lhb ? 2.58f : 2.56f;
                for (int i = 0; i < count; i++)
                {
                    float zc = -usable + pitch * (i + 0.5f);
                    m.Gloss = 0.2f;
                    m.Color = lhb ? Black : band.Scale(0.6f);
                    Panel(m, x, n, zc - w / 2 - 0.05f, zc + w / 2 + 0.05f, y0 - 0.05f, y1 + 0.05f);
                    m.Gloss = lhb ? 1f : 0.4f;
                    bool lit = MathUtil.Hash01(i, s, 3) < 0.8f;
                    m.Color = lit ? LitGlass : Glass;
                    Panel(m, x + s * 0.008f, n, zc - w / 2, zc + w / 2, y0, y1);
                    if (lhb) continue;
                    m.Color = band.Scale(0.5f);      // window bars
                    for (int k = 1; k < 5; k++)
                    {
                        float y = y0 + (y1 - y0) * k / 5f;
                        Panel(m, x + s * 0.016f, n, zc - w / 2, zc + w / 2, y - 0.012f, y + 0.012f);
                    }
                }
                // Number panel and destination board
                m.Gloss = 0.2f;
                m.Color = White;
                Panel(m, x, n, -1.1f, 1.1f, 2.88f, 3.06f);
                m.Color = Rgba.Hex(0x7a1f1f);
                m.Text("MUMBAI PUNE", new Vector3(x + s * 0.01f, 2.97f, 0), new Vector3(0, 0, s), 0.11f);
            }

            // Gangway bellows
            m.Gloss = 0;
            foreach (int e in new[] { -1, 1 })
            {
                m.Color = Black;
                m.BoxAt(0, 1.2f, e * (half + 0.14f), 1.25f, 2.25f, 0.3f, true);
                m.Color = Rgba.Hex(0xd8c437);
                foreach (int s in new[] { -1, 1 }) m.BoxAt(s * 1.05f, 1.3f, e * (half + 0.02f), 0.12f, 1.9f, 0.03f);
                if (!lhb) Buffers(m, e * (spec.Length / 2f), e);
                else { m.Color = Dark; m.BoxAt(0, 0.92f, e * (half + 0.15f), 0.3f, 0.28f, 0.4f, true); }
            }

            // Underframe equipment
            m.Sky = 0.6f;
            Rng rng = new Rng(lhb ? 11 : 12);
            for (float z = -4.6f; z < 4.7f; z += 1.9f)
            {
                m.Color = Steel.Scale(rng.Range(0.7f, 1.1f));
                m.BoxAt(rng.Pick(new[] { -0.75f, 0.75f, 0f }), 0.5f, z, rng.Range(1.0f, 1.5f), 0.55f, rng.Range(1.0f, 1.7f), true);
            }
            m.Color = Dark;
            m.BoxAt(0, 0.95f, 0, 2.7f, 0.1f, half * 2f, true);
            m.Sky = 1f;

            float pivot = spec.Length * 0.312f * 1.0f + 0.0f;
            foreach (int e in new[] { -1, 1 }) Bogie(m, e * pivot, 0.4575f, new[] { -1.28f, 1.28f }, lhb);
            return m;
        }

        private static void Panel(MeshData m, float x, Vector3 n, float z0, float z1, float y0, float y1)
        {
            m.Quad(new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), n);
        }

        /// <summary>Distance from the centre to each bogie pivot, used to lay the vehicle along the track.</summary>
        public static float Pivot(float length) { return length * 0.312f; }

        // ------------------------------------------------------------------ engines

        public static MeshData Loco(LocoSpec spec) { return spec.Kind == LocoKind.Electric ? Electric(spec) : Diesel(spec); }

        /// <summary>Full-width cab end: side profile (z, y) swept across the body, facing "dir" along Z.</summary>
        private static void CabNose(MeshData m, float zBase, int dir, float w, float roofY, Rgba upper, Rgba bandC, Rgba lower, Rgba roof)
        {
            // Profile from the bottom of the nose to the roof, as distance ahead of zBase.
            Vector2[] p = { V(1.18f, 0.95f), V(1.25f, 1.25f), V(1.25f, 1.72f), V(1.22f, 2.16f), V(1.12f, 2.42f), V(0.58f, roofY - 0.42f), V(0.28f, roofY - 0.12f), V(0f, roofY) };
            Rgba[] c = { lower, lower, bandC, upper, upper, upper, roof };
            // The front tapers slightly in plan, like the real thing.
            float taper = 0.16f;
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector2 a = p[i], b = p[i + 1];
                float wa = w - taper * a.X / 1.25f, wb = w - taper * b.X / 1.25f;
                Vector2 e = b - a;
                Vector3 n = Vector3.Normalize(new Vector3(0, a.X - b.X, dir * e.Y));
                m.Gloss = 0.5f;
                m.Color = c[i];
                Vector3 al = new Vector3(-wa, a.Y, zBase + dir * a.X), ar = new Vector3(wa, a.Y, zBase + dir * a.X);
                Vector3 bl = new Vector3(-wb, b.Y, zBase + dir * b.X), br = new Vector3(wb, b.Y, zBase + dir * b.X);
                m.Quad(al, ar, br, bl, n);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a0 = new Vector3(s * w, a.Y, zBase), b0 = new Vector3(s * w, b.Y, zBase);
                    m.Quad(a0, s < 0 ? al : ar, s < 0 ? bl : br, b0, Vector3.Normalize(new Vector3(s, 0, dir * 0.13f)));
                }
            }

            // Windscreens: two panes lying in the sloped face, just proud of it.
            Vector2 lo = Vector2.Lerp(p[4], p[5], 0.06f), hi = Vector2.Lerp(p[4], p[5], 0.94f);
            Vector3 wn = Vector3.Normalize(new Vector3(0, lo.X - hi.X, dir * (hi.Y - lo.Y)));
            Vector3 off = wn * 0.012f;
            m.Color = Black;
            m.Gloss = 0.3f;
            m.Quad(new Vector3(-w + 0.2f, lo.Y, zBase + dir * lo.X) + off, new Vector3(w - 0.2f, lo.Y, zBase + dir * lo.X) + off,
                   new Vector3(w - 0.2f, hi.Y, zBase + dir * hi.X) + off, new Vector3(-w + 0.2f, hi.Y, zBase + dir * hi.X) + off, wn);
            m.Color = Rgba.Hex(0x2a3a42);
            m.Gloss = 1f;
            Vector2 lo2 = Vector2.Lerp(lo, hi, 0.1f), hi2 = Vector2.Lerp(lo, hi, 0.9f);
            foreach (int s in new[] { -1, 1 })
            {
                float x0 = s * 0.06f, x1 = s * (w - 0.28f);
                m.Quad(new Vector3(x0, lo2.Y, zBase + dir * lo2.X) + off * 2, new Vector3(x1, lo2.Y, zBase + dir * lo2.X) + off * 2,
                       new Vector3(x1, hi2.Y, zBase + dir * hi2.X) + off * 2, new Vector3(x0, hi2.Y, zBase + dir * hi2.X) + off * 2, wn);
                m.Color = Black;
                m.Bar(new Vector3(s * 0.2f, lo2.Y, zBase + dir * lo2.X) + off * 3, new Vector3(s * 0.95f, lo2.Y + 0.03f, zBase + dir * lo2.X) + off * 3, 0.02f);
                m.Color = Rgba.Hex(0x2a3a42);
            }

            float front = zBase + dir * 1.25f;
            Vector3 fn = new Vector3(0, 0, dir);
            // Headlight above the windscreen
            m.Gloss = 0.3f;
            m.Color = Dark;
            m.BoxAt(0, roofY - 0.2f, zBase + dir * 0.34f, 0.62f, 0.26f, 0.42f);
            m.Color = new Rgba(1f, 0.96f, 0.82f, 0.9f);
            foreach (int s in new[] { -1, 1 })
                m.Cylinder(new Vector3(s * 0.15f, roofY - 0.07f, zBase + dir * 0.5f), new Vector3(s * 0.15f, roofY - 0.07f, zBase + dir * 0.575f), 0.105f, 0.105f, 12);
            // Marker lights, tail lights, number, grab rails
            foreach (int s in new[] { -1, 1 })
            {
                m.Color = Dark;
                m.Cylinder(new Vector3(s * 1.05f, 1.52f, front - dir * 0.05f), new Vector3(s * 1.05f, 1.52f, front + dir * 0.03f), 0.13f, 0.13f, 12);
                m.Color = new Rgba(1f, 0.93f, 0.75f, 0.7f);
                m.Cylinder(new Vector3(s * 1.05f, 1.52f, front + dir * 0.03f), new Vector3(s * 1.05f, 1.52f, front + dir * 0.045f), 0.095f, 0.095f, 10);
                m.Color = new Rgba(0.55f, 0.05f, 0.05f, 0.35f);
                m.Cylinder(new Vector3(s * 0.8f, 1.52f, front - dir * 0.03f), new Vector3(s * 0.8f, 1.52f, front + dir * 0.03f), 0.07f, 0.07f, 10);
                m.Color = Rgba.Hex(0xd9c23a);
                m.Bar(new Vector3(s * 0.45f, 2.05f, front + dir * 0.08f), new Vector3(s * 1.2f, 2.05f, front + dir * 0.06f), 0.03f);
            }
            m.Color = White;
            m.Quad(new Vector3(-0.52f, 1.38f, front + dir * 0.012f), new Vector3(0.52f, 1.38f, front + dir * 0.012f),
                   new Vector3(0.52f, 1.68f, front + dir * 0.012f), new Vector3(-0.52f, 1.68f, front + dir * 0.012f), fn);
            m.Color = Black;
            m.Text("30742", new Vector3(0, 1.53f, front + dir * 0.02f), new Vector3(-dir, 0, 0), 0.19f);
            // Buffer beam and rail guard with warning stripes
            m.Color = Rgba.Hex(0x8c1f1f);
            m.BoxAt(0, 0.86f, front - dir * 0.12f, w * 2 - 0.35f, 0.42f, 0.25f, true);
            for (int i = 0; i < 10; i++)
            {
                m.Color = i % 2 == 0 ? Rgba.Hex(0xd8b72c) : Black;
                float x0 = -1.35f + i * 0.27f;
                m.Quad(new Vector3(x0, 0.28f, front + dir * 0.06f), new Vector3(x0 + 0.27f, 0.28f, front + dir * 0.06f),
                       new Vector3(x0 + 0.27f, 0.82f, front - dir * 0.0f), new Vector3(x0, 0.82f, front - dir * 0.0f), Vector3.Normalize(new Vector3(0, 0.1f, dir)));
            }
            Buffers(m, front + dir * 0.5f, dir);
            // Side cab window and door
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 n = new Vector3(s, 0, 0);
                float x = s * (w + 0.014f);
                float a = zBase - dir * 0.1f, b = zBase - dir * 0.85f;
                m.Gloss = 1f;
                m.Color = Rgba.Hex(0x2a3a42);
                Panel(m, x, n, Math.Min(a, b), Math.Max(a, b), 2.4f, 3.05f);
                a = zBase - dir * 1.1f; b = zBase - dir * 1.75f;
                m.Gloss = 0.3f;
                m.Color = upper.Scale(0.8f);
                Panel(m, x, n, Math.Min(a, b), Math.Max(a, b), 1.2f, 3.1f);
                m.Gloss = 1f;
                m.Color = Rgba.Hex(0x2a3a42);
                Panel(m, x + s * 0.01f, n, Math.Min(a, b) + 0.12f, Math.Max(a, b) - 0.12f, 2.4f, 2.95f);
                m.Gloss = 0.5f;
                m.Color = Bright;
                foreach (float z in new[] { a + dir * 0.06f, b - dir * 0.06f })
                    m.Bar(new Vector3(x + s * 0.06f, 1.1f, z), new Vector3(x + s * 0.06f, 2.35f, z), 0.035f);
                m.Color = Steel;
                for (int k = 0; k < 3; k++) m.BoxAt(s * (w - 0.1f), 0.35f + k * 0.28f, (a + b) / 2f, 0.25f, 0.04f, 0.6f, true);
            }
        }

        private static MeshData Electric(LocoSpec spec)
        {
            MeshData m = new MeshData();
            Rgba cream = Rgba.Hex(0xe9e3d1), red = Rgba.Hex(0xb3261f), grey = Rgba.Hex(0x5a5d60), roof = Rgba.Hex(0x74787a);
            const float w = 1.56f, roofY = 3.72f;
            float body = spec.Length / 2f - 1.85f;

            m.Gloss = 0.5f;
            Vector2[] outline = Mirror(V(w - 0.08f, 0.98f), V(w, 1.12f), V(w, 1.25f), V(w, 1.72f), V(w, 2.16f), V(w, 3.3f), V(1.36f, 3.62f), V(0.9f, roofY), V(0, roofY + 0.04f));
            m.Extrude(outline, MirrorColors(grey, red.Scale(0.8f), red, cream, red, cream, roof, roof), -body, body, true, false, false, grey);
            foreach (int d in new[] { -1, 1 }) CabNose(m, d * body, d, w, roofY, cream, red, red.Scale(0.95f), roof);

            foreach (int s in new[] { -1, 1 })
            {
                Vector3 n = new Vector3(s, 0, 0);
                float x = s * (w + 0.012f);
                // Air intake louvres along the machine room
                for (int i = 0; i < 9; i++)
                {
                    float zc = -5.0f + i * 1.25f;
                    m.Gloss = 0.1f;
                    m.Color = grey.Scale(0.75f);
                    Panel(m, x, n, zc - 0.48f, zc + 0.48f, 2.48f, 3.15f);
                    m.Color = Dark;
                    for (int k = 0; k < 6; k++) Panel(m, x + s * 0.008f, n, zc - 0.44f, zc + 0.44f, 2.53f + k * 0.1f, 2.58f + k * 0.1f);
                }
                m.Gloss = 0.3f;
                m.Color = White;
                Panel(m, x, n, -1.3f, 1.3f, 1.8f, 2.1f);
                m.Color = Rgba.Hex(0x7a1f1f);
                m.Text("GHAT EXPRESS", new Vector3(x + s * 0.01f, 1.95f, 0), new Vector3(0, 0, s), 0.17f);
            }

            // Roof equipment, insulators and pantographs
            m.Gloss = 0.1f;
            m.Color = roof.Scale(0.85f);
            m.BoxAt(0, 3.72f, 0, 1.6f, 0.3f, 4.2f);
            m.BoxAt(0.3f, 3.72f, 3.1f, 1.1f, 0.24f, 1.2f);
            m.BoxAt(-0.3f, 3.72f, -3.1f, 1.1f, 0.24f, 1.2f);
            m.Color = Rgba.Hex(0x5b2e1f);
            for (int i = 0; i < 8; i++)
                m.Cylinder(new Vector3(0.75f, 3.72f, -5.6f + i * 1.6f), new Vector3(0.75f, 4.06f, -5.6f + i * 1.6f), 0.08f, 0.05f, 7);
            m.Color = Rgba.Hex(0xb87333);
            m.Bar(new Vector3(0.75f, 4.08f, -5.8f), new Vector3(0.75f, 4.08f, 5.8f), 0.045f);
            Pantograph(m, 6.4f, false);
            Pantograph(m, -6.4f, true);

            // Transformer and underframe
            m.Sky = 0.6f;
            m.Color = Steel;
            m.BoxAt(0, 0.35f, 0, 2.5f, 0.75f, 4.0f, true);
            m.Color = Dark;
            m.BoxAt(0, 0.9f, 0, 2.7f, 0.14f, body * 2f, true);
            m.Sky = 1f;
            foreach (int d in new[] { -1, 1 }) Bogie(m, d * 5.7f, 0.546f, new[] { -1.85f, 0f, 1.85f }, true);
            return m;
        }

        private static void Pantograph(MeshData m, float z, bool raised)
        {
            m.Gloss = 0.3f;
            m.Color = Rgba.Hex(0x5b2e1f);
            foreach (int s in new[] { -1, 1 })
                foreach (int e in new[] { -1, 1 })
                    m.Cylinder(new Vector3(s * 0.5f, 3.72f, z + e * 0.6f), new Vector3(s * 0.5f, 4.0f, z + e * 0.6f), 0.08f, 0.06f, 7);
            m.Color = Rgba.Hex(0x9c2a22);
            foreach (int s in new[] { -1, 1 }) m.Bar(new Vector3(s * 0.5f, 4.02f, z - 0.75f), new Vector3(s * 0.5f, 4.02f, z + 0.75f), 0.06f);
            foreach (int e in new[] { -1, 1 }) m.Bar(new Vector3(-0.5f, 4.02f, z + e * 0.7f), new Vector3(0.5f, 4.02f, z + e * 0.7f), 0.06f);
            float top = raised ? 5.52f : 4.22f;
            float kneeY = raised ? 4.85f : 4.14f, kneeZ = z + (raised ? 1.0f : 1.35f);
            m.Bar(new Vector3(0, 4.05f, z - 0.55f), new Vector3(0, kneeY, kneeZ), 0.09f);
            foreach (int s in new[] { -1, 1 }) m.Bar(new Vector3(0, kneeY, kneeZ), new Vector3(s * 0.38f, top, z), 0.05f);
            m.Color = Dark;
            foreach (int e in new[] { -1, 1 })
            {
                m.Bar(new Vector3(-0.62f, top + 0.03f, z + e * 0.16f), new Vector3(0.62f, top + 0.03f, z + e * 0.16f), 0.05f);
                foreach (int s in new[] { -1, 1 }) m.Bar(new Vector3(s * 0.62f, top + 0.03f, z + e * 0.16f), new Vector3(s * 0.86f, top - 0.14f, z + e * 0.16f), 0.04f);
            }
        }

        private static MeshData Diesel(LocoSpec spec)
        {
            MeshData m = new MeshData();
            Rgba blue = Rgba.Hex(0x1f4f8f), cream = Rgba.Hex(0xe8dfc6), orange = Rgba.Hex(0xd9792b), grey = Rgba.Hex(0x55585a), roof = Rgba.Hex(0x6d7072);
            const float w = 1.56f, roofY = 3.82f;
            float body = spec.Length / 2f - 1.85f;     // where the noses begin
            float cabBack = body - 2.1f;               // cab rear wall

            m.Gloss = 0.5f;
            Vector2[] cab = Mirror(V(w - 0.08f, 0.98f), V(w, 1.12f), V(w, 1.25f), V(w, 1.72f), V(w, 2.16f), V(w, 3.35f), V(1.36f, 3.7f), V(0.9f, roofY), V(0, roofY + 0.04f));
            Rgba[] cabPaint = MirrorColors(grey, blue, blue, orange, blue, blue, roof, roof);
            foreach (int d in new[] { -1, 1 })
            {
                float a = d * cabBack, b = d * body;
                m.Extrude(cab, cabPaint, Math.Min(a, b), Math.Max(a, b), true, true, true, blue.Scale(0.8f));
                CabNose(m, d * body, d, w, roofY, blue, orange, blue, roof);
            }

            // Walkway, long hood and doors
            m.Gloss = 0.2f;
            m.Color = grey;
            m.Box(-w, w, 1.0f, 1.28f, -cabBack, cabBack, true);
            Vector2[] hood = Mirror(V(1.02f, 1.28f), V(1.02f, 1.74f), V(1.02f, 2.14f), V(1.02f, 3.35f), V(0.85f, 3.66f), V(0, 3.74f));
            m.Gloss = 0.45f;
            m.Extrude(hood, MirrorColors(blue, orange, blue, blue, roof), -cabBack, cabBack, false, false, false, blue);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 n = new Vector3(s, 0, 0);
                float x = s * 1.032f;
                int doors = 13;
                for (int i = 0; i < doors; i++)
                {
                    float zc = -cabBack + (i + 0.5f) * cabBack * 2f / doors;
                    m.Gloss = 0.2f;
                    m.Color = blue.Scale(0.72f);
                    Panel(m, x, n, zc - 0.5f, zc - 0.47f, 1.4f, 3.25f);
                    m.Color = Dark;
                    Panel(m, x, n, zc + 0.3f, zc + 0.36f, 2.2f, 2.42f);
                    if (i > 1 && i < 6) { m.Color = Dark; Panel(m, x, n, zc - 0.38f, zc + 0.2f, 2.5f, 3.2f); }
                }
                m.Gloss = 0.5f;
                m.Color = cream;
                for (int i = 0; i <= 10; i++)
                {
                    float z = -cabBack + i * cabBack * 2f / 10f;
                    m.Bar(new Vector3(s * (w - 0.04f), 1.28f, z), new Vector3(s * (w - 0.04f), 2.25f, z), 0.035f);
                }
                m.Bar(new Vector3(s * (w - 0.04f), 2.25f, -cabBack), new Vector3(s * (w - 0.04f), 2.25f, cabBack), 0.04f);
                m.Bar(new Vector3(s * (w - 0.04f), 1.8f, -cabBack), new Vector3(s * (w - 0.04f), 1.8f, cabBack), 0.03f);
                m.Color = White;
                m.Text("GHAT EXPRESS", new Vector3(x + s * 0.01f, 1.95f, 2.4f), new Vector3(0, 0, s), 0.2f);
            }

            // Radiator fans, exhaust, dynamic brake housing
            m.Gloss = 0.1f;
            m.Color = roof.Scale(0.85f);
            m.BoxAt(0, 3.6f, -4.7f, 2.3f, 0.36f, 4.0f);
            m.BoxAt(0, 3.6f, 3.6f, 1.9f, 0.3f, 2.2f);
            m.Color = Dark;
            for (int i = 0; i < 3; i++) m.Cylinder(new Vector3(0, 3.96f, -6.0f + i * 1.3f), new Vector3(0, 4.02f, -6.0f + i * 1.3f), 0.55f, 0.55f, 14);
            m.Cylinder(new Vector3(0, 3.7f, 0.6f), new Vector3(0, 4.05f, 0.6f), 0.3f, 0.26f, 10);

            m.Sky = 0.6f;
            m.Color = Steel;
            m.Cylinder(new Vector3(0, 0.72f, -2.2f), new Vector3(0, 0.72f, 2.2f), 0.62f, 0.62f, 14, true, true);
            m.BoxAt(0, 0.25f, 0, 2.5f, 0.75f, 3.8f, true);
            m.Color = Dark;
            m.BoxAt(0, 0.9f, 0, 2.7f, 0.12f, body * 2f, true);
            m.Sky = 1f;
            foreach (int d in new[] { -1, 1 }) Bogie(m, d * 6.6f, 0.546f, new[] { -1.85f, 0f, 1.85f }, true);
            return m;
        }

        /// <summary>Where the driver's eyes are: Indian drivers sit on the left.</summary>
        public static Vector3 DriverEye(LocoSpec spec)
        {
            return new Vector3(-0.62f, 2.92f, spec.Length / 2f - 1.85f - 0.25f);
        }

        /// <summary>The desk and window frame seen from the driver's seat. Origin is the driver's eye.</summary>
        public static MeshData CabInterior()
        {
            MeshData m = new MeshData();
            Rgba trim = Rgba.Hex(0x9db0a4), desk = Rgba.Hex(0x59645f), pale = Rgba.Hex(0xc5cfc2);
            // Eye is at x = -0.62 in the cab, so the cab spans x -0.9 .. +2.15 around it.
            const float l = -0.92f, r = 2.16f;
            m.Sky = 0.95f;
            m.Color = desk;
            m.Gloss = 0.15f;
            m.Quad(new Vector3(l, -0.52f, 0.55f), new Vector3(r, -0.52f, 0.55f), new Vector3(r, -0.44f, 1.2f), new Vector3(l, -0.44f, 1.2f), Vector3.Normalize(new Vector3(0, 1, -0.12f)));
            m.Quad(new Vector3(l, -1.4f, 0.55f), new Vector3(r, -1.4f, 0.55f), new Vector3(r, -0.52f, 0.55f), new Vector3(l, -0.52f, 0.55f), -Vector3.UnitZ);
            // Sloped instrument panel
            m.Color = desk.Scale(1.25f);
            m.Quad(new Vector3(-0.62f, -0.47f, 0.92f), new Vector3(0.72f, -0.47f, 0.92f), new Vector3(0.72f, -0.29f, 1.1f), new Vector3(-0.62f, -0.29f, 1.1f), Vector3.Normalize(new Vector3(0, 0.7f, -0.7f)));
            Vector3 pn = Vector3.Normalize(new Vector3(0, 0.7f, -0.7f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = new Vector3(-0.42f + i * 0.3f, -0.375f, 1.015f);
                m.Color = Black;
                m.Cylinder(c, c + pn * 0.012f, 0.085f, 0.085f, 18);
                m.Color = new Rgba(0.85f, 0.88f, 0.8f, 0.2f);
                m.Cylinder(c + pn * 0.012f, c + pn * 0.022f, 0.07f, 0.07f, 18);
                m.Color = new Rgba(0.8f, 0.12f, 0.08f, 0.45f);
                m.Bar(c + pn * 0.032f, c + pn * 0.032f + new Vector3(-0.035f + i * 0.02f, 0.03f, 0.03f), 0.008f);
            }
            // Levers and lamps
            m.Gloss = 0.5f;
            m.Color = Bright.Scale(0.8f);
            m.Bar(new Vector3(-0.72f, -0.5f, 0.75f), new Vector3(-0.72f, -0.32f, 0.72f), 0.025f);
            m.Bar(new Vector3(0.9f, -0.5f, 0.75f), new Vector3(0.9f, -0.32f, 0.72f), 0.025f);
            m.Color = Black;
            m.BoxAt(-0.72f, -0.33f, 0.72f, 0.09f, 0.05f, 0.05f, true);
            m.Color = Rgba.Hex(0xa3261f);
            m.BoxAt(0.9f, -0.33f, 0.72f, 0.09f, 0.05f, 0.05f, true);
            for (int i = 0; i < 6; i++)
            {
                m.Color = i % 3 == 0 ? new Rgba(0.1f, 0.6f, 0.2f, 0.8f) : i % 3 == 1 ? new Rgba(0.8f, 0.5f, 0.1f, 0.45f) : new Rgba(0.6f, 0.1f, 0.1f, 0.4f);
                m.BoxAt(1.1f + i * 0.09f, -0.475f, 0.95f, 0.05f, 0.03f, 0.05f);
            }

            // Window surround: pillars, centre post, header and side walls
            m.Gloss = 0.1f;
            m.Color = trim;
            FramePost(m, l, -0.46f, 1.32f, l + 0.10f, 0.42f, 0.75f, 0.09f);
            FramePost(m, r, -0.46f, 1.32f, r - 0.10f, 0.42f, 0.75f, 0.09f);
            FramePost(m, 0.62f, -0.46f, 1.32f, 0.62f, 0.42f, 0.75f, 0.055f);
            m.Color = trim.Scale(0.8f);
            m.Quad(new Vector3(l, 0.40f, 0.78f), new Vector3(r, 0.40f, 0.78f), new Vector3(r, 0.75f, 0.35f), new Vector3(l, 0.75f, 0.35f), Vector3.Normalize(new Vector3(0, -0.7f, -0.7f)));
            m.Quad(new Vector3(l, -0.46f, 1.3f), new Vector3(r, -0.46f, 1.3f), new Vector3(r, -0.40f, 1.27f), new Vector3(l, -0.40f, 1.27f), -Vector3.UnitZ);
            m.Color = pale.Scale(0.6f);
            foreach (float x in new[] { l, r })
            {
                Vector3 n = new Vector3(x < 0 ? 1 : -1, 0, 0);
                m.Quad(new Vector3(x, -1.5f, -0.9f), new Vector3(x, -1.5f, 1.3f), new Vector3(x, -0.47f, 1.3f), new Vector3(x, -0.47f, -0.9f), n);
                m.Quad(new Vector3(x, 0.3f, -0.9f), new Vector3(x, 0.3f, 0.85f), new Vector3(x, 0.8f, 0.4f), new Vector3(x, 0.8f, -0.9f), n);
                m.Quad(new Vector3(x, -0.47f, 0.42f), new Vector3(x, -0.47f, 1.3f), new Vector3(x, 0.32f, 0.85f), new Vector3(x, 0.32f, 0.42f), n);
            }
            return m;
        }

        private static void FramePost(MeshData m, float x0, float y0, float z0, float x1, float y1, float z1, float w)
        {
            m.Bar(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), w);
        }
    }
}
