using UnityEngine;
using UnityEngine.UIElements;

namespace FacilityEscape
{
    // Local camera/input and HUD. The LAN session assigns this machine's role.
    [DefaultExecutionOrder(100), RequireComponent(typeof(UIDocument))]
    public sealed class MultiEscapeLocalSession : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private MultiEscapePlayer playerA;
        [SerializeField] private MultiEscapePlayer playerB;
        private VisualElement root, modal, crosshair;
        private Label roleLabel, timerLabel, heartsA, heartsB, statusLabel, hintLabel, noticeLabel, modalTitle, modalBody;
        private Button switchButton, restartButton, startButton;
        private Button inviteButton, hostButton, joinButton, leaveButton, lobbyLeaveButton;
        private TextField addressField;
        private VisualElement connectionControls;
        private Label connectionLabel;
        private MultiEscapeLanSession lan;
        private Label voiceLabel;
        private DropdownField microphoneField;
        private Button microphoneRefresh, microphoneMute;
        private Slider inputGain, outputVolume;
        private double noticeUntil;
        private string notice;
        public EscapeRole ActiveRole { get; private set; }
        public bool MouseCaptured => UnityEngine.Cursor.lockState == CursorLockMode.Locked;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            modal = root.Q("modal");
            crosshair = root.Q("crosshair");
            roleLabel = root.Q<Label>("roleLabel"); timerLabel = root.Q<Label>("timerLabel");
            heartsA = root.Q<Label>("heartsA"); heartsB = root.Q<Label>("heartsB");
            statusLabel = root.Q<Label>("statusLabel"); hintLabel = root.Q<Label>("hintLabel");
            noticeLabel = root.Q<Label>("noticeLabel"); modalTitle = root.Q<Label>("modalTitle");
            modalBody = root.Q<Label>("modalBody");
            switchButton = root.Q<Button>("switchButton"); restartButton = root.Q<Button>("restartButton");
            startButton = root.Q<Button>("startButton");
            lan = game.Lan;
            voiceLabel = root.Q<Label>("voiceLabel");
            microphoneField = root.Q<DropdownField>("microphoneField");
            microphoneRefresh = root.Q<Button>("microphoneRefresh");
            microphoneMute = root.Q<Button>("microphoneMute");
            inputGain = root.Q<Slider>("voiceInputGain"); outputVolume = root.Q<Slider>("voiceOutputVolume");
            if (inputGain != null) { inputGain.SetValueWithoutNotify(lan?.Voice?.InputGain ?? 1); inputGain.RegisterValueChangedCallback(InputGainChanged); }
            if (outputVolume != null) { outputVolume.SetValueWithoutNotify(lan?.Voice?.OutputVolume ?? 1); outputVolume.RegisterValueChangedCallback(OutputVolumeChanged); }
            microphoneField?.RegisterValueChangedCallback(MicrophoneChanged);
            if (microphoneRefresh != null) microphoneRefresh.clicked += RefreshMicrophones;
            if (microphoneMute != null) microphoneMute.clicked += MuteMicrophone;
            RefreshMicrophones();
            inviteButton = root.Q<Button>("inviteButton");
            hostButton = root.Q<Button>("hostButton"); joinButton = root.Q<Button>("joinButton");
            leaveButton = root.Q<Button>("leaveButton"); lobbyLeaveButton = root.Q<Button>("lobbyLeaveButton");
            roomList = root.Q<ScrollView>("wifiRooms"); roomHeading = root.Q<Label>("wifiHeading");
            addressField = root.Q<TextField>("addressField");
            connectionControls = root.Q("connectionControls"); connectionLabel = root.Q<Label>("connectionLabel");
            if (lan != null)
            {
                if (inviteButton != null) inviteButton.clicked += lan.CopyInvite;
                hostButton.clicked += lan.Host; joinButton.clicked += Join;
                leaveButton.clicked += lan.Leave; lobbyLeaveButton.clicked += lan.Leave;
                lan.Changed += NetworkChanged;
                game.onRoundStarted.AddListener(RoundStarted);
            }
            switchButton.clicked += SwitchRole; restartButton.clicked += Retry; startButton.clicked += StartOrRetry;
            game.StateChanged += Refresh;
            game.onWrongAnswer.AddListener(Wrong);
            game.onElectricShock.AddListener(Shock);
            playerA.IsPointerBlocked = PointerBlocked;
            playerB.IsPointerBlocked = PointerBlocked;
        }

        private void Start()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            SelectRole(EscapeRole.HostA);
            Refresh();
        }

        private void OnDisable()
        {
            CloseBrowser();
            inputGain?.UnregisterValueChangedCallback(InputGainChanged); outputVolume?.UnregisterValueChangedCallback(OutputVolumeChanged);
            microphoneField?.UnregisterValueChangedCallback(MicrophoneChanged);
            if (microphoneRefresh != null) microphoneRefresh.clicked -= RefreshMicrophones;
            if (microphoneMute != null) microphoneMute.clicked -= MuteMicrophone;
            if (lan != null)
            {
                if (inviteButton != null) inviteButton.clicked -= lan.CopyInvite;
                hostButton.clicked -= lan.Host; joinButton.clicked -= Join;
                leaveButton.clicked -= lan.Leave; lobbyLeaveButton.clicked -= lan.Leave;
                lan.Changed -= NetworkChanged;
                game.onRoundStarted.RemoveListener(RoundStarted);
            }
            if (switchButton != null) switchButton.clicked -= SwitchRole;
            if (restartButton != null) restartButton.clicked -= Retry;
            if (startButton != null) startButton.clicked -= StartOrRetry;
            if (game != null)
            {
                game.StateChanged -= Refresh;
                game.onWrongAnswer.RemoveListener(Wrong);
                game.onElectricShock.RemoveListener(Shock);
            }
            if (playerA != null) playerA.IsPointerBlocked = null;
            if (playerB != null) playerB.IsPointerBlocked = null;
            SetMouseCaptured(false);
        }

        private RoomDiscovery browser;
        private WifiNetwork browsingWifi;
        private ScrollView roomList;
        private Label roomHeading;
        private double checkWifiAt, searchStarted;
        private readonly System.Collections.Generic.Dictionary<string, (string code, Button row, double expires)> rooms =
            new System.Collections.Generic.Dictionary<string, (string, Button, double)>();

        private void CloseBrowser()
        {
            browser?.Dispose();
            browser = null;
            browsingWifi = null;
            rooms.Clear();
            roomList?.Clear();
            checkWifiAt = 0;
        }

        private void RoomFound(string ip, string code)
        {
            if (!rooms.TryGetValue(ip, out var room) || room.code != code)
            {
                if (rooms.Count >= 64 && room.row == null) return;
                room.row?.RemoveFromHierarchy();
                var button = new Button(() =>
                {
                    if (!lan.IsBusy && rooms.TryGetValue(ip, out var current) && current.code == code &&
                        current.expires > Time.realtimeSinceStartupAsDouble)
                        lan.Join(ip + "#" + code);
                });
                button.name = "wifiRoom";
                button.text = "방 " + code + "      ·      " + ip + "                         1 / 2     참가하기  >";
                button.AddToClassList("control");
                button.AddToClassList("wifi-room");
                roomList.Add(button);
                room = (code, button, 0);
            }
            rooms[ip] = (code, room.row, Time.realtimeSinceStartupAsDouble + 4);
        }

        private void UpdateRoomList()
        {
            if (lan == null || roomList == null) return;
            bool visible = !lan.IsBusy && game.Rules.Stage == EscapeStage.Ready;
            roomHeading.EnableInClassList("hidden", !visible);
            if (!visible)
            {
                if (browser != null) CloseBrowser();
                roomList.AddToClassList("hidden");
                return;
            }
            double now = Time.realtimeSinceStartupAsDouble;
            try
            {
                if (now >= checkWifiAt)
                {
                    var current = WifiNetwork.Current();
                    if (current == null || browsingWifi == null || !current.Address.Equals(browsingWifi.Address)
                        || !current.Broadcast.Equals(browsingWifi.Broadcast))
                    {
                        CloseBrowser();
                        if (current != null)
                        {
                            browser = new RoomDiscovery(false, null, lan.Port + 1, current);
                            browsingWifi = current; searchStarted = now;
                        }
                        else roomHeading.text = "Wi-Fi에 연결하면 참가 가능한 방이 표시됩니다.";
                    }
                    checkWifiAt = now + 3;
                }
                if (browser != null)
                {
                    browser.Poll(now, RoomFound);
                    string expired = null;
                    foreach (var entry in rooms)
                        if (entry.Value.expires <= now) { expired = entry.Key; break; }
                    if (expired != null)
                    {
                        rooms[expired].row.RemoveFromHierarchy();
                        rooms.Remove(expired);
                    }
                    string heading = rooms.Count > 0 ? "참가 가능한 방   " + rooms.Count : now - searchStarted < 4 ? "같은 Wi-Fi에서 빈 방을 찾는 중…" : "열린 방이 없습니다 · 자동 갱신 중 · 호스트 IP만 입력해도 참가할 수 있습니다.";
                    if (roomHeading.text != heading) roomHeading.text = heading;
                }
            }
            catch (System.Net.Sockets.SocketException)
            {
                CloseBrowser();
                checkWifiAt = now + 3;
                roomHeading.text = "자동 검색 재시도 중 · 직접 참가도 가능합니다.";
            }
            roomList.EnableInClassList("hidden", rooms.Count == 0);
        }

        private void Update()
        {
            UpdateRoomList();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) SetMouseCaptured(false);
            else if (!MouseCaptured && CanLook() && Input.GetMouseButtonDown(0) && !PointerBlocked())
                SetMouseCaptured(true);
            if (Input.GetKeyDown(KeyCode.Tab) && game.Campaign?.State.chapter != EscapeChapter.SafeRoom) SwitchRole();
            bool typing = addressField != null && addressField.Contains(root.focusController.focusedElement as VisualElement);
            if (!typing && Input.GetKeyDown(KeyCode.R)) Retry();
            else if (!typing && Input.GetKeyDown(KeyCode.Space) && game.Rules != null &&
                (game.Rules.Stage == EscapeStage.Ready || game.Rules.Stage == EscapeStage.Failed ||
                 (game.Campaign != null && game.Campaign.Rules.Terminal))) StartOrRetry();
