using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    /// <summary>The handful of materials used by the whole game.</summary>
    public sealed class Materials
    {
        public readonly Material Ground, Solid, Walls, Sky, Rain;
        public static readonly int Shade = Shader.PropertyToID("_Shade");

        public Materials()
        {
            Texture2D facade = MakeTexture(512, TextureGen.Facade(512), "Facade");
            Texture2D noise = MakeTexture(256, TextureGen.Noise(256), "Noise");
            Shader surface = Load("RailSurface");
            Ground = Make(surface, facade, noise, 0f, 1f);
            Solid = Make(surface, facade, noise, 0f, 0f);
            Walls = Make(surface, facade, noise, 1f, 0f);
            Sky = new Material(Load("RailSky"));
            Sky.SetTexture("_NoiseTex", noise);
            Rain = new Material(Load("RailRain"));
        }

        // Shaders live in a Resources folder so that builds always include them.
        private static Shader Load(string file)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + file);
            if (s == null) Debug.LogError("Missing shader: " + file);
            return s;
        }

        private static Material Make(Shader s, Texture2D facade, Texture2D noise, float useFacade, float detail)
        {
            Material m = new Material(s);
            m.SetTexture("_MainTex", facade);
            m.SetTexture("_NoiseTex", noise);
            m.SetFloat("_Facade", useFacade);
            m.SetFloat("_Detail", detail);
            m.SetFloat("_Shade", 1f);
            return m;
        }

        private static Texture2D MakeTexture(int size, byte[] rgba, string name)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.SetPixelData(rgba, 0);
            t.Apply(true, true);
            return t;
        }
    }
}
