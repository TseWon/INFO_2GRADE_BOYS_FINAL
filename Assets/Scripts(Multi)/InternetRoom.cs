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
        private readonly Uri serverUri;
        private Task<Uri> ResolveEndpoint(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(serverUri);
        }

        private readonly UdpClient udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private volatile IPEndPoint peer;
        private volatile ClientWebSocket active;
        public readonly ushort Port;
        public readonly bool Host;
        public volatile string Code, Error;

        public InternetRoom(bool host, ushort port, string code, Uri endpoint, string hostKey = null)
        {
            serverUri = endpoint;
            Host = host;
            Port = (ushort)((IPEndPoint)udp.Client.LocalEndPoint).Port;
            if (host) peer = new IPEndPoint(IPAddress.Loopback, port);
            _ = Task.Run(() => Connect(code, stop.Token, hostKey));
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

        private async Task Connect(string requested, CancellationToken token, string hostKey)
        {
            string secret = hostKey ?? Guid.NewGuid().ToString("N");
            var buffer = new byte[4096];
            int failures = 0;
            string detail = "Connection closed.";
            while (!token.IsCancellationRequested)
            {
                using (var ws = new ClientWebSocket())
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(token))
                using (limit.Token.Register(ws.Abort))
                {
                    try
                    {
                        bool testRelay = !Host && serverUri.Host.EndsWith(".lhr.life", StringComparison.OrdinalIgnoreCase);
                        limit.CancelAfter(testRelay ? (Code == null ? 35000 : 14000) : (Code == null ? 6000 : 4000));
                        var endpoint = await ResolveEndpoint(limit.Token);
                        await ws.ConnectAsync(endpoint, limit.Token);
                        detail = "Room server did not reply.";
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
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        var cause = ex.GetBaseException();
                        var socket = cause as SocketException;
                        if (limit.IsCancellationRequested)
                            detail = "중계 연결 시간 초과 · 방 번호와 인터넷 연결을 확인하세요.";
                        else if (socket != null && (socket.SocketErrorCode == SocketError.HostNotFound ||
                                 socket.SocketErrorCode == SocketError.TryAgain || socket.SocketErrorCode == SocketError.NoData))
                            detail = "중계 주소를 찾지 못했습니다. 잠시 후 같은 방 번호로 다시 참가하세요.";
                        else if (cause is System.Security.Authentication.AuthenticationException)
                            detail = "TLS failed. Check device clock and network.";
                        else
                            detail = "Tunnel failed: " + (socket == null ? cause.GetType().Name : socket.SocketErrorCode.ToString());
                        UnityEngine.Debug.LogWarning("Room relay: " + cause.GetType().Name + " " + cause.Message);
                        if (cause is System.Security.Authentication.AuthenticationException) { Error = detail; return; }
                    }
                    finally { active = null; }
                }
                if (++failures >= (Code == null ? (Host ? 2 : 3) : 4))
                {
                    Error = detail;
                    return;
                }
                await Task.Delay((Code == null && !Host ? 1500 : 350) * failures, token);
            }
        }

        public void Dispose()
        {
            stop.Cancel();
            udp.Close();
        }
    }
}