#endif
            if (noticeLabel != null) noticeLabel.text = Time.realtimeSinceStartupAsDouble < noticeUntil ? notice : "";
            crosshair?.EnableInClassList("hidden", !CanLook());
            if (lan?.Voice != null)
            {
                if (voiceLabel != null) voiceLabel.text = lan.Voice.Status;
                // A can prepare a headset and mute preference before the escape unlocks its microphone.
                microphoneField?.SetEnabled(true);
                microphoneMute?.SetEnabled(lan.IsBusy);
                if (microphoneMute != null) microphoneMute.text = lan.Voice.Muted ? "마이크 켜기" : "음소거";
            }
        }

        private void RefreshMicrophones()
        {
            if (microphoneField == null) return;
            var choices = new System.Collections.Generic.List<string> { MultiEscapeVoiceChat.DefaultDevice };
            choices.AddRange(Microphone.devices);
            string selected = lan?.Voice != null ? lan.Voice.SelectedDevice : MultiEscapeVoiceChat.DefaultDevice;
            if (!choices.Contains(selected)) choices.Add(selected);
            microphoneField.choices = choices;
            microphoneField.SetValueWithoutNotify(selected);
        }

        private void MicrophoneChanged(ChangeEvent<string> change) => lan?.Voice?.SelectMicrophone(change.newValue);
        private void MuteMicrophone() => lan?.Voice?.ToggleMute();
        private void InputGainChanged(ChangeEvent<float> change) => lan?.Voice?.SetInputGain(change.newValue);
        private void OutputVolumeChanged(ChangeEvent<float> change) => lan?.Voice?.SetOutputVolume(change.newValue);

        private bool CanLook() => game != null && game.Rules != null &&
            (game.Campaign == null || !game.Campaign.Rules.Terminal) &&
            (lan == null || lan.Connected) &&
            (game.Rules.IsRunning || game.Rules.Stage == EscapeStage.Escaped);

        public void SetMouseCaptured(bool captured)
        {
            UnityEngine.Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !captured;
            if (playerA != null) playerA.SuppressMouseForTwoFrames();
            if (playerB != null) playerB.SuppressMouseForTwoFrames();
            crosshair?.EnableInClassList("hidden", !CanLook());
        }

        internal void Retry()
        {
            if (!Application.isPlaying || (game.Campaign != null && game.Campaign.PlayingScare)) return;
            game.RetryInRoom();
        }

        private void StartOrRetry()
        {
            if (game.Rules.Stage == EscapeStage.Ready) StartRound();
            else Retry();
        }

        public void StartRound()
        {
            if (!Application.isPlaying || (game.Campaign != null && game.Campaign.PlayingScare) || (lan != null && !lan.CanStartRound)) return;
            noticeUntil = 0;
            SelectRole(EscapeRole.HostA);
            playerA.ResetView(); playerB.ResetView();
            game.StartRound();
            if (game.Rules != null && game.Rules.IsRunning) SetMouseCaptured(true);
        }
        private void Join() => lan.Join(addressField.value);
        private void NetworkChanged() { SelectRole(lan.LocalRole); Refresh(); }
        private void RoundStarted()
        {
            noticeUntil = 0;
            playerA.ResetView(); playerB.ResetView();
            SetMouseCaptured(game.Rules.IsRunning);
        }
        public void SwitchRole()
        {
            if (lan == null) SelectRole(ActiveRole == EscapeRole.HostA ? EscapeRole.ParticipantB : EscapeRole.HostA);
        }
        public void SelectRole(EscapeRole role)
        {
            if (lan != null) role = lan.LocalRole;
            ActiveRole = role;
            SetActivePlayer(playerA, role == EscapeRole.HostA);
            SetActivePlayer(playerB, role == EscapeRole.ParticipantB);
            playerA.SuppressMouseForTwoFrames(); playerB.SuppressMouseForTwoFrames();
            Refresh();
        }
        private static void SetActivePlayer(MultiEscapePlayer player, bool active)
        {
            player.LocalInput = active;
            player.ViewCamera.enabled = active;
            var listener = player.ViewCamera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = active;
        }

        private bool PointerBlocked()
        {
            if (root?.panel == null) return false;
            Vector2 position = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            var element = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, position));
            while (element != null)
            {
                if (element.ClassListContains("blocks-world")) return true;
                element = element.parent;
            }
            return false;
        }

        private void Wrong() { notice = "WRONG INPUT / TRY AGAIN"; noticeUntil = Time.realtimeSinceStartupAsDouble + 2; }
        private void Shock() { notice = "ELECTRIC SHOCK / BOTH PLAYERS -1 HP"; noticeUntil = Time.realtimeSinceStartupAsDouble + 1; }
        private static string Hearts(int count) => string.Join(" ", new[]
            { count > 0 ? "♥" : "♡", count > 1 ? "♥" : "♡", count > 2 ? "♥" : "♡" });

        private void Refresh()
        {
            if (root == null || game == null || game.Rules == null) return;
            var rules = game.Rules;
            bool observer = ActiveRole == EscapeRole.ParticipantB;
            roleLabel.text = rules.Stage == EscapeStage.Escaped
                ? (observer ? "B" : "A") + " / FREE / COLOR"
                : observer ? "B / 왼쪽 제어판" : "A / 오른쪽 종이 매뉴얼";
            timerLabel.text = Mathf.CeilToInt((float)rules.RemainingSeconds).ToString("00") + "s";
            timerLabel.EnableInClassList("hidden", rules.Stage == EscapeStage.Escaped);
            heartsA.text = "A  [ " + Hearts(rules.HeartsA) + " ]  " + rules.HeartsA + " HP";
            heartsB.text = "B  [ " + Hearts(rules.HeartsB) + " ]  " + rules.HeartsB + " HP";
            hintLabel.text = "Mouse: look  |  Aim + left-click: operate  |  Esc: free cursor  |  Tab: role  |  R: restart";
            modal.EnableInClassList("hidden", rules.IsRunning || rules.Stage == EscapeStage.Escaped);
            switch (rules.Stage)
            {
                case EscapeStage.Ready:
                    if (MouseCaptured) SetMouseCaptured(false);
                    statusLabel.text = "WAITING / TWO LOCKS";
                    modalTitle.text = "RELEASE THE RESTRAINTS";
                    modalBody.text = "A reads the printed manual. B describes and operates the controls.\n\nMove the mouse to look. Aim at a control and left-click. Esc releases the cursor; click the room to resume. Tab switches roles.";
                    startButton.text = "게임 시작    Space";
                    break;
                case EscapeStage.ColorLock:
                    statusLabel.text = rules.ColorLockoutSeconds > 0 ? $"PANEL LOCKED / {rules.ColorLockoutSeconds:0.0}s"
                        : observer ? $"색깔 버튼 {rules.ColorCount}개 · 개수를 알려 주고 순서대로 누르세요" : "종이 매뉴얼로 색깔 순서를 알려 주세요";
                    break;
                case EscapeStage.SymbolLock:
                    statusLabel.text = observer ? $"모양 다이얼 {rules.DialCount}개 · 맞춘 뒤 레버를 당기세요" : "종이 매뉴얼로 다이얼 순서를 알려 주세요";
                    break;
                case EscapeStage.Escaped:
                    statusLabel.text = "구속 해제 / 양방향 음성";
                    hintLabel.text = "WASD: walk through the exit  |  Mouse: look  |  Esc: free cursor  |  Tab: role  |  R: restart";
                    break;
                case EscapeStage.Failed:
                    if (MouseCaptured) SetMouseCaptured(false);
                    statusLabel.text = "TEAM FAILED / CONTROLS DISABLED";
                    modalTitle.text = "TIME RAN OUT";
                    modalBody.text = "The team did not release both locks in time.\nUse the printed manual.";
                    startButton.text = game.TeamDeaths >= 2 ? "시작 화면으로 돌아가는 중" : "다시하기    Space";
                    break;
            }
            if (lan != null)
            {
                switchButton.AddToClassList("hidden");
                connectionLabel.text = lan.Connected && rules.Stage == EscapeStage.Ready
                    ? (lan.IsHost ? "두 명 모두 연결됨  ·  준비되면 게임을 시작하세요." : "두 명 모두 연결됨  ·  호스트의 시작을 기다리는 중")
                    : lan.Status;
                connectionControls.EnableInClassList("hidden", rules.Stage != EscapeStage.Ready || lan.Connected);
                connectionLabel.EnableInClassList("hidden", rules.Stage != EscapeStage.Ready);
                inviteButton?.EnableInClassList("hidden",!lan.CanCopyInvite);
                hostButton.SetEnabled(!lan.IsBusy); joinButton.SetEnabled(!lan.IsBusy); addressField.SetEnabled(!lan.IsBusy);
                leaveButton.EnableInClassList("hidden", !lan.IsBusy);
                lobbyLeaveButton.text = lan.Connected ? "방 나가기" : "취소";
                lobbyLeaveButton.EnableInClassList("hidden", !lan.IsBusy);
                startButton.SetEnabled(lan.CanStartRound && game.TeamDeaths < 2);
                restartButton.SetEnabled(lan.CanStartRound && game.TeamDeaths < 2);
                startButton.EnableInClassList("hidden", rules.Stage == EscapeStage.Ready && !lan.CanStartRound);
                timerLabel.EnableInClassList("hidden", rules.Stage == EscapeStage.Escaped || rules.Stage == EscapeStage.Ready);
                hintLabel.text = (rules.Stage == EscapeStage.Escaped ? "WASD: walk  |  " : "Aim + left-click: operate  |  ")
                    + "Mouse: look  |  Esc: free cursor" + (lan.IsHost ? "  |  R: restart" : "  |  Host controls restart");
                if (rules.Stage == EscapeStage.Ready)
                {
                    modalTitle.text = "TWO-PLAYER LAN";
                    modalBody.text = "A creates a room. B clicks it in the Wi-Fi list.\nB describes the panel and operates it. A reads the printed manual. Both players can talk.\nVoice starts when both players connect.";
                    statusLabel.text = lan.Connected ? "TWO PLAYERS CONNECTED / READY" : "WAITING FOR TWO PLAYERS";
                    if (MouseCaptured) SetMouseCaptured(false);
                }
                else if (rules.Stage == EscapeStage.Failed && !lan.IsHost)
                    modalBody.text = "Team failed. Waiting for the host to start a new round.";
            }
        }
    }
}
