using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Runebound.Gameplay;
using UnityEngine;

namespace Runebound.Net
{
    /// <summary>
    /// Day 3: one multiplayer room for the real game. Wraps RoomSocket and the reference contract
    /// (ready/full/left, spawn, state, shot, end) and raises main-thread events from Pump().
    /// </summary>
    public sealed class MultiplayerLink
    {
        public enum Phase { Idle, Connecting, Waiting, Playing, Ended, Closed }

        RoomSocket socket;
        public Phase State { get; private set; } = Phase.Idle;
        public string Room { get; private set; }
        public string Role { get; private set; }
        public string LastError { get; private set; }
        public int StatesSent { get; private set; }
        public int StatesReceived { get; private set; }

        public event Action Ready, Full, OtherLeft;
        public event Action<string> Failed;
        public event Action<int, float, float> SpawnReceived;
        public event Action<float, int, float, List<RemoteMonster>> StateReceived;
        public event Action<Vec2[][], string, float, float> ShotReceived;
        public event Action<bool> EndReceived;

        public bool Active => State == Phase.Connecting || State == Phase.Waiting || State == Phase.Playing;

        public async Task Connect(string server, string room, string role, bool development)
        {
            if (Active) throw new InvalidOperationException("Đang ở trong phòng.");
            Room = (room ?? "").Trim().ToUpperInvariant(); Role = role; LastError = null; StatesSent = StatesReceived = 0;
            var endpoint = RoomProtocol.Endpoint((server ?? "").Trim(), Room, role, development);
            socket = new RoomSocket();
            socket.Received += OnSocketEvent;
            State = Phase.Connecting;
            try { await socket.Connect(endpoint); }
            catch (Exception error) { Fail("connect_" + error.GetType().Name); throw; }
            if (State == Phase.Connecting) State = Phase.Waiting;
            Debug.Log($"[Runebound.Net] room_connected room={Room} role={role}");
        }

        public void Pump() => socket?.Pump();

        void OnSocketEvent(string kind, string data)
        {
            if (kind == "connected") return;
            if (kind == "closed") { if (State == Phase.Waiting || State == Phase.Playing) Fail("server_closed"); return; }
            if (kind == "error") { Fail("receive_" + data); return; }
            JObject message;
            try { message = RoomProtocol.Parse(data); }
            catch (Exception error) { Fail("protocol_" + error.GetType().Name); return; }
            switch (message.Value<string>("t"))
            {
                case "ready": State = Phase.Playing; Debug.Log($"[Runebound.Net] room_ready room={Room} role={Role}"); Ready?.Invoke(); break;
                case "full": State = Phase.Closed; Debug.Log("[Runebound.Net] room_full"); Full?.Invoke(); _ = Leave(); break;
                case "left":
                    var wasPlaying = State == Phase.Playing;
                    State = Phase.Closed; Debug.Log($"[Runebound.Net] other_left playing={wasPlaying}");
                    OtherLeft?.Invoke(); _ = Leave(); break;
                case "spawn":
                    if (Role == "def") SpawnReceived?.Invoke(message.Value<int>("type"), message.Value<float>("x"), message.Value<float>("y"));
                    break;
                case "state":
                    if (Role != "att") break;
                    StatesReceived++;
                    var monsters = new List<RemoteMonster>();
                    foreach (JArray row in (JArray)message["m"])
                        monsters.Add(new RemoteMonster(row[0].Value<int>(), row[1].Value<int>(), row[2].Value<float>(), row[3].Value<float>(), row[4].Value<float>(), row[5].Value<float>(), row[6].Value<float>()));
                    StateReceived?.Invoke(message.Value<float>("hp"), message.Value<int>("score"), message.Value<float>("left"), monsters);
                    break;
                case "shot":
                    if (Role != "att") break;
                    var strokes = (JArray)message["shape"];
                    var shape = new Vec2[strokes.Count][];
                    for (var s = 0; s < strokes.Count; s++)
                    {
                        var points = (JArray)strokes[s];
                        shape[s] = new Vec2[points.Count];
                        for (var i = 0; i < points.Count; i++) shape[s][i] = new Vec2(points[i][0].Value<float>(), points[i][1].Value<float>());
                    }
                    ShotReceived?.Invoke(shape, message.Value<string>("color"), message.Value<float>("x"), message.Value<float>("y"));
                    break;
                case "end":
                    State = Phase.Ended;
                    Debug.Log($"[Runebound.Net] end_received win={message.Value<bool>("win")}");
                    EndReceived?.Invoke(message.Value<bool>("win"));
                    break;
            }
        }

