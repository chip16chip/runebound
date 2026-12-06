using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.Net
{
    /// <summary>Day 1 wire/replication lab; test controls, not the full combat game.</summary>
    public sealed class Day1NetworkLab : MonoBehaviour
    {
        public InputField serverInput, roomInput;
        public Dropdown roleInput, tierInput;
        public Text connectionText, snapshotText, traceText;
        public Transform arenaRoot;
        public Material markerMaterial;
        public string Role { get; private set; } = "def";
        public string Room { get; private set; } = "IUH01";
        public bool Connected { get; private set; }
        public bool Ready { get; private set; }
        public bool Ended { get; private set; }
        public bool Full { get; private set; }
        public bool OtherLeft { get; private set; }
        public bool Win { get; private set; }
        public string Failure { get; private set; }
        public int SpawnReceived { get; private set; }
        public int StateReceived { get; private set; }
        public int StateSent { get; private set; }
        public int ShotReceived { get; private set; }
        public JObject Snapshot { get; private set; } = EmptySnapshot();
        public JObject LastShot { get; private set; }
        public event Action<string, JObject> Trace;
        readonly Queue<string> history = new Queue<string>();
        readonly Dictionary<int, GameObject> markers = new Dictionary<int, GameObject>();
        readonly List<(GameObject root, Material material, Vector3 target, float started)> shots = new List<(GameObject, Material, Vector3, float)>();
        RoomSocket socket;
        int nextId;
        float sendAt, snapshotAt;
        bool sendingState, ending;
        string status = "Chọn phòng và hai vai khác nhau, rồi Kết nối.";

        void Awake() { Application.runInBackground = true; }

        static JObject EmptySnapshot() => new JObject { ["t"] = "state", ["hp"] = 100, ["score"] = 0, ["left"] = 120, ["m"] = new JArray() };

        public void Configure(string server, string room, string role)
        {
            serverInput.text = server; roomInput.text = room;
            roleInput.value = role == "att" ? 1 : 0;
        }

        public async void ConnectRoom()
        {
            if (Connected || socket != null) { status = "Rời phòng trước khi kết nối lại."; return; }
            Role = roleInput.value == 1 ? "att" : "def";
            Room = roomInput.text.Trim().ToUpperInvariant();
            roomInput.text = Room;
            try
            {
                var endpoint = RoomProtocol.Endpoint(serverInput.text.Trim(), Room, Role, Application.isEditor || Debug.isDebugBuild);
                ResetSession();
                socket = new RoomSocket(); socket.Received += OnSocketEvent;
                status = "Đang kết nối...";
                await socket.Connect(endpoint);
            }
            catch (Exception error) { Fail("connect_" + error.GetType().Name); socket?.Dispose(); socket = null; }
        }

        void ResetSession()
        {
            Ready = Ended = Full = OtherLeft = Connected = ending = false; Failure = null;
            SpawnReceived = StateReceived = StateSent = ShotReceived = nextId = 0;
            Snapshot = EmptySnapshot(); LastShot = null;
            foreach (var marker in markers.Values) Destroy(marker); markers.Clear();
            foreach (var shot in shots) { Destroy(shot.root); Destroy(shot.material); } shots.Clear();
            history.Clear();
        }

        void OnSocketEvent(string kind, string raw)
        {
            if (kind == "connected") { Connected = true; status = "Đã kết nối, chờ vai còn lại..."; Record("connected"); return; }
            if (kind == "error") { Fail("receive_" + raw); socket?.Dispose(); return; }
            if (kind == "closed")
            {
                Connected = Ready = false;
                if (!Full && !Ended) Fail("connection_closed");
                Record("closed"); return;
            }
            try
            {
                var packet = RoomProtocol.Parse(raw);
                var type = packet.Value<string>("t");
                switch (type)
                {
                    case "ready": Ready = true; status = "Hai vai đã sẵn sàng."; sendAt = 0; break;
                    case "full": Full = true; Ready = Connected = false; status = "Vai này đã có người. Chọn vai còn lại hoặc phòng khác."; socket.Dispose(); break;
                    case "left":
                        OtherLeft = true; Ready = Connected = false;
                        if (!Ended) { Ended = true; status = "Đối thủ đã rời phòng; dừng đồng bộ."; }
                        socket.Dispose(); break;
                    case "spawn":
                        if (Role != "def" || !Ready || Ended) throw new FormatException("Sai vai nhận spawn.");
                        var tier = packet.Value<int>("type");
                        ((JArray)Snapshot["m"]).Add(new JArray(++nextId, tier, Mathf.Clamp(packet.Value<float>("x"), .08f, .92f), packet.Value<float>("y"), RoomProtocol.HitPoints[tier], RoomProtocol.HitPoints[tier], RoomProtocol.Speeds[tier] / RoomProtocol.ReferenceHeight));
                        SpawnReceived++; RefreshMarkers(); break;
                    case "state":
                        if (Role != "att" || !Ready || Ended) throw new FormatException("Sai vai nhận state.");
                        Snapshot = packet; snapshotAt = Time.unscaledTime; StateReceived++; RefreshMarkers(); break;
                    case "shot":
                        if (Role != "att" || !Ready || Ended) throw new FormatException("Sai vai nhận shot.");
                        LastShot = packet; ShotReceived++; DrawShot(packet); break;
                    case "end":
                        if (Role != "att" || !Ready) throw new FormatException("Sai vai nhận end.");
                        Ended = true; Win = packet.Value<bool>("win"); status = Win ? "Defender thắng — kết thúc đồng bộ." : "Attacker thắng — kết thúc đồng bộ."; break;
                }
                Record("received_" + type, packet);
            }
            catch (Exception error) { Fail("protocol_" + error.GetType().Name); socket?.Dispose(); }
        }

        public async Task SendPacket(JObject packet)
        {
            if (!Ready || Ended || socket == null || !socket.Connected) throw new InvalidOperationException("Phòng chưa sẵn sàng hoặc đã kết thúc.");
            var type = packet.Value<string>("t");
            if ((Role == "att" && type != "spawn") || (Role == "def" && type != "state" && type != "shot" && type != "end"))
                throw new InvalidOperationException("Vai này không được gửi message đó.");
            var sent = (JObject)packet.DeepClone();
            if (type == "end") ending = true;
            try { await socket.Send(sent.ToString(Formatting.None)); }
            finally { if (type == "end") ending = false; }
            if (type == "state") StateSent++;
            if (type == "end") { Ended = true; Win = sent.Value<bool>("win"); status = "Đã gửi kết thúc trận."; }
            Record("sent_" + type, sent);
        }

        public async Task Leave()
        {
            Ready = Connected = false;
            var previous = socket; socket = null;
            if (previous != null) await previous.Disconnect();
            status = "Đã rời phòng."; Record("left_local");
        }

        public async void LeaveButton() { try { await Leave(); } catch (Exception error) { Fail("leave_" + error.GetType().Name); } }
        public async void SpawnButton()
        {
            try { await SendPacket(new JObject { ["t"] = "spawn", ["type"] = RoomProtocol.SpawnTypes[tierInput.value], ["x"] = .5, ["y"] = .15 }); }
            catch (Exception error) { status = error.Message; Record("action_rejected"); }
        }
        public void SnapshotButton()
        {
            if (Role != "def" || !Ready || Ended) { status = "Defender dùng nút này sau khi phòng sẵn sàng."; return; }
            SetSampleSnapshot(); Record("sample_changed");
        }
        public async void ShotButton() { try { await SendPacket(SampleShot()); } catch (Exception error) { status = error.Message; Record("action_rejected"); } }
        public async void EndButton() { try { await SendPacket(new JObject { ["t"] = "end", ["win"] = true }); } catch (Exception error) { status = error.Message; Record("action_rejected"); } }

        public void SetSampleSnapshot()
        {
            Snapshot["hp"] = 87; Snapshot["score"] = 123; Snapshot["left"] = 117.5;
            foreach (JArray row in (JArray)Snapshot["m"]) { row[3] = .25; row[4] = Math.Max(1, row[5].Value<double>() - 3); }
            RefreshMarkers();
        }

        public static JObject SampleShot() => new JObject
        {
            ["t"] = "shot", ["shape"] = new JArray(new JArray(new JArray(-.25, -.125), new JArray(.125, .25), new JArray(.25, -.125)), new JArray(new JArray(-.125, 0), new JArray(.125, 0))),
            ["color"] = "#77dfea", ["x"] = .7, ["y"] = .2
        };

        async void SendState()
        {
            sendingState = true;
            try { await SendPacket(Snapshot); }
            catch (Exception error) { if (Ready && !Ended) Fail("send_" + error.GetType().Name); }
            finally { sendingState = false; }
        }

        void Update()
        {
            socket?.Pump();
            if (Ready && !Ended && !ending && Role == "def" && !sendingState && Time.unscaledTime >= sendAt)
            {
                sendAt = Time.unscaledTime + .1f; SendState();
            }
            if (Ready && !Ended && Role == "att") RefreshMarkers(Mathf.Clamp(Time.unscaledTime - snapshotAt, 0, .25f));
            for (var i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i]; var age = (Time.unscaledTime - shot.started) / .52f;
                if (age >= 1) { Destroy(shot.root); Destroy(shot.material); shots.RemoveAt(i); }
                else shot.root.transform.localPosition = Vector3.Lerp(RoomProtocol.WorldPosition(.5f, .76f), shot.target, age);
            }
            if (connectionText) connectionText.text = $"{Room} | {Role} | {status}";
            if (snapshotText) snapshotText.text = $"HP {Snapshot["hp"]} | Điểm {Snapshot["score"]} | Còn {Snapshot["left"]} s | Quái {((JArray)Snapshot["m"]).Count}\nSnapshot gửi {StateSent} / nhận {StateReceived} | Spawn nhận {SpawnReceived} | Shot nhận {ShotReceived}";
        }

        void RefreshMarkers(float extrapolation = 0)
        {
            var active = new HashSet<int>();
            foreach (JArray row in (JArray)Snapshot["m"])
            {
                var id = row[0].Value<int>(); active.Add(id);
                if (!markers.TryGetValue(id, out var marker))
                {
                    marker = GameObject.CreatePrimitive(PrimitiveType.Capsule); marker.name = "NetworkMonster_" + id;
                    marker.transform.SetParent(arenaRoot, false); marker.transform.localScale = Vector3.one * .045f;
                    marker.GetComponent<Renderer>().sharedMaterial = markerMaterial; markers[id] = marker;
                }
                marker.transform.localPosition = RoomProtocol.WorldPosition(row[2].Value<float>(), Mathf.Clamp01(row[3].Value<float>() + row[6].Value<float>() * extrapolation));
            }
            foreach (var id in markers.Keys.Where(id => !active.Contains(id)).ToArray()) { Destroy(markers[id]); markers.Remove(id); }
        }

        void DrawShot(JObject packet)
        {
            var root = new GameObject("ReplicatedShot"); root.transform.SetParent(arenaRoot, false);
            ColorUtility.TryParseHtmlString(packet.Value<string>("color"), out var color);
            var material = new Material(markerMaterial); material.SetColor("_BaseColor", color);
            foreach (JArray stroke in (JArray)packet["shape"])
            {
                var line = new GameObject("Stroke").AddComponent<LineRenderer>(); line.transform.SetParent(root.transform, false);
                line.useWorldSpace = false; line.sharedMaterial = material; line.startColor = line.endColor = color;
                line.startWidth = line.endWidth = .004f; line.positionCount = stroke.Count;
                for (var i = 0; i < stroke.Count; i++) line.SetPosition(i, new Vector3(stroke[i][0].Value<float>() * .1f, .035f, -stroke[i][1].Value<float>() * .1f));
            }
            shots.Add((root, material, RoomProtocol.WorldPosition(packet.Value<float>("x"), packet.Value<float>("y")), Time.unscaledTime));
        }

        void Fail(string reason)
        {
            Failure = reason; Ready = Connected = false; status = "Lỗi: " + reason;
            Debug.LogWarning("[Runebound.Net] " + reason); Record("failure");
        }

        void Record(string kind, JObject packet = null)
        {
            history.Enqueue(kind); while (history.Count > 5) history.Dequeue();
            if (traceText) traceText.text = string.Join(" → ", history);
            Trace?.Invoke(kind, packet);
        }

        public JObject MarkerPositions()
        {
            var result = new JObject();
            foreach (var pair in markers) { var p = pair.Value.transform.localPosition; result[pair.Key.ToString()] = new JArray(p.x, p.y, p.z); }
            return result;
        }

        void OnDestroy() { socket?.Dispose(); foreach (var shot in shots) Destroy(shot.material); }
        void OnApplicationQuit() { socket?.Dispose(); }
    }
}
