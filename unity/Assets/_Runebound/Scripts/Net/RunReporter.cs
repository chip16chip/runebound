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
    /// a duplicate), keeps matches it could not save in PlayerPrefs to send later, and reads the 20 latest matches. The HTTP base comes from the room server address:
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

        /// <summary>PlayerPrefs key of matches that could not be saved yet (survives closing the app).</summary>
        public const string PendingKey = "runebound.pending_runs";
        public const int MaxPending = 20;

        public static IEnumerator Save(string httpBase, RunRecord run, Action<string> done)
        {
            var body = run.ToJson().ToString(Formatting.None);
            var id = run.Id.ToString();
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                long code = 0;
                yield return Post(httpBase, body, c => code = c);
                Debug.Log($"[Runebound.Net] run_save id={id} attempt={attempt} code={code}");
                if (code == 201 || code == 200)
                {
                    Dequeue(id);
                    done?.Invoke(code == 201 ? "Đã lưu kết quả trận lên server." : "Kết quả trận đã có trên server.");
                    yield return FlushPending(); // the server is reachable: send what is still waiting
                    yield break;
                }
                if (code == 409 || code == 422) { Dequeue(id); done?.Invoke($"Server từ chối kết quả trận ({code})."); yield break; }
                if (attempt < 3) yield return new WaitForSecondsRealtime(attempt * 2f);
            }
            Enqueue(httpBase, id, body);
            done?.Invoke("Chưa lưu được kết quả trận (mất kết nối server). Trận sẽ được gửi lại ở lần lưu sau hoặc khi mở lại game.");
        }

        /// <summary>
        /// Sends matches saved locally after a failed upload, oldest first, each once. Same UUID, so a match that did
        /// reach the server earlier is answered 200 and not duplicated. Stops at the first network failure.
        /// </summary>
        public static IEnumerator FlushPending()
        {
            var pending = LoadPending();
            if (pending.Count == 0) yield break;
            int sent = 0, dropped = 0;
            foreach (var entry in pending)
            {
                var id = entry.Value<string>("id");
                long code = 0;
                yield return Post(entry.Value<string>("base"), entry.Value<string>("body"), c => code = c);
                Debug.Log($"[Runebound.Net] run_flush id={id} code={code}");
                if (code == 201 || code == 200) { Dequeue(id); sent++; }
                else if (code == 409 || code == 422) { Dequeue(id); dropped++; }
                else break;
            }
            Debug.Log($"[Runebound.Net] run_flush_done sent={sent} dropped={dropped} pending={PendingCount}");
        }

        public static int PendingCount => LoadPending().Count;

        static IEnumerator Post(string httpBase, string body, Action<long> done)
        {
            using (var request = new UnityWebRequest(httpBase + "/api/runs", "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "application/json" };
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 10;
                yield return request.SendWebRequest();
                done(request.responseCode);
            }
        }

        static JArray LoadPending()
        {
            try { return JArray.Parse(PlayerPrefs.GetString(PendingKey, "[]")); }
            catch (Exception) { return new JArray(); }
        }

        static void StorePending(JArray pending)
        {
            PlayerPrefs.SetString(PendingKey, pending.ToString(Formatting.None));
            PlayerPrefs.Save();
        }

        static void Enqueue(string httpBase, string id, string body)
        {
            var pending = LoadPending();
            foreach (var entry in pending) if (entry.Value<string>("id") == id) return;
            pending.Add(new JObject { ["id"] = id, ["base"] = httpBase, ["body"] = body });
            while (pending.Count > MaxPending) pending.RemoveAt(0);
            StorePending(pending);
            Debug.Log($"[Runebound.Net] run_queued id={id} pending={pending.Count}");
        }

        static void Dequeue(string id)
        {
            var pending = LoadPending();
            for (var i = pending.Count - 1; i >= 0; i--)
                if (pending[i].Value<string>("id") == id) { pending.RemoveAt(i); StorePending(pending); return; }
        }

        /// <summary>
        /// Day 4 join-by-code: asks GET /api/rooms/{code} whether someone is waiting in that room and which role is
        /// still free. done(freeRole, error): freeRole is "def" or "att"; error is a message for the player.
        /// </summary>
        public static IEnumerator FindRoom(string httpBase, string room, Action<string, string> done)
        {
            using (var request = UnityWebRequest.Get(httpBase + "/api/rooms/" + Uri.EscapeDataString(room)))
            {
                request.timeout = 10;
                yield return request.SendWebRequest();
                var code = request.responseCode;
                Debug.Log($"[Runebound.Net] room_lookup room={room} code={code}");
                if (code == 404) { done?.Invoke(null, $"Không có phòng {room}. Kiểm tra lại mã, hoặc nhờ đối thủ bấm Tạo phòng trước."); yield break; }
                if (code == 422) { done?.Invoke(null, $"Mã phòng {room} không hợp lệ."); yield break; }
                if (request.result != UnityWebRequest.Result.Success) { done?.Invoke(null, $"Không kết nối được server ({code})."); yield break; }
                string free;
                try { free = JObject.Parse(request.downloadHandler.text).Value<string>("free"); }
                catch (Exception error) { done?.Invoke(null, "Dữ liệu phòng không hợp lệ: " + error.GetType().Name); yield break; }
                if (free != "def" && free != "att") { done?.Invoke(null, $"Phòng {room} đã đủ 2 người."); yield break; }
                done?.Invoke(free, null);
            }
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
