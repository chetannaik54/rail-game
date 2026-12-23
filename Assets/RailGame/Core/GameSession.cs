using System;
using System.Collections.Generic;

namespace RailGame.Core
{
    public enum Aspect { Red, Yellow, DoubleYellow, Green }

    public enum Phase { Boarding, Driving, Finished }

    public enum GameEvent
    {
        None, DoorsOpen, DoorsClosed, StationMissed, SignalPassedAtDanger, Overspeed, HarshBraking,
        HornBonus, CrossingNoHorn, SignalCleared, EmergencyApplied, JourneyDone, HitBuffers
    }

    public struct SessionMessage
    {
        public GameEvent Event;
        public string Text;
        public int Points;
    }

    /// <summary>All the rules of a run: signals, stations, timetable and scoring. Knows nothing about Unity.</summary>
    public sealed class GameSession
    {
        private const float BoardingSeconds = 18f;
        private const float FirstBoardingSeconds = 7f;

        public readonly Route Route;
        public readonly TrainPhysics Train;
        public readonly Queue<SessionMessage> Messages = new Queue<SessionMessage>();
        public readonly float[] ArrivalPlan;       // seconds from start, per station

        public Phase Phase = Phase.Boarding;
        public int StationIndex;                   // boarding here, or the next stop when driving
        public float BoardingLeft = FirstBoardingSeconds;
        public float Clock;
        public int Score;
        public int StopsMade, PerfectStops, Penalties;
        public float LastStopError;
        public bool HornOn;

        private readonly bool[] _held, _passed;
        private readonly float[] _heldTimer;
        private readonly bool[] _crossingDone, _crossingHorn;
        private float _overspeedTimer, _harshTimer;
        private float _prevFront;

        public GameSession(Route route, LocoSpec loco, CoachSpec coach, int coaches, bool wet)
        {
            Route = route;
            Train = new TrainPhysics(route, loco, coach, coaches) { Wet = wet, Brake = 0.6f, Cylinder = 0.6f };
            Train.Front = route.Stations[0].StopBoard;
            _prevFront = Train.Front;

            int n = route.SignalPositions.Count;
            _held = new bool[n];
            _passed = new bool[n];
            _heldTimer = new float[n];
            foreach (int i in route.HeldSignals) _held[i] = true;
            foreach (Station st in route.Stations)
            {
                int i = StarterFor(st);
                if (i >= 0) _held[i] = true;
            }
            _crossingDone = new bool[route.LevelCrossings.Count];
            _crossingHorn = new bool[route.LevelCrossings.Count];
            ArrivalPlan = BuildTimetable();
        }

        private float[] BuildTimetable()
        {
            float[] plan = new float[Route.Stations.Count];
            float t = FirstBoardingSeconds;
            for (int i = 1; i < plan.Length; i++)
            {
                float from = Route.Stations[i - 1].StopBoard, to = Route.Stations[i].StopBoard;
                for (float s = from; s < to; s += 10f) t += 10f / (Route.SpeedLimit(s) / 3.6f * 0.82f);
                t += 55f;   // starting and stopping
                plan[i] = t;
                t += BoardingSeconds;
            }
            return plan;
        }

        /// <summary>Index of the signal that lets trains leave a station, or -1 at the end of the line.</summary>
        public int StarterFor(Station st)
        {
            for (int i = 0; i < Route.SignalPositions.Count; i++)
                if (Route.SignalPositions[i] > st.End && Route.SignalPositions[i] < st.End + 60f) return i;
            return -1;
        }

        public Aspect AspectOf(int i)
        {
            if (_passed[i] || _held[i]) return Aspect.Red;
            if (i + 1 >= Route.SignalPositions.Count) return Aspect.Yellow;   // the line ends in the next platform
            switch (AspectOf(i + 1))
            {
                case Aspect.Red: return Aspect.Yellow;
                case Aspect.Yellow: return Aspect.DoubleYellow;
                default: return Aspect.Green;
            }
        }

        /// <summary>Index of the next signal ahead, or -1.</summary>
        public int NextSignal
        {
            get
            {
                for (int i = 0; i < Route.SignalPositions.Count; i++)
                    if (Route.SignalPositions[i] > Train.Front) return i;
                return -1;
            }
        }

        public Station NextStation { get { return Route.Stations[StationIndex]; } }

        public float DistanceToStop { get { return NextStation.StopBoard - Train.Front; } }

