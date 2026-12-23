using System;
using System.Numerics;

namespace RailGame.Core
{
    /// <summary>Reusable scenery pieces. Each is drawn in the mesh's current Frame.</summary>
    public static class Props
    {
        private static readonly Rgba[] Clothes =
        {
            Rgba.Hex(0xc8372d), Rgba.Hex(0xe0a526), Rgba.Hex(0x2f6fb0), Rgba.Hex(0x1f8a5b), Rgba.Hex(0xd45c8e),
            Rgba.Hex(0xf0ece0), Rgba.Hex(0x7a3f8f), Rgba.Hex(0xdd7430), Rgba.Hex(0x35424d), Rgba.Hex(0x9ec3d8)
        };

        public static readonly Rgba[] Walls =
        {
            Rgba.Hex(0xd9cdb0), Rgba.Hex(0xc9a98a), Rgba.Hex(0xb8c4b4), Rgba.Hex(0xc7b7c0), Rgba.Hex(0xd8b878),
            Rgba.Hex(0xa9bcc9), Rgba.Hex(0xcfc7bd), Rgba.Hex(0xc48f74), Rgba.Hex(0xb5b09f), Rgba.Hex(0xdad5c8)
        };

        public static void Person(MeshData m, float x, float y, float z, Rng r)
        {
            bool sari = r.Chance(0.42f);
            Rgba top = r.Pick(Clothes), skin = Rgba.Lerp(Rgba.Hex(0x6e4630), Rgba.Hex(0x9a6b4a), r.Next());
            float h = r.Range(0.92f, 1.06f);
            m.Gloss = 0;
            if (sari)
            {
                m.Color = top;
                m.Cylinder(new Vector3(x, y, z), new Vector3(x, y + 0.95f * h, z), 0.24f, 0.17f, 6, false);
                m.Color = top.Scale(0.85f);
                m.Cylinder(new Vector3(x, y + 0.95f * h, z), new Vector3(x, y + 1.42f * h, z), 0.17f, 0.19f, 6);
            }
            else
            {
                m.Color = r.Pick(new[] { Rgba.Hex(0x2e3440), Rgba.Hex(0x5a4a3a), Rgba.Hex(0x6d7278), Rgba.Hex(0xe4e0d4) });
                m.Cylinder(new Vector3(x, y, z), new Vector3(x, y + 0.85f * h, z), 0.13f, 0.17f, 6, false);
                m.Color = top;
                m.Cylinder(new Vector3(x, y + 0.82f * h, z), new Vector3(x, y + 1.42f * h, z), 0.18f, 0.21f, 6);
            }
            m.Color = skin;
            m.Cylinder(new Vector3(x, y + 1.42f * h, z), new Vector3(x, y + 1.62f * h, z), 0.09f, 0.1f, 6, false);
            m.Color = Rgba.Hex(0x1d1613);
            m.Cylinder(new Vector3(x, y + 1.6f * h, z), new Vector3(x, y + 1.72f * h, z), 0.115f, 0.07f, 6);
            if (r.Chance(0.3f))
            {
                m.Color = r.Pick(Clothes).Scale(0.7f);
                m.BoxAt(x + 0.38f, y, z, 0.3f, 0.45f, 0.5f);
            }
        }

        public static void BroadTree(MeshData m, float scale, int seed, bool detailed)
        {
            Rng r = new Rng(seed);
            float h = r.Range(3.2f, 5f) * scale;
            m.Gloss = 0;
            m.Color = Rgba.Hex(0x5b4636);
            m.Cylinder(new Vector3(0, -1f, 0), new Vector3(r.Range(-0.3f, 0.3f), h, r.Range(-0.3f, 0.3f)), 0.26f * scale, 0.15f * scale, detailed ? 6 : 4, false);
            Rgba leaf = Rgba.Lerp(Rgba.Hex(0x35532a), Rgba.Hex(0x647f34), r.Next());
            if (r.Chance(0.02f)) leaf = r.Pick(new[] { Rgba.Hex(0xb8452b), Rgba.Hex(0xc77f9a) });   // gulmohar, bougainvillea
            int n = detailed ? r.Int(4, 7) : 2;
            for (int i = 0; i < n; i++)
            {
                m.Color = leaf.Scale(r.Range(0.85f, 1.15f));
                float a = i * 2.4f + r.Next(), d = (i == 0 ? 0f : r.Range(0.9f, 1.9f)) * scale;
                float rad = r.Range(1.5f, 2.3f) * scale * (detailed ? 1f : 1.35f);
                m.Blob(new Vector3((float)Math.Cos(a) * d, h + r.Range(0f, 1.5f) * scale, (float)Math.Sin(a) * d), new Vector3(rad, rad * 0.78f, rad), seed + i * 13);
            }
        }

