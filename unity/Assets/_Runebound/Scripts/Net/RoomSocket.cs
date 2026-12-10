using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Runebound.Net
{
    /// <summary>
    /// One sender / one receiver; Unity callbacks are dispatched by Pump on the main thread.
    /// Day 3 fix for leave_ObjectDisposedException (Day 1 P2): the receive loop used to Abort the socket while
    /// Disconnect was still in CloseOutputAsync, and Dispose disposed the socket under a running ReceiveAsync.
    /// Now closing takes the send lock, every Abort tolerates a disposed socket, and the ClientWebSocket is only
    /// disposed after the receive loop has finished.
    /// </summary>
    public sealed class RoomSocket : IDisposable
    {
        readonly ClientWebSocket socket = new ClientWebSocket();
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        readonly ConcurrentQueue<(string kind, string data)> events = new ConcurrentQueue<(string, string)>();
        readonly object gate = new object();
        Task receiveTask = Task.CompletedTask;
        volatile bool disposed, closing;
        bool socketDisposed;
        public event Action<string, string> Received;
        public bool Connected => !disposed && socket.State == WebSocketState.Open;

        public async Task Connect(Uri endpoint)
        {
            socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(8));
                try { await socket.ConnectAsync(endpoint, timeout.Token).ConfigureAwait(false); }
                catch { Abort(); throw; }
            }
            events.Enqueue(("connected", ""));
            receiveTask = ReceiveLoop();
        }

        public async Task Send(string json)
        {
            RoomProtocol.Parse(json);
            if (disposed || closing) throw new InvalidOperationException("Socket đã đóng.");
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                var acquired = false;
                try
                {
                    await sendLock.WaitAsync(timeout.Token).ConfigureAwait(false); acquired = true;
                    if (!Connected) throw new InvalidOperationException("Socket chưa kết nối.");
                    var data = Encoding.UTF8.GetBytes(json);
                    await socket.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, timeout.Token).ConfigureAwait(false);
                }
                catch { Abort(); throw; }
                finally { if (acquired) sendLock.Release(); }
            }
        }

        async Task ReceiveLoop()
        {
            var buffer = new byte[4096];
            try
            {
                while (!lifetime.IsCancellationRequested && socket.State == WebSocketState.Open)
                {
                    using (var message = new MemoryStream())
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(150));
                        WebSocketReceiveResult frame;
                        do
                        {
                            frame = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token).ConfigureAwait(false);
                            if (frame.MessageType == WebSocketMessageType.Close) { events.Enqueue(("closed", "server_close")); return; }
                            if (frame.MessageType != WebSocketMessageType.Text) throw new FormatException("Chỉ nhận WebSocket text.");
                            message.Write(buffer, 0, frame.Count);
                            if (message.Length > 65536) throw new FormatException("Message quá lớn.");
                        } while (!frame.EndOfMessage);
                        if (events.Count >= 256) throw new FormatException("Receive queue vượt giới hạn.");
                        events.Enqueue(("message", new UTF8Encoding(false, true).GetString(message.ToArray())));
                    }
                }
            }
            catch (Exception error)
            {
                if (!lifetime.IsCancellationRequested && !closing) events.Enqueue(("error", error.GetType().Name));
            }
            finally
            {
                // A leave in progress owns the close handshake; do not abort under it.
                if (!closing) Abort();
                if (disposed) DisposeSocket();
            }
        }

        /// <summary>Best-effort leave: never throws, always ends disposed.</summary>
        public async Task Disconnect()
        {
            if (disposed) return;
            closing = true;
            var acquired = false;
            try
            {
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                {
                    await sendLock.WaitAsync(timeout.Token).ConfigureAwait(false); acquired = true;
                    if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "leave", timeout.Token).ConfigureAwait(false);
                }
                await Task.WhenAny(receiveTask, Task.Delay(1000)).ConfigureAwait(false);
            }
            catch (Exception) { /* the server may already be gone; leaving still succeeds locally */ }
            finally
            {
                if (acquired) sendLock.Release();
                Dispose();
            }
        }

        void Abort()
        {
            lock (gate)
            {
                if (socketDisposed) return;
                try { socket.Abort(); } catch (ObjectDisposedException) { }
            }
        }

        void DisposeSocket()
        {
            lock (gate)
            {
                if (socketDisposed) return;
                socketDisposed = true;
                try { socket.Abort(); } catch (ObjectDisposedException) { }
                socket.Dispose();
            }
        }

        public void Pump()
        {
            var count = 0;
            while (count++ < 128 && events.TryDequeue(out var item)) Received?.Invoke(item.kind, item.data);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            lifetime.Cancel();
            Abort();
            // Dispose the ClientWebSocket only once the receive loop is out of ReceiveAsync.
            receiveTask.ContinueWith(_ => DisposeSocket(), TaskScheduler.Default);
        }
    }
}
