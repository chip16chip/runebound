using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Runebound.Editor
{
    /// <summary>Separate Android development artifact; temporary identity is restored even on failure.</summary>
    public static class NetworkLabDevelopmentBuild
    {
        public const string Package = "com.runebound.sketchdefense.networklab.dev";
        public const string Product = "Runebound NetworkLab DEV";
        public const string RelativeOutput = "builds/Android/Development/Runebound-NetworkLab-DEV.apk";
        static bool scheduled;
        static string pendingOutput, pendingEvidence;

        public static string Schedule()
        {
            if (scheduled || BuildPipeline.isBuildingPlayer || EditorApplication.isCompiling || EditorApplication.isPlaying)
                throw new InvalidOperationException("Editor is busy; no build scheduled.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch to Android before scheduling this build.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP
                || PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64
                || PlayerSettings.insecureHttpOption != InsecureHttpOption.DevelopmentOnly)
                throw new InvalidOperationException("Expected IL2CPP ARM64 and DevelopmentOnly HTTP; no settings changed.");
            if (PlayerSettings.Android.useCustomKeystore)
                throw new InvalidOperationException("A custom keystore needs a separate review; no credentials accessed.");
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save the dirty scene before building.");
            var root = Directory.GetParent(Application.dataPath).Parent.FullName;
            var output = Path.Combine(root, RelativeOutput);
            if (File.Exists(output)) throw new IOException("Development APK already exists; refusing overwrite.");
            if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, Day1NetworkSceneBuilder.ScenePath)))
                throw new FileNotFoundException("NetworkLab scene is missing.");
            var evidence = Path.Combine(root, "evidence/local/networklab-android-dev-build-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ") + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            scheduled = true;
            pendingOutput = output; pendingEvidence = evidence;
            // Unlike delayCall, update does not wait for an Inspector repaint while unfocused.
            EditorApplication.update += StartScheduled;
            return evidence;
        }

        static void StartScheduled()
        {
            EditorApplication.update -= StartScheduled;
            Build(pendingOutput, pendingEvidence);
        }

        static JObject Settings() => new JObject
        {
            ["package"] = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
            ["product"] = PlayerSettings.productName,
            ["orientation"] = PlayerSettings.defaultInterfaceOrientation.ToString(),
            ["internet"] = PlayerSettings.Android.forceInternetPermission,
            ["bundle"] = EditorUserBuildSettings.buildAppBundle,
            ["export"] = EditorUserBuildSettings.exportAsGoogleAndroidProject,
            ["http"] = PlayerSettings.insecureHttpOption.ToString(),
            ["backend"] = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android).ToString(),
            ["architecture"] = PlayerSettings.Android.targetArchitectures.ToString(),
            ["preloaded_assets"] = PreloadedPaths()
        };

        static JArray PreloadedPaths()
        {
            var paths = new JArray();
            foreach (var asset in PlayerSettings.GetPreloadedAssets()) paths.Add(AssetDatabase.GetAssetPath(asset));
            return paths;
        }

        static void Build(string output, string evidence)
        {
            var before = Settings();
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            var preloaded = PlayerSettings.GetPreloadedAssets();
            var report = new JObject
            {
                ["scope"] = "Development NetworkLab APK only; device transport/UI not yet verified",
                ["started_utc"] = DateTime.UtcNow.ToString("O"),
                ["output"] = output,
                ["before"] = before,
                ["scenes"] = new JArray(Day1NetworkSceneBuilder.ScenePath)
            };
            try
            {
                if (File.Exists(output)) throw new IOException("Refusing APK overwrite.");
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package);
                PlayerSettings.productName = Product;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.Android.forceInternetPermission = true;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                report["built_settings"] = Settings();
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Day1NetworkSceneBuilder.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development | BuildOptions.DetailedBuildReport | BuildOptions.CompressWithLz4
                });
                report["result"] = result.summary.result.ToString();
                report["errors"] = result.summary.totalErrors;
                report["warnings"] = result.summary.totalWarnings;
                report["seconds"] = result.summary.totalTime.TotalSeconds;
                report["bytes"] = result.summary.totalSize;
                report["options"] = result.summary.options.ToString();
                var messages = new JArray();
                foreach (var step in result.steps)
                    foreach (var message in step.messages)
                        if (message.type == LogType.Warning || message.type == LogType.Error || message.type == LogType.Exception)
                            messages.Add(new JObject { ["type"] = message.type.ToString(), ["message"] = message.content });
                report["build_messages"] = messages;
                if (result.summary.result != BuildResult.Succeeded)
                    Debug.LogError("[Runebound.NetDevBuild] " + result.summary.result);
            }
            catch (Exception error)
            {
                report["result"] = "Failed";
                report["exception"] = error.ToString();
                Debug.LogException(error);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, before.Value<string>("package"));
                PlayerSettings.productName = before.Value<string>("product");
                PlayerSettings.defaultInterfaceOrientation = orientation;
                PlayerSettings.Android.forceInternetPermission = before.Value<bool>("internet");
                EditorUserBuildSettings.buildAppBundle = before.Value<bool>("bundle");
                EditorUserBuildSettings.exportAsGoogleAndroidProject = before.Value<bool>("export");
                PlayerSettings.SetPreloadedAssets(preloaded);
                // BuildPlayer persists the temporary identity; flush restoration to disk as well.
                AssetDatabase.SaveAssets();
                report["after"] = Settings();
                report["settings_restored"] = JToken.DeepEquals(before, report["after"]);
                report["completed_utc"] = DateTime.UtcNow.ToString("O");
                scheduled = false;
                using (var writer = new StreamWriter(new FileStream(evidence, FileMode.CreateNew, FileAccess.Write)))
                    writer.Write(report.ToString(Formatting.Indented));
                if (!report.Value<bool>("settings_restored")) Debug.LogError("[Runebound.NetDevBuild] Settings restoration mismatch.");
                Debug.Log("[Runebound.NetDevBuild] result=" + report.Value<string>("result") + " settings_restored=" + report.Value<bool>("settings_restored"));
            }
        }
    }
}
