using RailGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The linker must keep this assembly even though almost nothing in the scene refers to it.
[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace RailGame
{
    /// <summary>Starts the game in any scene and runs the main loop. Everything else is created from here.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private enum State { Loading, Menu, Playing, Paused, Done }

        private const float SimStep = 1f / 60f;

        private readonly GameOptions _options = new GameOptions();
        private State _state = State.Loading;
        private Route _route;
        private Materials _mat;
        private WorldStreamer _world;
        private Atmosphere _air;
        private CameraRig _camera;
        private GameAudio _audio;
        private Hud _hud;
        private Menus _menus;
        private GameObject _loading;
        private GameSession _session;
        private AutoDriver _auto;
        private TrainView _train, _oncoming;
        private SignalView _signals;
        private float _oncomingFront, _oncomingWait = 20f, _simDebt;
        private bool _lights = true, _autoOn, _usedAuto;
        private int _fullWidth, _fullHeight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
            // The generated scene is empty, but if someone presses Play in a default scene, clear its camera and light.
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            new GameObject("Rail Game").AddComponent<GameRoot>();
        }

        private void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _fullWidth = Mathf.Max(Screen.width, Screen.height);
            _fullHeight = Mathf.Min(Screen.width, Screen.height);
            _options.Load();
            _route = new Route();
            _mat = new Materials();
            _world = new WorldStreamer(_route, _mat, transform);
            _air = new Atmosphere(_mat, transform);
            _camera = new CameraRig(_route, transform);
            _audio = new GameAudio(transform);
            BuildInterface();
            ApplyGraphics();
            NewSession();
            _air.Apply(_options.Time, _options.Rain);
        }

        private void BuildInterface()
        {
            GameObject events = new GameObject("Events");
            events.transform.SetParent(transform, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();

            GameObject go = new GameObject("Canvas");
            go.transform.SetParent(transform, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;    // fits both 4:3 tablets and long phones
            go.AddComponent<GraphicRaycaster>();

            GameObject look = new GameObject("Look area");
            Stretch(look, go.transform);
            Image clear = look.AddComponent<Image>();
            clear.color = new Color(0, 0, 0, 0);
            look.AddComponent<LookArea>().OnLook = d => { if (_state == State.Playing) _camera.Drag(d); };

            GameObject safe = new GameObject("Safe area");
            Stretch(safe, go.transform);
            safe.AddComponent<SafeArea>();

            _hud = new Hud(safe.transform);
            _hud.Power.OnMove = v => { TakeOver(); _session.Train.Notch = Mathf.RoundToInt(v * TrainPhysics.MaxNotch); };
            _hud.Brake.OnMove = v =>
            {
                TakeOver();
                _session.Train.Brake = v;
                if (v > 0.1f) _session.Train.Notch = 0;     // braking always cuts power
            };
            _hud.OnPause = () => SetPaused(true);
            _hud.OnCamera = () => _camera.Next();
            _hud.OnLights = () => _lights = !_lights;
            _hud.OnAuto = ToggleAuto;
            _hud.OnEmergency = () => { TakeOver(); if (!_session.Train.Stopped) { _session.Train.Emergency = true; _session.Train.Notch = 0; } };
            _hud.OnReverser = () =>
            {
                TakeOver();
                TrainPhysics t = _session.Train;
                if (!t.Stopped || t.Notch != 0) { _hud.Say("Stop with power at 0 to change direction", UiKit.Amber, 2.5f); return; }
                t.SetReverser(t.Reverser > 0 ? -1 : 1);
            };

            _menus = new Menus(safe.transform, _options)
            {
                OnStart = StartRun,
                OnResume = () => SetPaused(false),
                OnRestart = () => { NewSession(); StartRun(); },
                OnQuit = () => { NewSession(); ToMenu(); },
                OnChanged = train =>
                {
                    if (train) NewSession();
                    _air.Apply(_options.Time, _options.Rain);
                    ApplyGraphics();
                }
            };

            Image cover = UiKit.Box(go.transform, "Loading", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.045f, 0.065f, 0.075f, 1f));
            _loading = cover.gameObject;
            Stretch(_loading, go.transform);
            cover.type = Image.Type.Simple;
            cover.sprite = null;
            UiKit.Label(_loading.transform, "GHAT EXPRESS", new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(900, 90), 76, UiKit.Amber, TextAnchor.MiddleCenter, true);
            UiKit.Label(_loading.transform, "Laying track...", new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(600, 40), 28, UiKit.Muted);
            _hud.Root.SetActive(false);
        }

        private static void Stretch(GameObject go, Transform parent)
        {
            RectTransform r = UiKit.Place(go, parent, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private void ApplyGraphics()
        {
            bool high = _options.HighGraphics;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = high ? 60 : 30;
            QualitySettings.shadows = high ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = high ? 4 : 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            _world.Ahead = high ? 6 : 4;
            if (!Application.isMobilePlatform) return;
            // Tablets often have more pixels than the GPU can fill: draw at up to 1080 lines, or 720 for Smooth.
            int lines = Mathf.Min(_fullHeight, high ? 1080 : 720);
            int width = Mathf.RoundToInt(_fullWidth * (lines / (float)_fullHeight));
            Screen.SetResolution(width, lines, true);
        }

        private void NewSession()
        {
            LocoSpec loco = LocoSpec.Get(_options.Loco);
            CoachSpec coach = CoachSpec.Get(_options.Coach);
            _session = new GameSession(_route, loco, coach, _options.Coaches, _options.Rain);
            _auto = new AutoDriver(_session);
            _autoOn = _usedAuto = false;
            _simDebt = 0f;
            if (_train != null) _train.Destroy();
            if (_oncoming != null) { _oncoming.Destroy(); _oncoming = null; }
            if (_signals != null) Destroy(_signals.Holder);
            _train = new TrainView(_route, _mat, transform, loco, coach, _options.Coaches, 1);
            _train.Place(_session.Train.Front, 0f);
            _signals = new SignalView(_session, _mat, transform);
            _oncomingWait = 25f;
            _audio.SetEngine(_options.Loco);
        }

        private void ToMenu()
        {
            _state = State.Menu;
            _hud.Root.SetActive(false);
            _menus.ShowMain();
        }

        private void StartRun()
        {
            if (_session.Clock > 0f || _session.Train.Wet != _options.Rain) NewSession();
            _state = State.Playing;
            _menus.ShowNone();
            _hud.Root.SetActive(true);
            _camera.Set(View.Cab);
            _audio.Chime();
            _hud.Say("Mumbai to Pune. Doors closing soon.", UiKit.Cream, 5f);
        }

        private void SetPaused(bool on)
        {
            if (on && _state != State.Playing || !on && _state != State.Paused) return;
            _state = on ? State.Paused : State.Playing;
            if (on) { _menus.ShowPause(); _audio.Silence(); } else _menus.ShowNone();
            _hud.Root.SetActive(!on);
        }

        private void OnApplicationPause(bool paused) { if (paused) SetPaused(true); }

        private void ToggleAuto()
        {
            _autoOn = !_autoOn;
            _usedAuto |= _autoOn;
        }

        private void TakeOver() { _autoOn = false; }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            _world.Update(_session.Train.Front);
            if (_state == State.Loading)
            {
                if (!_world.Settled) return;
                _loading.SetActive(false);
                ToMenu();
            }

            Keys();
            bool horn = false;
            if (_state == State.Playing)
            {
                horn = _hud.Horn.Held || Input.GetKey(KeyCode.H) || _autoOn && _auto.Horn;
                _session.HornOn = horn;
                _simDebt += dt;
                while (_simDebt >= SimStep)
                {
                    _simDebt -= SimStep;
                    if (_autoOn) _auto.Tick(SimStep);
                    _session.Tick(SimStep);
                }
                Messages();
            }

            TrainPhysics t = _session.Train;
            float speed = _state == State.Playing ? t.Speed : 0f;
            _train.Place(t.Front + speed * _simDebt, speed);
            Oncoming(_state == State.Paused ? 0f : dt);
            if (_state == State.Playing || _state == State.Paused) _camera.Update(_train, t.Front, speed, dt); else _camera.Showcase(_train, dt);

            Vector3 cam = _camera.Camera.transform.position;
            float openness = TrainView.Openness(_route, t.Front - 5f);
            _signals.Update(cam);
            _air.Update(_train.Engine, _train.Loco.Length, _lights, openness, cam, openness, dt);
            if (_state != State.Paused)
                _audio.Update(t, horn, _options.Rain, _camera.Active, Vector3.Distance(cam, _train.Engine.position), openness, dt);
            if (_state == State.Playing) _hud.Update(_session, _camera.View, _lights, _autoOn, dt);
        }

        private void Messages()
        {
            while (_session.Messages.Count > 0)
            {
                SessionMessage m = _session.Messages.Dequeue();
                string pts = m.Points > 0 ? "  +" + m.Points : m.Points < 0 ? "  " + m.Points : "";
                _hud.Say(m.Text + pts, m.Points < 0 ? new Color(1f, 0.52f, 0.45f) : m.Points > 0 ? new Color(0.55f, 0.95f, 0.66f) : UiKit.Cream, m.Points == 0 ? 3f : 4.5f);
                if (m.Points < 0) _audio.Alert();
                if (m.Event == GameEvent.DoorsOpen || m.Event == GameEvent.DoorsClosed) _audio.Chime();
                if (m.Event != GameEvent.JourneyDone) continue;
                _state = State.Done;
                _hud.Root.SetActive(false);
                _menus.ShowDone(_session, _usedAuto);
            }
        }

        /// <summary>A train the other way every so often.</summary>
        private void Oncoming(float dt)
        {
            float front = _session.Train.Front;
            if (_oncoming == null)
            {
                _oncomingWait -= dt;
                if (_oncomingWait > 0f || _state != State.Playing || front + 1500f > _route.Length - 60f) return;
                bool diesel = _options.Loco == LocoKind.Electric;
                _oncoming = new TrainView(_route, _mat, transform, diesel ? LocoSpec.Diesel : LocoSpec.Electric,
                    _options.Coach == CoachKind.Lhb ? CoachSpec.Icf : CoachSpec.Lhb, 8, -1);
                _oncomingFront = front + 1500f;
            }
            const float speed = 17f;
            _oncomingFront -= speed * dt;
            _oncoming.Place(_oncomingFront, speed);
            if (_oncomingFront + _oncoming.Length > front - 500f && _oncomingFront > 60f) return;
            _oncoming.Destroy();
            _oncoming = null;
            _oncomingWait = Random.Range(45f, 100f);
        }

        /// <summary>Keyboard control, for testing in the Unity editor. Escape is also Android's Back.</summary>
        private void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_state == State.Playing) SetPaused(true);
                else if (_state == State.Paused) SetPaused(false);
            }
            if (_state != State.Playing) return;
            TrainPhysics t = _session.Train;
            if (Input.GetKeyDown(KeyCode.W)) { TakeOver(); t.Notch = Mathf.Min(TrainPhysics.MaxNotch, t.Notch + 1); }
            if (Input.GetKeyDown(KeyCode.S)) { TakeOver(); t.Notch = Mathf.Max(0, t.Notch - 1); }
            if (Input.GetKeyDown(KeyCode.D)) { TakeOver(); t.Brake = Mathf.Min(1f, t.Brake + 0.1f); t.Notch = 0; }
            if (Input.GetKeyDown(KeyCode.A)) { TakeOver(); t.Brake = Mathf.Max(0f, t.Brake - 0.1f); }
            if (Input.GetKeyDown(KeyCode.C)) _camera.Next();
            if (Input.GetKeyDown(KeyCode.L)) _lights = !_lights;
        }
    }
}
