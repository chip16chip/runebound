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
    /// Day 3: batch-mode Windows x64 development build of the game scenes, used as the PC player for online matches.
    /// Usage: Unity -batchmode -projectPath unity -executeMethod Runebound.Editor.Day3WindowsBuild.BuildFromCommandLine -folderName Runebound-Day3-Win
    /// Writes builds/Windows/&lt;folder&gt;/Runebound.exe, refuses to overwrite, and a JSON report under evidence/local.
    /// </summary>
    public static class Day3WindowsBuild
    {
        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-folderName");
            var folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : "Runebound-Day3-Win-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmss");
            var root = Directory.GetParent(Application.dataPath).Parent.FullName;
            var directory = Path.Combine(root, "builds/Windows", folder);
            var output = Path.Combine(directory, "Runebound.exe");
            var evidence = Path.Combine(root, "evidence/local/day3-windows-build-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + ".json");
            var report = new JObject { ["started_utc"] = DateTime.UtcNow.ToString("O"), ["output"] = output, ["active_target_before"] = EditorUserBuildSettings.activeBuildTarget.ToString() };
            var code = 1;
            try
            {
                if (Directory.Exists(directory)) throw new IOException("Refusing to overwrite " + directory);
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                report["scenes"] = new JArray(scenes);
                Directory.CreateDirectory(directory);
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                });
                report["result"] = result.summary.result.ToString();
                report["errors"] = result.summary.totalErrors;
                report["warnings"] = result.summary.totalWarnings;
                report["bytes"] = (long)result.summary.totalSize;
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
                report["active_target_after"] = EditorUserBuildSettings.activeBuildTarget.ToString();
                report["finished_utc"] = DateTime.UtcNow.ToString("O");
                Directory.CreateDirectory(Path.GetDirectoryName(evidence));
                File.WriteAllText(evidence, report.ToString());
                Debug.Log("[Runebound.Day3Build] " + report["result"] + " report=" + evidence);
            }
            EditorApplication.Exit(code);
        }
    }
}
