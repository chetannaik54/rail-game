using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    /// <summary>Keeps the stretch of line around the train loaded. Geometry is generated on a worker thread.</summary>
    public sealed class WorldStreamer
    {
        private sealed class Ready
        {
            public int Index;
            public Vector3 Origin;
            public MeshBuffers Ground, Solid, Walls;
        }

        private sealed class Chunk
        {
            public GameObject Root;
            public readonly List<Mesh> Meshes = new List<Mesh>();
        }

        public int Ahead = 6, Behind = 2;

        private readonly WorldBuilder _builder;
        private readonly Materials _mat;
        private readonly Transform _root;
        private readonly int _last;
        private readonly Dictionary<int, Chunk> _live = new Dictionary<int, Chunk>();
        private Task<Ready> _task;
        private int _taskIndex;

        public WorldStreamer(Route route, Materials mat, Transform root)
        {
            _builder = new WorldBuilder(route);
            _mat = mat;
            _root = root;
            _last = _builder.ChunkCount;
        }

        /// <summary>True once everything near the train is on screen.</summary>
        public bool Settled { get; private set; }

        private static Ready Generate(WorldBuilder b, int index)
        {
            ChunkMesh c = b.Build(index);
            return new Ready
            {
                Index = index,
                Origin = c.Origin.ToUnity(),
                Ground = new MeshBuffers(c.Ground),
                Solid = new MeshBuffers(c.Solid),
                Walls = new MeshBuffers(c.Walls)
            };
        }

        public void Update(float s)
        {
            int here = Mathf.FloorToInt(s / WorldBuilder.ChunkLength);
            int lo = Mathf.Max(-3, here - Behind), hi = Mathf.Min(_last, here + Ahead);

            List<int> drop = null;
            foreach (int k in _live.Keys)
                if (k < lo - 1 || k > hi + 1) (drop = drop ?? new List<int>()).Add(k);
            if (drop != null) foreach (int k in drop) Remove(k);

            if (_task != null && _task.IsCompleted)
            {
                if (_task.IsFaulted) Debug.LogException(_task.Exception);
                else if (!_live.ContainsKey(_taskIndex)) Show(_task.Result);
                _task = null;
            }
            if (_task != null) return;

            // Nearest missing piece first, looking ahead before behind.
            int want = int.MinValue;
            for (int d = 0; d <= Ahead + Behind && want == int.MinValue; d++)
            {
                if (here + d <= hi && !_live.ContainsKey(here + d)) want = here + d;
                else if (here - d >= lo && !_live.ContainsKey(here - d)) want = here - d;
            }
            Settled = want == int.MinValue || want > here + 3;
            if (want == int.MinValue) return;
            _taskIndex = want;
            WorldBuilder b = _builder;
            _task = Task.Run(() => Generate(b, want));
        }

        private void Show(Ready r)
        {
            Chunk c = new Chunk { Root = new GameObject("Chunk " + r.Index) };
            c.Root.transform.SetParent(_root, false);
            c.Root.transform.position = r.Origin;
            Part(c, r.Ground, _mat.Ground, "Ground");
            Part(c, r.Solid, _mat.Solid, "Solid");
            Part(c, r.Walls, _mat.Walls, "Walls");
            _live[r.Index] = c;
        }

        private static void Part(Chunk c, MeshBuffers b, Material mat, string name)
        {
            if (b.Empty) return;
            Mesh mesh = b.ToMesh(name);
            c.Meshes.Add(mesh);
            GameObject go = new GameObject(name);
            go.transform.SetParent(c.Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void Remove(int k)
        {
            Chunk c = _live[k];
            foreach (Mesh m in c.Meshes) UnityEngine.Object.Destroy(m);   // meshes are not freed with their object
            UnityEngine.Object.Destroy(c.Root);
            _live.Remove(k);
        }
    }
}
