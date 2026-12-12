using System;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Runebound.Net
{
    /// <summary>The reference wire contract. No new message types or acknowledgement fields.</summary>
    public static class RoomProtocol
    {
        public const float ReferenceHeight = 720f;
        public static readonly int[] SpawnTypes = { 0, 2, 3, 6, 9 };
        public static readonly float[] HitPoints = { 26, 35, 44, 55, 70, 85, 105, 125, 155, 230 };
        public static readonly float[] Speeds = { 22, 26, 31, 37, 43, 48, 53, 59, 66, 71 };

        public static Uri Endpoint(string server, string room, string role, bool development)
        {
            if (!Regex.IsMatch(room ?? "", "^[A-Z0-9][A-Z0-9_-]{0,11}$")) throw new ArgumentException("Mã phòng không hợp lệ.");
            if (role != "def" && role != "att") throw new ArgumentException("Vai phải là def hoặc att.");
            if (!Uri.TryCreate(server, UriKind.Absolute, out var uri) || (uri.Scheme != "ws" && uri.Scheme != "wss"))
                throw new ArgumentException("Server phải là ws:// hoặc wss://.");
            if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) || uri.AbsolutePath != "/")
                throw new ArgumentException("Chỉ nhập địa chỉ server gốc, không kèm credential/path/query.");
            if (uri.Scheme == "ws")
            {
                if (!development) throw new ArgumentException("Release yêu cầu WSS.");
                var local = uri.IsLoopback;
                if (IPAddress.TryParse(uri.Host, out var address))
                {
                    var bytes = address.GetAddressBytes();
                    local |= bytes.Length == 4 && (bytes[0] == 10 || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) || (bytes[0] == 192 && bytes[1] == 168));
                }
                if (!local) throw new ArgumentException("Development WS chỉ cho loopback hoặc địa chỉ IPv4 LAN riêng.");
            }
            return new UriBuilder(uri) { Path = "/ws/" + room, Query = "role=" + role }.Uri;
        }

        public static Vector3 WorldPosition(float x, float y) => new Vector3((x - .5f) * .6f, .035f, (.5f - y) * .9f);

        public static bool EquivalentShot(string receivedJson, string expectedJson)
        {
            var received = Parse(receivedJson); var expected = Parse(expectedJson);
            if (received.Value<string>("t") != "shot" || expected.Value<string>("t") != "shot") return false;
            if (received.Value<string>("color") != expected.Value<string>("color")) return false;
            if (received.Value<double>("x") != expected.Value<double>("x") || received.Value<double>("y") != expected.Value<double>("y")) return false;
            var a = (JArray)received["shape"]; var b = (JArray)expected["shape"];
            if (a.Count != b.Count) return false;
            for (var stroke = 0; stroke < a.Count; stroke++)
            {
                if (((JArray)a[stroke]).Count != ((JArray)b[stroke]).Count) return false;
                for (var point = 0; point < ((JArray)a[stroke]).Count; point++)
                    for (var axis = 0; axis < 2; axis++)
                        if (a[stroke][point][axis].Value<double>() != b[stroke][point][axis].Value<double>()) return false;
            }
            // JSON numbers have the same value when Pydantic canonicalizes 0 to 0.0.
            return true;
        }

        public static JObject Parse(string json)
        {
            if (System.Text.Encoding.UTF8.GetByteCount(json) > 65536) throw new FormatException("Message quá lớn.");
            JObject message;
            using (var reader = new JsonTextReader(new System.IO.StringReader(json)) { MaxDepth = 32 })
            {
                message = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (reader.Read()) throw new FormatException("Nội dung dư sau JSON message.");
            }
            var kind = message.Value<string>("t");
            switch (kind)
            {
                case "ready": case "full": case "left": case "bye": Fields(message, "t"); break;
                case "spawn":
                    Fields(message, "t", "type", "x", "y");
                    var tier = Integer(message["type"], 0, 9);
                    if (!SpawnTypes.Contains(tier)) throw new FormatException("Tier spawn không hợp lệ.");
                    Number(message["x"], 0, 1); Number(message["y"], 0, .45); break;
                case "state":
                    Fields(message, "t", "hp", "score", "left", "m");
                    Number(message["hp"], 0, 100); Integer(message["score"], 0, 10000000); Number(message["left"], 0, 120);
                    if (!(message["m"] is JArray monsters) || monsters.Count > 256) throw new FormatException("Snapshot m không hợp lệ.");
                    var ids = new System.Collections.Generic.HashSet<int>();
                    foreach (var item in monsters)
                    {
                        if (!(item is JArray row) || row.Count != 7) throw new FormatException("Monster phải có 7 phần tử.");
                        if (!ids.Add(Integer(row[0], 1, int.MaxValue))) throw new FormatException("Monster ID bị lặp.");
                        Integer(row[1], 0, 9); Number(row[2], 0, 1); Number(row[3], 0, 1);
                        var maximum = Number(row[5], double.Epsilon, double.MaxValue);
                        Number(row[4], 0, maximum); Number(row[6], 0, 10);
                    }
                    break;
                case "shot":
                    Fields(message, "t", "shape", "color", "x", "y");
                    Number(message["x"], 0, 1); Number(message["y"], 0, 1);
                    if (!Regex.IsMatch(message.Value<string>("color") ?? "", "^#[0-9a-fA-F]{6}$")) throw new FormatException("Màu shot không hợp lệ.");
                    if (!(message["shape"] is JArray strokes) || strokes.Count < 1 || strokes.Count > 8) throw new FormatException("Shape không hợp lệ.");
                    var total = 0;
                    foreach (var stroke in strokes)
                    {
                        if (!(stroke is JArray points) || points.Count < 2 || points.Count > 512) throw new FormatException("Stroke không hợp lệ.");
                        total += points.Count;
                        foreach (var point in points)
                        {
                            if (!(point is JArray pair) || pair.Count != 2) throw new FormatException("Point không hợp lệ.");
                            Number(pair[0], -.5, .5); Number(pair[1], -.5, .5);
                        }
                    }
                    if (total > 2048) throw new FormatException("Shape quá nhiều điểm.");
                    break;
                case "end":
                    Fields(message, "t", "win");
                    if (message["win"]?.Type != JTokenType.Boolean) throw new FormatException("win phải là boolean.");
                    break;
                default: throw new FormatException("Loại message không nằm trong reference.");
            }
            return message;
        }

        static void Fields(JObject value, params string[] fields)
        {
            if (value.Count != fields.Length || fields.Any(name => value[name] == null)) throw new FormatException("Sai trường protocol.");
        }

        static int Integer(JToken token, int min, int max)
        {
            if (token?.Type != JTokenType.Integer) throw new FormatException("Cần số nguyên.");
            var number = token.Value<long>();
            if (number < min || number > max) throw new FormatException("Số nguyên ngoài miền.");
            return (int)number;
        }

        static double Number(JToken token, double min, double max)
        {
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)) throw new FormatException("Cần số hữu hạn.");
            var number = token.Value<double>();
            if (double.IsNaN(number) || double.IsInfinity(number) || number < min || number > max) throw new FormatException("Số ngoài miền.");
            return number;
        }
    }
}
