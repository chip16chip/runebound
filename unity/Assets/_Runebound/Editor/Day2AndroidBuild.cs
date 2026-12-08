using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Runebound.Editor
{
    /// <summary>
    /// Batch-mode Android development build of the enabled scenes (Day2Game first).
    /// Usage: Unity -batchmode -quit -projectPath unity -executeMethod Runebound.Editor.Day2AndroidBuild.BuildFromCommandLine -apkName Runebound-Day2-Game-X.apk
    /// Refuses to overwrite an existing APK; writes a JSON report under evidence/local.
    /// </summary>
    public static class Day2AndroidBuild
    {
        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-apkName");
            var name = index >= 0 && index + 1 < args.Length ? args[index + 1] : "Runebound-Day2-Game-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmss") + ".apk";
            var root = Directory.GetParent(Application.dataPath).Parent.FullName;
            var output = Path.Combine(root, "builds/Android", name);
            var evidence = Path.Combine(root, "evidence/local/day2-android-build-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + ".json");
            var report = new JObject { ["started_utc"] = DateTime.UtcNow.ToString("O"), ["output"] = output };
            var code = 1;
            try
            {
                if (File.Exists(output)) throw new IOException("Refusing to overwrite " + output);
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new InvalidOperationException("Active build target is not Android.");
                if (PlayerSettings.Android.useCustomKeystore) throw new InvalidOperationException("Custom keystore needs separate review.");
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                report["scenes"] = new JArray(scenes);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development | BuildOptions.CompressWithLz4
                });
                report["result"] = result.summary.result.ToString();
                report["errors"] = result.summary.totalErrors;
                report["warnings"] = result.summary.totalWarnings;
                report["bytes"] = result.summary.totalSize;
                report["seconds"] = result.summary.totalTime.TotalSeconds;
                if (result.summary.result == BuildResult.Succeeded) code = 0;
            }
            catch (Exception error)
            {
                report["result"] = "Failed";
                report["exception"] = error.ToString();
                Debug.LogException(error);
            }
            finally
            {
                report["finished_utc"] = DateTime.UtcNow.ToString("O");
                Directory.CreateDirectory(Path.GetDirectoryName(evidence));
                File.WriteAllText(evidence, report.ToString());
                Debug.Log("[Runebound.Day2Build] " + report["result"] + " report=" + evidence);
            }
            EditorApplication.Exit(code);
        }
    }
}
