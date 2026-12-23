using System;
using System.Numerics;

namespace RailGame.Core
{
    public enum TimeOfDay { Morning, Evening, Night }

    /// <summary>Sun, sky and haze values for one time of day, optionally in the monsoon.</summary>
    public sealed class AtmospherePreset
    {
        public Vector3 SunDir;
        public Rgba Sun, Sky, Ground, Fog, FogSun, Zenith;
        public float Density, Cloud, Night, Wet;

        public static AtmospherePreset Get(TimeOfDay time, bool rain)
        {
            AtmospherePreset p;
            switch (time)
            {
                case TimeOfDay.Evening:
                    p = new AtmospherePreset
                    {
                        SunDir = new Vector3(-0.62f, 0.26f, 0.60f), Sun = new Rgba(1.28f, 0.80f, 0.44f), Sky = new Rgba(0.56f, 0.53f, 0.62f),
                        Ground = new Rgba(0.40f, 0.31f, 0.27f), Fog = new Rgba(0.80f, 0.62f, 0.52f), FogSun = new Rgba(1.0f, 0.70f, 0.38f),
                        Zenith = new Rgba(0.27f, 0.36f, 0.56f), Density = 0.00115f, Cloud = 0.45f, Night = 0.35f
                    };
                    break;
                case TimeOfDay.Night:
                    p = new AtmospherePreset
                    {
                        SunDir = new Vector3(0.45f, 0.62f, -0.40f), Sun = new Rgba(0.13f, 0.17f, 0.27f), Sky = new Rgba(0.085f, 0.105f, 0.17f),
                        Ground = new Rgba(0.045f, 0.048f, 0.062f), Fog = new Rgba(0.075f, 0.088f, 0.135f), FogSun = new Rgba(0.10f, 0.12f, 0.18f),
                        Zenith = new Rgba(0.018f, 0.026f, 0.062f), Density = 0.0011f, Cloud = 0.25f, Night = 1f
                    };
                    break;
                default:
                    p = new AtmospherePreset
                    {
                        SunDir = new Vector3(0.52f, 0.66f, -0.38f), Sun = new Rgba(0.98f, 0.90f, 0.74f), Sky = new Rgba(0.48f, 0.55f, 0.66f),
                        Ground = new Rgba(0.30f, 0.27f, 0.23f), Fog = new Rgba(0.74f, 0.79f, 0.83f), FogSun = new Rgba(0.93f, 0.89f, 0.80f),
                        Zenith = new Rgba(0.24f, 0.45f, 0.74f), Density = 0.00092f, Cloud = 0.4f, Night = 0f
                    };
                    break;
            }
            p.SunDir = Vector3.Normalize(p.SunDir);
            if (!rain) return p;

            float k = time == TimeOfDay.Night ? 0.5f : 0.16f;
            Rgba grey = time == TimeOfDay.Night ? new Rgba(0.062f, 0.072f, 0.098f) : time == TimeOfDay.Evening ? new Rgba(0.44f, 0.42f, 0.44f) : new Rgba(0.55f, 0.60f, 0.63f);
            p.Sun = p.Sun.Scale(k);
            p.Sky = Rgba.Lerp(p.Sky, grey, 0.6f).Scale(1.02f);
            p.Fog = grey;
            p.FogSun = grey.Scale(1.06f);
            p.Zenith = grey.Scale(0.72f);
            p.Density *= 1.75f;
            p.Cloud = 1f;
            p.Wet = 1f;
            p.Night = Math.Max(p.Night, 0.22f);
            return p;
        }
    }
}
