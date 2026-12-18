using System;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FacilityEscape
{
    // Unity Transport sees a stable loopback peer across WebSocket reconnects.
    internal sealed class InternetRoom : IDisposable
    {
        private static readonly System.Net.Http.HttpClient DirectoryClient = new System.Net.Http.HttpClient();

        private static async Task<Uri> ResolveEndpoint(CancellationToken token)
        {
            const string directory = "https://facility-rooms-9354.vercel.app/endpoint.txt";
            using (var response = await DirectoryClient.GetAsync(directory, token))
            {
                response.EnsureSuccessStatusCode();
                string url = (await response.Content.ReadAsStringAsync()).Trim();
                if (!System.Text.RegularExpressions.Regex.IsMatch(url, @"^https://[a-z0-9-]+\.trycloudflare\.com$"))
                    throw new FormatException("Invalid room server address");
                return new Uri("wss://" + new Uri(url).Host + "/play");
            }
        }
        private readonly UdpClient udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private volatile IPEndPoint peer;
        private volatile ClientWebSocket active;
        public readonly ushort Port;
        public readonly bool Host;
        public volatile string Code, Error;

        public InternetRoom(bool host, ushort port, string code)
        {
            Host = host;
            Port = (ushort)((IPEndPoint)udp.Client.LocalEndPoint).Port;
            if (host) peer = new IPEndPoint(IPAddress.Loopback, port);
            _ = Task.Run(() => Connect(code, stop.Token));
            _ = Task.Run(() => SendPackets(stop.Token));
        }

        private async Task SendPackets(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var packet = await udp.ReceiveAsync();
                    if (peer == null) peer = packet.RemoteEndPoint;
                    var ws = active;
                    if (ws == null || !peer.Equals(packet.RemoteEndPoint)) continue;
                    try
                    {
                        await ws.SendAsync(new ArraySegment<byte>(packet.Buffer), WebSocketMessageType.Binary, true, token);
                    }
                    catch (Exception) { ws.Abort(); }
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset) { }
                catch (Exception) { Error = "Local connection closed."; return; }
            }
        }

        private async Task Connect(string requested, CancellationToken token)
        {
            string secret = Guid.NewGuid().ToString("N");
            var buffer = new byte[4096];
            int failures = 0;
            while (!token.IsCancellationRequested)
            {
                using (var ws = new ClientWebSocket())
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    try
                    {
                        limit.CancelAfter(Code == null ? 12000 : 4000);
                        var endpoint = await ResolveEndpoint(limit.Token);
                        await ws.ConnectAsync(endpoint, limit.Token);
                        var hello = (Host ? "A " : "B ") + (Code == null ? "new " : "resume ")
                            + (Code ?? requested ?? "000000") + " " + secret;
                        await ws.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes(hello)),
                            WebSocketMessageType.Text, true, limit.Token);
                        bool waiting = true;
                        while (!token.IsCancellationRequested)
                        {
                            int size = 0;
                            WebSocketReceiveResult frame;
                            do
                            {
                                if (size == buffer.Length) throw new WebSocketException();
                                frame = await ws.ReceiveAsync(new ArraySegment<byte>(buffer, size, buffer.Length - size), limit.Token);
                                size += frame.Count;
                            } while (!frame.EndOfMessage);
                            if (frame.MessageType == WebSocketMessageType.Close)
                            {
                                if (frame.CloseStatus == WebSocketCloseStatus.PolicyViolation)
                                {
                                    Error = "Room unavailable or full. Check the code and try again.";
                                    return;
                                }
                                break;
                            }
                            if (waiting)
                            {
                                if (frame.MessageType != WebSocketMessageType.Text || size != 6) throw new WebSocketException();
                                limit.CancelAfter(Timeout.Infinite);
                                waiting = false;
                                failures = 0;
                                active = ws;
                                Code = Encoding.ASCII.GetString(buffer, 0, size);
                            }
                            else if (peer != null && frame.MessageType == WebSocketMessageType.Binary)
                                udp.Send(buffer, size, peer);
                        }
                    }
                    catch (Exception) when (!token.IsCancellationRequested) { /* Retry a dropped relay connection. */ }
                    finally { active = null; }
                }
                if (++failures >= (Code == null ? 2 : 4))
                {
                    Error = "Online server unavailable. Check your internet connection.";
                    return;
                }
                await Task.Delay(350 * failures, token);
            }
        }

        public void Dispose()
        {
            stop.Cancel();
            udp.Close();
        }
    }
}