        public static void Palm(MeshData m, float scale, int seed)
        {
            Rng r = new Rng(seed);
            float h = r.Range(7f, 11f) * scale;
            Vector3 lean = new Vector3(r.Range(-1.4f, 1.4f), 0, r.Range(-1.4f, 1.4f));
            m.Gloss = 0;
            m.Color = Rgba.Hex(0x7b6a55);
            Vector3 prev = new Vector3(0, -0.5f, 0);
            for (int i = 1; i <= 4; i++)
            {
                float t = i / 4f;
                Vector3 p = new Vector3(lean.X * t * t, h * t, lean.Z * t * t);
                m.Cylinder(prev, p, 0.2f - 0.02f * i, 0.18f - 0.02f * i, 5, false);
                prev = p;
            }
            Rgba leaf = Rgba.Lerp(Rgba.Hex(0x4f7430), Rgba.Hex(0x7d9440), r.Next());
            for (int i = 0; i < 13; i++)
            {
                float a = i * 0.4833f * 2f + r.Range(-0.2f, 0.2f), len = r.Range(2.6f, 3.6f) * scale, rise = r.Range(-0.1f, 1.1f);
                Vector3 d = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)), w = new Vector3(-d.Z, 0, d.X) * 0.27f * scale;
                Vector3 p1 = prev + d * len * 0.42f + Vector3.UnitY * (rise * 0.62f) * scale;
                Vector3 p2 = prev + d * len * 0.8f + Vector3.UnitY * (rise * 0.5f - 0.45f) * scale;
                Vector3 tip = prev + d * len + Vector3.UnitY * (rise * 0.2f - 1.25f) * scale;
                m.Color = leaf.Scale(r.Range(0.75f, 1.1f));
                m.Sheet(prev, p1 - w, p2 - w * 0.8f, p2 + w * 0.8f);
                m.Sheet(prev, p1 - w, p2 + w * 0.8f, p1 + w);
                m.Sheet(p2 - w * 0.8f, tip, tip, p2 + w * 0.8f);
            }
            m.Color = Rgba.Hex(0x7d6a2c);
            for (int i = 0; i < 3; i++) m.BoxAt(prev.X + r.Range(-0.3f, 0.3f), prev.Y - 0.4f, prev.Z + r.Range(-0.3f, 0.3f), 0.26f, 0.28f, 0.26f);
        }

        public static void Bush(MeshData m, float scale, int seed)
        {
            Rng r = new Rng(seed);
            m.Gloss = 0;
            m.Color = Rgba.Lerp(Rgba.Hex(0x4a6a2e), Rgba.Hex(0x7f8a45), r.Next());
            m.Blob(new Vector3(0, 0.35f * scale, 0), new Vector3(1.1f, 0.75f, 1.0f) * scale, seed);
        }

        /// <summary>Multi-storey block. Walls use the facade texture: one UV unit = one bay by one floor.</summary>
        public static void Building(MeshData walls, MeshData solid, Frame f, float w, float d, int floors, int seed, bool shops)
        {
            Rng r = new Rng(seed);
            const float floorH = 3.1f, bay = 3.3f;
            float h = floors * floorH;
            walls.Frame = solid.Frame = f;
            Rgba tint = r.Pick(Walls).Scale(r.Range(0.82f, 1.04f));
            walls.Color = tint;
            float ou = r.Int(0, 4), ov = r.Int(0, 4);
            Wall(walls, new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0, -d / 2), h, -Vector3.UnitZ, bay, ou, ov, floors);
            Wall(walls, new Vector3(w / 2, 0, d / 2), new Vector3(-w / 2, 0, d / 2), h, Vector3.UnitZ, bay, ou + 1, ov, floors);
            Wall(walls, new Vector3(-w / 2, 0, d / 2), new Vector3(-w / 2, 0, -d / 2), h, -Vector3.UnitX, bay, ou + 2, ov, floors);
            Wall(walls, new Vector3(w / 2, 0, -d / 2), new Vector3(w / 2, 0, d / 2), h, Vector3.UnitX, bay, ou + 3, ov, floors);

            solid.Gloss = 0;
            solid.Color = Rgba.Hex(0x7a746a);
            solid.Box(-w / 2 - 0.15f, w / 2 + 0.15f, -4f, 0.02f, -d / 2 - 0.15f, d / 2 + 0.15f);
            solid.Color = Rgba.Hex(0x8d877b).Scale(r.Range(0.85f, 1.05f));
            solid.Quad(new Vector3(-w / 2, h, -d / 2), new Vector3(w / 2, h, -d / 2), new Vector3(w / 2, h, d / 2), new Vector3(-w / 2, h, d / 2), Vector3.UnitY);
            solid.Color = tint.Scale(0.88f);
            const float t = 0.2f, ph = 0.95f;
            solid.Box(-w / 2 - 0.1f, w / 2 + 0.1f, h - 0.15f, h + ph, -d / 2 - 0.1f, -d / 2 + t);
            solid.Box(-w / 2 - 0.1f, w / 2 + 0.1f, h - 0.15f, h + ph, d / 2 - t, d / 2 + 0.1f);
            solid.Box(-w / 2 - 0.1f, -w / 2 + t, h - 0.15f, h + ph, -d / 2, d / 2);
            solid.Box(w / 2 - t, w / 2 + 0.1f, h - 0.15f, h + ph, -d / 2, d / 2);
            // Stair head and the black water tanks seen on every Indian roof
            solid.Color = tint.Scale(0.95f);
            solid.BoxAt(r.Range(-w / 4, w / 4), h, r.Range(-d / 5, d / 5), 3.2f, 2.6f, 3.6f);
            solid.Color = Rgba.Hex(0x1f2022);
            int tanks = r.Int(1, 4);
            for (int i = 0; i < tanks; i++)
            {
                float x = -w / 2 + 1.6f + i * 1.7f, z = d / 2 - 1.8f;
                solid.Cylinder(new Vector3(x, h + 0.5f, z), new Vector3(x, h + 1.8f, z), 0.65f, 0.6f, 8);
            }
            // Slab lines
            solid.Color = tint.Scale(0.72f);
            for (int i = 1; i < floors; i += floors > 10 ? 4 : 1)
                solid.Box(-w / 2 - 0.12f, w / 2 + 0.12f, i * floorH - 0.09f, i * floorH + 0.09f, -d / 2 - 0.12f, d / 2 + 0.12f);
            if (!shops) return;
            for (float x = -w / 2 + 1.9f; x < w / 2 - 1.5f; x += 3.6f)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = s * (d / 2 + 0.05f);
                    solid.Color = r.Pick(Clothes).WithGlow(0.35f);
                    solid.BoxAt(x, 2.5f, z, 3.3f, 0.75f, 0.2f, true);
                    solid.Color = Rgba.Hex(0x4a4238).WithGlow(0.18f);
                    solid.BoxAt(x, 0f, z, 2.9f, 2.4f, 0.06f);
                }
        }

        private static void Wall(MeshData m, Vector3 a, Vector3 b, float h, Vector3 n, float bay, float u0, float v0, int floors)
        {
            float bays = Math.Max(1f, (float)Math.Round(Vector3.Distance(a, b) / bay));
            Vector3 up = Vector3.UnitY * h;
            float keep = m.Sky;
            int i = m.VertexCount;
            m.QuadUv(a, b, b + up, a + up, n, new Vector2(u0, v0), new Vector2(u0 + bays, v0), new Vector2(u0 + bays, v0 + floors), new Vector2(u0, v0 + floors));
            // Darken the base a little: cheap ambient occlusion
            for (int k = 0; k < 2; k++) m.Extras[i + k] = new Vector2(0.25f, 0.7f);
            m.Sky = keep;
        }

        /// <summary>Single-storey home with a tin or tarpaulin roof.</summary>
        public static void Shed(MeshData m, float w, float d, Rng r)
        {
            float h = r.Range(2.3f, 2.9f) * (r.Chance(0.3f) ? 1.9f : 1f);
            m.Gloss = 0;
            m.Color = r.Pick(new[] { Rgba.Hex(0x9c8f7d), Rgba.Hex(0x7fa3b0), Rgba.Hex(0xb58a6b), Rgba.Hex(0x8ea38a), Rgba.Hex(0xb4a68d), Rgba.Hex(0xa86f5a) });
            m.Box(-w / 2, w / 2, -1.5f, h, -d / 2, d / 2);
            m.Color = r.Pick(new[] { Rgba.Hex(0x7d8286), Rgba.Hex(0x2f62a8), Rgba.Hex(0x7a4b38), Rgba.Hex(0x8f9290), Rgba.Hex(0x5c5a56) });
            float o = 0.35f, rise = r.Range(0.2f, 0.7f);
            Vector3 a = new Vector3(-w / 2 - o, h, -d / 2 - o), b = new Vector3(w / 2 + o, h, -d / 2 - o);
            Vector3 c = new Vector3(w / 2 + o, h + rise, d / 2 + o), e = new Vector3(-w / 2 - o, h + rise, d / 2 + o);
            m.Sheet(a, b, c, e);
            m.Color = r.Pick(Clothes).Scale(0.8f).WithGlow(0.12f);
            foreach (int s in new[] { -1, 1 }) m.BoxAt(r.Range(-w / 4, w / 4), 0, s * d / 2, 0.85f, 1.9f, 0.08f);
            m.Color = new Rgba(0.35f, 0.28f, 0.16f, 0.5f);
            foreach (int s in new[] { -1, 1 }) m.BoxAt(s * w / 2, 1.1f, r.Range(-d / 4, d / 4), 0.06f, 0.7f, 0.8f);
        }

        public static void Hut(MeshData m, Rng r)
        {
            float w = r.Range(4.5f, 7f), d = r.Range(4f, 5f), h = 2.3f, e = 0.7f, top = h + r.Range(1.6f, 2.2f);
            m.Gloss = 0;
            m.Color = r.Pick(new[] { Rgba.Hex(0xb99a72), Rgba.Hex(0xd6cbb2), Rgba.Hex(0x8fb0b5), Rgba.Hex(0xc9a37c) });
            m.Box(-w / 2, w / 2, -1.5f, h, -d / 2, d / 2);
            GableRoof(m, w + e * 2, d + e * 2, h - 0.15f, top, r.Chance(0.6f) ? Rgba.Hex(0x9a4a30) : Rgba.Hex(0x8a7448));
            m.Color = Rgba.Hex(0x4a3526);
            m.BoxAt(0, 0, -d / 2, 1f, 1.95f, 0.1f);
            m.Color = new Rgba(0.35f, 0.28f, 0.16f, 0.5f);
            foreach (int s in new[] { -1, 1 }) m.BoxAt(s * w * 0.32f, 1f, -d / 2, 0.8f, 0.75f, 0.08f);
        }

        public static void GableRoof(MeshData m, float w, float d, float y0, float y1, Rgba c)
        {
            m.Color = c;
            Vector3 a = new Vector3(-w / 2, y0, -d / 2), b = new Vector3(w / 2, y0, -d / 2), p = new Vector3(-w / 2, y1, 0), q = new Vector3(w / 2, y1, 0);
            Vector3 e = new Vector3(-w / 2, y0, d / 2), f = new Vector3(w / 2, y0, d / 2);
            m.Sheet(a, b, q, p);
            m.Sheet(e, f, q, p);
            m.Color = c.Scale(1.1f);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 n = new Vector3(s, 0, 0);
                float x = s * (w / 2 - 0.7f);
                int i = m.Add(new Vector3(x, y0, -d / 2 + 0.4f), n);
                m.Add(new Vector3(x, y0, d / 2 - 0.4f), n);
                m.Add(new Vector3(x, y1 - 0.2f, 0), n);
                m.Tri(i, i + 1, i + 2);
            }
        }

        public static void AutoRickshaw(MeshData m)
        {
            m.Gloss = 0.4f;
            m.Color = Rgba.Hex(0x1f1f1f);
            foreach (int s in new[] { -1, 1 }) m.Cylinder(new Vector3(s * 0.55f, 0.22f, -0.75f), new Vector3(s * 0.65f, 0.22f, -0.75f), 0.22f, 0.22f, 8, true, true);
            m.Cylinder(new Vector3(-0.06f, 0.22f, 1.05f), new Vector3(0.06f, 0.22f, 1.05f), 0.22f, 0.22f, 8, true, true);
            m.Color = Rgba.Hex(0x1c1d1e);
            m.Box(-0.65f, 0.65f, 0.25f, 0.95f, -1.2f, 0.55f);
            m.Color = Rgba.Hex(0xe0b01f);
            Vector2[] top = { new Vector2(-0.66f, 0.95f), new Vector2(-0.64f, 1.5f), new Vector2(-0.45f, 1.72f), new Vector2(0.45f, 1.72f), new Vector2(0.64f, 1.5f), new Vector2(0.66f, 0.95f) };
            m.Extrude(top, new[] { Rgba.Hex(0x1c1d1e), Rgba.Hex(0xe0b01f), Rgba.Hex(0xe0b01f), Rgba.Hex(0xe0b01f), Rgba.Hex(0x1c1d1e) }, -1.2f, 0.5f, false, true, false, Rgba.Hex(0xe0b01f));
            m.Color = Rgba.Hex(0xe0b01f);
            m.Box(-0.4f, 0.4f, 0.35f, 0.95f, 0.5f, 1.25f);
            m.Color = Rgba.Hex(0x2a3a42);
            m.Quad(new Vector3(-0.6f, 0.95f, 0.75f), new Vector3(0.6f, 0.95f, 0.75f), new Vector3(0.5f, 1.65f, 0.5f), new Vector3(-0.5f, 1.65f, 0.5f), Vector3.Normalize(new Vector3(0, 0.35f, 1)));
            m.Color = new Rgba(1, 0.95f, 0.8f, 0.5f);
            m.BoxAt(0, 0.72f, 1.26f, 0.2f, 0.16f, 0.05f);
        }

        public static void Truck(MeshData m, int seed)
        {
            Rng r = new Rng(seed);
            m.Gloss = 0.3f;
            m.Color = Rgba.Hex(0x1f1f1f);
            foreach (float z in new[] { -2.4f, -1.4f, 1.9f })
                foreach (int s in new[] { -1, 1 }) m.Cylinder(new Vector3(s * 0.85f, 0.5f, z), new Vector3(s * 1.15f, 0.5f, z), 0.5f, 0.5f, 10, true, true);
            m.Color = r.Pick(new[] { Rgba.Hex(0xd9792b), Rgba.Hex(0xb3261f), Rgba.Hex(0x2f62a8) });
            m.Box(-1.15f, 1.15f, 0.7f, 2.7f, 1.3f, 2.9f);
            m.Box(-1.2f, 1.2f, 0.95f, 1.15f, -3.3f, 1.3f, true);
            m.Color = Rgba.Hex(0xc79a3a);
            m.Box(-1.2f, 1.2f, 1.15f, 2.6f, -3.3f, 1.1f);
            m.Color = Rgba.Hex(0x8d6b3f);
            m.Box(-1.05f, 1.05f, 2.6f, 2.9f, -3.1f, 0.9f);
            m.Color = Rgba.Hex(0x2a3a42);
            m.Box(-1.0f, 1.0f, 1.75f, 2.4f, 2.9f, 2.92f);
            m.Color = Rgba.Hex(0xe0b01f);
            m.Box(-1.1f, 1.1f, 2.7f, 3.0f, 1.5f, 2.6f);
            m.Color = new Rgba(1, 0.95f, 0.8f, 0.5f);
            foreach (int s in new[] { -1, 1 }) m.BoxAt(s * 0.85f, 1.0f, 2.92f, 0.25f, 0.2f, 0.05f);
        }

        public static void Lamp(MeshData m, float x, float y, float z, float h, float arm)
        {
            m.Gloss = 0.3f;
            m.Color = Rgba.Hex(0x4e5b55);
            m.Bar(new Vector3(x, y, z), new Vector3(x, y + h, z), 0.09f);
            m.Bar(new Vector3(x, y + h, z), new Vector3(x + arm, y + h + 0.1f, z), 0.06f);
            m.Color = new Rgba(1f, 0.92f, 0.7f, 0.5f);
            m.BoxAt(x + arm, y + h - 0.02f, z, 0.45f, 0.1f, 0.2f, true);
        }

        public static void Dome(MeshData m, float x, float y, float z, float r, float squash, Rgba c)
        {
            m.Color = c;
            const int rings = 5, seg = 12;
            for (int i = 0; i < rings; i++)
            {
                float a0 = i * (float)Math.PI / 2 / rings, a1 = (i + 1) * (float)Math.PI / 2 / rings;
                m.Cylinder(new Vector3(x, y + (float)Math.Sin(a0) * r * squash, z), new Vector3(x, y + (float)Math.Sin(a1) * r * squash, z),
                    (float)Math.Cos(a0) * r, Math.Max(0.02f, (float)Math.Cos(a1) * r), seg, false);
            }
            m.Cylinder(new Vector3(x, y + r * squash, z), new Vector3(x, y + r * squash + r * 0.5f, z), r * 0.05f, 0.01f, 5, false);
        }
    }
}
