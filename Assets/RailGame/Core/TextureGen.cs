using System;

namespace RailGame.Core
{
    /// <summary>Textures drawn in code, as RGBA bytes with the first row at the bottom (Unity order).</summary>
    public static class TextureGen
    {
        /// <summary>Tileable grey noise: R fine grain, G broad patches, B streaks.</summary>
        public static byte[] Noise(int size)
        {
            byte[] px = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float fine = 0.55f * Tile(u, v, 64, 1) + 0.45f * Tile(u, v, 128, 2);
                    float broad = 0.5f * Tile(u, v, 5, 3) + 0.3f * Tile(u, v, 11, 4) + 0.2f * Tile(u, v, 23, 5);
                    float streak = 0.6f * Tile(u, v * 0.12f, 40, 6) + 0.4f * Tile(u, v, 17, 7);
                    int i = (y * size + x) * 4;
                    px[i] = B(fine);
                    px[i + 1] = B(broad);
                    px[i + 2] = B(streak);
                    px[i + 3] = 255;
                }
            return px;
        }

        private static float Tile(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            int x1 = (xi + 1) % cells, y1 = (yi + 1) % cells;
            xi %= cells;
            yi %= cells;
            return MathUtil.Lerp(
                MathUtil.Lerp(MathUtil.Hash01(xi, yi, seed), MathUtil.Hash01(x1, yi, seed), fx),
                MathUtil.Lerp(MathUtil.Hash01(xi, y1, seed), MathUtil.Hash01(x1, y1, seed), fx), fy);
        }

        private static byte B(float v) { return (byte)MathUtil.Clamp(v * 255f, 0, 255); }

        /// <summary>
        /// A 4 x 4 sheet of apartment bays (one bay by one floor each): windows, balconies, grilles, AC units.
        /// RGB multiplies the wall colour. Alpha marks glass that lights up at night.
        /// </summary>
        public static byte[] Facade(int size)
        {
            float[] rgb = new float[size * size * 3];
            float[] a = new float[size * size];
            int cell = size / 4;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Plaster with rain streaks running down from each floor line
                    float u = x / (float)size, v = y / (float)size;
                    float g = 0.90f + 0.09f * Tile(u, v, 48, 11);
                    float down = (y % cell) / (float)cell;
                    g -= 0.17f * Tile(u, v * 0.05f, 70, 12) * Tile(u, v, 9, 13) * (0.4f + 0.6f * down);
                    Set(rgb, size, x, y, g, g * 0.985f, g * 0.95f);
                }

            Rng r = new Rng(4242);
            for (int cy = 0; cy < 4; cy++)
                for (int cx = 0; cx < 4; cx++)
                {
                    int ox = cx * cell, oy = cy * cell;
                    float lit = r.Chance(0.62f) ? r.Range(0.5f, 1f) : 0f;
                    int kind = r.Int(0, 4);
                    if (kind == 0)
                    {
                        // Balcony with a railing and washing
                        Fill(rgb, a, size, ox, oy, cell, 0.10f, 0.14f, 0.90f, 0.86f, 0.42f, 0.40f, 0.38f, 0);
                        Fill(rgb, a, size, ox, oy, cell, 0.22f, 0.14f, 0.56f, 0.78f, 0.24f, 0.22f, 0.20f, lit);
                        for (int i = 0; i < 13; i++) Fill(rgb, a, size, ox, oy, cell, 0.10f + i * 0.0635f, 0.12f, 0.115f + i * 0.0635f, 0.42f, 0.70f, 0.68f, 0.64f, 0);
                        Fill(rgb, a, size, ox, oy, cell, 0.07f, 0.41f, 0.93f, 0.445f, 0.92f, 0.9f, 0.86f, 0);
                        Fill(rgb, a, size, ox, oy, cell, 0.05f, 0.08f, 0.95f, 0.135f, 0.72f, 0.71f, 0.69f, 0);
                        for (int i = 0; i < 4; i++)
                            Fill(rgb, a, size, ox, oy, cell, 0.18f + i * 0.17f, 0.46f, 0.29f + i * 0.17f, r.Range(0.60f, 0.72f), r.Range(0.4f, 1.15f), r.Range(0.35f, 1f), r.Range(0.35f, 1.1f), 0);
                    }
                    else
                    {
                        float x0 = kind == 1 ? 0.16f : 0.26f, x1 = kind == 1 ? 0.84f : 0.74f, y0 = 0.30f, y1 = 0.80f;
                        Fill(rgb, a, size, ox, oy, cell, x0 - 0.035f, y0 - 0.035f, x1 + 0.035f, y1 + 0.035f, 1.06f, 1.05f, 1.02f, 0);
                        Fill(rgb, a, size, ox, oy, cell, x0, y0, x1, y1, 0.26f, 0.29f, 0.31f, lit);
                        int panes = kind == 1 ? 3 : 2;
                        for (int i = 1; i < panes; i++)
                        {
                            float x = MathUtil.Lerp(x0, x1, i / (float)panes);
                            Fill(rgb, a, size, ox, oy, cell, x - 0.012f, y0, x + 0.012f, y1, 0.85f, 0.83f, 0.78f, 0);
                        }
                        if (kind == 2)     // security grille
                            for (int i = 1; i < 6; i++)
                                Fill(rgb, a, size, ox, oy, cell, x0, y0 + i * 0.083f, x1, y0 + i * 0.083f + 0.012f, 0.62f, 0.6f, 0.57f, 0);
                        // Sunshade and its shadow
                        Fill(rgb, a, size, ox, oy, cell, x0 - 0.07f, 0.845f, x1 + 0.07f, 0.895f, 0.98f, 0.96f, 0.92f, 0);
                        Fill(rgb, a, size, ox, oy, cell, x0 - 0.05f, 0.80f, x1 + 0.05f, 0.845f, 0.58f, 0.57f, 0.55f, 0);
                        if (r.Chance(0.5f))
                        {
                            Fill(rgb, a, size, ox, oy, cell, 0.55f, 0.10f, 0.80f, 0.245f, 0.96f, 0.96f, 0.95f, 0);
                            Fill(rgb, a, size, ox, oy, cell, 0.58f, 0.125f, 0.70f, 0.22f, 0.45f, 0.45f, 0.45f, 0);
                        }
                    }
                }

            byte[] px = new byte[size * size * 4];
            for (int i = 0; i < size * size; i++)
            {
                for (int k = 0; k < 3; k++) px[i * 4 + k] = B(rgb[i * 3 + k] * 0.85f);   // headroom for tints above 1
                px[i * 4 + 3] = B(a[i]);
            }
            return px;
        }

        private static void Set(float[] rgb, int size, int x, int y, float r, float g, float b)
        {
            int i = (y * size + x) * 3;
            rgb[i] = r;
            rgb[i + 1] = g;
            rgb[i + 2] = b;
        }

        private static void Fill(float[] rgb, float[] a, int size, int ox, int oy, int cell, float x0, float y0, float x1, float y1, float r, float g, float b, float glow)
        {
            for (int y = oy + (int)(y0 * cell); y < oy + (int)Math.Ceiling(y1 * cell); y++)
                for (int x = ox + (int)(x0 * cell); x < ox + (int)Math.Ceiling(x1 * cell); x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    float n = 0.94f + 0.12f * MathUtil.Hash01(x / 3, y / 3, 5);
                    Set(rgb, size, x, y, r * n, g * n, b * n);
                    a[y * size + x] = glow;
                }
        }
    }
}
