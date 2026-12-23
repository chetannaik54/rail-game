using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    public enum View { Cab, Chase, Trackside, Drone }

    /// <summary>All camera behaviour. Dragging on an empty part of the screen looks around.</summary>
    public sealed class CameraRig
    {
        public readonly Camera Camera;
        public View View { get; private set; }

        /// <summary>The view really in use: outside views fall back to the cab inside tunnels.</summary>
        public View Active { get; private set; }

        private readonly Route _route;
        private readonly GroundShape _terrain;
        private float _yaw, _pitch, _idle;
        private float _sideAt = float.NaN, _sideLat;
        private Vector3 _smooth;
        private bool _snap = true;

        public CameraRig(Route route, Transform parent)
        {
            _route = route;
            _terrain = new GroundShape(route);
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            Camera = go.AddComponent<Camera>();
            Camera.nearClipPlane = 0.12f;
            Camera.farClipPlane = 3600f;
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.allowHDR = false;
            Camera.useOcclusionCulling = false;
            go.AddComponent<AudioListener>();
        }

        public void Set(View v)
        {
            View = v;
            _yaw = 0f;
            _pitch = 0f;
            _sideAt = float.NaN;
            _snap = true;
        }

        public void Next() { Set((View)(((int)View + 1) % 4)); }

        public void Drag(Vector2 delta)
        {
            float k = 180f / Mathf.Max(1, Screen.height);
            _yaw += delta.x * k;
            _pitch = Mathf.Clamp(_pitch - delta.y * k, -35f, 50f);
            _idle = 0f;
        }

        public void Update(TrainView train, float front, float speed, float dt)
        {
            Transform cam = Camera.transform;
            Transform engine = train.Engine;
            Vector3 f = engine.forward;
            bool buried = TrainView.Openness(_route, front - 10f) < 0.95f || TrainView.Openness(_route, front - 45f) < 0.95f;
            Active = buried ? View.Cab : View;
            train.ShowCab(Active == View.Cab);
            _idle += dt;

            // A farther near plane outside keeps thin details, like lettering, from flickering at a distance.
            Camera.nearClipPlane = Active == View.Cab ? 0.2f : 0.6f;
            switch (Active)
            {
                case View.Cab:
                {
                    float yaw = Mathf.Clamp(_yaw, -100f, 100f);
                    if (_idle > 2.5f && Mathf.Abs(speed) > 1f) { _yaw = Mathf.Lerp(_yaw, 0f, dt * 1.6f); _pitch = Mathf.Lerp(_pitch, 0f, dt * 1.6f); }
                    float shake = Mathf.Clamp01(Mathf.Abs(speed) / 30f), t = Time.time;
                    Vector3 eye = VehicleModels.DriverEye(train.Loco).ToUnity();
                    eye += new Vector3(Mathf.Sin(t * 7.3f) * 0.004f, Mathf.Sin(t * 11.7f) * 0.006f, 0f) * shake;
                    Camera.fieldOfView = 60f;
                    cam.SetPositionAndRotation(engine.TransformPoint(eye), engine.rotation * Quaternion.Euler(4f + Mathf.Clamp(_pitch, -30f, 30f), yaw, 0f));
                    _snap = true;
                    return;
                }
                case View.Chase:
                {
                    Vector3 target = engine.position + Vector3.up * 2.6f - f * 4f;
                    Quaternion rot = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z), Vector3.up) * Quaternion.Euler(12f + _pitch, 24f + _yaw, 0f);
                    Vector3 pos = target - rot * Vector3.forward * 27f;
                    Camera.fieldOfView = 55f;
                    Settle(cam, Above(pos, front - 25f), target, dt, 9f);
                    return;
                }
                case View.Trackside:
                {
                    // Stand beside the line ahead and let the train go by, then move on.
                    if (float.IsNaN(_sideAt) || front - _sideAt > train.Length * 0.75f + 30f || _sideAt - front > 420f)
                    {
                        _sideAt = front + Mathf.Clamp(Mathf.Abs(speed) * 6f, 45f, 170f);
                        while (TrainView.Openness(_route, _sideAt) < 1f) _sideAt += 25f;
                        _sideLat = _route.OnViaduct(_sideAt) ? 34f : _route.StationNear(_sideAt, 20f) != null ? -6.5f : Mathf.Repeat(_sideAt, 200f) > 100f ? 17f : -8.5f;
                    }
                    TrackPoint p = _route.Sample(_sideAt);
                    Vector3 stand = (p.Position + p.Right * _sideLat).ToUnity();
                    float h;
                    float ground = _terrain.Point(_sideAt, _sideLat, false, out h).Y;
                    stand.y = Mathf.Max(ground + 1.9f, p.Position.Y + (_sideLat > 20f ? 1.5f : 2.7f));
                    Vector3 look = engine.position + Vector3.up * 2f;
                    float dist = Vector3.Distance(stand, look);
                    cam.position = stand;
                    cam.rotation = Quaternion.LookRotation(look - stand, Vector3.up) * Quaternion.Euler(_pitch * 0.4f, _yaw * 0.4f, 0f);
                    Camera.fieldOfView = Mathf.Clamp(2600f / Mathf.Max(dist, 20f), 18f, 62f);
                    _snap = true;
                    return;
                }
                default:
                {
                    Vector3 target = engine.position + f * 6f;
                    Quaternion rot = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z), Vector3.up) * Quaternion.Euler(18f + _pitch, 205f + _yaw, 0f);
                    Vector3 pos = target - rot * Vector3.forward * 46f;
                    Camera.fieldOfView = 50f;
                    Settle(cam, Above(pos, front + 40f), target, dt, 5f);
                    return;
                }
            }
        }

        /// <summary>Slow orbit used behind the menus.</summary>
        public void Showcase(TrainView train, float dt)
        {
            train.ShowCab(false);
            Active = View.Drone;
            Camera.nearClipPlane = 0.6f;
            Transform e = train.Engine;
            float a = -148f + Mathf.Sin(Time.time * 0.09f) * 26f;
            Vector3 target = e.position + Vector3.up * 2.2f - e.forward * 3f;
            Vector3 pos = target - Quaternion.LookRotation(e.forward, Vector3.up) * Quaternion.Euler(9f, a, 0f) * Vector3.forward * 21f;
            Camera.fieldOfView = 46f;
            // Aim left of the engine so it sits clear of the menu panel
            Vector3 side = Vector3.Cross(Vector3.up, (target - pos).normalized) * -5.5f;
            Settle(Camera.transform, pos, target + side, dt, 4f);
        }

        private Vector3 Above(Vector3 pos, float near)
        {
            // Find the matching place on the line, then keep the camera out of the hillside.
            TrackPoint p = _route.Sample(near);
            for (int i = 0; i < 2; i++)
            {
                near += System.Numerics.Vector3.Dot(pos.ToCore() - p.Position, p.Forward);
                p = _route.Sample(near);
            }
            float lat = System.Numerics.Vector3.Dot(pos.ToCore() - p.Position, p.Right), h;
            float ground = _terrain.Point(near, lat, false, out h).Y;
            pos.y = Mathf.Max(pos.y, ground + 2.2f);
            return pos;
        }

        private void Settle(Transform cam, Vector3 pos, Vector3 target, float dt, float rate)
        {
            // Smooth the offset from the target, not the position, or the camera trails behind at speed.
            Vector3 offset = pos - target;
            _smooth = _snap ? offset : Vector3.Lerp(_smooth, offset, 1f - Mathf.Exp(-rate * dt));
            _snap = false;
            cam.position = target + _smooth;
            cam.rotation = Quaternion.LookRotation(target - cam.position, Vector3.up);
        }
    }
}
