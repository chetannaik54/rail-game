using System;
using System.Numerics;

namespace RailGame.Core
{
    /// <summary>Ground shape and colour around the line, as pure functions of position.</summary>
    public sealed class GroundShape
    {
        private readonly Route _r;
        public GroundShape(Route r) { _r = r; }

        public const float Formation = -0.78f;     // ground level under the ballast, relative to rail top

        private static float CityWeight(float s) { return Math.Max(1f - MathUtil.Smooth(2300, 3000, s), MathUtil.Smooth(12800, 13400, s)); }
        private static float SuburbWeight(float s) { return Math.Max(1f - MathUtil.Smooth(3700, 4250, s), MathUtil.Smooth(12300, 12700, s)); }

        /// <summary>Half width of level ground either side of the corridor centre.</summary>
        private float Flat(float s)
        {
            float f = 8f + 6f * SuburbWeight(s);
            foreach (Station st in _r.Stations) f = Math.Max(f, 8f + 30f * MathUtil.Window(s, st.Start - 10, st.End + 10, 60f));
            foreach (float c in _r.LevelCrossings) f = Math.Max(f, 8f + 50f * MathUtil.Window(s, c - 12, c + 12, 40f));
            return f;
        }

        private float TunnelWeight(float s)
        {
            float w = 0;
            foreach (Interval t in _r.Tunnels) w = Math.Max(w, MathUtil.Window(s, t.A + 12, t.B - 12, 46f));
            return w;
        }

        /// <summary>Height relative to rail top. "covered" gives the hill above a tunnel instead of the cutting.</summary>
        public float Height(float s, float lat, Vector3 world, bool covered)
        {
            float rel = lat - Route.CorridorCentre, a = Math.Abs(rel);
            float city = CityWeight(s), suburb = SuburbWeight(s), ghat = _r.GhatWeight(s);

            float amp = MathUtil.Lerp(MathUtil.Lerp(5.5f, 1.6f, suburb), 0.5f, city) + 8f * ghat;
            float y = -0.95f + (MathUtil.Fbm(world.X / 95f, world.Z / 95f, 3, 3) - 0.5f) * amp;

            float hills = MathUtil.Lerp(MathUtil.Lerp(75f, 40f, suburb), 6f, city) + 150f * ghat;
            y += MathUtil.Smooth(220f, 1000f, a) * hills * (0.15f + 1.1f * MathUtil.Fbm(world.X / 420f, world.Z / 420f, 3, 41));

            if (ghat > 0f)
            {
                float rough = 0.75f + 0.6f * MathUtil.Fbm(world.X / 60f, world.Z / 60f, 2, 77);
                float side = rel < 0f
                    ? 95f * (1f - (float)Math.Exp(-a / 105f)) * rough
                    : -72f * (1f - (float)Math.Exp(-a / 95f)) * rough + MathUtil.Smooth(260f, 620f, a) * 130f;
                y += side * ghat;
            }

            float tunnel = TunnelWeight(s);
            if (tunnel > 0f)
            {
                float rough = MathUtil.Fbm(world.X / 40f, world.Z / 40f, 3, 91) * 9f;
                float spur = 21f + rough + (rel < 0f ? 0.32f * Math.Min(a, 220f) : -0.42f * Math.Max(0f, Math.Min(a, 200f) - 22f));
                y = MathUtil.Lerp(y, spur, tunnel);
            }

            y -= _r.Depth(s) * MathUtil.Lerp(1f, 0.55f, MathUtil.Smooth(60f, 400f, a));
            if (covered) return y;

            float flat = Flat(s);
            float ease = MathUtil.Lerp(34f, 17f, ghat);
            return MathUtil.Lerp(Formation - _r.Depth(s), y, MathUtil.Smooth(flat, flat + ease, a));
        }

        public Vector3 Point(float s, float lat, bool covered, out float height)
        {
            TrackPoint tp = _r.Sample(s);
            // On the inside of a curve the strip would fold over itself, so pull it in.
            if (Math.Abs(tp.Curvature) > 1e-5f)
            {
                float limit = 0.82f / Math.Abs(tp.Curvature);
                if (tp.Curvature > 0 && lat > limit) lat = limit;
                if (tp.Curvature < 0 && lat < -limit) lat = -limit;
            }
            Vector3 p = tp.Position + tp.Right * lat;
            height = Height(s, lat, p, covered);
            p.Y += height;
            return p;
        }

        public Rgba Colour(float s, float lat, Vector3 world, Vector3 normal, float height)
        {
            float a = Math.Abs(lat - Route.CorridorCentre);
            float city = CityWeight(s), suburb = SuburbWeight(s), ghat = _r.GhatWeight(s);
            float n = MathUtil.Fbm(world.X / 38f, world.Z / 38f, 3, 7);
            float big = MathUtil.Fbm(world.X / 210f, world.Z / 210f, 2, 19);

            Rgba grass = Rgba.Lerp(Rgba.Hex(0x546434), Rgba.Hex(0x89834c), MathUtil.Smooth(0.3f, 0.75f, n));
            Rgba soil = Rgba.Lerp(Rgba.Hex(0x8c6e4c), Rgba.Hex(0x7d4f38), MathUtil.Smooth(0.35f, 0.65f, big));
            Rgba c = Rgba.Lerp(grass, soil, MathUtil.Smooth(0.52f, 0.72f, n) * 0.6f);

            // Patchwork of fields in open country
            float open = (1f - suburb) * (1f - ghat) * MathUtil.Smooth(16f, 26f, a) * (1f - MathUtil.Smooth(420f, 800f, a));
            if (open > 0f)
            {
                int fx = (int)Math.Floor(s / 44f + (lat > 0 ? 0.37f : 0f)), fy = (int)Math.Floor(lat / 58f);
                float pick = MathUtil.Hash01(fx, fy, 23);
                Rgba f = pick < 0.34f ? Rgba.Hex(0x778e40) : pick < 0.58f ? Rgba.Hex(0x4e6a38) : pick < 0.76f ? Rgba.Hex(0x87694a) : Rgba.Hex(0xb09a5a);
                c = Rgba.Lerp(c, f, open * 0.85f);
            }

            Rgba lush = Rgba.Lerp(Rgba.Hex(0x3b4f2a), Rgba.Hex(0x667240), n);
            c = Rgba.Lerp(c, lush, ghat * 0.9f);
            Rgba dust = Rgba.Lerp(Rgba.Hex(0x857c6c), Rgba.Hex(0x665f4d), n);
            c = Rgba.Lerp(c, dust, Math.Max(city * 0.9f, suburb * 0.45f));

            Rgba rock = Rgba.Lerp(Rgba.Hex(0x6a5f54), Rgba.Hex(0x4c453f), n);
            c = Rgba.Lerp(c, rock, (1f - MathUtil.Smooth(0.52f, 0.78f, normal.Y)) * 0.92f);

            // Oily, dusty strip beside the ballast
            c = Rgba.Lerp(Rgba.Hex(0x6b5d4d), c, MathUtil.Smooth(6.5f, 12f, a));
            if (_r.Creek.Overlaps(s - 20, s + 20) && height < -4.5f) c = Rgba.Lerp(c, Rgba.Hex(0x4a4a38), 0.8f);
            return c;
        }
    }
}