        private void Say(GameEvent e, string text, int points)
        {
            Score = Math.Max(0, Score + points);
            if (points < 0) Penalties++;
            Messages.Enqueue(new SessionMessage { Event = e, Text = text, Points = points });
        }

        private void TripBrakes()
        {
            Train.Emergency = true;
            Train.Notch = 0;
        }

        public void Tick(float dt)
        {
            if (Phase == Phase.Finished) { Train.Notch = 0; Train.Brake = 1f; Train.Step(dt); return; }

            Clock += dt;
            if (Phase == Phase.Boarding) Train.Notch = 0;   // doors are open: no traction
            Train.Step(dt);
            if (Train.Emergency && Train.Stopped) { Train.Emergency = false; Train.Brake = 1f; Train.Notch = 0; }

            UpdateSignals(dt);
            if (Phase == Phase.Boarding) UpdateBoarding(dt); else UpdateDriving(dt);
            _prevFront = Train.Front;
        }

        private void UpdateSignals(float dt)
        {
            for (int i = 0; i < _held.Length; i++)
            {
                float pos = Route.SignalPositions[i];
                if (_held[i] && Route.HeldSignals.Contains(i) && pos - Train.Front < 750f)
                {
                    _heldTimer[i] += dt;
                    if (_heldTimer[i] > 26f)
                    {
                        _held[i] = false;
                        Say(GameEvent.SignalCleared, "Signal cleared, proceed", 0);
                    }
                }
                if (!_passed[i] && _prevFront < pos && Train.Front >= pos)
                {
                    if (AspectOf(i) == Aspect.Red)
                    {
                        Say(GameEvent.SignalPassedAtDanger, "Signal passed at danger!", -100);
                        TripBrakes();
                    }
                    _held[i] = false;
                    _passed[i] = true;
                }
            }
        }

        private void UpdateBoarding(float dt)
        {
            BoardingLeft -= dt;
            if (BoardingLeft > 0f) return;
            int starter = StarterFor(NextStation);
            if (starter >= 0) _held[starter] = false;
            StationIndex++;
            Phase = Phase.Driving;
            Say(GameEvent.DoorsClosed, "Doors closed. Next stop " + NextStation.Name, 0);
        }

        private void UpdateDriving(float dt)
        {
            Station st = NextStation;
            bool last = StationIndex == Route.Stations.Count - 1;

            if (Train.Stopped && Train.Front < st.End + 6f && Train.Front > st.End - 75f)
            {
                LastStopError = Math.Abs(Train.Front - st.StopBoard);
                int pts = LastStopError <= 3f ? 200 : LastStopError <= 10f ? 140 : LastStopError <= 30f ? 80 : 40;
                float late = Clock - ArrivalPlan[StationIndex];
                int onTime = late < 30f ? 100 : late < 120f ? 50 : 0;
                StopsMade++;
                if (LastStopError <= 3f) PerfectStops++;
                string how = LastStopError <= 3f ? "Perfect stop" : LastStopError <= 10f ? "Good stop" : "Stopped";
                string when = onTime == 100 ? ", on time" : onTime == 50 ? ", slightly late" : ", late";
                Say(GameEvent.DoorsOpen, st.Name + ": " + how + when, pts + onTime);
                if (last)
                {
                    Phase = Phase.Finished;
                    Say(GameEvent.JourneyDone, "Journey complete", 0);
                }
                else
                {
                    Phase = Phase.Boarding;
                    BoardingLeft = BoardingSeconds;
                }
                return;
            }

            if (!last && Train.Front > st.End + 60f)
            {
                Say(GameEvent.StationMissed, "Missed the stop at " + st.Name, -150);
                StationIndex++;
            }

            if (Train.Front > Route.Length - 40f && Train.Speed > 0f)
            {
                Say(GameEvent.HitBuffers, "Ran into the buffer stop", -200);
                Train.Speed = 0f;
                Train.Front = Route.Length - 40f;
                Phase = Phase.Finished;
                Say(GameEvent.JourneyDone, "Journey complete", 0);
                return;
            }
            if (Train.Rear < 20f && Train.Speed < 0f) Train.Speed = 0f;

            float over = Train.Kmh - Route.SpeedLimit(Train.Front);
            if (over > 4f)
            {
                _overspeedTimer += dt;
                if (_overspeedTimer > 4f)
                {
                    _overspeedTimer = 0f;
                    Say(GameEvent.Overspeed, "Over the speed limit", -20);
                    if (over > 25f) { TripBrakes(); Say(GameEvent.EmergencyApplied, "Automatic brake applied", 0); }
                }
            }
            else _overspeedTimer = Math.Max(0f, _overspeedTimer - dt);

            _harshTimer -= dt;
            if (Train.Accel < -0.98f && _harshTimer <= 0f)
            {
                _harshTimer = 8f;
                Say(GameEvent.HarshBraking, "Harsh braking", -15);
            }

            for (int i = 0; i < _crossingDone.Length; i++)
            {
                float d = Route.LevelCrossings[i] - Train.Front;
                if (d > 0f && d < 650f && HornOn && !_crossingHorn[i])
                {
                    _crossingHorn[i] = true;
                    Say(GameEvent.HornBonus, "Horn for level crossing", 30);
                }
                if (d <= 0f && !_crossingDone[i])
                {
                    _crossingDone[i] = true;
                    if (!_crossingHorn[i]) Say(GameEvent.CrossingNoHorn, "No horn at level crossing", -30);
                }
            }
        }

