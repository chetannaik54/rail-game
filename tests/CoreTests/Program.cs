using System;
using System.Collections.Generic;
using System.Numerics;
using RailGame.Core;

/// <summary>Plain console tests: no packages to restore, so they run in seconds before a long Unity build.</summary>
public static class Program
{
    private static int _failed, _passed;

    private static void Check(bool ok, string what)
    {
        if (ok) { _passed++; return; }
        _failed++;
        Console.WriteLine("FAIL  " + what);
    }

    public static int Main()
    {
        RouteTests();
        PhysicsTests();
        RuleTests();
        MeshTests();
        JourneyTests();
        Console.WriteLine(_passed + " passed, " + _failed + " failed");
        return _failed == 0 ? 0 : 1;
    }

    private static void RouteTests()
    {
        var r = new Route();
        float maxGrade = 0, extent = 0;
        for (float s = 1; s < r.Length - 2; s += 1f)
        {
            TrackPoint a = r.Sample(s), b = r.Sample(s + 1f);
            Check(Math.Abs(Vector3.Distance(a.Position, b.Position) - 1f) < 0.02f, "track step is 1 m at " + s);
            Check(Vector3.Dot(a.Forward, b.Forward) > 0.9999f, "no kink at " + s);
            Check(Math.Abs(a.Curvature) < 1f / 690f, "radius at least 700 m at " + s);
            maxGrade = Math.Max(maxGrade, a.Grade);
            extent = Math.Max(extent, a.Position.Length());
        }
        Frame f = r.Sample(5000).Frame;
        Check(f.Up.Y > 0.99f && Math.Abs(Vector3.Dot(f.Up, f.Right)) < 1e-4f, "frame is upright and orthogonal");
        Check(Vector3.Dot(Vector3.Cross(f.Up, f.Forward), f.Right) > 0.99f, "frame uses Unity handedness");
        Check(maxGrade > 0.02f && maxGrade < 0.025f, "ghat gradient near 1 in 45");
        Check(extent < 8000f, "route stays near the origin, got " + extent);
        foreach (Station st in r.Stations)
        {
            Check(!r.InTunnel(st.Start) && !r.InTunnel(st.End) && !r.OnViaduct(st.Center), st.Name + " on open ground");
            Check(Math.Abs(r.Sample(st.Center).Grade) < 0.001f, st.Name + " is level");
        }
        foreach (float s in r.SignalPositions) Check(!r.InTunnel(s), "signal outside tunnel at " + s);
    }

    private static TrainPhysics NewTrain(LocoSpec l, CoachSpec c, bool wet = false)
    {
        return new TrainPhysics(new Route(), l, c, 10) { Front = 2700, Wet = wet };
    }

    private static float TimeTo(TrainPhysics t, float kmh)
    {
        float time = 0;
        t.Notch = 8;
        while (t.Kmh < kmh && time < 600) { t.Step(0.02f); time += 0.02f; }
        return time;
    }

    private static float StopFrom(TrainPhysics t, float kmh, bool emergency)
    {
        t.Speed = kmh / 3.6f;
        t.Brake = 1f;
        t.Emergency = emergency;
        float from = t.Front;
        for (int i = 0; i < 20000 && !t.Stopped; i++) t.Step(0.02f);
        return t.Front - from;
    }

    private static void PhysicsTests()
    {
        float e = TimeTo(NewTrain(LocoSpec.Electric, CoachSpec.Lhb), 60);
        float d = TimeTo(NewTrain(LocoSpec.Diesel, CoachSpec.Lhb), 60);
        float eWet = TimeTo(NewTrain(LocoSpec.Electric, CoachSpec.Lhb, true), 60);
        float lhb = StopFrom(NewTrain(LocoSpec.Electric, CoachSpec.Lhb), 100, false);
        float icf = StopFrom(NewTrain(LocoSpec.Electric, CoachSpec.Icf), 100, false);
        float emg = StopFrom(NewTrain(LocoSpec.Electric, CoachSpec.Lhb), 100, true);
        Console.WriteLine("0-60 km/h: electric {0:0}s, diesel {1:0}s, electric wet {2:0}s", e, d, eWet);
        Console.WriteLine("100-0 km/h: LHB {0:0}m, ICF {1:0}m, LHB emergency {2:0}m", lhb, icf, emg);
        Check(e > 25 && e < 80, "electric 0-60 is believable");
        Check(d > e, "diesel is slower than electric");
        Check(eWet > e, "rain slows the start");
        Check(lhb > 300 && lhb < 900 && icf > lhb && emg < lhb, "stopping distances are ordered");

        var hill = NewTrain(LocoSpec.Electric, CoachSpec.Lhb);
        hill.Front = 9200;
        hill.Notch = 0;
        for (int i = 0; i < 500; i++) hill.Step(0.02f);
        Check(hill.Speed < 0, "rolls back on the ghat with no brake");
        hill.Speed = 0; hill.Brake = 1; hill.Cylinder = 1;
        for (int i = 0; i < 500; i++) hill.Step(0.02f);
        Check(hill.Stopped, "brake holds the train on the ghat");
        hill.Brake = 0; hill.Notch = 8;
        for (int i = 0; i < 3000; i++) hill.Step(0.02f);
        Check(hill.Speed > 5, "electric restarts on the ghat, got " + hill.Kmh + " km/h");

        var ghatDiesel = NewTrain(LocoSpec.Diesel, CoachSpec.Icf, true);
        ghatDiesel.Front = 9000; ghatDiesel.Notch = 8;
        for (int i = 0; i < 4000; i++) ghatDiesel.Step(0.02f);
        Check(ghatDiesel.Speed > 3, "diesel restarts on the wet ghat, got " + ghatDiesel.Kmh + " km/h");
    }

