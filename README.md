# Ghat Express

A train driving game for Android, made with Unity 6.3 LTS. Drive from Mumbai to Pune over the Bhor Ghat: obey the signals, keep to the limits, stop at each station and arrive on time.

![Train on the ghat viaduct](docs/viaduct.jpg)

*These pictures come from the preview tool in this repository, not from Unity. The game uses the same models and lighting maths.*

## What is in it

- 14 km route inspired by the Mumbai to Pune line: city, creek bridge, villages, ghat climb, three tunnels and a viaduct
- Two engines (WAP-7 style electric, WDP-4D style diesel) and two coach types (LHB style, ICF style), 6 to 12 coaches
- Realistic pulling power, gradients, air brake delay and wheel slip in the rain
- Four-aspect signals, level crossings, timetable, scoring and oncoming trains
- Morning, evening or night, clear or monsoon rain
- Cab, chase, trackside and front views, plus an automatic driver

## One-time setup (needs a PC)

GitHub builds the app, but Unity needs a free licence file from you first.

1. On a PC, install [Unity Hub](https://unity.com/download) and sign in.
2. Open **Preferences > Licenses > Add > Get a free personal license**.
3. Find the licence file. On Windows it is `C:\ProgramData\Unity\Unity_lic.ulf` (a hidden folder).
4. In this repository on GitHub, open **Settings > Secrets and variables > Actions** and add three repository secrets:

| Secret | Value |
|---|---|
| `UNITY_LICENSE` | Everything inside `Unity_lic.ulf` |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |

Secrets stay hidden even though this repository is public. Never commit the `.ulf` file. If you sign in to Unity with Google, set a Unity password first. GameCI advises a password with letters and numbers only.

## Build and install from your tablet

1. Open the **Actions** tab, choose **Build Android**, then **Run workflow**.
2. When it finishes, open **Releases** and tap the newest `.apk`.
3. Allow installs from your browser when Android asks.

The first build is the slowest, because it downloads a Unity image of about 8 GB.

## Controls

| Control | What it does |
|---|---|
| POWER lever | Notches 0 to 8. Lower the brake first |
| BRAKE lever | Air brakes: they take a few seconds to build up and release |
| HORN | Hold it. Needed before level crossings |
| EMERGENCY | Stops the train as fast as possible |
| Drag the screen | Look around |

In the Unity editor: W/S power, A/D brake, H horn, C view, L lights, Esc pause.

## Work on it in Unity

Install Unity 6000.3.28f1 with Android Build Support, open this folder and press Play in any scene. **Rail Game > Build Android APK** builds locally.

| Folder | Contents |
|---|---|
| `Assets/RailGame/Core` | Route, physics, signals, scoring and all generated models. No Unity code |
| `Assets/RailGame/Game` | Unity side: streaming, cameras, touch controls, sound |
| `Assets/RailGame/Editor` | Build script and app settings |
| `tests` | Run on every push without Unity: `dotnet run --project tests/CoreTests` |
| `tools/Preview` | Renders the world in a browser for quick visual checks |

## Before a Play Store release

- Create your own signing key and add `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME` and `ANDROID_KEYALIAS_PASS` as secrets. Back the key up. `ci/test.keystore` is public and only for test builds.
- Confirm the app id `com.chetannaik.ghatexpress` in `BuildScript.cs`. It cannot change after publishing.
- Make the repository private before adding bought 3D models: most asset licences do not allow public sharing.
- Trains are generic designs with no railway logos. Get advice before using official names or marks.
