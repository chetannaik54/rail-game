using System;

namespace RailGame.Core
{
    public enum LocoKind { Electric, Diesel }
    public enum CoachKind { Lhb, Icf }

    public sealed class LocoSpec
    {
        public LocoKind Kind;
        public string Name, Blurb;
        public float MassT, Length, TractiveKn, PowerKw, MaxKmh;

        // Figures are rounded from published class data; good enough for play, not for training.
        public static readonly LocoSpec Electric = new LocoSpec
        {
            Kind = LocoKind.Electric, Name = "WAP-7 style", Blurb = "Electric  |  6,120 hp  |  140 km/h",
            MassT = 123, Length = 20.6f, TractiveKn = 322, PowerKw = 4560, MaxKmh = 140
        };

        public static readonly LocoSpec Diesel = new LocoSpec
        {
            Kind = LocoKind.Diesel, Name = "WDP-4D style", Blurb = "Diesel  |  4,500 hp  |  135 km/h",
            MassT = 123, Length = 23.0f, TractiveKn = 270, PowerKw = 2950, MaxKmh = 135
        };

        public static LocoSpec Get(LocoKind k) { return k == LocoKind.Electric ? Electric : Diesel; }
    }

    public sealed class CoachSpec
    {
        public CoachKind Kind;
        public string Name, Blurb;
        public float MassT, Length, BrakeDecel;

        public static readonly CoachSpec Lhb = new CoachSpec
        {
            Kind = CoachKind.Lhb, Name = "LHB style", Blurb = "Red, disc brakes, stops quicker",
            MassT = 48, Length = 24.0f, BrakeDecel = 0.95f
        };

        public static readonly CoachSpec Icf = new CoachSpec
        {
            Kind = CoachKind.Icf, Name = "ICF style", Blurb = "Blue, classic, longer braking distance",
            MassT = 45, Length = 22.3f, BrakeDecel = 0.78f
        };

        public static CoachSpec Get(CoachKind k) { return k == CoachKind.Lhb ? Lhb : Icf; }
    }

    public sealed class TrainPhysics
    {
        public const int MaxNotch = 8;
        private const float G = 9.81f;

        public readonly LocoSpec Loco;
        public readonly CoachSpec Coach;
        public readonly int Coaches;
        public readonly float MassT, Length;
        private readonly Route _route;

        // Controls
        public int Notch;                // 0..8
        public float Brake;              // 0..1 handle position
        public bool Emergency;
        public int Reverser = 1;         // +1, 0, -1
        public bool Wet;

        // State
        public float Front;              // distance of the front buffer along the route
        public float Speed;              // m/s, negative when rolling back
        public float Accel;
        public float EffectiveNotch;
        public float Cylinder;           // brake cylinder pressure, 0..1
        public float TractionKn;
        public bool Slipping;

        public float Kmh { get { return Math.Abs(Speed) * 3.6f; } }
        public float Rear { get { return Front - Length; } }
        public bool Stopped { get { return Speed == 0f; } }

        public TrainPhysics(Route route, LocoSpec loco, CoachSpec coach, int coaches)
        {
            _route = route;
            Loco = loco;
            Coach = coach;
            Coaches = coaches;
            MassT = loco.MassT + coach.MassT * coaches;
            Length = loco.Length + coach.Length * coaches;
        }

        public void SetReverser(int dir)
        {
            if (Stopped && Notch == 0) Reverser = Math.Sign(dir);
        }

        public void Step(float dt)
        {
            // Air brakes take time to build up and longer to release: the main thing to learn in this game.
            float target = Emergency ? 1.2f : MathUtil.Clamp01(Brake);
            float rate = target > Cylinder ? (Emergency ? 0.9f : 0.33f) : 0.24f;
            Cylinder = MathUtil.MoveTowards(Cylinder, target, rate * dt);

            bool cut = Emergency || Cylinder > 0.15f || Reverser == 0;
            float wanted = cut ? 0f : Notch;
            EffectiveNotch = MathUtil.MoveTowards(EffectiveNotch, wanted, (wanted < EffectiveNotch ? 4f : 1.6f) * dt);

            float v = Math.Abs(Speed);
            float frac = EffectiveNotch / MaxNotch;
            float te = Math.Min(Loco.TractiveKn * frac, Loco.PowerKw * frac / Math.Max(v, 1f));
            te *= 1f - MathUtil.Smooth(Loco.MaxKmh - 4f, Loco.MaxKmh + 1f, v * 3.6f);
            float adhesion = Loco.MassT * G * (Wet ? 0.24f : 0.36f) * (1f - 0.004f * Math.Min(v, 40f));
            Slipping = te > adhesion;
            if (Slipping) te = adhesion * 0.8f;
            TractionKn = te;

            // Average the gradient over the whole train, not just the engine.
            float grade = 0;
            for (int i = 0; i < 5; i++) grade += _route.Sample(Front - Length * (i + 0.5f) / 5f).Grade / 5f;
            float curve = Math.Abs(_route.Sample(Front - Length * 0.5f).Curvature);

            float kmh = v * 3.6f;
            float resist = MassT * G * (1.6f + 0.0054f * kmh + 0.00026f * kmh * kmh + curve * 700f) / 1000f; // kN
            float brake = Cylinder * Coach.BrakeDecel * (Wet ? 0.85f : 1f) * MassT;
            float push = te * Reverser - MassT * G * grade;
            float hold = resist + brake;

            if (Speed == 0f)
            {
                if (Math.Abs(push) <= hold) { Accel = 0f; return; }
                Accel = (push - Math.Sign(push) * hold) / MassT;
                Speed = Accel * dt;
            }
            else
            {
                float a = (push - Math.Sign(Speed) * hold) / MassT;
                float next = Speed + a * dt;
                if (Math.Sign(next) != Math.Sign(Speed) && Math.Abs(push) <= hold) next = 0f;   // come to rest
                Accel = (next - Speed) / dt;
                Speed = next;
            }
            Front += Speed * dt;
        }

        /// <summary>Distance needed to stop with the given brake setting, including build-up time.</summary>
        public float StoppingDistance(float setting)
        {
            float v = Math.Abs(Speed);
            float a = Math.Max(0.05f, setting * Coach.BrakeDecel * (Wet ? 0.85f : 1f) + 0.02f);
            float build = Math.Max(0f, setting - Cylinder) / 0.33f;
            return v * build * 0.6f + v * v / (2f * a);
        }
    }
}