    private static void RuleTests()
    {
        var g = new GameSession(new Route(), LocoSpec.Electric, CoachSpec.Lhb, 10, false);
        Check(g.AspectOf(0) == Aspect.Red, "starter is red while boarding");
        g.Train.Notch = 8; g.Train.Brake = 0;
        for (int i = 0; i < 100; i++) { g.Train.Notch = 8; g.Tick(0.02f); }
        Check(g.Train.Stopped, "cannot drive off with doors open");
        for (int i = 0; i < 400; i++) g.Tick(0.02f);
        Check(g.Phase == Phase.Driving && g.AspectOf(0) != Aspect.Red, "starter clears after boarding");
        Check(g.AspectOf(2) == Aspect.Yellow && g.AspectOf(1) == Aspect.DoubleYellow, "aspects step up behind a red");

        // Ignore everything and drive flat out: must be caught at the held red signal.
        bool spad = false;
        for (int i = 0; i < 20000 && !spad; i++)
        {
            g.Train.Emergency = false; g.Train.Brake = 0; g.Train.Notch = 8;
            g.Tick(0.02f);
            while (g.Messages.Count > 0) spad |= g.Messages.Dequeue().Event == GameEvent.SignalPassedAtDanger;
        }
        Check(spad && g.Train.Emergency, "passing a red trips the brakes");
    }

    private static void CheckMesh(MeshData m, string name)
    {
        int bad = 0;
        for (int i = 0; i < m.VertexCount; i++)
        {
            Vector3 p = m.Positions[i], n = m.Normals[i];
            if (float.IsNaN(p.X + p.Y + p.Z) || Math.Abs(n.Length() - 1f) > 0.01f) bad++;
        }
        Check(bad == 0, name + " has " + bad + " bad vertices");
        Check(m.Indices.Count % 3 == 0 && m.Indices.TrueForAll(i => i >= 0 && i < m.VertexCount), name + " indices are valid");
    }

    private static void MeshTests()
    {
        foreach (LocoSpec l in new[] { LocoSpec.Electric, LocoSpec.Diesel }) CheckMesh(VehicleModels.Loco(l), l.Name);
        foreach (CoachSpec c in new[] { CoachSpec.Lhb, CoachSpec.Icf }) CheckMesh(VehicleModels.Coach(c), c.Name);
        CheckMesh(VehicleModels.CabInterior(), "cab");
        var world = new WorldBuilder(new Route());
        int most = 0;
        for (int i = -3; i <= world.ChunkCount; i++)
        {
            ChunkMesh c = world.Build(i);
            CheckMesh(c.Ground, "ground " + i);
            CheckMesh(c.Solid, "solid " + i);
            CheckMesh(c.Walls, "walls " + i);
            most = Math.Max(most, c.Ground.VertexCount + c.Solid.VertexCount + c.Walls.VertexCount);
        }
        Console.WriteLine("Heaviest 200 m of scenery: " + most + " vertices");
        Check(most < 110000, "scenery stays within the budget");
    }

    private static void JourneyTests()
    {
        var route = new Route();
        foreach (LocoSpec loco in new[] { LocoSpec.Electric, LocoSpec.Diesel })
            foreach (CoachSpec coach in new[] { CoachSpec.Lhb, CoachSpec.Icf })
                foreach (bool wet in new[] { false, true })
                {
                    var g = new GameSession(route, loco, coach, 10, wet);
                    var ai = new AutoDriver(g);
                    var events = new List<string>();
                    float dt = 1f / 30f, t = 0, worst = 0;
                    while (g.Phase != Phase.Finished && t < 3600)
                    {
                        ai.Tick(dt);
                        g.HornOn = ai.Horn;
                        g.Tick(dt);
                        t += dt;
                        while (g.Messages.Count > 0)
                        {
                            SessionMessage m = g.Messages.Dequeue();
                            if (m.Points < 0) events.Add(m.Text + " @" + g.Train.Front.ToString("0"));
                            if (m.Event == GameEvent.DoorsOpen) worst = Math.Max(worst, g.LastStopError);
                        }
                    }
                    string name = loco.Name + " / " + coach.Name + (wet ? " / rain" : "");
                    Console.WriteLine("{0,-38} {1:0.0} min, score {2}, worst stop {3:0.0} m, late {4:0}s {5}",
                        name, t / 60, g.Score, worst, g.Clock - g.ArrivalPlan[3], string.Join("; ", events));
                    Check(g.Phase == Phase.Finished && g.StopsMade == 3, name + " reaches Pune with every stop made");
                    Check(events.Count == 0, name + " has no penalties");
                    Check(worst < 10f, name + " stops accurately");
                }
    }
}
