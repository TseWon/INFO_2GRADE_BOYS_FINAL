using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

using System.Net.Sockets;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace FacilityEscape
{
    internal sealed class RoomDiscovery : IDisposable
    {
        private readonly UdpClient socket;
        private readonly bool host;
        private readonly byte[] query, reply;
        private readonly IPEndPoint broadcast, loopback;
        private double nextQuery;
        private readonly IPEndPoint[] targets;

        internal static IPAddress[] LocalAddresses()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(n => n.GetIPProperties())
                    .OrderByDescending(p => p.GatewayAddresses.Count > 0)
                    .SelectMany(p => p.UnicastAddresses)
                    .Select(u => u.Address)
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)
                        && !a.ToString().StartsWith("169.254.", StringComparison.Ordinal))
                    .Distinct().ToArray();
            }
            catch (NetworkInformationException) { return Array.Empty<IPAddress>(); }
        }

        private static IPEndPoint[] SearchTargets(IPEndPoint fallback)
        {
            try
            {
                var result = new System.Collections.Generic.List<IPEndPoint> { fallback };
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var u in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork || u.IPv4Mask == null) continue;
                        var bytes = u.Address.GetAddressBytes();
                        var mask = u.IPv4Mask.GetAddressBytes();
                        if (mask[3] >= 254 || bytes[0] == 169 && bytes[1] == 254) continue;
                        for (int i = 0; i < 4; i++) bytes[i] = (byte)(bytes[i] | ~mask[i]);
                        result.Add(new IPEndPoint(new IPAddress(bytes), fallback.Port));
                    }
                }
                return result.Distinct().ToArray();
            }
            catch (NetworkInformationException) { return new[] { fallback }; }
        }

        public RoomDiscovery(bool host, string code, int port)
        {
            this.host = host;
            query = Encoding.ASCII.GetBytes("Facility.Find.1/" + code);
            reply = Encoding.ASCII.GetBytes("Facility.Here.1/" + code);
            broadcast = new IPEndPoint(IPAddress.Broadcast, port);
            loopback = new IPEndPoint(IPAddress.Loopback, port);
            targets = host ? Array.Empty<IPEndPoint>() : SearchTargets(broadcast);
            socket = new UdpClient(host ? port : 0);
            try
            {
                socket.EnableBroadcast = !host;
                socket.Client.Blocking = false;
            }
            catch { Dispose(); throw; }
        }

        public string Poll(double now)
        {
            if (!host && now >= nextQuery)
            {
                nextQuery = now + 0.6;
                socket.Send(query, query.Length, loopback);
                foreach (var endpoint in targets)
                {
                    try { socket.Send(query, query.Length, endpoint); }
                    catch (SocketException) { /* Other adapters can still reach the host. */ }
                }
            }

            IPEndPoint sender = null;
            // Limit work per frame even on a busy network.
            for (int i = 0; i < 16 && socket.Available > 0; i++)
            {
                var bytes = socket.Receive(ref sender);
                if (host && bytes.SequenceEqual(query))
                    socket.Send(reply, reply.Length, sender);
                else if (!host && sender.Port == broadcast.Port && bytes.SequenceEqual(reply))
                    return sender.Address.ToString();
            }
            return null;
        }

        public void Dispose() => socket.Close();
    }

    // Direct LAN connection. Both peers load MultiScene1; only the host simulates the puzzles.
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class MultiEscapeLanSession : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private MultiEscapePlayer playerA, playerB;
        [SerializeField] private ushort port = 7777;
        private const string StateMessage = "Facility.State.v1", PoseMessage = "Facility.Pose.v1";
        private const string Protocol = "FacilityEscape-8-UTF8";
        private const string CampaignMessage = "Facility.Campaign.v1";
        private const string VoiceMessage = "Facility.Voice.v2";
        private readonly short[] voiceFrame = new short[MultiEscapeVoiceBuffer.FrameSamples];
        public event Action<uint, short[]> VoiceReceived;
        public MultiEscapeVoiceChat Voice { get; private set; }
        public bool VoiceUnlocked => game.Rules != null && game.Rules.Stage == EscapeStage.Escaped;
        public bool CanSendVoice => Connected && MultiEscapeVoiceBuffer.CanHear(RemoteRole, LocalRole, game.Rules.Stage);
        public bool CanReceiveVoice => Connected && MultiEscapeVoiceBuffer.CanHear(LocalRole, RemoteRole, game.Rules.Stage);
        private EscapeRole RemoteRole => LocalRole == EscapeRole.HostA ? EscapeRole.ParticipantB : EscapeRole.HostA;
        private NetworkManager manager;
        private ulong peerId = ulong.MaxValue;
        private bool stopping, receivedState, savedBackground;
        private double connectingSince, nextSend;
        private Vector3 remotePosition;
        private Quaternion remoteRotation;
        private bool hasRemotePose;
        private long sentSequence, lastSequence;
        public event Action Changed;
        public bool IsHost => manager != null && manager.IsHost && !stopping;
        public bool IsBusy => manager != null || discovery != null || online != null || relay != null;
        private bool CanSend => manager != null && !stopping && manager.IsListening && !manager.ShutdownInProgress;
        public bool Connected => CanSend && (manager.IsHost
            ? manager.ConnectedClientsIds.Count == 2 : manager.IsConnectedClient && receivedState);
        public bool CanStartRound => IsHost && Connected;
        public EscapeRole LocalRole { get; private set; } = EscapeRole.HostA;
        public string Status { get; private set; } = "같은 네트워크에서는 A가 LAN 방 생성 · B는 6자리 번호 또는 IP#번호로 참가";

        public ushort Port => port;

        private void Awake()
        {
            game.Lan = this;
            Voice = gameObject.AddComponent<MultiEscapeVoiceChat>();
            Voice.Initialize(this, game);
            game.onRoundStarted.AddListener(ResetRemotePose);
            savedBackground = Application.runInBackground;
            Application.runInBackground = true;
        }


        private readonly bool lanOnly = Environment.GetCommandLineArgs().Contains("-escape-lan");
        private InternetRoom online;

        
        private ushort onlineHostPort;

        private static ushort FindLocalPort()
        {
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                return (ushort)((IPEndPoint)probe.Client.LocalEndPoint).Port;
        }
        private System.Diagnostics.Process relay;
        private System.Threading.Tasks.Task<string> launch;
        private string hostKey, pendingCode, invitation;
        private bool directOnly, alternateTunnel;
        public bool CanCopyInvite => IsHost && invitation != null;
        public void CopyInvite()
        {
            if (!CanCopyInvite) return;
            GUIUtility.systemCopyBuffer=invitation;
            Status=online == null ? "LAN 직접 참가 주소 복사 완료 · " + invitation : "초대 주소 복사 완료 · B가 방 번호 칸에 주소 전체를 붙여 넣으세요.";
            Changed?.Invoke();
        }
        private double launchTime;

        public void HostNumberRoom()
        {
            if (!IsBusy && Application.isPlaying) LaunchRoom();
        }

        private void LaunchRoom(bool testRoom = false, string guestCode = null, string invite = null)
        {
            var dir = System.IO.Path.Combine(Application.streamingAssetsPath, "BoothRelay");
            var info = new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(dir, "node.exe"), testRoom ? "booth.cjs --test-room" : "booth.cjs") {
                WorkingDirectory = dir, CreateNoWindow = true, UseShellExecute = false,
                RedirectStandardInput = true, RedirectStandardOutput = true
            };
            hostKey = Guid.NewGuid().ToString("N");
            info.EnvironmentVariables["BOOTH_KEY"] = hostKey;
            pendingCode = guestCode;
            alternateTunnel = testRoom;
            info.EnvironmentVariables["BOOTH_JOIN"] = guestCode ?? "";
            info.EnvironmentVariables["BOOTH_INVITE"] = invite ?? "";
            try
            {
                relay = System.Diagnostics.Process.Start(info);
                launch = relay.StandardOutput.ReadLineAsync();
                launchTime = Time.realtimeSinceStartupAsDouble;
                Status = guestCode != null ? "호스트 PC에 연결 중…" : testRoom ? "초대 주소 방 생성 중 · localhost.run" : "Cloudflare 외부 접속 확인 중… 최대 2분 소요";
                Changed?.Invoke();
            }
            catch(Exception e) { Debug.LogWarning(e.Message); RelayFailed("relay launch failed"); }
        }

        private void FindRoom(string code)
        {
            var parts = code.Split('#');
            string number = parts[parts.Length-1];
            if(parts.Length>2 || !System.Text.RegularExpressions.Regex.IsMatch(number, @"^[1-9][0-9]{5}\z") ||
               (parts.Length==2 && !System.Text.RegularExpressions.Regex.IsMatch(parts[0],
                   @"^https://[a-z0-9-]{1,63}(?:(?:\.z[0-9]{1,3})?\.trycloudflare\.com|(?:\.app)?\.lhr\.life)\z")))
            {
                Status = "방 번호 6자리 또는 초대 주소 전체를 입력하세요.";
                Changed?.Invoke();
                return;
            }
            LaunchRoom(false,number,parts.Length==2 ? parts[0] : null);
        }

        private void PollRoom()
        {
            if(relay == null) return;
            if(relay.HasExited && launch == null){ Leave("중계 서버 연결이 종료됐습니다. 방을 다시 만들어 주세요.");return; }
            if(launch == null) return;
            if(Time.realtimeSinceStartupAsDouble-launchTime > (pendingCode != null ? 15 : alternateTunnel ? 85 : 70)){ RelayFailed("relay startup timeout");return; }
            if(!launch.IsCompleted) return;
            var fields = (launch.IsFaulted || launch.IsCanceled ? "" : launch.Result ?? "").Split(' ');
            launch = null;
            if(pendingCode != null)
            {
                if(fields.Length!=4 || fields[0]!="GUEST" || fields[2]!=pendingCode ||
                    !ushort.TryParse(fields[1],out var guestPort) || guestPort==0)
                {
                    Leave(string.Join(" ",fields).Contains("Directory 404") ?
                        "방이 없거나 종료됐습니다. 번호를 확인하세요." :
                        "방 조회 실패 · A의 초대 주소 전체를 붙여 넣어 주세요.");
                    return;
                }
                try { online = new InternetRoom(false,port,pendingCode,new Uri("ws://127.0.0.1:"+guestPort+"/play")); }
                catch(SocketException){ Leave("게임 연결을 열 수 없습니다."); }
                return;
            }
            if(fields.Length!=4 || (fields[0]!="READY" && fields[0]!="DIRECT") || !ushort.TryParse(fields[1],out var localPort) || localPort==0)
            { RelayFailed(fields[0]=="ERROR" ? string.Join(" ",fields) : "relay closed before READY");return; }
            try
            {
                directOnly=fields[0]=="DIRECT";
                invitation=fields[3]+"#"+fields[2];
                onlineHostPort = FindLocalPort();
                online = new InternetRoom(true,onlineHostPort,null,new Uri("ws://127.0.0.1:"+localPort+"/play"),hostKey);
            }
            catch(SocketException){Leave("호스트 연결을 열 수 없습니다.");}
        }

        private void CloseOnline()
        {
            pendingCode=null;
            online?.Dispose(); online=null;
            launch=null; hostKey=null; invitation=null; directOnly=false;
            if(relay!=null)
            {
                try { relay.StandardInput.Close(); }
                catch(System.IO.IOException) {}
                catch(InvalidOperationException) {}
                finally { relay.Dispose(); relay=null; }
            }
        }
        private RoomDiscovery discovery;
        public string RoomCode { get; private set; }
        private string Handshake => Protocol + "/" + RoomCode;

        public void Host()
        {
            if (IsBusy || !Application.isPlaying) return;
            if (!lanOnly) { LaunchRoom(true); return; }
            HostLan();
        }

        private void RelayFailed(string reason)
        {
            Debug.LogWarning("Internet room unavailable: "+reason);
            if(pendingCode == null && alternateTunnel && relay != null)
            {
                CloseOnline();
                LaunchRoom();
                return;
            }
            Leave(reason.Contains("OpenSSH") ? "Windows OpenSSH 클라이언트를 확인하세요." :
                reason.Contains("Test tunnel") ? "테스트 중계 연결 실패 · 다른 PC에서 방을 만들어 보세요." :
                reason.Contains("429") ? "Cloudflare 방 발급 한도 초과 · 잠시 후 다시 시도하세요." :
                reason.Contains("Public") ? "외부 중계 주소 확인 실패 · 잠시 후 다시 시도하세요." :
                "인터넷 방 생성 실패 · 중계 프로그램과 인터넷 연결을 확인하세요.");
        }

        public void CreateLanRoom() => HostLan();

        private void HostLan()
        {
            if (IsBusy || !Application.isPlaying) return;
            // Public codes range from 100000 to 999999. Reserve a leading zero for LAN.
            RoomCode = UnityEngine.Random.Range(0,100000).ToString("D6");
            bool searchable = OpenDiscovery(true);
            Begin(true, "127.0.0.1");
            if (!IsHost || !manager.IsListening) return;
            GUIUtility.systemCopyBuffer = RoomCode;
            var addresses = RoomDiscovery.LocalAddresses();
            if (addresses.Length > 0) invitation = addresses[0] + "#" + RoomCode;
            Status = "LAN 방 " + RoomCode + (searchable ? "" : " · 자동 검색 불가")
                + (invitation == null ? " · 네트워크 연결 확인" : " · 직접 참가 " + invitation);
            if (!searchable && invitation != null) GUIUtility.systemCopyBuffer = invitation;
            Changed?.Invoke();
        }

        private void ResetRemotePose() => hasRemotePose = false;

        public void Join(string code)
        {
            if (IsBusy || !Application.isPlaying) return;
            code = code?.Trim();
            if (code != null && code.Contains("#") && !code.StartsWith("https://", StringComparison.Ordinal))
            {
                var parts = code.Split('#');
                if (parts.Length != 2 || !System.Text.RegularExpressions.Regex.IsMatch(parts[1], @"^0[0-9]{5}\z")
                    || !IPAddress.TryParse(parts[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork
                    || ip.ToString() != parts[0] || ip.GetAddressBytes()[0] == 0 || ip.GetAddressBytes()[0] >= 224)
                {
                    Status = "LAN 직접 참가 주소를 확인하세요. 예시 192.168.0.10#012345";
                    Changed?.Invoke();
                    return;
                }
                RoomCode = parts[1];
                Begin(false, ip.ToString());
                return;
            }
            if (!lanOnly && !(code != null && code.Length == 6 && code[0] == '0')) { FindRoom(code ?? ""); return; }
            if (code == null || code.Length != 6 || code.Any(c => c < '0' || c > '9'))
            {
                Status = "Enter the 6-digit room code.";
                Changed?.Invoke();
                return;
            }

            RoomCode = code;
            if (!OpenDiscovery(false)) return;
            connectingSince = Time.realtimeSinceStartupAsDouble;
            Status = "같은 네트워크에서 방 검색 중 " + code + "...";
            Changed?.Invoke();
        }

        private bool OpenDiscovery(bool host)
        {
            try
            {
                discovery = new RoomDiscovery(host, RoomCode, port + 1);
                return true;
            }
            catch (SocketException)
            {
                if (!host) Leave("자동 검색 불가 · A 화면의 IP#번호로 직접 참가하세요.");
                return false;
            }
        }

        private void CloseDiscovery()
        {
            discovery?.Dispose();
            discovery = null;
        }

        private void UpdateDiscovery()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (manager == null && now - connectingSince > 6)
            {
                Leave("자동 검색 실패 · A 화면의 IP#번호 전체를 입력해 직접 참가하세요.");
                return;
            }
            string address;
            try { address = discovery.Poll(now); }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset ||
                                            e.SocketErrorCode == SocketError.WouldBlock) { return; }
            catch (SocketException) { Leave("Room search failed. Check Wi-Fi and firewall."); return; }
            if (address == null) return;
            CloseDiscovery();
            Begin(false, address);
        }

        private void Begin(bool host, string address)
        {
            if (manager != null || !Application.isPlaying) return;
            LocalRole = host ? EscapeRole.HostA : EscapeRole.ParticipantB;
            receivedState = hasRemotePose = false;
            peerId = ulong.MaxValue;
            game.ReturnToLobby();
            var networkRoot = new GameObject("Facility_LAN_Runtime");
            manager = networkRoot.AddComponent<NetworkManager>();
            var transport = networkRoot.AddComponent<SessionUnityTransport>();
            transport.SetConnectionData(address, online == null ? port : (host ? onlineHostPort : online.Port),
                online == null ? "0.0.0.0" : "127.0.0.1");
            manager.NetworkConfig = new NetworkConfig {
                NetworkTransport = transport, EnableSceneManagement = false,
                ConnectionApproval = true, ForceSamePrefabs = false, ProtocolVersion = 8,
                ConnectionData = Encoding.UTF8.GetBytes(Handshake), TickRate = 20
            };
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
            manager.OnTransportFailure += TransportFailed;
            Status = host ? "Room code: " + RoomCode + "  /  Waiting for B" : "Connecting to room " + RoomCode + "...";
            connectingSince = Time.realtimeSinceStartupAsDouble;
            bool started = host ? manager.StartHost() : manager.StartClient();
            if (!started || stopping) { if (!stopping) Leave("Could not start connection. Try again."); return; }
            manager.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage, ReceiveState);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(PoseMessage, ReceivePose);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(VoiceMessage, ReceiveVoice);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(CampaignMessage, ReceiveCampaignAction);
            Changed?.Invoke();
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool matching = Encoding.UTF8.GetString(request.Payload) == Handshake;
            bool hostSelf = request.ClientNetworkId == NetworkManager.ServerClientId;
            response.Approved = matching && (hostSelf || peerId == ulong.MaxValue) && game.Rules.Stage == EscapeStage.Ready;
            if (response.Approved && !hostSelf) peerId = request.ClientNetworkId;
            response.CreatePlayerObject = false;
            response.Pending = false;
            response.Reason = matching ? "This two-player room is full or already playing." : "Use the same game build as the host.";
        }

        private void OnConnected(ulong id)
        {
            if (manager.IsHost && manager.ConnectedClientsIds.Count == 2)
            {
                CloseDiscovery();
                Status = "A + B connected. Host can start the round.";
            }
            else if (!manager.IsHost) Status = "Connected. Waiting for the host to start.";
            nextSend = 0;
            Changed?.Invoke();
        }

        private void OnDisconnected(ulong id)
        {
            if (stopping || manager == null) return;
            // A rejected third connection is not a departure of our B player.
            if (manager.IsHost && id != peerId) return;
            string reason = manager.DisconnectReason;
            Leave(reason == "This two-player room is full or already playing." || reason == "Use the same game build as the host."
                ? reason : "Connection lost. Both players return to the lobby. Create or join again.");
        }

        private void TransportFailed() => Leave("Network connection failed. Check network, room code and firewall access.");
        public void Leave() => Leave("Left the room. Create a new room or join your friend.");
        private void Leave(string message)
        {
            if (stopping) return;
            CloseDiscovery();
            CloseOnline();
            RoomCode = null;
            Status = message;
            stopping = manager != null;
            receivedState = hasRemotePose = false;
            if (manager != null && !manager.ShutdownInProgress) manager.Shutdown(discardMessageQueue: true);
            game.ReturnToLobby();
            Changed?.Invoke();
        }

        private void Update()
        {
            PollRoom();
            if (online != null)
            {
                if (online.Error != null) { Leave(online.Error); return; }
                if (manager == null && online.Code != null)
                {
                    RoomCode = online.Code;
                    bool hosting = online.Host;
                    Begin(hosting, "127.0.0.1");
                    if (hosting && IsHost && manager.IsListening && online != null &&
                        RoomCode != null && RoomCode.Length == 6 && RoomCode == online.Code)
                    {
                        if (directOnly) { CopyInvite(); return; }
                        GUIUtility.systemCopyBuffer = RoomCode;
                        Status = "방 번호 " + RoomCode + " 복사 완료 · 조회 실패 시 초대 주소 복사";
                        Changed?.Invoke();
                    }
                }
            }
            if (discovery != null) UpdateDiscovery();
            if (manager == null) return;
            if (stopping)
            {
                if (!manager.ShutdownInProgress)
                {
                    Destroy(manager.gameObject);
                    manager = null;
                    stopping = false;
                    Changed?.Invoke();
                }
                return;
            }
            if (!manager.IsHost && !Connected && Time.realtimeSinceStartupAsDouble - connectingSince > 12)
                Leave(online == null ? $"LAN 연결 실패 · 방 번호, PC 간 통신 허용 및 UDP {port} 방화벽 확인" : "인터넷 연결 시간 초과");
        }

        private void LateUpdate()
        {
            if (manager == null || stopping) return;
            bool booth = game.Campaign != null && game.Campaign.State.chapter == EscapeChapter.SafeRoom;
            if(booth) hasRemotePose=false;
            if (hasRemotePose)
            {
                var remote = IsHost ? playerB : playerA;
                var motor = remote.GetComponent<CharacterController>();
                if (motor != null) motor.enabled = false;
                var walk=remote.GetComponent<MultiEscapeWalk>();
                if (!walk.IsClimbing)
                    remote.transform.position = Vector3.Lerp(remote.transform.position, remotePosition,
                        1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
                if(!walk.OnRope) remote.ViewCamera.transform.rotation = Quaternion.Slerp(remote.ViewCamera.transform.rotation,
                    remoteRotation, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            }
            double now = Time.realtimeSinceStartupAsDouble;
            if (!CanSend || now < nextSend) return;
            nextSend = now + (online == null ? .05 : .08);
            if (IsHost && Connected)
            {
                ulong peer = manager.ConnectedClientsIds.First(id => id != NetworkManager.ServerClientId);
                var snapshot = game.CaptureSnapshot();
                snapshot.sequence = ++sentSequence;
                Send(StateMessage, peer, JsonUtility.ToJson(snapshot));
                if(!booth) SendPose(peer, playerA);
            }
            else if (!booth && !IsHost && manager.IsConnectedClient) SendPose(NetworkManager.ServerClientId, playerB);
        }

        private void Send(string name, ulong recipient, string json)
        {
            // Each snapshot is complete. Retransmitting stale frames stalls long-distance links.
            var data = Encoding.UTF8.GetBytes(json);
            using (var writer = new FastBufferWriter(data.Length, Allocator.Temp))
            {
                writer.WriteBytesSafe(data, data.Length);
                manager.CustomMessagingManager.SendNamedMessage(name, recipient, writer,
                    data.Length <= 1200 ? NetworkDelivery.UnreliableSequenced : NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        private static string ReadSnapshot(FastBufferReader reader)
        {
            int count = reader.Length - reader.Position;
            var data = new byte[count];
            reader.ReadBytesSafe(ref data, count);
            return Encoding.UTF8.GetString(data);
        }

        [Serializable]
        private sealed class Pose
        {
            public int round;
            public int lifted;
            public bool sprint;
            public bool reaching;
            public HandAction gesture;
            public Vector3 fingertip;
            public Vector3 position;
            public Quaternion rotation;
        }
        private void SendPose(ulong recipient, MultiEscapePlayer player)
        {
            var avatar=player.GetComponentInChildren<MultiEscapeAvatar>(true);
            Send(PoseMessage, recipient,
            JsonUtility.ToJson(new Pose { round = game.RoundNumber, position = player.transform.position,
                sprint = player.GetComponent<MultiEscapeWalk>().Sprinting,
                lifted = game.Campaign != null ? game.Campaign.State.lifted : 0,
                reaching = avatar && avatar.PressHeld,
                gesture = avatar ? avatar.Gesture : HandAction.Push,
                fingertip = avatar && avatar.PressHeld ? avatar.PressTarget : Vector3.zero,
                rotation = player.ViewCamera.transform.rotation }));
        }

        private void ReceiveState(ulong sender, FastBufferReader reader)
        {
            if (IsHost || sender != NetworkManager.ServerClientId || stopping) return;
            string json = ReadSnapshot(reader);
            var state = JsonUtility.FromJson<MultiEscapeSnapshot>(json);
             // Large and small packets travel on independently ordered channels.
            if (state == null || (receivedState && state.sequence > 0 && state.sequence <= lastSequence)) return;
            lastSequence = state.sequence;
            if (state.round != game.RoundNumber) hasRemotePose = false;
            game.ApplyRemoteSnapshot(state);
            if (!receivedState) { receivedState = true; Changed?.Invoke(); }
        }

        private void ReceivePose(ulong sender, FastBufferReader reader)
        {
            if (stopping || (IsHost ? !manager.ConnectedClients.ContainsKey(sender) || sender == NetworkManager.ServerClientId
                : sender != NetworkManager.ServerClientId)) return;
            string json = ReadSnapshot(reader);
            var pose = JsonUtility.FromJson<Pose>(json);
            if (game.Campaign != null && pose.lifted != game.Campaign.State.lifted) { hasRemotePose = false; return; }
            if (pose.round != game.RoundNumber || !Finite(pose.position.x) || !Finite(pose.position.y) || !Finite(pose.position.z)
                || !Finite(pose.rotation.x) || !Finite(pose.rotation.y) || !Finite(pose.rotation.z) || !Finite(pose.rotation.w)) return;
            var remote = IsHost ? playerB : playerA;
            var avatar=remote.GetComponentInChildren<MultiEscapeAvatar>(true);
            if(avatar)
            {
                avatar.RemoteSprint=pose.sprint;
                avatar.RemoteReach(pose.reaching,pose.fingertip,pose.gesture);
            }
            // Bound players can turn their heads, but cannot leave their chairs.
            remotePosition = game.Rules.Stage == EscapeStage.Escaped ? pose.position : remote.transform.position;
            remotePosition = new Vector3(Mathf.Clamp(remotePosition.x, game.Campaign != null && game.Campaign.State.chapter != EscapeChapter.Search ? -47 : -5, 5), Mathf.Clamp(remotePosition.y, -1, 3), Mathf.Clamp(remotePosition.z, -4, game.Campaign != null ? 66 : 10));
            if (game.Campaign != null && IsHost)
            {
                var campaign = game.Campaign.State;
                if (campaign.chapter == EscapeChapter.Search) remotePosition.z = Mathf.Min(remotePosition.z, 19.8f);
                if (!campaign.gateOpen) remotePosition.z = Mathf.Min(remotePosition.z, 42.1f);
                if ((campaign.lifted & 2) == 0) remotePosition.z = Mathf.Min(remotePosition.z, 51.2f);
            }
            remoteRotation = pose.rotation.normalized;
            hasRemotePose = true;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        // Negative IDs are reserved for the seated panel. Campaign targets use nonnegative IDs.
        public void SendChairInput(EscapeControl control, int color, int dial)
        {
            switch (control)
            {
                case EscapeControl.ColorButton: SendCampaignAction(-1 - color); break;
                case EscapeControl.DialClockwise: SendCampaignAction(-6 - dial); break;
                case EscapeControl.DialCounterclockwise: SendCampaignAction(-11 - dial); break;
                case EscapeControl.ConfirmLever: SendCampaignAction(-16); break;
            }
        }

        public void SendCampaignAction(int action)
        {
            if (IsHost || !Connected) return;
            using (var writer = new FastBufferWriter(8, Allocator.Temp))
            {
                writer.WriteValueSafe(game.RoundNumber); writer.WriteValueSafe(action);
                manager.CustomMessagingManager.SendNamedMessage(CampaignMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }
        private void ReceiveCampaignAction(ulong sender, FastBufferReader reader)
        {
            if (!IsHost || sender != peerId || reader.Length - reader.Position != 8) return;
            reader.ReadValueSafe(out int round); reader.ReadValueSafe(out int action);
            if (round != game.RoundNumber || !Connected) return;
            if (action >= 0)
            {
                if (game.CanExplore && game.Campaign != null) game.Campaign.Act(EscapeRole.ParticipantB, action);
                return;
            }
            if (!game.Rules.IsRunning) return;
            if (action >= -5) game.PressColor(playerB, (LockColor)(-1 - action));
            else if (action >= -10) game.RotateDial(playerB, -6 - action, 1);
            else if (action >= -15) game.RotateDial(playerB, -11 - action, -1);
            else if (action == -16) game.PullLever(playerB);
        }

        public void SendVoice(uint sequence, short[] samples)
        {
            if (!CanSendVoice || samples == null ||
                samples.Length != MultiEscapeVoiceBuffer.FrameSamples) return;
            using (var writer = new FastBufferWriter(8 + samples.Length * 2, Allocator.Temp))
            {
                writer.WriteValueSafe(game.RoundNumber);
                writer.WriteValueSafe(sequence);
                for (int i = 0; i < samples.Length; i++) writer.WriteValueSafe(samples[i]);
                manager.CustomMessagingManager.SendNamedMessage(VoiceMessage, IsHost ? peerId : NetworkManager.ServerClientId,
                    writer, NetworkDelivery.Unreliable);
            }
        }

        private void ReceiveVoice(ulong sender, FastBufferReader reader)
        {
            // Role/stage gates apply on both peers. Old-round audio cannot cross a restart.
            if (!CanReceiveVoice || sender != (IsHost ? peerId : NetworkManager.ServerClientId) ||
                reader.Length - reader.Position != 8 + voiceFrame.Length * 2) return;
            reader.ReadValueSafe(out int round);
            if (round != game.RoundNumber) return;
            reader.ReadValueSafe(out uint sequence);
            for (int i = 0; i < voiceFrame.Length; i++) reader.ReadValueSafe(out voiceFrame[i]);
            VoiceReceived?.Invoke(sequence, voiceFrame);
        }

        private void OnDestroy()
        {
            CloseOnline();
            CloseDiscovery();
            stopping = true;
            if (manager != null)
            {
                if (!manager.ShutdownInProgress) manager.Shutdown(discardMessageQueue: true);
                Destroy(manager.gameObject);
            }
            if (game != null && game.Lan == this) game.Lan = null;
            if (game != null) game.onRoundStarted.RemoveListener(ResetRemotePose);
            Application.runInBackground = savedBackground;
        }
    }
}
