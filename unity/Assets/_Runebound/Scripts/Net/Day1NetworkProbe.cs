using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Runebound.Net
{
    /// <summary>Runs only with explicit development CLI arguments. Evidence comes from real sockets.</summary>
    public sealed class Day1NetworkProbe : MonoBehaviour
    {
        public Day1NetworkLab lab;
        string scenario, evidence;
        float deadline, readyAt = -1;
        bool acted, sampled, shotSent, endSent, finishing, leaving;
        bool sampleReceived, shapeReceived;
        int readyEvents;
        readonly JArray events = new JArray();

        static string Argument(string name, string fallback = "")
        {
            var args = Environment.GetCommandLineArgs(); var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        IEnumerator Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("-rb-probe")) { enabled = false; yield break; }
            if (!Debug.isDebugBuild) { Debug.LogError("[Runebound.NetProbe] Development build required"); Application.Quit(2); yield break; }
            scenario = Argument("-rb-scenario", "exchange");
            evidence = Path.GetFullPath(Argument("-rb-evidence"));
            var workspace = Path.GetFullPath(Argument("-rb-workspace"));
            var approved = Path.GetFullPath(Path.Combine(workspace, "evidence", "local")) + Path.DirectorySeparatorChar;
            if (!evidence.StartsWith(approved, StringComparison.OrdinalIgnoreCase) || File.Exists(evidence))
            {
                Debug.LogError("[Runebound.NetProbe] Refusing evidence path/overwrite"); Application.Quit(2); yield break;
            }
            lab.Configure(Argument("-rb-endpoint", "ws://127.0.0.1:8000"), Argument("-rb-room", "NET01"), Argument("-rb-role", "def"));
            Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            lab.Trace += OnTrace;
            deadline = Time.realtimeSinceStartup + 25;
            yield return null;
            lab.ConnectRoom();
        }

        void OnTrace(string kind, JObject packet)
        {
            if (events.Count < 300) events.Add(new JObject { ["event"] = kind, ["at_s"] = Time.realtimeSinceStartup, ["packet"] = packet?.DeepClone() });
            if (kind == "connected")
            {
                // Exclusive marker lets the CLI start the second client after a real connection.
                var marker = evidence + ".connected";
                using (var output = new StreamWriter(new FileStream(marker, FileMode.CreateNew))) output.Write("connected");
            }
            if (kind == "received_ready") { readyEvents++; readyAt = Time.realtimeSinceStartup; }
            if (kind == "received_state" && packet.Value<int>("hp") == 87 && packet.Value<int>("score") == 123 && Math.Abs(packet.Value<double>("left") - 117.5) < .0001)
            {
                var m = (JArray)packet["m"];
                sampleReceived = m.Count == 2 && m[0][0].Value<int>() == 1 && m[1][0].Value<int>() == 2
                    && m[0][1].Value<int>() == 0 && m[1][1].Value<int>() == 9
                    && Math.Abs(m[0][2].Value<double>() - .3) < .0001 && Math.Abs(m[1][2].Value<double>() - .7) < .0001
                    && Math.Abs(m[0][3].Value<double>() - .25) < .0001 && Math.Abs(m[1][3].Value<double>() - .25) < .0001
                    && m[0][4].Value<int>() == 23 && m[1][4].Value<int>() == 227
                    && Math.Abs(m[0][6].Value<double>() - 22.0 / 720) < .0001 && Math.Abs(m[1][6].Value<double>() - 71.0 / 720) < .0001;
            }
            if (kind == "received_shot") shapeReceived = RoomProtocol.EquivalentShot(packet.ToString(Formatting.None), Day1NetworkLab.SampleShot().ToString(Formatting.None));
        }

        async void Update()
        {
            if (finishing || string.IsNullOrEmpty(scenario)) return;
            if (Time.realtimeSinceStartup > deadline) { Finish(false, "25_second_deadline"); return; }
            if (scenario == "expect_failure")
            {
                if (lab.Failure != null) Finish(!lab.Ready && !lab.Connected && lab.Failure.StartsWith("connect_", StringComparison.Ordinal), "connection_failure_observed");
                return;
            }
            if (lab.Failure != null) { Finish(false, lab.Failure); return; }
            if (scenario == "expect_full") { if (lab.Full) Finish(!lab.Ready, "duplicate_role_rejected"); return; }
            if (scenario == "hold")
            {
                if (lab.Connected && Time.realtimeSinceStartup > deadline - 20) { await lab.Leave(); Finish(readyEvents == 0, "waiting_role_hold_complete"); }
                return;
            }
            if (scenario == "disconnect")
            {
                if (lab.Ready && lab.Role == "att" && !acted)
                {
                    acted = true; await lab.Leave(); Finish(readyEvents == 1, "intentional_disconnect");
                }
                else if (lab.OtherLeft) Finish(readyEvents == 1 && !lab.Ready && lab.Ended, "peer_left_observed");
                return;
            }
            try
            {
                if (lab.Ready && lab.Role == "att" && !acted)
                {
                    acted = true;
                    await lab.SendPacket(new JObject { ["t"] = "spawn", ["type"] = 0, ["x"] = .3, ["y"] = .1 });
                    await lab.SendPacket(new JObject { ["t"] = "spawn", ["type"] = 9, ["x"] = .7, ["y"] = .2 });
                }
                if (lab.Role == "def" && lab.SpawnReceived == 2 && !sampled)
                {
                    sampled = true; lab.SetSampleSnapshot();
                }
                if (sampled && !shotSent && lab.StateSent >= 3)
                {
                    shotSent = true; await lab.SendPacket(Day1NetworkLab.SampleShot());
                }
                if (shotSent && !endSent && Time.realtimeSinceStartup - readyAt > 1.5f && lab.StateSent >= 8)
                {
                    endSent = true; await lab.SendPacket(new JObject { ["t"] = "end", ["win"] = true });
                }
                if (lab.Role == "att" && lab.Ended && !finishing && !leaving)
                {
                    leaving = true;
                    var passed = sampleReceived && shapeReceived && lab.ShotReceived == 1 && lab.StateReceived >= 8 && lab.Win && readyEvents == 1;
                    await lab.Leave(); Finish(passed, "received_snapshot_shape_and_end");
                }
                if (lab.Role == "def" && lab.OtherLeft)
                    Finish(sampled && shotSent && endSent && lab.SpawnReceived == 2 && lab.StateSent >= 8 && readyEvents == 1, "spawn_and_peer_left_verified");
            }
            catch (Exception error) { Finish(false, "probe_" + error.GetType().Name); }
        }

        void Finish(bool passed, string reason)
        {
            if (finishing) return; finishing = true;
            var report = new JObject
            {
                ["scope"] = "Real Unity Windows player + real backend WebSocket; lab data, not full gameplay or phone acceptance",
                ["result"] = passed ? "PASS" : "FAIL", ["reason"] = reason, ["role"] = lab.Role, ["room"] = lab.Room,
                ["scenario"] = scenario, ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id,
                ["unity"] = Application.unityVersion, ["platform"] = Application.platform.ToString(),
                ["ready_events"] = readyEvents, ["spawn_received"] = lab.SpawnReceived, ["states_sent"] = lab.StateSent,
                ["states_received"] = lab.StateReceived, ["shot_received"] = lab.ShotReceived,
                ["other_left"] = lab.OtherLeft, ["full"] = lab.Full, ["ended"] = lab.Ended,
                ["win"] = lab.Win, ["failure"] = lab.Failure,
                ["screen_width"] = Screen.width, ["screen_height"] = Screen.height,
                ["sample_snapshot_verified"] = sampleReceived, ["shot_shape_color_target_verified"] = shapeReceived,
                ["snapshot"] = lab.Snapshot.DeepClone(), ["marker_positions"] = lab.MarkerPositions(), ["events"] = events
            };
            Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            using (var output = new StreamWriter(new FileStream(evidence, FileMode.CreateNew))) output.Write(report.ToString(Formatting.Indented));
            Debug.Log($"[Runebound.NetProbe] {lab.Role} {scenario} result={(passed ? "PASS" : "FAIL")} reason={reason}");
            if (!Application.isEditor) Application.Quit(passed ? 0 : 1);
        }
    }
}
