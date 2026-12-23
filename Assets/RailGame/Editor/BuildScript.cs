using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RailGame.EditorTools
{
    /// <summary>
    /// Builds the Android app. GitHub Actions calls BuildAndroid; in the editor use the Rail Game menu.
    /// All player settings are set here, so there is one place to read or change them.
    /// </summary>
    public static class BuildScript
    {
        private const string AppId = "com.chetannaik.ghatexpress";
        private const string ScenePath = "Assets/RailGame/Main.unity";

        // Test signing only: this key is public. Play Store builds use the repository secrets instead.
        private const string TestKeystore = "ci/test.keystore", TestAlias = "railgame-test", TestPassword = "railgame-test";

        [MenuItem("Rail Game/Build Android APK")]
        private static void BuildFromMenu()
        {
            Build("build/Android/RailGame.apk", new Dictionary<string, string>());
        }

        [MenuItem("Rail Game/Create Main Scene")]
        public static void CreateScene()
        {
            // The scene holds one object: GameRoot creates everything else when the game starts.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            new GameObject("Rail Game").AddComponent<GameRoot>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save " + ScenePath);
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Entry point for GitHub Actions (GameCI passes the arguments).</summary>
        public static void BuildAndroid()
        {
            Dictionary<string, string> args = ReadArguments(Environment.GetCommandLineArgs());
            string path;
            if (!args.TryGetValue("customBuildPath", out path) || path.Length == 0) path = "build/Android/RailGame.apk";
            Build(path, args);
        }

        private static Dictionary<string, string> ReadArguments(string[] raw)
        {
            var args = new Dictionary<string, string>();
            for (int i = 0; i < raw.Length; i++)
            {
                if (!raw[i].StartsWith("-")) continue;
                bool hasValue = i + 1 < raw.Length && !raw[i + 1].StartsWith("-");
                args[raw[i].Substring(1)] = hasValue ? raw[i + 1] : "";
            }
            return args;
        }

        private static string Get(Dictionary<string, string> args, string key)
        {
            string v;
            return args.TryGetValue(key, out v) ? v : "";
        }

        private static void Build(string path, Dictionary<string, string> args)
        {
            CreateScene();
            Configure(args);
            bool bundle = path.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
            EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            BuildSummary s = report.summary;
            Debug.Log("Build " + s.result + ": " + s.outputPath + ", " + (s.totalSize / 1048576) + " MB, " + s.totalErrors + " errors, " + s.totalTime);
            // Throwing makes Unity exit with an error code, which fails the workflow.
            if (s.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed: " + s.result);
        }

        private static void Configure(Dictionary<string, string> args)
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Chetan Naik";
            PlayerSettings.productName = "Ghat Express";
            PlayerSettings.SetApplicationIdentifier(android, AppId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.maxAspectRatio = 2.4f;
            PlayerSettings.colorSpace = ColorSpace.Gamma;            // the shaders are written for gamma space
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.statusBarHidden = true;
            UseClassicInput();
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RailGame/Icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            string version = Get(args, "buildVersion"), code = Get(args, "androidVersionCode");
            int number;
            if (version.Length > 0 && version != "none") PlayerSettings.bundleVersion = version;
            if (int.TryParse(code, out number) && number > 0) PlayerSettings.Android.bundleVersionCode = number;

            // Signing: real key if the workflow supplied one, otherwise the shared test key so updates install over each other.
            string store = Get(args, "androidKeystoreName"), pass = Get(args, "androidKeystorePass");
            string alias = Get(args, "androidKeyaliasName"), aliasPass = Get(args, "androidKeyaliasPass");
            bool real = store.Length > 0 && pass.Length > 0 && File.Exists(store);
            if (!real && IsBundle(args)) Debug.LogWarning("Play Store bundle signed with the public test key: add the ANDROID_KEYSTORE secrets before uploading.");
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(real ? store : TestKeystore);
            PlayerSettings.Android.keystorePass = real ? pass : TestPassword;
            PlayerSettings.Android.keyaliasName = real ? alias : TestAlias;
            PlayerSettings.Android.keyaliasPass = real ? aliasPass : TestPassword;
        }

        /// <summary>The touch controls use Unity's built-in input, so make sure it is the active one.</summary>
        private static void UseClassicInput()
        {
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"))
            {
                var settings = new SerializedObject(o);
                SerializedProperty p = settings.FindProperty("activeInputHandler");
                if (p == null || p.intValue == 0) continue;
                p.intValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("Switched the project back to the built-in Input Manager");
            }
        }

        private static bool IsBundle(Dictionary<string, string> args) { return Get(args, "customBuildPath").EndsWith(".aab", StringComparison.OrdinalIgnoreCase); }
    }
}
