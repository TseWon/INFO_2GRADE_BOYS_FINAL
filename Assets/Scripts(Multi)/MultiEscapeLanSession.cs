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
    internal sealed class WifiNetwork
    {
        public readonly IPAddress Address, Broadcast;
        private readonly byte[] network, mask;

        internal WifiNetwork(IPAddress address, IPAddress subnet)
        {
            Address = address;
            network = address.GetAddressBytes();
            mask = subnet.GetAddressBytes();
            var last = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                network[i] &= mask[i];
                last[i] = (byte)(network[i] | (255 - mask[i]));
            }
            Broadcast = new IPAddress(last);
        }

        public bool Contains(IPAddress address)
        {
            if (address == null || address.AddressFamily != AddressFamily.InterNetwork ||
                address.Equals(Broadcast) || IPAddress.IsLoopback(address)) return false;
            var bytes = address.GetAddressBytes();
            for (int i = 0; i < 4; i++)
                if ((bytes[i] & mask[i]) != network[i]) return false;
            return !bytes.SequenceEqual(network);
        }

        public static WifiNetwork Current()
        {
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 ||
                        nic.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (var u in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork ||
                            u.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal)) continue;
                        var subnet = u.IPv4Mask;
                        if (subnet != null && subnet.GetAddressBytes()[0] == 255 &&
                            subnet.GetAddressBytes()[3] < 254) return new WifiNetwork(u.Address, subnet);
                    }
                }
            }
            catch (NetworkInformationException) { }
            return null;
        }
    }

    internal sealed class RoomDiscovery : IDisposable
    {
        private readonly UdpClient socket;
        private readonly bool host;
        private readonly byte[] query, reply;
        private static readonly byte[] Browse = Encoding.ASCII.GetBytes("Facility.Wifi.List.9/");
        private const string Offer = "Facility.Wifi.Open.9/";
        private readonly byte[] offer;
        private readonly IPEndPoint broadcast;
        private readonly WifiNetwork wifi;
        private double nextQuery;

        public RoomDiscovery(bool host, string code, int port, WifiNetwork wifi, IPAddress target = null)
        {
            this.host = host;
            this.wifi = wifi;
            query = Encoding.ASCII.GetBytes("Facility.Wifi.Find.2/" + code);
            reply = Encoding.ASCII.GetBytes("Facility.Wifi.Here.2/" + code);
            if (host) offer = Encoding.ASCII.GetBytes(Offer + code);
            broadcast = new IPEndPoint(target ?? wifi.Broadcast, port);
            // Broadcast packets are addressed to the subnet, not the adapter's unicast IP.
            // Accept discovery only from the Wi-Fi subnet. Gameplay stays bound to Wi-Fi.
            socket = new UdpClient(new IPEndPoint(host ? IPAddress.Any : wifi.Address, host ? port : 0));
            try
            {
                socket.EnableBroadcast = !host;
                socket.Client.Blocking = false;
            }
            catch { Dispose(); throw; }
        }

        public string Poll(double now, Action<string,string> found = null)
        {
            if (!host && now >= nextQuery)
            {
                nextQuery = now + (found == null ? 0.6 : 1.25);
                var request = found == null ? query : Browse;
                socket.Send(request, request.Length, broadcast);
                if (broadcast.Address.Equals(wifi.Broadcast))
                {
                    try { socket.Send(request, request.Length, new IPEndPoint(IPAddress.Broadcast, broadcast.Port)); }
                    catch (SocketException) { /* Directed query already sent. */ }
                }
            }

            IPEndPoint sender = null;
            // Limit work per frame even on a busy network.
            for (int i = 0; i < 16 && socket.Available > 0; i++)
            {
                var bytes = socket.Receive(ref sender);
                if (!wifi.Contains(sender.Address)) continue;
                if (host && bytes.SequenceEqual(Browse))
                    socket.Send(offer, offer.Length, sender);
                else if (!host && found != null)
                {
                    if (sender.Port != broadcast.Port || bytes.Length != Offer.Length + 6) continue;
                    var message = Encoding.ASCII.GetString(bytes);
                    if (!message.StartsWith(Offer, StringComparison.Ordinal)) continue;
                    var code = message.Substring(Offer.Length);
                    if (code[0] != '0' && code.All(c => c >= '0' && c <= '9'))
                        found(sender.Address.ToString(), code);
                }
                else if (host && bytes.SequenceEqual(query))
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
        private const string Protocol = "FacilityEscape-Wifi-9";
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
        public bool IsBusy => manager != null || discovery != null;
        private bool CanSend => manager != null && !stopping && manager.IsListening && !manager.ShutdownInProgress;
        public bool Connected => CanSend && (manager.IsHost
            ? manager.ConnectedClientsIds.Count == 2 : manager.IsConnectedClient && receivedState);
        public bool CanStartRound => IsHost && Connected;
        public EscapeRole LocalRole { get; private set; } = EscapeRole.HostA;
        public string Status { get; private set; } = "A가 방을 만들면 B는 목록에서 해당 방을 클릭하세요.";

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


        private WifiNetwork wifi;
        private double nextNetworkCheck;
        private string invitation;
        public bool CanCopyInvite => IsHost && invitation != null;
        public void CopyInvite()
        {
            if (!CanCopyInvite) return;
            GUIUtility.systemCopyBuffer = invitation;
            Status = "Wi-Fi 참가 주소 복사 완료 · " + invitation;
            Changed?.Invoke();
        }

        private bool SelectWifi()
        {
            wifi = WifiNetwork.Current();
            if (wifi != null) return true;
            Status = "두 PC를 같은 Wi-Fi에 연결한 후 다시 시도하세요.";
            Changed?.Invoke();
            return false;
        }

        private RoomDiscovery discovery;
        private IPAddress targetHost;
        private bool hostAnswered;
        private string FailureHint()
        {
            if (manager != null && manager.IsConnectedClient) return "호스트 연결 후 게임 상태 수신 실패 · 두 PC의 게임 버전을 확인하세요.";
            return hostAnswered ? $"방은 응답했지만 게임 연결 실패 · 호스트 UDP {port} 허용과 게임 버전을 확인하세요."
                : $"호스트 응답 없음 · 주소와 호스트 방화벽(UDP {port}, {port+1}), Wi-Fi 기기 간 통신을 확인하세요.";
        }
        public string RoomCode { get; private set; }
        private string Handshake => Protocol + "/" + RoomCode;

        public void Host()
        {
            if (IsBusy || !Application.isPlaying || !SelectWifi()) return;
            targetHost = null;
            RoomCode = UnityEngine.Random.Range(100000, 1000000).ToString();
            bool searchable = OpenDiscovery(true);
            Begin(true, wifi.Address.ToString());
            if (!IsHost || !manager.IsListening) return;
            invitation = wifi.Address + "#" + RoomCode;
            GUIUtility.systemCopyBuffer = searchable ? RoomCode : invitation;
            Status = "Wi-Fi 방 " + RoomCode + (searchable ? "" : " · 자동 검색 불가")
                + " · 직접 참가 " + invitation;
            Changed?.Invoke();
        }

        private void ResetRemotePose() => hasRemotePose = false;

        public void Join(string code)
        {
            if (IsBusy || !Application.isPlaying || !SelectWifi()) return;
            targetHost = null;
            hostAnswered = false;
            code = code?.Trim();
            if (code != null && code.Contains(".") && !code.Contains("#"))
            {
                if (!IPAddress.TryParse(code, out var hostIp) || hostIp.ToString() != code || !wifi.Contains(hostIp))
                {
                    Status = "같은 Wi-Fi의 호스트 IPv4 주소를 입력하세요.";
                    Changed?.Invoke();
                    return;
                }
                targetHost = hostIp;
                if (!OpenDiscovery(false)) return;
                connectingSince = Time.realtimeSinceStartupAsDouble;
                Status = hostIp + "에서 방 확인 중…";
                Changed?.Invoke();
                return;
            }
            if (code != null && code.Contains("#"))
            {
                var parts = code.Split('#');
                if (parts.Length != 2 || !System.Text.RegularExpressions.Regex.IsMatch(parts[1], @"^[1-9][0-9]{5}\z")
                    || !IPAddress.TryParse(parts[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork
                    || ip.ToString() != parts[0] || ip.GetAddressBytes()[0] == 0 || ip.GetAddressBytes()[0] >= 224)
                {
                    Status = "Wi-Fi 참가 주소를 확인하세요. 예시 192.168.0.10#123456";
                    Changed?.Invoke();
                    return;
                }
                if (!wifi.Contains(ip))
                {
                    Status = "같은 Wi-Fi의 호스트 주소만 입력할 수 있습니다.";
                    Changed?.Invoke();
                    return;
                }
                RoomCode = parts[1];
                targetHost = ip;
                OpenDiscovery(false);
                Begin(false, ip.ToString());
                return;
            }

            if (code == null || code.Length != 6 || code[0] == '0' || code.Any(c => c < '0' || c > '9'))
            {
                Status = "Wi-Fi 방 번호 6자리를 입력하세요.";
                Changed?.Invoke();
                return;
            }

            RoomCode = code;
            if (!OpenDiscovery(false)) return;
            connectingSince = Time.realtimeSinceStartupAsDouble;
            Status = "같은 Wi-Fi에서 방 검색 중 " + code + "...";
            Changed?.Invoke();
        }

        private bool OpenDiscovery(bool host)
        {
            try
            {
                discovery = new RoomDiscovery(host, RoomCode, port + 1, wifi, host ? null : targetHost);
                return true;
            }
            catch (SocketException)
            {
                if (!host && (targetHost == null || RoomCode == null)) Leave("자동 검색 불가 · A 화면의 IP#번호로 직접 참가하세요.");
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
                Leave(targetHost != null ? FailureHint() : "자동 검색 실패 · A 화면의 IP#번호 전체를 입력해 직접 참가하세요.");
                return;
            }
            string address;
            try
            {
                if (targetHost != null && !IsHost)
                {
                    string offered = null;
                    discovery.Poll(now, (ip, code) => { if (ip == targetHost.ToString()) offered = code; });
                    if (offered == null) return;
                    hostAnswered = true;
                    CloseDiscovery();
                    if (RoomCode != null && offered != RoomCode)
                    {
                        Leave("호스트의 방 번호가 바뀌었습니다. 목록에서 새 방을 선택하세요.");
                        return;
                    }
                    if (manager == null)
                    {
                        RoomCode = offered;
                        Begin(false, targetHost.ToString());
                    }
                    return;
                }
                address = discovery.Poll(now);
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset ||
                                            e.SocketErrorCode == SocketError.WouldBlock) { return; }
            catch (SocketException)
            {
                CloseDiscovery();
                if (manager == null) Leave("방 검색 실패 · Wi-Fi 상태를 확인하세요.");
                return;
            }
            if (address == null) return;
            CloseDiscovery();
            hostAnswered = true;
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
            transport.SetConnectionData(address, port, wifi.Address.ToString());
            manager.NetworkConfig = new NetworkConfig {
                NetworkTransport = transport, EnableSceneManagement = false,
                ConnectionApproval = true, ForceSamePrefabs = false, ProtocolVersion = 9,
                ConnectionData = Encoding.UTF8.GetBytes(Handshake), TickRate = 20
            };
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
            manager.OnTransportFailure += TransportFailed;
            Status = host ? "Room code: " + RoomCode + "  /  Waiting for B" : address + " 게임 연결 중…";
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
            if (!hostSelf)
            {
                var transport = (SessionUnityTransport)manager.NetworkConfig.NetworkTransport;
                string endpoint = transport.GetEndpoint(request.ClientNetworkId).Address;
                matching &= IPAddress.TryParse(endpoint.Split(':')[0], out var remote) && wifi.Contains(remote);
            }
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
            else if (!manager.IsHost) { CloseDiscovery(); Status = "호스트 연결 완료 · 게임 상태 수신 중…"; }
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
                ? reason : !manager.IsHost && !receivedState ? FailureHint() : "연결이 끊겼습니다. 다시 참가하세요.");
        }

        private void TransportFailed() => Leave("Network connection failed. Check network, room code and firewall access.");
        public void Leave() => Leave("Left the room. Create a new room or join your friend.");
        private void Leave(string message)
        {
            if (stopping) return;
            CloseDiscovery();
            invitation = null;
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
            if (IsBusy && !stopping && Time.realtimeSinceStartupAsDouble >= nextNetworkCheck)
            {
                nextNetworkCheck = Time.realtimeSinceStartupAsDouble + 3;
                var current = WifiNetwork.Current();
                if (current == null || !current.Address.Equals(wifi.Address) || !current.Broadcast.Equals(wifi.Broadcast))
                {
                    Leave("Wi-Fi 연결이 변경됐습니다. 같은 Wi-Fi에서 다시 참가하세요.");
                    return;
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
                Leave(FailureHint());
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
            nextSend = now + .05;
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
            if (!receivedState) { receivedState = true; Status = "연결 완료 · A가 시작할 때까지 기다려 주세요."; Changed?.Invoke(); }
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
            invitation = null;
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
