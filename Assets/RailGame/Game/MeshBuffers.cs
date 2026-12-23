using RailGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailGame
{
    /// <summary>Mesh data copied into Unity's types. Construct on any thread; call ToMesh on the main thread.</summary>
    public sealed class MeshBuffers
    {
        private readonly Vector3[] _pos, _nrm;
        private readonly Color32[] _col;
        private readonly Vector2[] _uv, _extra;
        private readonly int[] _idx;

        public MeshBuffers(MeshData d)
        {
            int n = d.VertexCount;
            _pos = new Vector3[n];
            _nrm = new Vector3[n];
            _col = new Color32[n];
            _uv = new Vector2[n];
            _extra = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                _pos[i] = d.Positions[i].ToUnity();
                _nrm[i] = d.Normals[i].ToUnity();
                Rgba c = d.Colors[i];
                _col[i] = new Color32(B(c.R), B(c.G), B(c.B), B(c.A));
                _uv[i] = new Vector2(d.Uvs[i].X, d.Uvs[i].Y);
                _extra[i] = new Vector2(d.Extras[i].X, d.Extras[i].Y);
            }
            _idx = d.Indices.ToArray();
        }

        private static byte B(float v) { return (byte)(MathUtil.Clamp01(v) * 255f + 0.5f); }

        public bool Empty { get { return _idx.Length == 0; } }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.indexFormat = _pos.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(_pos);
            m.SetNormals(_nrm);
            m.SetColors(_col);
            m.SetUVs(0, _uv);
            m.SetUVs(1, _extra);
            m.SetTriangles(_idx, 0, true);
            m.UploadMeshData(true);
            return m;
        }
    }

    public static class UnityConvert
    {
        public static Vector3 ToUnity(this System.Numerics.Vector3 v) { return new Vector3(v.X, v.Y, v.Z); }
        public static System.Numerics.Vector3 ToCore(this Vector3 v) { return new System.Numerics.Vector3(v.x, v.y, v.z); }
        public static Vector4 ToVector(this Rgba c, float w) { return new Vector4(c.R, c.G, c.B, w); }
    }
}
