using RailGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailGame
{
    /// <summary>Sun, sky, haze, rain and the headlight, passed to the shaders as global values.</summary>
    public sealed class Atmosphere
    {
        private const float RainBox = 26f;

        private static readonly int SunDir = Shader.PropertyToID("_RGSunDir"), Sun = Shader.PropertyToID("_RGSun"), Sky = Shader.PropertyToID("_RGSky"),
            Ground = Shader.PropertyToID("_RGGround"), Fog = Shader.PropertyToID("_RGFog"), FogSun = Shader.PropertyToID("_RGFogSun"),
            Zenith = Shader.PropertyToID("_RGZenith"), Params = Shader.PropertyToID("_RGParams"), HeadPos = Shader.PropertyToID("_RGHeadPos"),
            HeadDir = Shader.PropertyToID("_RGHeadDir"), RainWind = Shader.PropertyToID("_RGRainWind"), RainShift = Shader.PropertyToID("_RGRainShift");

        private readonly Light _sun;
        private readonly GameObject _rain;
        private Vector3 _shift, _lastCamera;
        private AtmospherePreset _p;

        public bool Raining { get; private set; }

        public Atmosphere(Materials mat, Transform parent)
        {
            GameObject go = new GameObject("Sun");
            go.transform.SetParent(parent, false);
            _sun = go.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowBias = 0.04f;
            _sun.shadowNormalBias = 0.5f;
            _sun.shadowStrength = 1f;
            RenderSettings.sun = _sun;
            RenderSettings.skybox = mat.Sky;
            RenderSettings.fog = false;                       // haze is done in the shader
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            _rain = new GameObject("Rain");
            _rain.transform.SetParent(parent, false);
            _rain.AddComponent<MeshFilter>().sharedMesh = RainMesh(2600);
            MeshRenderer r = _rain.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat.Rain;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Mesh RainMesh(int drops)
        {
            Vector3[] v = new Vector3[drops * 4];
            Vector2[] uv = new Vector2[drops * 4];
            int[] idx = new int[drops * 6];
            Rng rng = new Rng(99);
            for (int i = 0; i < drops; i++)
            {
                Vector3 p = new Vector3(rng.Next(), rng.Next(), rng.Next());
                for (int k = 0; k < 4; k++)
                {
                    v[i * 4 + k] = p;
                    uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1f : 0f, k >= 2 ? 1f : 0f);
                }
                int[] q = { 0, 1, 2, 0, 2, 3 };
                for (int k = 0; k < 6; k++) idx[i * 6 + k] = i * 4 + q[k];
            }
            Mesh m = new Mesh { name = "Rain" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(idx, 0, true);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // positioned by the shader, so never cull it
            return m;
        }

        public void Apply(TimeOfDay time, bool rain)
        {
            _p = AtmospherePreset.Get(time, rain);
            Raining = rain;
            Vector3 dir = _p.SunDir.ToUnity();
            _sun.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            _sun.color = Color.white;
            _sun.intensity = 1f;
            Shader.SetGlobalVector(SunDir, new Vector4(dir.x, dir.y, dir.z, 0f));
            Shader.SetGlobalVector(Sun, _p.Sun.ToVector(1f));
            Shader.SetGlobalVector(Sky, _p.Sky.ToVector(1f));
            Shader.SetGlobalVector(Ground, _p.Ground.ToVector(1f));
            Shader.SetGlobalVector(Fog, _p.Fog.ToVector(_p.Density));
            Shader.SetGlobalVector(FogSun, _p.FogSun.ToVector(1f));
            Shader.SetGlobalVector(Zenith, _p.Zenith.ToVector(_p.Cloud));
            Shader.SetGlobalVector(Params, new Vector4(_p.Night, _p.Wet, 0f, 0f));
            _rain.SetActive(rain);
        }

        public void Update(Transform engine, float locoLength, bool headlight, float openness, Vector3 camera, float cameraOpenness, float dt)
        {
            Vector3 f = engine.forward;
            Vector3 lamp = engine.position + engine.up * 3.5f + f * (locoLength * 0.5f);
            float dark = Mathf.Max(_p.Night > 0.3f ? 1f : _p.Night, 1f - openness);
            float power = headlight ? Mathf.Lerp(0.4f, 2.5f, dark) : 0f;
            Shader.SetGlobalVector(HeadPos, new Vector4(lamp.x, lamp.y, lamp.z, power));
            Vector3 d = (f - engine.up * 0.035f).normalized;
            Shader.SetGlobalVector(HeadDir, new Vector4(d.x, d.y, d.z, 0f));

            Vector3 moved = camera - _lastCamera;
            _lastCamera = camera;
            if (!Raining) return;
            Vector3 cameraVelocity = dt > 0f && moved.magnitude < 20f ? moved / dt : Vector3.zero;
            Vector3 fall = new Vector3(1.6f, -13f, 0.8f), relative = fall - cameraVelocity;
            _shift += relative * dt;
            for (int i = 0; i < 3; i++) _shift[i] = Mathf.Repeat(_shift[i], RainBox);
            Shader.SetGlobalVector(RainWind, new Vector4(relative.x, relative.y, relative.z, Mathf.Clamp01(cameraOpenness * 1.5f - 0.5f)));
            Shader.SetGlobalVector(RainShift, new Vector4(_shift.x, _shift.y, _shift.z, 0f));
        }
    }
}
