using RailGame.Core;
using UnityEngine;

namespace RailGame
{
    public sealed class GameAudio
    {
        private readonly AudioSource _roll, _motor, _horn, _rain, _brake, _clack, _ui;
        private readonly AudioClip _motorClip, _dieselClip, _clackClip, _chime, _alert;
        private float _joint;
        private bool _diesel;

        public GameAudio(Transform parent)
        {
            _motorClip = Clip("Motor", AudioGen.Motor());
            _dieselClip = Clip("Diesel", AudioGen.Diesel());
            _clackClip = Clip("Clack", AudioGen.Clack());
            _chime = Clip("Chime", AudioGen.Chime());
            _alert = Clip("Alert", AudioGen.Alert());
            _roll = Source(parent, "Roll", Clip("Roll", AudioGen.Rolling()));
            _motor = Source(parent, "Motor", _motorClip);
            _horn = Source(parent, "Horn", Clip("Horn", AudioGen.Horn()));
            _rain = Source(parent, "Rain", Clip("Rain", AudioGen.Rain()));
            _brake = Source(parent, "Brake", Clip("Brake", AudioGen.Brake()));
            _clack = Source(parent, "Clack", null);
            _ui = Source(parent, "Interface", null);
        }

        private static AudioClip Clip(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, AudioGen.Rate, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioSource Source(Transform parent, string name, AudioClip loop)
        {
            GameObject go = new GameObject("Audio " + name);
            go.transform.SetParent(parent, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = loop == null ? 1f : 0f;
            s.loop = loop != null;
            if (loop == null) return s;
            s.clip = loop;
            s.Play();
            return s;
        }

        public void SetEngine(LocoKind kind)
        {
            bool diesel = kind == LocoKind.Diesel;
            if (_diesel == diesel && _motor.clip != null && _motor.isPlaying) return;
            _diesel = diesel;
            _motor.clip = diesel ? _dieselClip : _motorClip;
            _motor.Play();
        }

        public void Chime() { _ui.PlayOneShot(_chime, 0.8f); }
        public void Alert() { _ui.PlayOneShot(_alert, 0.7f); }

        public void Silence()
        {
            foreach (AudioSource s in new[] { _roll, _motor, _horn, _rain, _brake }) s.volume = 0f;
        }

        public void Update(TrainPhysics t, bool horn, bool rain, View view, float distance, float openness, float dt)
        {
            float v = Mathf.Abs(t.Speed), inside = view == View.Cab ? 1f : 0f;
            float near = view == View.Cab ? 0.62f : Mathf.Clamp01(34f / Mathf.Max(34f, distance));
            float tunnel = 1f + (1f - openness) * 0.7f;
            float k = 1f - Mathf.Exp(-dt * 9f);

            Fade(_roll, Mathf.Clamp01(v / 26f) * 0.62f * near * tunnel, k);
            _roll.pitch = 0.65f + v / 42f;

            float power = t.EffectiveNotch / TrainPhysics.MaxNotch;
            if (_diesel)
            {
                Fade(_motor, (0.24f + 0.5f * power) * near, k);
                _motor.pitch = Mathf.Lerp(_motor.pitch, 0.62f + 0.75f * power, dt * 1.4f);
            }
            else
            {
                Fade(_motor, (0.06f + 0.42f * power * Mathf.Clamp01(0.35f + v / 20f)) * near, k);
                _motor.pitch = Mathf.Clamp(0.45f + v * 0.052f, 0.45f, 2.4f);
            }

            Fade(_horn, horn ? 0.85f * Mathf.Max(near, 0.35f) : 0f, 1f - Mathf.Exp(-dt * 22f));
            Fade(_rain, rain ? Mathf.Lerp(0.5f, 0.3f, inside) * openness : 0f, k);
            float squeal = t.Cylinder * Mathf.Clamp01(v / 3f) * Mathf.Clamp01(1.4f - v / 22f);
            Fade(_brake, squeal * 0.30f * near, k);
            _brake.pitch = 0.85f + v * 0.012f;

            _joint += v * dt;
            if (_joint > 13f)
            {
                _joint %= 13f;
                _clack.pitch = Mathf.Clamp(0.72f + v / 38f, 0.72f, 1.6f);
                _clack.PlayOneShot(_clackClip, Mathf.Clamp01(0.25f + v / 40f) * near * 0.8f);
            }
        }

        private static void Fade(AudioSource s, float target, float k) { s.volume = Mathf.Lerp(s.volume, Mathf.Clamp01(target), k); }
    }
}
