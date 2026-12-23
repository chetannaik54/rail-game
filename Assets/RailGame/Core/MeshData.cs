using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailGame.Core
{
    /// <summary>
    /// Engine-independent mesh under construction. Positions are transformed by the current Frame.
    /// Extra.X = lamp light received at night, Extra.Y = how open to the sky the surface is (1 open, 0 sealed).
    /// Uv is the facade texture coordinate for buildings, or gloss (X) for everything else.
    /// Triangles use Unity's winding: cross(b - a, c - a) points out of the surface.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Rgba> Colors = new List<Rgba>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<Vector2> Extras = new List<Vector2>();
        public readonly List<int> Indices = new List<int>();

        public Frame Frame = Frame.Identity;
        public Rgba Color = new Rgba(1, 1, 1);
        public float Gloss, Lamp, Sky = 1f;

        public int VertexCount { get { return Positions.Count; } }

        public int Add(Vector3 p, Vector3 n) { return Add(p, n, new Vector2(Gloss, 0)); }

        public int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            Positions.Add(Frame.Point(p));
            Normals.Add(Vector3.Normalize(Frame.Dir(n)));
            Colors.Add(Color);
            Uvs.Add(uv);
            Extras.Add(new Vector2(Lamp, Sky));
            return Positions.Count - 1;
        }

        /// <summary>Adds a triangle, flipping it if needed so that it faces along its vertex normals.</summary>
        public void Tri(int a, int b, int c)
        {
            Vector3 pa = Positions[a];
            Vector3 n = Vector3.Cross(Positions[b] - pa, Positions[c] - pa);
            bool flip = Vector3.Dot(n, Normals[a] + Normals[b] + Normals[c]) < 0f;
            Indices.Add(a);
            Indices.Add(flip ? c : b);
            Indices.Add(flip ? b : c);
        }

        /// <summary>Four corners in order around the edge, facing "normal".</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = Add(a, normal);
            Add(b, normal);
            Add(c, normal);
            Add(d, normal);
            Tri(i, i + 1, i + 2);
            Tri(i, i + 2, i + 3);
        }

        public void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = Add(a, normal, ua);
            Add(b, normal, ub);
            Add(c, normal, uc);
            Add(d, normal, ud);
            Tri(i, i + 1, i + 2);
            Tri(i, i + 2, i + 3);
        }

        /// <summary>A quad visible from both sides (cloth, thin sheet, railings).</summary>
        public void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Either half may have collapsed to nothing (pointed leaves, clipped panels)
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-10f) n = Vector3.Cross(c - a, d - a);
            if (n.LengthSquared() < 1e-10f) return;
            n = Vector3.Normalize(n);
            Quad(a, b, c, d, n);
            Quad(a, b, c, d, -n);
        }

        public void Box(float x0, float x1, float y0, float y1, float z0, float z1, bool bottom = false)
        {
            Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y0, z0), c = new Vector3(x1, y1, z0), d = new Vector3(x0, y1, z0);
            Vector3 e = new Vector3(x0, y0, z1), f = new Vector3(x1, y0, z1), g = new Vector3(x1, y1, z1), h = new Vector3(x0, y1, z1);
            Quad(a, b, c, d, -Vector3.UnitZ);
            Quad(e, f, g, h, Vector3.UnitZ);
            Quad(a, e, h, d, -Vector3.UnitX);
            Quad(b, f, g, c, Vector3.UnitX);
            Quad(d, c, g, h, Vector3.UnitY);
            if (bottom) Quad(a, b, f, e, -Vector3.UnitY);
        }

        public void BoxAt(float x, float y, float z, float w, float h, float d, bool bottom = false)
        {
            Box(x - w / 2, x + w / 2, y, y + h, z - d / 2, z + d / 2, bottom);
        }

        /// <summary>A square bar between two points.</summary>
        public void Bar(Vector3 a, Vector3 b, float w)
        {
            Vector3 dir = Vector3.Normalize(b - a);
            Vector3 side = Math.Abs(dir.Y) > 0.95f ? Vector3.UnitX : Vector3.Normalize(Vector3.Cross(Vector3.UnitY, dir));
            Vector3 up = Vector3.Cross(dir, side);
            side *= w / 2;
            up *= w / 2;
            Quad(a - side - up, a + side - up, b + side - up, b - side - up, -up);
            Quad(a - side + up, a + side + up, b + side + up, b - side + up, up);
            Quad(a - side - up, a - side + up, b - side + up, b - side - up, -side);
            Quad(a + side - up, a + side + up, b + side + up, b + side - up, side);
        }

        public void Cylinder(Vector3 a, Vector3 b, float r0, float r1, int seg, bool capB = true, bool capA = false)
        {
            Vector3 dir = Vector3.Normalize(b - a);
            Vector3 side = Math.Abs(dir.Y) > 0.95f ? Vector3.UnitX : Vector3.Normalize(Vector3.Cross(Vector3.UnitY, dir));
            Vector3 other = Vector3.Cross(dir, side);
            int start = VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float t = i * 2f * (float)Math.PI / seg;
                Vector3 n = side * (float)Math.Cos(t) + other * (float)Math.Sin(t);
                Add(a + n * r0, n);
                Add(b + n * r1, n);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = start + i * 2;
                Tri(k, k + 1, k + 3);
                Tri(k, k + 3, k + 2);
            }
            if (capB) Disc(b, dir, side, other, r1, seg);
            if (capA) Disc(a, -dir, side, other, r0, seg);
        }

        private void Disc(Vector3 c, Vector3 n, Vector3 side, Vector3 other, float r, int seg)
        {
            int m = Add(c, n);
            for (int i = 0; i <= seg; i++)
            {
                float t = i * 2f * (float)Math.PI / seg;
                Add(c + (side * (float)Math.Cos(t) + other * (float)Math.Sin(t)) * r, n);
            }
            for (int i = 0; i < seg; i++) Tri(m, m + 1 + i, m + 2 + i);
        }

        /// <summary>Sweeps an (x, y) outline from z0 to z1. colors[i] paints the edge from point i to i + 1.</summary>
        public void Extrude(Vector2[] outline, Rgba[] colors, float z0, float z1, bool smooth, bool capStart, bool capEnd, Rgba capColor)
        {
            int n = outline.Length;
            Vector2 mid = Vector2.Zero;
            foreach (Vector2 p in outline) mid += p / n;
            Vector2[] en = new Vector2[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 e = outline[i + 1] - outline[i];
                Vector2 q = Vector2.Normalize(new Vector2(e.Y, -e.X));
                if (Vector2.Dot(q, (outline[i] + outline[i + 1]) * 0.5f - mid) < 0) q = -q;
                en[i] = q;
            }
            Rgba keep = Color;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 na = en[i], nb = en[i];
                if (smooth && i > 0 && Vector2.Dot(en[i], en[i - 1]) > 0.5f) na = Vector2.Normalize(en[i] + en[i - 1]);
                if (smooth && i < n - 2 && Vector2.Dot(en[i], en[i + 1]) > 0.5f) nb = Vector2.Normalize(en[i] + en[i + 1]);
                Color = colors[Math.Min(i, colors.Length - 1)];
                int k = Add(new Vector3(outline[i], z0), new Vector3(na, 0));
                Add(new Vector3(outline[i], z1), new Vector3(na, 0));
                Add(new Vector3(outline[i + 1], z1), new Vector3(nb, 0));
                Add(new Vector3(outline[i + 1], z0), new Vector3(nb, 0));
                Tri(k, k + 1, k + 2);
                Tri(k, k + 2, k + 3);
            }
            Color = capColor;
            if (capStart) Fan(outline, mid, z0, -Vector3.UnitZ);
            if (capEnd) Fan(outline, mid, z1, Vector3.UnitZ);
            Color = keep;
        }

        private void Fan(Vector2[] outline, Vector2 mid, float z, Vector3 n)
        {
            int m = Add(new Vector3(mid, z), n);
            foreach (Vector2 p in outline) Add(new Vector3(p, z), n);
            for (int i = 0; i < outline.Length; i++) Tri(m, m + 1 + i, m + 1 + (i + 1) % outline.Length);
        }

        private static readonly Vector3[] IcoV = MakeIco();
        private static readonly int[] IcoF =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        private static Vector3[] MakeIco()
        {
            float t = 1.618034f;
            Vector3[] v =
            {
                new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
                new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
                new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1)
            };
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Normalize(v[i]);
            return v;
        }

        /// <summary>A lumpy leaf mass: smooth shading, darker underneath.</summary>
        public void Blob(Vector3 c, Vector3 radius, int seed)
        {
            Rgba keep = Color;
            float keepSky = Sky;
            int start = VertexCount;
            for (int i = 0; i < IcoV.Length; i++)
            {
                Vector3 v = IcoV[i];
                float k = 0.78f + 0.44f * MathUtil.Hash01(i, seed, 5);
                float shade = 0.72f + 0.38f * (v.Y * 0.5f + 0.5f) + 0.12f * (MathUtil.Hash01(i, seed, 9) - 0.5f);
                Color = keep.Scale(shade);
                Sky = keepSky * (0.55f + 0.45f * (v.Y * 0.5f + 0.5f));
                Add(c + v * radius * k, Vector3.Normalize(v / radius));
            }
            for (int i = 0; i < IcoF.Length; i += 3) Tri(start + IcoF[i], start + IcoF[i + 1], start + IcoF[i + 2]);
            Color = keep;
            Sky = keepSky;
        }

        // 5 x 7 capitals, one string of rows per letter. Only what station names and boards need.
        private static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            {'A',"01110100011000111111100011000110001"},{'B',"11110100011000111110100011000111110"},{'C',"01111100001000010000100001000001111"},
            {'D',"11110100011000110001100011000111110"},{'E',"11111100001000011110100001000011111"},{'F',"11111100001000011110100001000010000"},
            {'G',"01111100001000010011100011000101111"},{'H',"10001100011000111111100011000110001"},{'I',"11111001000010000100001000010011111"},
            {'J',"00111000100001000010000101001001100"},{'K',"10001100101010011000101001001010001"},{'L',"10000100001000010000100001000011111"},
            {'M',"10001110111010110101100011000110001"},{'N',"10001110011010110011100011000110001"},{'O',"01110100011000110001100011000101110"},
            {'P',"11110100011000111110100001000010000"},{'Q',"01110100011000110001101011001001101"},{'R',"11110100011000111110101001001010001"},
            {'S',"01111100001000001110000010000111110"},{'T',"11111001000010000100001000010000100"},{'U',"10001100011000110001100011000101110"},
            {'V',"10001100011000110001100010101000100"},{'W',"10001100011000110101101011101110001"},{'X',"10001100010101000100010101000110001"},
            {'Y',"10001100010101000100001000010000100"},{'Z',"11111000010001000100010001000011111"},{'0',"01110100011001110101110011000101110"},
            {'1',"00100011000010000100001000010001110"},{'2',"01110100010000100010001000100011111"},{'3',"11110000010000101110000010000111110"},
            {'4',"00010001100101010010111110001000010"},{'5',"11111100001111000001000011000101110"},{'6',"01110100001000011110100011000101110"},
            {'7',"11111000010001000100010000100001000"},{'8',"01110100011000101110100011000101110"},{'9',"01110100011000101111000010000101110"},
            {'/',"00001000010001000100010001000010000"}
        };

        public static float TextWidth(string text, float height) { return (text.Length * 6 - 1) * height / 7f; }

        /// <summary>Flat lettering centred on "centre", reading along "right".</summary>
        public void Text(string text, Vector3 centre, Vector3 right, float height)
        {
            float px = height / 7f;
            Vector3 up = Vector3.UnitY;
            Vector3 n = Vector3.Normalize(Vector3.Cross(right, up));
            // In Unity's left-handed space the reader stands on the side cross(right, up) points away from.
            n = -n;
            Vector3 origin = centre - right * (TextWidth(text, height) / 2f) + up * (height / 2f);
            for (int k = 0; k < text.Length; k++)
            {
                string glyph;
                if (!Font.TryGetValue(text[k], out glyph)) continue;
                for (int row = 0; row < 7; row++)
                {
                    int col = 0;
                    while (col < 5)
                    {
                        if (glyph[row * 5 + col] != '1') { col++; continue; }
                        int end = col;
                        while (end < 5 && glyph[row * 5 + end] == '1') end++;
                        Vector3 a = origin + right * ((k * 6 + col) * px) - up * (row * px);
                        Vector3 b = origin + right * ((k * 6 + end) * px) - up * (row * px);
                        Quad(a, b, b - up * px, a - up * px, n);
                        col = end;
                    }
                }
            }
        }
    }
}
