using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Runebound.Net
{
    /// <summary>One finished match for POST /api/runs (backend RunCreate).</summary>
    public sealed class RunRecord
    {
        public Guid Id = Guid.NewGuid();
        public string Room;           // null offline
        public bool Multiplayer;
        public bool DefenderWon;
        public int Score, Wave, GateHp;
        public float DurationSeconds;

        public JObject ToJson() => new JObject
        {
            ["id"] = Id.ToString(),
            ["room"] = Room == null ? JValue.CreateNull() : (JToken)Room,
            ["mode"] = Multiplayer ? "multiplayer" : "offline",
            ["winner"] = DefenderWon ? "def" : "att",
            ["score"] = Math.Max(0, Math.Min(10000000, Score)),
            ["wave"] = Math.Max(0, Math.Min(10, Wave)),
            ["gate_hp"] = Math.Max(0, Math.Min(100, GateHp)),
            ["duration_s"] = Math.Round(Math.Max(0, Math.Min(3600, DurationSeconds)), 1),
        };
    }

    /// <summary>
    /// Day 3: saves each finished match once (same UUID on retry, so the backend answers 200 instead of creating
    /// a duplicate) and reads the 20 latest matches. The HTTP base comes from the room server address:
    /// ws → http (development only, same loopback/LAN rule as the socket) and wss → https.
    /// </summary>
    public static class RunReporter
    {
        public static string HttpBase(string server, bool development)
        {
            var ws = RoomProtocol.Endpoint((server ?? "").Trim(), "CHECK", "def", development); // same validation as the socket
            var scheme = ws.Scheme == "wss" ? "https" : "http";
            return new UriBuilder(ws) { Scheme = scheme, Path = "", Query = "", Port = ws.Port }.Uri.GetLeftPart(UriPartial.Authority);
        }

        public static IEnumerator Save(string httpBase, RunRecord run, Action<string> done)
        {
            var body = Encoding.UTF8.GetBytes(run.ToJson().ToString(Formatting.None));
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                using (var request = new UnityWebRequest(httpBase + "/api/runs", "POST"))
                {
                    request.uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" };
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.timeout = 10;
                    yield return request.SendWebRequest();
                    var code = request.responseCode;
                    Debug.Log($"[Runebound.Net] run_save id={run.Id} attempt={attempt} code={code} result={request.result}");
                    if (code == 201 || code == 200) { done?.Invoke(code == 201 ? "Đã lưu kết quả trận lên server." : "Kết quả trận đã có trên server."); yield break; }
                    if (code == 409 || code == 422) { done?.Invoke($"Server từ chối kết quả trận ({code})."); yield break; }
                }
                if (attempt < 3) yield return new WaitForSecondsRealtime(attempt * 2f);
            }
            done?.Invoke("Chưa lưu được kết quả trận (mất kết nối server).");
        }

        public static IEnumerator Latest(string httpBase, Action<List<string>, string> done)
        {
            using (var request = UnityWebRequest.Get(httpBase + "/api/runs"))
            {
                request.timeout = 10;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) { done?.Invoke(null, $"Không đọc được danh sách trận ({request.responseCode})."); yield break; }
                var lines = new List<string>();
                try
                {
                    foreach (var run in (JArray)JObject.Parse(request.downloadHandler.text)["runs"])
                    {
                        var mode = run.Value<string>("mode") == "multiplayer" ? $"Online {run.Value<string>("room")}" : "Offline";
                        var winner = run.Value<string>("winner") == "def" ? "chống thắng" : "thả thắng";
                        var when = DateTime.TryParse(run.Value<string>("created_at"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t) ? t.ToLocalTime().ToString("dd/MM HH:mm") : "";
                        lines.Add($"{when}  {mode}  {winner}  điểm {run.Value<int>("score")}  màn {run.Value<int>("wave")}  cổng {run.Value<int>("gate_hp")}");
                    }
                }
                catch (Exception error) { done?.Invoke(null, "Dữ liệu trận không hợp lệ: " + error.GetType().Name); yield break; }
                Debug.Log($"[Runebound.Net] runs_loaded count={lines.Count}");
                done?.Invoke(lines, null);
            }
        }
    }
}
