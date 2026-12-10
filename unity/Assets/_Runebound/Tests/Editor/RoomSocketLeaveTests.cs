using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Runebound.Tests
{
    /// <summary>
    /// Day 3: leaving a room must not throw (Day 1 P2 leave_ObjectDisposedException). A local HttpListener server
    /// keeps sending while the client leaves, so CloseOutputAsync races the receive loop as on the phone.
    /// </summary>
    public class RoomSocketLeaveTests
    {
        static readonly Type SocketType = Type.GetType("Runebound.Net.RoomSocket, Assembly-CSharp", true);

        static int FreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        static async Task Serve(HttpListener listener, bool serverCloses, CancellationToken stop)
        {
            while (!stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync(); } catch { return; }
                _ = Task.Run(async () =>
                {
                    WebSocket ws = null;
                    try
                    {
                        ws = (await context.AcceptWebSocketAsync(null)).WebSocket;
                        var ready = Encoding.UTF8.GetBytes("{\"t\":\"ready\"}");
                        var receive = ws.ReceiveAsync(new ArraySegment<byte>(new byte[1024]), CancellationToken.None);
                        for (var i = 0; i < 400 && ws.State == WebSocketState.Open && !receive.IsCompleted; i++)
                        {
                            if (serverCloses && i == 3) { await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); break; }
                            await ws.SendAsync(new ArraySegment<byte>(ready), WebSocketMessageType.Text, true, CancellationToken.None);
                            await Task.Delay(2);
                        }
                        await Task.WhenAny(receive, Task.Delay(500));
                    }
                    catch { /* client went away: expected */ }
                    finally { ws?.Dispose(); }
                });
            }
        }

        static void RunLeaves(bool serverCloses)
        {
            var port = FreePort();
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            try { listener.Start(); }
            catch (Exception error) when (error is HttpListenerException || error is PlatformNotSupportedException) { Assert.Ignore("HttpListener unavailable: " + error.Message); }
            using (var stop = new CancellationTokenSource())
            {
                var server = Serve(listener, serverCloses, stop.Token);
                var errors = new List<string>();
                try
                {
                    for (var round = 0; round < 15; round++)
                    {
                        var socket = (IDisposable)Activator.CreateInstance(SocketType);
                        var received = SocketType.GetEvent("Received");
                        Action<string, string> handler = (kind, data) => { if (kind == "error") lock (errors) errors.Add(data); };
                        received.AddEventHandler(socket, handler);
                        var connect = (Task)SocketType.GetMethod("Connect").Invoke(socket, new object[] { new Uri($"ws://127.0.0.1:{port}/ws/T?role=def") });
                        try { connect.Wait(5000); }
                        catch (AggregateException error) when (error.InnerException is WebSocketException || error.InnerException is NotImplementedException || error.InnerException is PlatformNotSupportedException)
                        { Assert.Ignore("WebSocket server unavailable in this Editor: " + error.InnerException.Message); }
                        Thread.Sleep(10 + round % 4 * 5);
                        var leave = (Task)SocketType.GetMethod("Disconnect").Invoke(socket, null);
                        Assert.That(leave.Wait(5000), Is.True, "leave finishes");
                        Assert.That(leave.IsFaulted, Is.False, leave.Exception?.ToString());
                        SocketType.GetMethod("Pump").Invoke(socket, null);
                        socket.Dispose(); // a second dispose after leave is harmless
                    }
                }
                finally { stop.Cancel(); listener.Stop(); listener.Close(); }
                Assert.That(errors, Is.Empty, "no receive error is reported for a normal leave");
            }
        }

        [Test]
        public void LeavingWhileServerSendsNeverThrows() => RunLeaves(serverCloses: false);

        [Test]
        public void LeavingAfterServerClosedNeverThrows() => RunLeaves(serverCloses: true);
    }
}
