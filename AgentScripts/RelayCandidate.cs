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
    internal sealed class RelayCandidate : IDisposable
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

        public RelayCandidate(bool host, ushort port, string code, Uri endpoint)
        {
            serverUri = endpoint;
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
            string detail = "Connection closed.";
            while (!token.IsCancellationRequested)
            {
                using (var ws = new ClientWebSocket())
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(token))
                using (limit.Token.Register(ws.Abort))
                {
                    try
                    {
                        limit.CancelAfter(Code == null ? 6000 : 4000);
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
                            detail = "Tunnel timed out. Check latest invite or try a hotspot.";
                        else if (socket != null && (socket.SocketErrorCode == SocketError.HostNotFound ||
                                 socket.SocketErrorCode == SocketError.TryAgain || socket.SocketErrorCode == SocketError.NoData))
                            detail = "DNS lookup failed. Check invite or try another network.";
                        else if (cause is System.Security.Authentication.AuthenticationException)
                            detail = "TLS failed. Check device clock and network.";
                        else
                            detail = "Tunnel failed: " + (socket == null ? cause.GetType().Name : socket.SocketErrorCode.ToString());
                        UnityEngine.Debug.LogWarning("Room relay: " + cause.GetType().Name + " " + cause.Message);
                        if (Code == null && limit.IsCancellationRequested) { Error = detail; return; }
                    }
                    finally { active = null; }
                }
                if (++failures >= (Code == null ? 2 : 4))
                {
                    Error = detail;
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

public class RelayCompile { public static string Run()=>"OK"; }
public class RelayPair {
 public static async Task<string> Run(){
 var uri=new Uri(System.IO.File.ReadAllText(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"/FacilityTunnel.txt").Replace("https:","wss:")+"/play");
 using(var a=new FacilityEscape.RelayCandidate(true,7777,null,uri)){
 for(int i=0;i<150&&a.Code==null&&a.Error==null;i++)await Task.Delay(50);
 if(a.Code==null)return "host "+a.Error;
 using(var b=new FacilityEscape.RelayCandidate(false,7777,a.Code,uri)){
 for(int i=0;i<150&&b.Code==null&&b.Error==null;i++)await Task.Delay(50);
 return b.Code==a.Code?"paired":"join "+b.Error;
 }}}
}
