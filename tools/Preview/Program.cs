using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using RailGame.Core;

/// <summary>Exports generated geometry so preview.mjs can render it without Unity. Usage: Preview outDir s,s,s</summary>
public static class Program
{
    private static readonly HashSet<string> Done = new HashSet<string>();
    private static string _dir;

    private static void Save(string name, MeshData m)
    {
        if (!Done.Add(name)) return;
        using (var w = new BinaryWriter(File.Create(Path.Combine(_dir, name + ".bin"))))
        {
            w.Write(m.VertexCount);
            w.Write(m.Indices.Count);
            foreach (Vector3 v in m.Positions) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
            foreach (Vector3 v in m.Normals) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
            foreach (Rgba c in m.Colors) { w.Write(c.R); w.Write(c.G); w.Write(c.B); w.Write(c.A); }
            foreach (Vector2 v in m.Uvs) { w.Write(v.X); w.Write(v.Y); }
            foreach (Vector2 v in m.Extras) { w.Write(v.X); w.Write(v.Y); }
            foreach (int i in m.Indices) w.Write(i);
        }
    }

    private static string J(Vector3 v) { return FormattableString.Invariant($"[{v.X},{v.Y},{v.Z}]"); }

    public static void Main(string[] args)
    {
        _dir = args[0];
        Directory.CreateDirectory(_dir);
        var route = new Route();
        var world = new WorldBuilder(route);
        File.WriteAllBytes(Path.Combine(_dir, "facade.rgba"), TextureGen.Facade(512));
        File.WriteAllBytes(Path.Combine(_dir, "noise.rgba"), TextureGen.Noise(256));
        foreach (LocoSpec l in new[] { LocoSpec.Electric, LocoSpec.Diesel }) Save("loco" + l.Kind, VehicleModels.Loco(l));
        foreach (CoachSpec c in new[] { CoachSpec.Lhb, CoachSpec.Icf }) Save("coach" + c.Kind, VehicleModels.Coach(c));
        Save("cab", VehicleModels.CabInterior());
        Console.WriteLine("verts: electric {0}, diesel {1}, LHB {2}, ICF {3}", VehicleModels.Loco(LocoSpec.Electric).VertexCount,
            VehicleModels.Loco(LocoSpec.Diesel).VertexCount, VehicleModels.Coach(CoachSpec.Lhb).VertexCount, VehicleModels.Coach(CoachSpec.Icf).VertexCount);

        var sb = new StringBuilder("{\"scenes\":[");
        for (int a = 1; a < args.Length; a++)
        {
            string[] q = args[a].Split(':');      // front distance : loco : coach
            float s = float.Parse(q[0]);
            var loco = LocoSpec.Get(q.Length > 1 && q[1] == "D" ? LocoKind.Diesel : LocoKind.Electric);
            var coach = CoachSpec.Get(q.Length > 2 && q[2] == "I" ? CoachKind.Icf : CoachKind.Lhb);
            int c0 = (int)Math.Floor(s / WorldBuilder.ChunkLength);
            if (a > 1) sb.Append(',');
            sb.Append("{\"chunks\":[");
            for (int i = c0 - 3; i <= c0 + 6; i++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                ChunkMesh c = world.Build(i);
                Save("g" + i, c.Ground);
                Save("s" + i, c.Solid);
                Save("w" + i, c.Walls);
                Console.WriteLine("chunk {0}: ground {1}, solid {2}, walls {3} verts, {4} ms", i, c.Ground.VertexCount, c.Solid.VertexCount, c.Walls.VertexCount, clock.ElapsedMilliseconds);
                if (i > c0 - 3) sb.Append(',');
                sb.Append("{\"i\":" + i + ",\"o\":" + J(c.Origin) + "}");
            }
            sb.Append("],\"cars\":[");
            float at = s;
            for (int k = 0; k <= 10; k++)
            {
                float len = k == 0 ? loco.Length : coach.Length, mid = at - len / 2;
                Vector3 f = route.Sample(mid + VehicleModels.Pivot(len)).Position, b = route.Sample(mid - VehicleModels.Pivot(len)).Position;
                if (k > 0) sb.Append(',');
                float tun = route.InTunnel(mid) ? 0.12f : 1f;
                sb.Append("{\"m\":\"" + (k == 0 ? "loco" + loco.Kind : "coach" + coach.Kind) + "\",\"p\":" + J((f + b) / 2) + ",\"f\":" + J(Vector3.Normalize(f - b)) + FormattableString.Invariant($",\"sh\":{tun}}}"));
                at -= len;
            }
            Vector3 eye = VehicleModels.DriverEye(loco);
            TrackPoint tp = route.Sample(s);
            sb.Append("],\"eye\":" + J(eye) + ",\"p\":" + J(tp.Position) + ",\"f\":" + J(tp.Forward) + ",\"r\":" + J(tp.Right) + "}");
        }
        sb.Append("],\"air\":{");
        bool firstA = true;
        foreach (TimeOfDay t in Enum.GetValues(typeof(TimeOfDay)))
            foreach (bool rain in new[] { false, true })
            {
                AtmospherePreset p = AtmospherePreset.Get(t, rain);
                Func<Rgba, float, string> v = (c, w) => FormattableString.Invariant($"[{c.R},{c.G},{c.B},{w}]");
                if (!firstA) sb.Append(',');
                firstA = false;
                sb.Append("\"" + t + (rain ? "Rain" : "") + "\":{\"_RGSunDir\":" + v(new Rgba(p.SunDir.X, p.SunDir.Y, p.SunDir.Z), 0) + ",\"_RGSun\":" + v(p.Sun, 1) + ",\"_RGSky\":" + v(p.Sky, 1)
                    + ",\"_RGGround\":" + v(p.Ground, 1) + ",\"_RGFog\":" + v(p.Fog, p.Density) + ",\"_RGFogSun\":" + v(p.FogSun, 1) + ",\"_RGZenith\":" + v(p.Zenith, p.Cloud)
                    + FormattableString.Invariant($",\"_RGParams\":[{p.Night},{p.Wet},0,0]}}"));
            }
        sb.Append("}}");
        File.WriteAllText(Path.Combine(_dir, "scenes.json"), sb.ToString());
    }
}