        void Fail(string reason)
        {
            if (State == Phase.Closed && LastError != null) return; // report only the first failure
            LastError = reason; State = Phase.Closed;
            Debug.LogWarning("[Runebound.Net] failure=" + reason);
            Failed?.Invoke(reason);
        }

        // ---------------------------------------------------------------- outgoing

        public void SendSpawn(int tier, float x, float y) =>
            Send(new JObject { ["t"] = "spawn", ["type"] = tier, ["x"] = Round(x), ["y"] = Round(y) });

        public void SendState(GameSession session)
        {
            var rows = new JArray();
            foreach (var m in session.RemoteMonsters())
                rows.Add(new JArray(m.Id, m.Tier, Round(m.X), Round(m.Y), Round(m.Hp), Round(m.MaxHp), Round(m.Speed)));
            var hp = Math.Max(0, Math.Min(100, session.Hp));
            if (Send(new JObject { ["t"] = "state", ["hp"] = Round(hp), ["score"] = Math.Max(0, session.Score), ["left"] = Round(session.TimeLeft), ["m"] = rows })) StatesSent++;
        }

        public void SendShot(Projectile shot, string color)
        {
            var strokes = new JArray();
            foreach (var stroke in GameRules.ShotShape(shot.Shape))
            {
                var points = new JArray();
                foreach (var p in stroke) points.Add(new JArray(Round(p.X), Round(p.Y)));
                strokes.Add(points);
            }
            Send(new JObject { ["t"] = "shot", ["shape"] = strokes, ["color"] = color, ["x"] = Round(Clamp01(shot.TargetX)), ["y"] = Round(Clamp01(shot.TargetY)) });
        }

        public void SendEnd(bool defenderWon)
        {
            if (Send(new JObject { ["t"] = "end", ["win"] = defenderWon })) State = Phase.Ended;
            Debug.Log($"[Runebound.Net] end_sent win={defenderWon}");
        }

        bool Send(JObject message)
        {
            if (socket == null || State != Phase.Playing) return false;
            var json = message.ToString(Formatting.None);
            var current = socket;
            current.Send(json).ContinueWith(task =>
            {
                if (task.IsFaulted) Debug.LogWarning("[Runebound.Net] send_failed " + message.Value<string>("t") + " " + task.Exception?.InnerException?.GetType().Name);
            }, TaskScheduler.Default);
            return true;
        }

        public async Task Leave()
        {
            var previous = socket; socket = null;
            var inRoom = State == Phase.Waiting || State == Phase.Playing || State == Phase.Ended;
            if (State != Phase.Idle) State = Phase.Closed;
            if (previous == null) return;
            previous.Received -= OnSocketEvent;
            // 12/12/2026: say "bye" before closing. On 4G the close frame reached the server 7 s late or not within
            // 10 s, so the opponent was not told; a message goes through as fast as the 10/s state updates.
            if (inRoom)
            {
                try { await previous.Send("{\"t\":\"bye\"}"); Debug.Log("[Runebound.Net] bye_sent"); }
                catch (Exception error) { Debug.Log("[Runebound.Net] bye_failed " + error.GetType().Name); }
            }
            await previous.Disconnect();
            Debug.Log("[Runebound.Net] left_local");
        }

        public void Dispose() { socket?.Dispose(); socket = null; State = Phase.Closed; }

        static float Clamp01(float v) => Math.Max(0, Math.Min(1, v));
        static double Round(float v) => Math.Round((double)v, 4);
    }
}
