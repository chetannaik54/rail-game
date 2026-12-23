using System;
using System.Numerics;

namespace RailGame.Core
{
    /// <summary>Linear RGB colour. A is "glow": up to 0.5 lights up only at night, above 0.5 is always lit.</summary>
    public struct Rgba
    {
        public float R, G, B, A;

        public Rgba(float r, float g, float b, float a = 0f) { R = r; G = g; B = b; A = a; }

        public static Rgba Hex(int rgb, float glow = 0f)
        {
            return new Rgba(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, glow);
        }

        public Rgba Scale(float k) { return new Rgba(R * k, G * k, B * k, A); }

        public Rgba WithGlow(float a) { return new Rgba(R, G, B, a); }

        public static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            t = MathUtil.Clamp01(t);
            return new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        }
    }

    /// <summary>Position plus an orthonormal basis (Unity convention: X right, Y up, Z forward).</summary>
    public struct Frame
    {
        public Vector3 Origin, Right, Up, Forward;

        public static readonly Frame Identity = new Frame
        {
            Origin = Vector3.Zero, Right = Vector3.UnitX, Up = Vector3.UnitY, Forward = Vector3.UnitZ
        };

        public Vector3 Point(Vector3 p) { return Origin + Right * p.X + Up * p.Y + Forward * p.Z; }

        public Vector3 Dir(Vector3 d) { return Right * d.X + Up * d.Y + Forward * d.Z; }

        /// <summary>A child frame at a local offset, turned about the local up axis.</summary>
        public Frame At(float x, float y, float z, float yaw = 0f)
        {
            float c = (float)Math.Cos(yaw), s = (float)Math.Sin(yaw);
            return new Frame
            {
                Origin = Point(new Vector3(x, y, z)),
                Right = Right * c - Forward * s,
                Up = Up,
                Forward = Forward * c + Right * s
            };
        }

        /// <summary>Same position and heading, but standing vertically (used for buildings on a gradient).</summary>
        public Frame Upright()
        {
            Vector3 f = Vector3.Normalize(new Vector3(Forward.X, 0, Forward.Z));
            return new Frame { Origin = Origin, Forward = f, Up = Vector3.UnitY, Right = Vector3.Cross(Vector3.UnitY, f) };
        }
    }

    public static class MathUtil
    {
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        public static float Smooth(float edge0, float edge1, float x)
        {
            float t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static float MoveTowards(float v, float target, float step)
        {
            return Math.Abs(target - v) <= step ? target : v + Math.Sign(target - v) * step;
        }

        /// <summary>1 inside [a, b], easing to 0 over "ramp" metres outside it.</summary>
        public static float Window(float x, float a, float b, float ramp)
        {
            return Smooth(a - ramp, a, x) * (1f - Smooth(b, b + ramp, x));
        }

        public static uint Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(seed * 2147483647 + 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                return h ^ (h >> 15);
            }
        }

        public static float Hash01(int x, int y, int seed = 0) { return (Hash(x, y, seed) & 0xFFFFFF) / 16777216f; }

        /// <summary>Smooth value noise in 0..1.</summary>
        public static float Noise(float x, float y, int seed = 0)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Hash01(xi, yi, seed), b = Hash01(xi + 1, yi, seed);
            float c = Hash01(xi, yi + 1, seed), d = Hash01(xi + 1, yi + 1, seed);
            return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fy);
        }

        public static float Fbm(float x, float y, int octaves, int seed = 0)
        {
            float sum = 0, amp = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, seed + i * 17) * amp;
                total += amp;
                amp *= 0.5f;
                x *= 2.03f;
                y *= 2.03f;
            }
            return sum / total;
        }
    }

    /// <summary>Small deterministic generator, so a chunk always rebuilds identically on every device.</summary>
    public sealed class Rng
    {
        private uint _s;
        public Rng(int seed) { _s = MathUtil.Hash(seed, 977, 31) | 1u; }

        public float Next()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            return (_s & 0xFFFFFF) / 16777216f;
        }

        public float Range(float a, float b) { return a + (b - a) * Next(); }
        public int Int(int a, int bExclusive) { return a + Math.Min(bExclusive - a - 1, (int)(Next() * (bExclusive - a))); }
        public bool Chance(float p) { return Next() < p; }
        public T Pick<T>(T[] items) { return items[Int(0, items.Length)]; }
    }
}
