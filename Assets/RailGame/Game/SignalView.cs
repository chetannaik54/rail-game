using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    /// <summary>The lit lamps on each signal. Lamps grow with distance so they stay readable on a small screen.</summary>
    public sealed class SignalView
    {
        private readonly GameSession _session;
        private readonly GameObject[] _root;
        private readonly GameObject[,] _lamps;
        private readonly Vector3[] _pos;

        public readonly GameObject Holder;

        public SignalView(GameSession session, Materials mat, Transform parent)
        {
            _session = session;
            Route route = session.Route;
            int n = route.SignalPositions.Count;
            Holder = new GameObject("Signals");
            Holder.transform.SetParent(parent, false);
            _root = new GameObject[n];
            _lamps = new GameObject[n, 4];
            _pos = new Vector3[n];
            Mesh yellow = Disc(new Rgba(1f, 0.66f, 0.05f, 1f)), green = Disc(new Rgba(0.1f, 1f, 0.42f, 1f)), red = Disc(new Rgba(1f, 0.08f, 0.05f, 1f));
            Mesh[] order = { yellow, green, yellow, red };
            for (int i = 0; i < n; i++)
            {
                Frame f = route.Sample(route.SignalPositions[i]).Frame;
                _root[i] = new GameObject("Signal " + (i + 1));
                _root[i].transform.SetParent(Holder.transform, false);
                _root[i].transform.SetPositionAndRotation(f.Origin.ToUnity(), Quaternion.LookRotation(f.Forward.ToUnity(), Vector3.up));
                _pos[i] = f.Origin.ToUnity();
                for (int k = 0; k < 4; k++)
                {
                    GameObject g = new GameObject("Lamp " + k);
                    g.transform.SetParent(_root[i].transform, false);
                    g.transform.localPosition = WorldBuilder.SignalLamps[k].ToUnity();
                    g.AddComponent<MeshFilter>().sharedMesh = order[k];
                    MeshRenderer r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat.Solid;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _lamps[i, k] = g;
                }
            }
        }

        private static readonly System.Collections.Generic.Dictionary<int, Mesh> Discs = new System.Collections.Generic.Dictionary<int, Mesh>();

        private static Mesh Disc(Rgba c)
        {
            int key = (int)(c.R * 255f) << 8 | (int)(c.G * 255f);
            Mesh made;
            if (Discs.TryGetValue(key, out made) && made != null) return made;
            MeshData m = new MeshData { Color = c };
            m.Cylinder(new System.Numerics.Vector3(0, 0, 0.03f), new System.Numerics.Vector3(0, 0, -0.03f), 0.11f, 0.11f, 14);
            return Discs[key] = new MeshBuffers(m).ToMesh("Lamp");
        }

        public void Update(Vector3 camera)
        {
            for (int i = 0; i < _root.Length; i++)
            {
                float d = Vector3.Distance(camera, _pos[i]);
                bool near = d < 1600f;
                if (_root[i].activeSelf != near) _root[i].SetActive(near);
                if (!near) continue;
                Aspect a = _session.AspectOf(i);
                float size = Mathf.Clamp(d / 95f, 1f, 7f);
                for (int k = 0; k < 4; k++)
                {
                    bool on = a == Aspect.Red ? k == 3 : a == Aspect.Yellow ? k == 2 : a == Aspect.Green ? k == 1 : k == 0 || k == 2;
                    if (_lamps[i, k].activeSelf != on) _lamps[i, k].SetActive(on);
                    if (!on) continue;
                    _lamps[i, k].transform.localScale = new Vector3(size, size, 1f);
                    // Push enlarged lamps apart so double yellow still reads as two lights
                    Vector3 p = WorldBuilder.SignalLamps[k].ToUnity();
                    if (a == Aspect.DoubleYellow) p.y = 4.97f + (k == 0 ? 0.38f : -0.38f) * Mathf.Max(1f, size * 0.42f);
                    p.z -= 0.02f * size;
                    _lamps[i, k].transform.localPosition = p;
                }
            }
        }
    }
}