        /// <summary>The highest speed (m/s) that still allows stopping or slowing for everything ahead.</summary>
        public float SafeSpeed(float decel)
        {
            float front = Train.Front;
            float v = Route.SpeedLimit(front) / 3.6f;
            float at, kmh, s = front;
            while (Route.NextLimit(s, out at, out kmh) && at - front < 2500f)
            {
                float vl = kmh / 3.6f;
                v = Math.Min(v, (float)Math.Sqrt(vl * vl + 2f * decel * Math.Max(0f, at - front - 25f)));
                s = at;
            }
            float stop = DistanceToStop;
            int sig = NextSignal;
            if (sig >= 0 && AspectOf(sig) == Aspect.Red) stop = Math.Min(stop, Route.SignalPositions[sig] - front - 30f);
            return Math.Min(v, (float)Math.Sqrt(2f * decel * Math.Max(0f, stop)));
        }
    }

    /// <summary>A careful driver. Used by the automated test, and by the "Auto" button in the game.</summary>
    public sealed class AutoDriver
    {
        private readonly GameSession _s;
        private float _think;
        public bool Horn;

        public AutoDriver(GameSession s) { _s = s; }

        public void Tick(float dt)
        {
            _think -= dt;
            if (_think > 0f) return;
            _think = 0.25f;

            TrainPhysics t = _s.Train;
            if (_s.Phase != Phase.Driving) { t.Notch = 0; t.Brake = 0.6f; Horn = false; return; }
            if (t.Emergency) return;
            if (t.Reverser != 1) { t.Notch = 0; if (t.Stopped) t.SetReverser(1); else t.Brake = 0.8f; return; }

            float full = t.Coach.BrakeDecel * (t.Wet ? 0.85f : 1f);
            float cruise = _s.SafeSpeed(full * 0.42f);
            float target = cruise * 0.985f - 0.3f;
            float v = t.Speed;
            float stop = _s.DistanceToStop;
            int sig = _s.NextSignal;
            bool red = sig >= 0 && _s.AspectOf(sig) == Aspect.Red;
            if (red) stop = Math.Min(stop, _s.Route.SignalPositions[sig] - t.Front - 30f);

            if (stop < 400f)
            {
                // Final approach: ask for exactly the deceleration that ends at the board.
                float need = v * v / (2f * Math.Max(stop - v * 0.9f, 0.4f));
                bool creep = stop > 2.5f && v < Math.Min(2.2f, 0.35f + stop * 0.12f);
                t.Notch = creep ? 2 : 0;
                t.Brake = creep ? 0f : need > full * 0.24f || stop < 2.5f ? MathUtil.Clamp(need / full, 0.12f, 1f) : 0f;
                if (!creep && need < full * 0.2f && v < 6f && stop > 60f) t.Notch = 3;
            }
            else if (v > target + 0.5f)
            {
                t.Notch = 0;
                t.Brake = MathUtil.Clamp((v - target) * 0.16f, 0.1f, 0.8f);
            }
            else
            {
                t.Brake = 0f;
                float gap = target - v;
                t.Notch = gap > 2.5f ? 8 : gap > 1.2f ? 6 : gap > 0.4f ? 4 : gap > 0f ? 2 : 0;
                if (t.Slipping) t.Notch = Math.Max(1, t.Notch - 2);
            }

            Horn = false;
            foreach (float c in _s.Route.LevelCrossings)
                if (c - t.Front > 380f && c - t.Front < 480f) Horn = true;
        }
    }
}
