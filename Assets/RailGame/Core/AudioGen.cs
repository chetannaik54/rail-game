using System;

namespace RailGame.Core
{
    /// <summary>Every sound in the game, synthesised as mono samples. Loops are cross-faded so they repeat cleanly.</summary>
    public static class AudioGen
    {
        public const int Rate = 24000;

        private static float[] Loop(float seconds, Func<float, float> f)
        {
            int n = (int)(seconds * Rate), fade = Rate / 8;
            float[] raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)Rate);
            float[] o = new float[n];
            Array.Copy(raw, o, n);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                o[i] = raw[i] * (float)Math.Sqrt(t) + raw[n + i] * (float)Math.Sqrt(1f - t);
            }
            return Normalise(o, 0.8f);
        }

        private static float[] Normalise(float[] o, float peak)
        {
            float m = 1e-6f;
            foreach (float v in o) m = Math.Max(m, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] *= peak / m;
            return o;
        }

        private static float Sin(float t, float hz) { return (float)Math.Sin(t * hz * Math.PI * 2.0); }

        /// <summary>Noise through a one-pole low-pass and high-pass.</summary>
        private static Func<float> Filtered(int seed, float lowHz, float highHz)
        {
            Rng r = new Rng(seed);
            float lp = 0, hp = 0;
            float a = 1f - (float)Math.Exp(-2 * Math.PI * lowHz / Rate), b = 1f - (float)Math.Exp(-2 * Math.PI * highHz / Rate);
            return () =>
            {
                lp += (r.Next() * 2f - 1f - lp) * a;
                hp += (lp - hp) * b;
                return lp - hp;
            };
        }

        /// <summary>Wheels on rail.</summary>
        public static float[] Rolling()
        {
            Func<float> low = Filtered(1, 260, 40), high = Filtered(2, 2600, 900);
            return Loop(3f, t => low() * 3f + high() * 0.28f * (0.8f + 0.2f * Sin(t, 3f)));
        }

        /// <summary>Traction motors and inverters; pitch follows speed.</summary>
        public static float[] Motor()
        {
            Func<float> n = Filtered(3, 900, 200);
            return Loop(2f, t => Sin(t, 110) * 0.5f + Sin(t, 220) * 0.35f + Sin(t, 331) * 0.18f + Sin(t, 880) * 0.10f * (0.7f + 0.3f * Sin(t, 6)) + n() * 0.35f);
        }

        public static float[] Diesel()
        {
            Func<float> n = Filtered(4, 700, 60);
            return Loop(2f, t =>
            {
                float beat = 0;
                for (int i = 0; i < 4; i++)
                {
                    float p = t * 10f + i * 0.25f + 0.013f * i;
                    p -= (float)Math.Floor(p);
                    beat += (float)Math.Exp(-p * 9f) * (float)Math.Sin(p * 34f);
                }
                return beat * 0.7f + n() * 0.9f + Sin(t, 40) * 0.3f;
            });
        }

        /// <summary>Two-tone air horn.</summary>
        public static float[] Horn()
        {
            Func<float> n = Filtered(5, 3000, 800);
            return Loop(1.5f, t =>
            {
                float v = 0;
                foreach (float f in new[] { 311f, 392f })
                    for (int h = 1; h <= 7; h++) v += Sin(t + 0.0006f * Sin(t, 5.5f) / h, f * h) / (float)Math.Pow(h, 0.85);
                return (float)Math.Tanh(v * 0.55f) + n() * 0.06f;
            });
        }

        /// <summary>A bogie crossing a rail joint: two quick knocks.</summary>
        public static float[] Clack()
        {
            float[] o = new float[(int)(0.34f * Rate)];
            Func<float> n = Filtered(6, 1500, 150);
            foreach (float at in new[] { 0f, 0.13f })
                for (int i = (int)(at * Rate); i < o.Length; i++)
                {
                    float t = i / (float)Rate - at;
                    o[i] += (float)Math.Exp(-t * 48f) * (Sin(t, 92) * 0.8f + n() * 2.2f) + (float)Math.Exp(-t * 90f) * Sin(t, 640) * 0.16f;
                }
            return Normalise(o, 0.85f);
        }

        public static float[] Rain()
        {
            Func<float> a = Filtered(7, 5200, 700), b = Filtered(8, 420, 60);
            return Loop(3f, t => a() + b() * 0.6f);
        }

        public static float[] Brake()
        {
            Func<float> hiss = Filtered(9, 6500, 2200);
            return Loop(1.6f, t => hiss() * 0.8f + (Sin(t, 1720) + Sin(t, 1733) * 0.8f) * 0.10f * (0.6f + 0.4f * Sin(t, 7f)));
        }

        /// <summary>Station chime: three soft bells, an original phrase.</summary>
        public static float[] Chime()
        {
            float[] o = new float[(int)(2.4f * Rate)], notes = { 784f, 659f, 988f };
            for (int k = 0; k < notes.Length; k++)
                for (int i = (int)(k * 0.42f * Rate); i < o.Length; i++)
                {
                    float t = i / (float)Rate - k * 0.42f;
                    o[i] += (float)Math.Exp(-t * 2.6f) * Math.Min(1f, t * 200f) * (Sin(t, notes[k]) + 0.35f * Sin(t, notes[k] * 2.01f) + 0.15f * Sin(t, notes[k] * 3.02f));
                }
            return Normalise(o, 0.6f);
        }

        /// <summary>Short buzz used for warnings.</summary>
        public static float[] Alert()
        {
            float[] o = new float[(int)(0.5f * Rate)];
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)Rate;
                float gate = t % 0.25f < 0.16f ? 1f : 0f;
                o[i] = gate * (float)Math.Tanh(Sin(t, 620) * 2f + Sin(t, 930)) * Math.Min(1f, (0.5f - t) * 20f);
            }
            return Normalise(o, 0.5f);
        }
    }
}
