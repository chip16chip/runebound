using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Runebound.Gameplay;
using Runebound.Net;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Day 3 match probe: drives the real online match flow of one player (menu choices, room, summon/fire through the
    /// same code as touch input) so two Windows players can play a full match against each other without a human.
    /// Off unless the player is started with -rb-match. Arguments:
    /// -rb-endpoint ws://127.0.0.1:8000  -rb-room ROOM  -rb-role def|att  -rb-plan defwin|attwin
    /// [-rb-leave-after SECONDS]  -rb-evidence report.json  [-rb-timeout SECONDS]
    /// It replaces only the human hand: no network, rule or scoring code is mocked.
    /// </summary>
    public sealed partial class MatchController
    {
        readonly List<string> probeLog = new List<string>();
        int probeExceptions;

        static string ProbeArgument(string name, string fallback = null)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        void StartMatchProbeIfRequested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rb-save-probe") >= 0) { StartCoroutine(SaveProbe()); return; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rb-match") < 0) return;
            StartCoroutine(MatchProbe());
        }

        void ProbeLogReceived(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || message.Contains("Exception")) probeExceptions++;
            if (message.StartsWith("[Runebound.") || type == LogType.Exception)
                lock (probeLog) probeLog.Add($"{Time.realtimeSinceStartup:F2} {type} {message}");
        }

        IEnumerator MatchProbe()
        {
            Application.logMessageReceivedThreaded += ProbeLogReceived;
            Application.runInBackground = true;
            var evidence = ProbeArgument("-rb-evidence");
            var role = ProbeArgument("-rb-role", "def") == "att" ? Role.Attacker : Role.Defender;
            var plan = ProbeArgument("-rb-plan", "defwin");
            var leaveAfter = float.TryParse(ProbeArgument("-rb-leave-after", "-1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var l) ? l : -1;
            var timeout = float.TryParse(ProbeArgument("-rb-timeout", "200"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var t) ? t : 200;
            var report = new JObject { ["role"] = role.ToString(), ["plan"] = plan, ["leave_after"] = leaveAfter, ["started_utc"] = DateTime.UtcNow.ToString("O") };
            var start = Time.realtimeSinceStartup;
            int shots = 0, summons = 0, refused = 0;
            var left = false;

            yield return null; // let the UI finish its first layout
            online = true; config.Role = role;
            serverInput.text = ProbeArgument("-rb-endpoint", "ws://127.0.0.1:8000");
            roomInput.text = ProbeArgument("-rb-room", "PROBE");
            RefreshChoices();
            StartMatch();

            while (!(inMatch && session != null && session.Config.Remote) && Time.realtimeSinceStartup - start < 30) yield return null;
            report["ready"] = session != null && session.Config.Remote;
            report["ready_after_s"] = Math.Round(Time.realtimeSinceStartup - start, 2);
            var matchStart = Time.realtimeSinceStartup;
            var clock = 0f;
            var random = new System.Random(role == Role.Defender ? 11 : 23);

            while (session != null && session.Config.Remote && !session.Ended && !session.Paused && Time.realtimeSinceStartup - start < timeout)
            {
                var elapsed = Time.realtimeSinceStartup - matchStart;
                if (leaveAfter >= 0 && elapsed >= leaveAfter && !left)
                {
                    left = true;
                    Debug.Log("[Runebound.Probe] leaving_mid_match");
                    var leaving = ForfeitMatch("probe"); // same path as the Leave button
                    while (!leaving.IsCompleted) yield return null;
                    break;
                }
                clock -= Time.deltaTime;
                if (clock <= 0)
                {
                    if (role == Role.Defender)
                    {
                        clock = 0.5f;
                        // defwin: keep shooting real rune shapes; attwin: never shoot, so the gate falls.
                        if (plan == "defwin" && session.Monsters.Count > 0)
                        {
                            var index = random.Next(GameRules.Runes.Length);
                            var strokes = Densify(GameRules.Runes[index].Template);
                            var result = session.Fire(strokes, index, 0.95f);
                            if (result.Status == FireStatus.Fired) shots++;
                        }
                    }
                    else
                    {
                        clock = plan == "attwin" ? 0.25f : 3f;
                        // attwin: the strongest affordable monster as soon as possible; defwin: a few small ones.
                        var tier = plan == "attwin"
                            ? GameRules.Picks.Where(p => GameRules.CanAffordSummon(session.Energy, p, true)).DefaultIfEmpty(-1).Max()
                            : 0;
                        if (tier >= 0 && GameRules.CanAffordSummon(session.Energy, tier, true))
                        {
                            if (SummonField(tier, 0.15f + 0.7f * (float)random.NextDouble(), GameRules.MaxSummonYFor(tier))) summons++;
                            else refused++;
                        }
                    }
                }
                yield return null;
            }

            report["match_s"] = Math.Round(Time.realtimeSinceStartup - matchStart, 2);
            report["ended"] = session != null && session.Ended;
            report["stopped"] = session != null && session.Paused && !session.Ended;
            report["defender_won"] = session != null && session.Ended ? (JToken)session.DefenderWon : JValue.CreateNull();
            report["score"] = session?.Score ?? 0;
            report["gate_hp"] = session != null ? Math.Round(session.Hp, 1) : 0;
            report["shots_fired"] = shots;
            report["summons"] = summons;
            report["summons_refused_locally"] = refused;
            report["left_mid_match"] = left;
            report["forfeit_win"] = forfeitWin;
            report["states_sent"] = link?.StatesSent ?? -1;
            report["states_received"] = link?.StatesReceived ?? -1;

            // Wait for the run save (defender, or the attacker after a forfeit win) and the opponent's end/leave to settle.
            var settle = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - settle < 15)
            {
                bool saved;
                lock (probeLog) saved = probeLog.Any(x => x.Contains("run_save") && (x.Contains("code=201") || x.Contains("code=200")));
                if (saved && Time.realtimeSinceStartup - settle > 3) break;
                if (role == Role.Attacker && !forfeitWin && Time.realtimeSinceStartup - settle > 5) break;
                yield return null;
            }
            var stillOpen = LeaveRoom();
            while (!stillOpen.IsCompleted) yield return null;
            yield return new WaitForSecondsRealtime(1f);

            lock (probeLog) report["log"] = new JArray(probeLog.ToArray());
            report["exceptions"] = probeExceptions;
            report["finished_utc"] = DateTime.UtcNow.ToString("O");
            if (!string.IsNullOrEmpty(evidence))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(evidence)));
                File.WriteAllText(evidence, report.ToString(Formatting.Indented));
            }
            Application.logMessageReceivedThreaded -= ProbeLogReceived;
            Application.Quit(0);
        }

        bool ProbeLogHas(string text) { lock (probeLog) return probeLog.Any(x => x.Contains(text)); }

        /// <summary>
        /// Day 3 save probe (-rb-save-probe): checks the start-up flush of matches saved locally, optionally finishes one
        /// offline match through the real end-of-match path (-rb-offline-match), and optionally opens Recent matches and
        /// takes a screenshot (-rb-screenshot file.png). Run with the backend stopped to test saving while offline.
        /// </summary>
        IEnumerator SaveProbe()
        {
            Application.logMessageReceivedThreaded += ProbeLogReceived;
            var args = Environment.GetCommandLineArgs();
            var evidence = ProbeArgument("-rb-evidence");
            var screenshot = ProbeArgument("-rb-screenshot");
            var report = new JObject { ["probe"] = "save", ["started_utc"] = DateTime.UtcNow.ToString("O") };
            yield return null;
            yield return null;
            online = false; config.Role = Role.Defender; config.Difficulty = Difficulty.Easy;
            serverInput.text = ProbeArgument("-rb-endpoint", "ws://127.0.0.1:8000");
            RefreshChoices();
            var pendingAtStart = RunReporter.PendingCount;
            report["pending_at_start"] = pendingAtStart;
            var wait = Time.realtimeSinceStartup;
            while (pendingAtStart > 0 && !ProbeLogHas("run_flush_done") && Time.realtimeSinceStartup - wait < 15) yield return null;
            report["pending_after_flush"] = RunReporter.PendingCount;

            if (Array.IndexOf(args, "-rb-offline-match") >= 0)
            {
                StartMatch();
                yield return null;
                session.Finish(true);
                wait = Time.realtimeSinceStartup;
                while (!ProbeLogHas("run_queued") && !ProbeLogHas("code=201") && !ProbeLogHas("code=200") && Time.realtimeSinceStartup - wait < 45) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                report["end_text"] = endBody.text;
            }
            report["pending_at_end"] = RunReporter.PendingCount;

            if (!string.IsNullOrEmpty(screenshot))
            {
                endPanel.SetActive(false);
                inMatch = false;
                ShowMenu(true);
                ShowRuns();
                wait = Time.realtimeSinceStartup;
                while (!ProbeLogHas("runs_loaded") && runsText.text == "Đang tải..." && Time.realtimeSinceStartup - wait < 15) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(screenshot));
                yield return new WaitForSecondsRealtime(1.5f);
                report["runs_text"] = runsText.text;
            }

            lock (probeLog) report["log"] = new JArray(probeLog.ToArray());
            report["exceptions"] = probeExceptions;
            report["finished_utc"] = DateTime.UtcNow.ToString("O");
            if (!string.IsNullOrEmpty(evidence))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(evidence)));
                File.WriteAllText(evidence, report.ToString(Formatting.Indented));
            }
            Application.logMessageReceivedThreaded -= ProbeLogReceived;
            Application.Quit(0);
        }

        /// <summary>A rune template (0..1, one stroke) as a drawn stroke with 12 points per segment, centred on 0.</summary>
        static List<List<Vec2>> Densify(Vec2[] template)
        {
            var stroke = new List<Vec2>();
            for (var i = 0; i + 1 < template.Length; i++)
                for (var k = 0; k < 12; k++)
                {
                    var f = k / 12f;
                    stroke.Add(new Vec2(template[i].X + (template[i + 1].X - template[i].X) * f - 0.5f, template[i].Y + (template[i + 1].Y - template[i].Y) * f - 0.5f));
                }
            var last = template[template.Length - 1];
            stroke.Add(new Vec2(last.X - 0.5f, last.Y - 0.5f));
            return new List<List<Vec2>> { stroke };
        }
    }
}
