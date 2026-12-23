using System.Collections.Generic;
using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    /// <summary>Draws one train and lays each vehicle along the curve and gradient.</summary>
    public sealed class TrainView
    {
        private sealed class Vehicle
        {
            public Transform T;
            public MeshRenderer Renderer;
            public float Length;
            public float Phase;
        }

        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public readonly GameObject Root;
        public readonly LocoSpec Loco;
        private readonly Route _route;
        private readonly List<Vehicle> _cars = new List<Vehicle>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly GameObject _cab;
        private readonly float _side;
        private readonly int _dir;

        public Transform Engine { get { return _cars[0].T; } }
        public float Length { get; private set; }

        /// <param name="dir">+1 for the player's direction, -1 for oncoming traffic on the other track.</param>
        public TrainView(Route route, Materials mat, Transform parent, LocoSpec loco, CoachSpec coach, int coaches, int dir)
        {
            _route = route;
            _dir = dir;
            _side = dir > 0 ? 0f : Route.SecondTrack;
            Loco = loco;
            Root = new GameObject(dir > 0 ? "Player train" : "Oncoming train");
            Root.transform.SetParent(parent, false);
            Add(GetMesh("loco" + loco.Kind, () => VehicleModels.Loco(loco)), mat, loco.Length);
            Mesh body = GetMesh("coach" + coach.Kind, () => VehicleModels.Coach(coach));
            for (int i = 0; i < coaches; i++) Add(body, mat, coach.Length);
            if (dir < 0) return;

            _cab = new GameObject("Cab interior");
            _cab.transform.SetParent(Engine, false);
            _cab.transform.localPosition = VehicleModels.DriverEye(loco).ToUnity();
            _cab.AddComponent<MeshFilter>().sharedMesh = GetMesh("cab", VehicleModels.CabInterior);
            MeshRenderer r = _cab.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat.Solid;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _cab.SetActive(false);
        }

        private static Mesh GetMesh(string key, System.Func<MeshData> make)
        {
            Mesh m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = new MeshBuffers(make()).ToMesh(key);
            Cache[key] = m;
            return m;
        }

        private void Add(Mesh mesh, Materials mat, float length)
        {
            GameObject go = new GameObject("Vehicle " + _cars.Count);
            go.transform.SetParent(Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat.Solid;
            _cars.Add(new Vehicle { T = go.transform, Renderer = r, Length = length, Phase = _cars.Count * 1.7f });
            Length += length;
        }

        public void ShowCab(bool on) { if (_cab != null) _cab.SetActive(on); }

        /// <param name="front">Distance of the leading end along the route.</param>
        public void Place(float front, float speed)
        {
            float at = front, sway = Mathf.Clamp01(Mathf.Abs(speed) / 28f), t = Time.time;
            foreach (Vehicle v in _cars)
            {
                float mid = at - _dir * v.Length * 0.5f, p = VehicleModels.Pivot(v.Length);
                TrackPoint a = _route.Sample(mid + _dir * p), b = _route.Sample(mid - _dir * p);
                Vector3 pa = (a.Position + a.Right * _side).ToUnity(), pb = (b.Position + b.Right * _side).ToUnity();
                Vector3 f = (pa - pb).normalized;
                float roll = (Mathf.Sin(t * 2.3f + v.Phase) * 0.28f + Mathf.Sin(t * 5.1f + v.Phase * 2f) * 0.10f) * sway;
                v.T.SetPositionAndRotation((pa + pb) * 0.5f, Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(0f, 0f, roll));
                _block.SetFloat(Materials.Shade, Openness(_route, mid));
                v.Renderer.SetPropertyBlock(_block);
                at -= _dir * v.Length;
            }
        }

        /// <summary>1 in the open, near 0 deep in a tunnel.</summary>
        public static float Openness(Route r, float s)
        {
            foreach (Interval t in r.Tunnels)
            {
                if (s < t.A - 12f || s > t.B + 12f) continue;
                float depth = Mathf.Min(s - t.A, t.B - s);
                return Mathf.Lerp(1f, 0.1f, Mathf.InverseLerp(-12f, 22f, depth));
            }
            return 1f;
        }

        public void Destroy() { Object.Destroy(Root); }
    }
}
