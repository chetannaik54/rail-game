using System;
using RailGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RailGame
{
    public sealed class GameOptions
    {
        public LocoKind Loco = LocoKind.Electric;
        public CoachKind Coach = CoachKind.Lhb;
        public int Coaches = 10;
        public TimeOfDay Time = TimeOfDay.Morning;
        public bool Rain;
        public bool HighGraphics = true;

        public void Load()
        {
            Loco = (LocoKind)PlayerPrefs.GetInt("loco", 0);
            Coach = (CoachKind)PlayerPrefs.GetInt("coach", 0);
            Coaches = Mathf.Clamp(PlayerPrefs.GetInt("coaches", 10), 6, 12);
            Time = (TimeOfDay)PlayerPrefs.GetInt("time", 0);
            Rain = PlayerPrefs.GetInt("rain", 0) == 1;
            HighGraphics = PlayerPrefs.GetInt("high", 1) == 1;
        }

        public void Save()
        {
            PlayerPrefs.SetInt("loco", (int)Loco);
            PlayerPrefs.SetInt("coach", (int)Coach);
            PlayerPrefs.SetInt("coaches", Coaches);
            PlayerPrefs.SetInt("time", (int)Time);
            PlayerPrefs.SetInt("rain", Rain ? 1 : 0);
            PlayerPrefs.SetInt("high", HighGraphics ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public sealed class Menus
    {
        private static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), ML = new Vector2(0, 0.5f), Mid = new Vector2(0.5f, 0.5f), BC = new Vector2(0.5f, 0), TC = new Vector2(0.5f, 1);

        private readonly GameOptions _o;
        private readonly GameObject _main, _pause, _done;
        private readonly Text _loco, _locoInfo, _coach, _coachInfo, _count, _time, _weather, _graphics, _best;
        private readonly Text _doneTitle, _doneScore, _doneInfo, _doneStars;

        public Action OnStart, OnResume, OnRestart, OnQuit;
        public Action<bool> OnChanged;   // true when the train itself changed

        public Menus(Transform parent, GameOptions options)
        {
            _o = options;

            // Main menu: a panel on the left, with the train on show to the right
            Image panel = UiKit.Box(parent, "Menu", ML, new Vector2(36, 0), new Vector2(640, 828), new Color(0.045f, 0.065f, 0.075f, 0.90f));
            _main = panel.gameObject;
            Transform p = panel.transform;
            UiKit.Label(p, "GHAT EXPRESS", TL, new Vector2(40, -32), new Vector2(560, 64), 56, UiKit.Amber, TextAnchor.MiddleLeft, true);
            UiKit.Label(p, "Drive from Mumbai to Pune over the Bhor Ghat", TL, new Vector2(42, -98), new Vector2(560, 30), 22, UiKit.Muted, TextAnchor.MiddleLeft);

            _loco = Row(p, 0, "ENGINE", out _locoInfo, d => { _o.Loco = _o.Loco == LocoKind.Electric ? LocoKind.Diesel : LocoKind.Electric; Changed(true); });
            _coach = Row(p, 1, "COACHES", out _coachInfo, d => { _o.Coach = _o.Coach == CoachKind.Lhb ? CoachKind.Icf : CoachKind.Lhb; Changed(true); });
            Text none;
            _count = Row(p, 2, "LENGTH", out none, d => { _o.Coaches = Mathf.Clamp(_o.Coaches + d * 2, 6, 12); Changed(true); });
            _time = Row(p, 3, "TIME", out none, d => { _o.Time = (TimeOfDay)(((int)_o.Time + d + 3) % 3); Changed(false); });
            _weather = Row(p, 4, "WEATHER", out none, d => { _o.Rain = !_o.Rain; Changed(false); });
            _graphics = Row(p, 5, "GRAPHICS", out none, d => { _o.HighGraphics = !_o.HighGraphics; Changed(false); });
            UiKit.Button(p, "START JOURNEY", BC, new Vector2(0, 66), new Vector2(560, 96), new Color(0.13f, 0.50f, 0.31f, 1f), 34, () => OnStart());
            _best = UiKit.Label(p, "", BC, new Vector2(0, 20), new Vector2(560, 30), 20, UiKit.Muted);

            _pause = Card(parent, "Paused", 460);
            UiKit.Label(_pause.transform, "PAUSED", TC, new Vector2(0, -40), new Vector2(500, 60), 46, UiKit.Cream, TextAnchor.MiddleCenter, true);
            UiKit.Button(_pause.transform, "RESUME", TC, new Vector2(0, -130), new Vector2(460, 84), new Color(0.13f, 0.50f, 0.31f, 1f), 30, () => OnResume());
            UiKit.Button(_pause.transform, "RESTART", TC, new Vector2(0, -228), new Vector2(460, 84), UiKit.InkSoft, 30, () => OnRestart());
            UiKit.Button(_pause.transform, "MAIN MENU", TC, new Vector2(0, -326), new Vector2(460, 84), UiKit.InkSoft, 30, () => OnQuit());

            _done = Card(parent, "Finished", 600);
            _doneTitle = UiKit.Label(_done.transform, "", TC, new Vector2(0, -36), new Vector2(640, 60), 42, UiKit.Amber, TextAnchor.MiddleCenter, true);
            _doneStars = UiKit.Label(_done.transform, "", TC, new Vector2(0, -98), new Vector2(640, 44), 28, UiKit.Cream);
            _doneScore = UiKit.Label(_done.transform, "", TC, new Vector2(0, -146), new Vector2(640, 90), 76, UiKit.Cream, TextAnchor.MiddleCenter, true);
            _doneInfo = UiKit.Label(_done.transform, "", TC, new Vector2(0, -250), new Vector2(640, 110), 24, UiKit.Muted);
            UiKit.Button(_done.transform, "DRIVE AGAIN", TC, new Vector2(0, -382), new Vector2(460, 84), new Color(0.13f, 0.50f, 0.31f, 1f), 30, () => OnRestart());
            UiKit.Button(_done.transform, "MAIN MENU", TC, new Vector2(0, -480), new Vector2(460, 84), UiKit.InkSoft, 30, () => OnQuit());
            ShowNone();
        }

        private static GameObject Card(Transform parent, string name, float height)
        {
            return UiKit.Box(parent, name, Mid, Vector2.zero, new Vector2(700, height), new Color(0.045f, 0.065f, 0.075f, 0.95f)).gameObject;
        }

        private static Text Row(Transform p, int i, string title, out Text info, Action<int> change)
        {
            float y = -146f - i * 84f;
            Image row = UiKit.Box(p, title, TL, new Vector2(40, y), new Vector2(560, 74), new Color(1f, 1f, 1f, 0.06f));
            UiKit.Label(row.transform, title, ML, new Vector2(20, 0), new Vector2(120, 40), 18, UiKit.Muted, TextAnchor.MiddleLeft, true);
            bool two = i < 2;
            Text value = UiKit.Label(row.transform, "", ML, new Vector2(214, two ? 12 : 0), new Vector2(262, 36), 27, UiKit.Cream, TextAnchor.MiddleCenter, true);
            info = UiKit.Label(row.transform, "", ML, new Vector2(214, -18), new Vector2(262, 26), 16, UiKit.Muted);
            UiKit.Button(row.transform, "<", ML, new Vector2(142, 0), new Vector2(66, 62), UiKit.InkSoft, 32, () => change(-1));
            UiKit.Button(row.transform, ">", ML, new Vector2(486, 0), new Vector2(66, 62), UiKit.InkSoft, 32, () => change(1));
            return value;
        }

        private void Changed(bool train)
        {
            _o.Save();
            Refresh();
            OnChanged(train);
        }

        private void Refresh()
        {
            LocoSpec l = LocoSpec.Get(_o.Loco);
            CoachSpec c = CoachSpec.Get(_o.Coach);
            _loco.text = l.Name;
            _locoInfo.text = l.Blurb;
            _coach.text = c.Name;
            _coachInfo.text = c.Blurb;
            _count.text = _o.Coaches + " coaches";
            _time.text = _o.Time.ToString();
            _weather.text = _o.Rain ? "Monsoon rain" : "Clear";
            _graphics.text = _o.HighGraphics ? "High" : "Smooth";
            int best = PlayerPrefs.GetInt("best", 0);
            _best.text = best > 0 ? "Best score: " + best : "Stop at every station, obey signals and arrive on time";
        }

        public void ShowNone()
        {
            _main.SetActive(false);
            _pause.SetActive(false);
            _done.SetActive(false);
        }

        public void ShowMain() { ShowNone(); Refresh(); _main.SetActive(true); }
        public void ShowPause() { ShowNone(); _pause.SetActive(true); }

        public void ShowDone(GameSession g, bool usedAuto)
        {
            ShowNone();
            int stars = g.StopsMade < 3 ? 1 : g.Score >= 750 && g.Penalties == 0 ? 3 : g.Score >= 450 ? 2 : 1;
            _doneTitle.text = g.StopsMade == 3 ? "ARRIVED AT PUNE" : "JOURNEY ENDED";
            _doneStars.text = stars == 3 ? "Excellent driving" : stars == 2 ? "Good run" : "Keep practising";
            _doneScore.text = g.Score.ToString();
            string info = "Stops made: " + g.StopsMade + " of 3   |   Perfect stops: " + g.PerfectStops + "\nPenalties: " + g.Penalties + "   |   Time: " + Hud.Clock(g.Clock);
            if (usedAuto) info += "\nAutomatic driver was used, so this score is not saved";
            else if (g.Score > PlayerPrefs.GetInt("best", 0))
            {
                PlayerPrefs.SetInt("best", g.Score);
                PlayerPrefs.Save();
                info += "\nNew best score!";
            }
            _doneInfo.text = info;
            _done.SetActive(true);
        }
    }
}
