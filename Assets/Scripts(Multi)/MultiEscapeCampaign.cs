using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace FacilityEscape
{
    [DefaultExecutionOrder(200)]
    public sealed class MultiEscapeCampaign : MonoBehaviour
    {
        public MultiEscapeGame game;
        public MultiEscapePlayer playerA, playerB;
        public Transform searchDoor, teamGate, killer, landingA, landingB;
        public Transform[] pursuitRoute;
        public MultiEscapeCampaignTarget[] targets;
        public Light[] alarmLights;
        public UIDocument hud;
        public MultiEscapeCampaignRules Rules { get; private set; } = new MultiEscapeCampaignRules();
        public CampaignState State => Rules.State;
        public MultiEscapePlayer LocalPlayer => playerA.LocalInput ? playerA : playerB;
        public string Message { get; private set; }
        private Label roomPanel;
        private Label journal, prompt, stamina;
        private VisualElement overlay;
        private Vector3 doorClosed, gateClosed;
        private int appliedLifted;
        private double lastTick, nextHold, messageUntil;
        private readonly System.Random random = new System.Random();
        private MultiEscapeAtmosphere atmosphere;
        private Transform rope;
        private Transform shutter;
        private VisualElement upperLid, lowerLid;
        private float blinkStart = -1;
        private void ChairGuide()
        {
            var rules = game.Rules;
            bool active = rules.Stage == EscapeStage.ColorLock || rules.Stage == EscapeStage.SymbolLock;
            if (!active) blinkStart = -1;
            else if (blinkStart < 0) blinkStart = Time.unscaledTime;
            float t = Time.unscaledTime - blinkStart;
            float closed = !active ? 0 : 1 - Mathf.SmoothStep(0,1,t/.85f)
                + Mathf.SmoothStep(0,1,(t-.85f)/.18f) - Mathf.SmoothStep(0,1,(t-1.03f)/.72f);
            upperLid.style.height = lowerLid.style.height = Length.Percent(51*closed);
            if (!active) return;
            journal.style.display = DisplayStyle.Flex;
            bool colors = rules.Stage == EscapeStage.ColorLock;
            if (LocalPlayer.Role == EscapeRole.Observer)
            {
                journal.text = "B   /   정비 매뉴얼\nA에게 코드를 물어보세요.\n" +
                    (colors ? "M  파랑  1번    R  노랑  2번\nK  빨강  3번    T  초록  4번\n버튼 번호를 알려 주세요." :
                    "1 원   2 삼각형   3 사각형\n4 별   5 마름모   6 십자\n왼쪽부터 기호를 알려 주세요.");
                return;
            }
            string sequence = "";
            int count = colors ? rules.ColorCount : MultiEscapeRules.DialCount;
            for(int i=0;i<count;i++)
                sequence += (colors ? "KMRT"[(int)rules.GetColorAnswer(i)].ToString() :
                    (1+(int)rules.GetSymbolAnswer(i)).ToString()) + "   ";
            journal.text = "A   /   제어판 코드\n" + sequence + "\nB에게 코드를 읽어 주세요.\n" +
                (colors ? "안내받은 번호 순서로 누르세요." : "기호를 맞추고 레버를 당기세요.");
        }
        private Vector3 killerScale;
        public static bool AtVent(Vector3 p) => p.x < -13.1f && p.x > -18.9f && Mathf.Abs(p.z - 24) < 1.55f;
        private static bool AtBend(Vector3 p) => p.x < -9.7f && p.x > -14.3f && p.z < 29 && p.z > 16;
        public static float ShutterDrop(double age) => Mathf.Clamp01((float)age / .58f) * Mathf.Clamp01((float)age / .58f);
        private int seenFeedback;
        private Transform killerTorso, killerMask;
        private float gateRouteDistance = float.PositiveInfinity;
        private Transform[] killerLegs;
        private Vector3 torsoRest, maskRest;

        private Vector3 shutterBase;
        private void ExtendBend()
        {
            var bend = shutter.parent;
            // Move the lower U-turn as a unit, including its colliders and pursuit nodes.
            bool Lower(Vector3 p) => p.x <= -9.8f && p.x >= -22.2f && p.z <= 32.01f && p.z >= 23;
            Material concrete = null, steel = null, paint = null;
            foreach(var r in bend.GetComponentsInChildren<MeshRenderer>())
            {
                if(r.transform.IsChildOf(shutter)) continue;
                var mat = r.sharedMaterial;
                if(mat && mat.name.StartsWith("AgedConcrete")) concrete = mat;
                if(mat && mat.name.StartsWith("BlackSteel")) steel = mat;
                if(mat && mat.name.StartsWith("WornSafetyPaint")) paint = mat;
                if(Lower(r.bounds.center)) r.transform.position += Vector3.back*6;
            }
            foreach(var c in bend.GetComponentsInChildren<BoxCollider>())
                if(c.transform != shutter && Lower(c.bounds.center)) c.transform.position += Vector3.back*6;
            foreach(var node in pursuitRoute)
                if(Lower(node.position)) node.position += Vector3.back*6;
            foreach(Transform lamp in bend.parent)
                if(lamp.name=="PracticalLight" && Lower(lamp.position)) lamp.position += Vector3.back*6;
            void Block(float x,float y,float z,float w,float h,float d,Material mat,bool solid=true)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.name="Switchback extension";
                o.transform.SetParent(bend,false);
                o.transform.position=new Vector3(x,y,z);
                o.transform.localScale=new Vector3(w,h,d);
                o.GetComponent<BoxCollider>().enabled=solid;
                if(mat) o.GetComponent<Renderer>().sharedMaterial=mat;
            }
            foreach(float x in new[]{-12f,-20f})
            {
                Block(x,-.12f,29,4,.24f,6,concrete);
                Block(x,3.7f,29,4,.2f,6,steel);
                foreach(int side in new[]{-1,1})
                {
                    Block(x+2*side,1.8f,29,.2f,3.6f,6,concrete);
                    Block(x+1.88f*side,.45f,29,.04f,.08f,6,paint,false);
                    for(int z=27;z<=31;z+=2) Block(x+1.88f*side,1.8f,z,.13f,3.6f,.16f,steel,false);
                }
            }
            // Face the incoming runners, leaving the side vent clear.
            shutter.rotation=Quaternion.Euler(0,90,0);
            shutterBase = new Vector3(-12,0,21.8f)-shutter.rotation*new Vector3(-15,0,26);
            shutter.position=shutterBase+Vector3.up*3.68f;
            foreach(float x in new[]{-13.86f,-10.14f})
                Block(x,1.8f,21.8f,.24f,3.6f,.35f,steel);
            Block(-12,3.46f,21.8f,4,.28f,.55f,steel);
            Physics.SyncTransforms();
        }

        private void Awake()
        {
            game.Campaign = this;
            shutter = transform.Find("03_Pursuit/Switchback/DropShutter");
            if(shutter) ExtendBend();
            foreach(var part in FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if(part.name == "ControlPanel" || part.name.StartsWith("Button_") ||
                    part.name.StartsWith("Dial_") || part.name=="ColorButtons_KeepLogicRoots")
                    foreach(var child in part.GetComponentsInChildren<Renderer>(true))
                        if(child.gameObject.layer != 30) child.gameObject.layer = 29;
            killerScale = killer.localScale;
            doorClosed = searchDoor.localPosition; gateClosed = teamGate.localPosition;
            atmosphere = gameObject.AddComponent<MultiEscapeAtmosphere>();
            atmosphere.campaign = this;
            rope = transform.Find("03_Pursuit/RescueRope");
            killerTorso = killer.Find("Torso"); killerMask = killer.Find("Mask");
            if (killerTorso != null) torsoRest = killerTorso.localPosition;
            if (killerMask != null) maskRest = killerMask.localPosition;
            var legs = new System.Collections.Generic.List<Transform>();
            foreach (Transform part in killer) if (part.name == "Boot") legs.Add(part);
            killerLegs = legs.ToArray();
            float travelled = 0;
            for (int i = 1; i < pursuitRoute.Length; i++)
            {
                Vector3 a = pursuitRoute[i - 1].position, b = pursuitRoute[i].position;
                float length = Vector3.Distance(a, b);
                float stopZ = teamGate.position.z - .9f;
                if (a.z <= stopZ && b.z > stopZ)
                { gateRouteDistance = travelled + length * (stopZ - a.z) / (b.z - a.z); break; }
                travelled += length;
            }
        }
        private void OnEnable()
        {
            game.onRoundStarted.AddListener(ResetCampaign);
            game.onEscaped.AddListener(BeginSearch);
        }
        private void OnDisable()
        {
            game.onRoundStarted.RemoveListener(ResetCampaign);
            game.onEscaped.RemoveListener(BeginSearch);
            if (game.Campaign == this) game.Campaign = null;
        }
        private void Start()
        {
            var root = hud.rootVisualElement;
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 20);
            root.style.unityFontDefinition = FontDefinition.FromFont(font);
            roomPanel = new Label();
            roomPanel.style.position = Position.Absolute;
            roomPanel.style.left = roomPanel.style.right = roomPanel.style.top = roomPanel.style.bottom = 0;
            roomPanel.style.unityTextAlign = TextAnchor.MiddleCenter;
            roomPanel.style.color = new Color(.95f,.88f,.73f);
            roomPanel.style.display = DisplayStyle.None;
            root.Add(roomPanel);
            journal = new Label { name = "campaignJournal", pickingMode = PickingMode.Ignore };
            journal.AddToClassList("campaign-journal"); root.Add(journal);
            prompt = new Label { name = "campaignPrompt", pickingMode = PickingMode.Ignore };
            prompt.AddToClassList("campaign-prompt"); root.Add(prompt);
            stamina = new Label { pickingMode = PickingMode.Ignore };
            stamina.AddToClassList("campaign-stamina"); root.Add(stamina);
            overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            overlay.AddToClassList("campaign-overlay"); root.Add(overlay);
            upperLid = new VisualElement(); lowerLid = new VisualElement();
            foreach(var lid in new[]{upperLid,lowerLid})
            {
                lid.pickingMode = PickingMode.Ignore;
                lid.style.position = Position.Absolute;
                lid.style.left = lid.style.right = 0;
                lid.style.backgroundColor = Color.black;
                root.Add(lid);
            }
            upperLid.style.top = lowerLid.style.bottom = 0;
            ResetCampaign();
        }
        private void ResetCampaign()
        {
            Rules = new MultiEscapeCampaignRules();
            appliedLifted = 0; nextHold = messageUntil = 0; Message = "";
            seenFeedback = 0;
            lastTick = Time.realtimeSinceStartupAsDouble;
            searchDoor.localPosition = doorClosed; teamGate.localPosition = gateClosed;
        }
        private void BeginSearch()
        {
            if (!game.HasAuthority) return;
            Rules.Begin(game.Rules.HeartsA, game.Rules.HeartsB, random);
            lastTick = Time.realtimeSinceStartupAsDouble;
            Tell("구속이 풀렸습니다. 열린 문 너머의 증거실로 이동하세요.");
        }
        public void ApplyRemote(CampaignState state)
        {
            Rules.Restore(state);
            if (State.feedbackSequence > seenFeedback)
            {
                if (State.feedbackRole == (int)LocalPlayer.Role) Tell(State.feedback);
                seenFeedback = State.feedbackSequence;
            }
            ApplyLifts();
        }
        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double dt = Math.Max(0, now - lastTick); lastTick = now;
            #if ENABLE_LEGACY_INPUT_MANAGER
            if (State.chapter == EscapeChapter.SafeRoom)
            {
                int key = -1;
                if (Input.GetKeyDown(KeyCode.E)) key = State.unlocked ? 21 : 20;
                if (Input.GetKeyDown(KeyCode.Backspace)) key = 22;
                for (int i = 0; i < 10; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i)) ||
                        Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+i))) key = 30+i;
                if (key >= 0)
                {
                    if (game.HasAuthority) Act(LocalPlayer.Role, key);
                    else game.Lan.SendCampaignAction(key);
                }
            }
#endif
            if (!game.HasAuthority || State.chapter == EscapeChapter.Chair || Rules.Terminal) return;
            Rules.Advance(dt, gateRouteDistance);
            if (State.chapter == EscapeChapter.Chase)
            {
                if (State.shutterAt < 0 && (AtBend(playerA.transform.position) || AtBend(playerB.transform.position)))
                    State.shutterAt = State.chaseElapsed;
                Vector3 position = RoutePosition(State.killerDistance);
                CheckCaught(playerA, position); CheckCaught(playerB, position);
            }
            ApplyLifts();
        }
        private void CheckCaught(MultiEscapePlayer player, Vector3 position)
        {
            if ((State.exited & (1 << (int)player.Role)) != 0 || State.chaseElapsed <= MultiEscapeCampaignRules.PursuitHeadStart) return;
            Vector3 target = player.transform.position + Vector3.up;
            Vector3 source = position + Vector3.up;
            if (Vector3.Distance(source, target) < 1.2f &&
                (!Physics.Linecast(source, target, out var hit, ~0, QueryTriggerInteraction.Ignore) ||
                 hit.collider.GetComponentInParent<MultiEscapePlayer>() == player))
                Rules.Fail((player.Role == EscapeRole.Blindfolded ? "A" : "B") + "가 살인마에게 붙잡혔습니다. 동료와 보조를 맞춰 다시 도전하세요.");
        }
        public Vector3 RoutePosition(float distance)
        {
            if (pursuitRoute == null || pursuitRoute.Length == 0) return Vector3.zero;
            for (int i = 1; i < pursuitRoute.Length; i++)
            {
                float length = Vector3.Distance(pursuitRoute[i - 1].position, pursuitRoute[i].position);
                if (distance <= length) return Vector3.Lerp(pursuitRoute[i - 1].position, pursuitRoute[i].position, length > 0 ? distance / length : 0);
                distance -= length;
            }
            return pursuitRoute[pursuitRoute.Length - 1].position;
        }
        private void ApplyLifts()
        {
            foreach (var player in new[] { playerA, playerB })
            {
                int bit = 1 << (int)player.Role;
                if ((State.lifted & bit) == 0 || (appliedLifted & bit) != 0) continue;
                player.GetComponent<MultiEscapeWalk>().BeginClimb(player.Role == EscapeRole.Blindfolded ? landingA.position : landingB.position);
            }
            appliedLifted = State.lifted;
        }
        public void CheckInteraction(MultiEscapePlayer player, bool held, bool pressed)
        {
            if (Rules.Terminal || !game.CanExplore || !player.LocalInput) return;
            if (!Physics.Raycast(player.InteractionRay, out var hit, 3.4f, ~0, QueryTriggerInteraction.Ignore)) return;
            var target = hit.collider.GetComponentInParent<MultiEscapeCampaignTarget>();
            if (target == null || !((target.hold && held && Time.unscaledTimeAsDouble >= nextHold) || pressed)) return;
            nextHold = Time.unscaledTimeAsDouble + .12;
            if (game.HasAuthority) Act(player.Role, target.action);
            else game.Lan.SendCampaignAction(target.action);
        }
        public bool Act(EscapeRole role, int action)
        {
            if (game.HasAuthority && State.chapter == EscapeChapter.SafeRoom) return Rules.Act(role, action);
            if (!game.HasAuthority || !game.CanExplore || action < 0 || action >= targets.Length ||
                (role != EscapeRole.Blindfolded && role != EscapeRole.Observer)) return false;
            var player = role == EscapeRole.Blindfolded ? playerA : playerB;
            if (player.GetComponent<MultiEscapeWalk>().IsClimbing) return false;
            var target = targets[action];
            if (target == null || Vector3.Distance(player.ViewCamera.transform.position, target.transform.position) > 4.2f) return false;
            if (action == 10 && Vector3.ProjectOnPlane(player.transform.position - target.transform.position, Vector3.up).magnitude > 1.7f)
            { Reply(role, "담장 가까이 다가온 뒤 E를 누르세요."); return false; }
            Vector3 origin = player.ViewCamera.transform.position;
            if (Physics.Linecast(origin, target.transform.position, out var obstruction, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<MultiEscapeCampaignTarget>() != target) return false;
            if (action == 6 && (Vector3.Distance(playerA.transform.position, target.transform.position) > 5 ||
                Vector3.Distance(playerB.transform.position, target.transform.position) > 5))
            { Reply(role, "두 사람이 문 앞에 모여야 합니다."); return false; }
            bool accepted = Rules.Act(role, action);
            if (action == 6 && !accepted) Reply(role, "증거 3개를 확인하고, 심장 → 눈 → 손 순서로 암호를 맞추세요. 동료도 문 앞으로 와야 합니다.");
            if ((action == 7 || action == 8) && !accepted && State.powerRelays != 3)
                Reply(role, "전원이 끊겼습니다. A는 첫 구역 왼쪽, B는 개구멍 통과 후 왼쪽 배전반을 복구하세요.");
            if ((action == 13 || action == 14) && !accepted) Reply(role, "자기 역할의 배전반만 복구할 수 있습니다. 이미 켠 전원은 유지됩니다.");
            if ((action == 13 || action == 14) && accepted) Reply(role, "전원을 복구했습니다. 동료의 전원도 확인한 뒤 철문으로 가세요.");
            if ((action == 15 || action == 16) && accepted) Reply(role, "소음 장치 작동! 5초 동안 추격이 느려집니다.");
            if ((action == 15 || action == 16) && !accepted) Reply(role, "이미 사용했거나 다른 소음 장치가 작동 중입니다.");
            if (action == 10 && !accepted) Reply(role, "한 사람은 발판에서 E를 계속 누르고, 다른 사람은 담장의 E를 누르세요.");
            if (accepted && action < 3) Reply(role, "증거를 기록했습니다. 왼쪽 수첩을 확인하세요.");
            ApplyLifts();
            return accepted;
        }
        public void Tell(string message) { Message = message; messageUntil = Time.realtimeSinceStartupAsDouble + 4; }
        private void Reply(EscapeRole role, string message)
        {
            if (LocalPlayer.Role == role) Tell(message);
            else { State.feedbackRole = (int)role; State.feedback = message; State.feedbackSequence++; }
        }
        private void LateUpdate()
        {
            if (shutter != null)
            {
                float drop = State.shutterAt < 0 ? 0 : ShutterDrop(State.chaseElapsed - State.shutterAt);
                shutter.position = shutterBase + Vector3.up * (3.68f * (1 - drop));
            }
            bool afterSearch = State.chapter == EscapeChapter.Chase || State.chapter == EscapeChapter.Won || State.chapter == EscapeChapter.Failed && State.chaseElapsed > 0;
            searchDoor.localPosition = Vector3.MoveTowards(searchDoor.localPosition, doorClosed + (afterSearch ? Vector3.up * 3.8f : Vector3.zero), Time.unscaledDeltaTime * 3);
            teamGate.localPosition = Vector3.MoveTowards(teamGate.localPosition, gateClosed + (State.gateOpen ? Vector3.up * 3.8f : Vector3.zero), Time.unscaledDeltaTime * 4);
            if (!State.gateOpen && State.gateBreach > 0)
                teamGate.localPosition = gateClosed + Vector3.right * Mathf.Sin((float)State.chaseElapsed * 45) * .035f;
            killer.gameObject.SetActive(State.chapter == EscapeChapter.Chase);
            if (rope != null) rope.gameObject.SetActive(State.ropeDown);
            if (killer.gameObject.activeSelf)
            {
                killer.position = RoutePosition(State.killerDistance);
                killer.localScale = Vector3.Scale(killerScale, new Vector3(1, AtVent(killer.position) ? .48f : 1, 1));
                Vector3 direction = RoutePosition(State.killerDistance + .2f) - killer.position;
                if (direction.sqrMagnitude > .001f) killer.rotation = Quaternion.LookRotation(direction);
                float gait = Mathf.Sin(State.killerDistance * 5.5f);
                if (killerTorso != null) killerTorso.localPosition = torsoRest + Vector3.up * Mathf.Abs(gait) * .045f;
                if (killerMask != null) killerMask.localPosition = maskRest + Vector3.up * Mathf.Abs(gait) * .035f;
                for (int i = 0; i < killerLegs.Length; i++)
                    killerLegs[i].localRotation = Quaternion.Euler(gait * 18 * (i % 2 == 0 ? 1 : -1), 0, 0);
            }
            foreach (var light in alarmLights)
                light.intensity = afterSearch ? 1.5f + Mathf.Sin(Time.unscaledTime * 5) * 1.1f :
                    State.chapter == EscapeChapter.Search && Rules.Remaining < 60 ? .25f + Mathf.PerlinNoise(Time.unscaledTime * 17, light.transform.position.z) * .7f : .7f;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i].display == null) continue;
                if (i < 3) targets[i].display.text = new[] { "HEART", "EYE", "HAND" }[i] + "\n" + State.code[i];
                else if (i < 6) targets[i].display.text = State.entry[i - 3].ToString();
                else if (i == 13 || i == 14) targets[i].display.text = (i == 13 ? "A / " : "B / ") + ((State.powerRelays & (1 << (i - 13))) != 0 ? "POWER ON" : "RESTORE POWER / E");
                else if (i == 15 || i == 16) targets[i].display.text = (State.distractions & (1 << (i - 15))) != 0 ? "USED" : "NOISE LURE / E";
            }
            UpdateHud();
        }
        private void UpdateHud()
        {
            if (journal == null) return;
            var root = hud.rootVisualElement;
            bool chair = State.chapter == EscapeChapter.Chair;
            bool room = State.chapter == EscapeChapter.SafeRoom;
            roomPanel.style.display = room ? DisplayStyle.Flex : DisplayStyle.None;
            if (room)
            {
                roomPanel.BringToFront();
                int roomSeconds = (int)Math.Ceiling(Rules.Remaining);
                bool cutting = State.roomTime >= 120;
                int cuts = Mathf.Clamp((int)(State.roomTime - 120) / 3, 0, 20);
                roomPanel.style.fontSize = Mathf.Clamp(root.resolvedStyle.width / 47f, 14, 32);
                roomPanel.style.backgroundColor = cutting ? new Color(.22f+.04f*Mathf.Sin(Time.time*19),.035f,.025f) : new Color(.045f,.066f,.072f);
                bool a = LocalPlayer.Role == EscapeRole.Blindfolded;
                int bit = a ? 1 : 2;
                string task;
                if ((State.notes & bit) == 0)
                    task = "책상 위 철제 상자   [ E ] 열기";
                else if (State.unlocked)
                    task = a ? "출구 잠금 해제   /   B에게 문을 열어 달라고 하세요." : "출구 잠금 해제   /   [ E ] 문 열기";
                else if (State.cards != 3)
                {
                    task = (a ? "B 부스 자물쇠   7294" : "A 부스 자물쇠   1316") +
                        "   →   상대에게 읽어 주세요.\n상대가 알려 준 번호로 내 부스의 실물 상자를 여세요.\n\n";
                    task += (State.cards & bit) != 0 ? "내 카드 확인 완료   /   상대 카드 대기 중" :
                        "내 카드 확인 번호   " + (a ? State.cardA : State.cardB).PadRight(2,'_') +
                        "   /   숫자 키 입력 · Backspace 초기화";
                }
                else
                    task = (a ? "숫자표   /   B가 읽는 좌표의 숫자를 순서대로 입력하세요.\n숫자 키 입력 · Backspace 초기화" :
                        "미로   /   탈출 경로의 원 네 개를 찾아\nA에게 열 문자와 행 번호를 순서대로 읽어 주세요.") +
                        "\n\n출구   " + State.digits.PadRight(4,'_');
                roomPanel.text = $"<b>격리실   /   {(a ? "A" : "B")} 부스   /   {roomSeconds/60:00}:{roomSeconds%60:00}</b>\n\n" +
                    (cutting ? "살인마가 전기톱으로 진입문을 자르고 있다\n[" + new string('#',cuts) + new string('-',20-cuts) + "]" : "진입문 잠금 완료") +
                    "\n\n" + task + "\n\n팀 오입력   " + State.mistakes;
                return;
            }
            // Keep microphone settings available with Esc, but give the room back to the player during movement.
            root.Q("voicePanel").style.display = Rules.Terminal || UnityEngine.Cursor.lockState == CursorLockMode.Locked ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q("crosshair").EnableInClassList("hidden", Rules.Terminal);
            journal.style.display = chair || Rules.Terminal ? DisplayStyle.None : DisplayStyle.Flex;
            stamina.style.display = chair || Rules.Terminal ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q("connectionControls").EnableInClassList("hidden", !chair || game.Rules.Stage != EscapeStage.Ready);
            root.Q("connectionLabel").EnableInClassList("hidden", !chair || game.Rules.Stage != EscapeStage.Ready);
            prompt.text = "";
            overlay.style.backgroundColor = State.swarmHit && State.elapsed < 140.2 && State.chapter == EscapeChapter.Search
                ? new Color(.5f, .025f, .015f, (float)(140.2 - State.elapsed) * .3f) : Color.clear;
            if (chair)
            {
                ChairGuide();
                var chairTimer = root.Q<Label>("timerLabel");
                chairTimer.style.translate = new Translate(0, 0); chairTimer.style.color = Color.white;
                if (game.Rules.Stage == EscapeStage.Ready)
                {
                    root.Q<Label>("modalTitle").text = "연쇄살인마의 집";
                    root.Q<Label>("modalBody").text = "01 전기의자: 왼쪽 A는 흑백 화면의 코드를 읽고, 오른쪽 B는 매뉴얼로 조작법을 알려 주세요. 서로 대화할 수 있습니다. 오답은 둘 다 -1 HP, 세 번 틀리면 감전사합니다.\n02 증거실: 3분 안에 증거 3개로 암호를 푸세요.\n03 추격전: 셔터 옆 낮은 통로로 이동하면 자동으로 숙입니다. A·B 전원을 복구하고 함께 철문을 여세요. 소음 장치로 추격을 늦추고 담장을 함께 넘으세요.\n04 격리실: 서로 자물쇠 번호를 전달하고 실물 카드로 출구 암호를 푸세요.\n\nE / 클릭: 상호작용 · 마우스: 시점\nWASD: 이동 · Shift: 달리기 · Esc: 커서 해제\n방 만들기 / 6자리 방 코드로 참가";
                    root.Q<Label>("statusLabel").text = "게임 시작 전 역할과 조작법을 확인하세요";
                }
                else if (game.Rules.Stage == EscapeStage.Failed)
                {
                    root.Q<Label>("modalTitle").text = "전기의자에서 사망했습니다";
                    root.Q<Label>("modalBody").text = "오답 세 번 또는 제한 시간 초과입니다. B가 단서를 전달하고 A가 입력하세요.";
                }
                root.Q<Label>("hintLabel").text = "E / 왼쪽 클릭: 조작  |  마우스: 시점  |  Esc: 커서  |  R: 재시작";
                return;
            }
            var walk = LocalPlayer.GetComponent<MultiEscapeWalk>();
            stamina.text = walk.IsClimbing ? "담장을 넘는 중…" : walk.Exhausted ? "숨 고르는 중…  " + Mathf.RoundToInt(walk.Stamina * 100) + "%"
                : "달리기 " + Mathf.RoundToInt(walk.Stamina * 100) + "%  ·  Shift";
            journal.text = "증거 수첩\n" + Evidence(0, "심장") + "\n" + Evidence(1, "눈") + "\n" + Evidence(2, "손") +
                "\n문 옆 메모: 심장 → 눈 → 손";
            if (State.chapter == EscapeChapter.Chase)
                journal.text = "협동 탈출\n" +
                    ((State.powerRelays & 1) != 0 ? "✓ A 전원" : "□ A 전원: 첫 구역 왼쪽") + "\n" +
                    ((State.powerRelays & 2) != 0 ? "✓ B 전원" : "□ B 전원: 개구멍 통과 후 왼쪽") + "\n" +
                    (State.gateOpen ? State.gateForced ? "철문 파괴됨 · 즉시 이동!" : "✓ 철문 개방" : "A / B 스위치 E 함께 2초") +
                    "\n" + (State.lifted == 3 ? "✓ 두 사람 모두 담장 통과" : State.ropeDown ? "밧줄이 내려왔습니다. 남은 사람은 담장에서 E" : State.lifted != 0 ? "올라간 사람: E로 밧줄 내리기" : "발판 E 유지 → 동료가 담장 E") +
                    "\n둘 다 마지막 출구에서 E";
            var timer = root.Q<Label>("timerLabel");
            timer.RemoveFromClassList("hidden");
            int seconds = Mathf.CeilToInt((float)Rules.Remaining);
            timer.text = Rules.Terminal ? "—" : $"{seconds / 60:00}:{seconds % 60:00}";
            float fear = State.chapter == EscapeChapter.Search ? Mathf.Clamp01((60 - seconds) / 60f) : 0;
            timer.style.translate = new Translate(Mathf.Sin(Time.unscaledTime * 43) * fear * 6, Mathf.Cos(Time.unscaledTime * 31) * fear * 4);
            timer.style.color = fear > 0 ? new Color(1, .4f, .28f) : Color.white;
            root.Q<Label>("heartsA").text = "A  " + new string('♥', State.heartsA) + "  " + State.heartsA + " HP";
            root.Q<Label>("heartsB").text = "B  " + new string('♥', State.heartsB) + "  " + State.heartsB + " HP";
            root.Q<Label>("roleLabel").text = (LocalPlayer.Role == EscapeRole.Blindfolded ? "A" : "B") + " / " +
                (State.chapter == EscapeChapter.Search ? "02  증거실" : "03  추격전");
            root.Q<Label>("hintLabel").text = "WASD 이동  ·  Shift 달리기  ·  E 상호작용 / 스위치 유지  ·  Esc 커서";
            root.Q<Label>("statusLabel").text = State.chapter == EscapeChapter.Search
                ? Rules.Swarming ? "벌레 떼가 덮쳐옵니다!" : Rules.Silent ? "…숨소리가 멈췄다." : State.swarmHit ? "탁자에 부딪혀 둘 다 -1 HP. 서둘러 문을 여세요!" : "단서를 찾아 암호를 입력하고, 동료와 문 앞에 모이세요."
                : "살인마가 쫓아옵니다. 노란 유도선을 따라 함께 탈출하세요!";
            if (State.chapter == EscapeChapter.Chase)
                root.Q<Label>("statusLabel").text = Rules.Distracted ? "소음에 주의가 분산됐습니다. 지금 이동하세요!" :
                    State.gateBreach > 0 && !State.gateOpen ? $"철문이 부서집니다! {Math.Ceiling(MultiEscapeCampaignRules.GateBreachDuration - State.gateBreach):0}초 남음" :
                    Rules.WindingUp ? "전기톱 소리가 커집니다… 곧 돌진합니다!" :
                    Rules.Rushing ? "살인마 돌진! 모퉁이를 돌고 동료와 함께 이동하세요!" :
                    State.chaseElapsed < MultiEscapeCampaignRules.PursuitHeadStart ? "추격이 시작되기 전 전원을 찾아 이동하세요!" :
                    "소음 장치는 각 1회 사용 가능 · 갈림길에서 동료의 위치를 확인하세요.";
            if (State.chapter == EscapeChapter.Chase && !State.gateOpen && State.gateProgress > 0)
                root.Q<Label>("statusLabel").text = $"철문 개방 중… {Mathf.Clamp01((float)State.gateProgress / 2) * 100:0}% · 두 사람 모두 E 유지";
            if (Time.realtimeSinceStartupAsDouble < messageUntil) prompt.text = Message;
            else if (!Rules.Terminal && Physics.Raycast(LocalPlayer.InteractionRay, out var hit, 3.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<MultiEscapeCampaignTarget>();
                if (target != null) prompt.text = "[E" + (target.hold ? " 유지" : "") + "] " + target.prompt;
            }
            root.Q("modal").EnableInClassList("hidden", !Rules.Terminal);
            if (Rules.Terminal)
            {
                prompt.text = "";
                UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true;
                root.Q<Label>("statusLabel").text = State.chapter == EscapeChapter.Won ? "탈출 성공 · 동료와 함께 살아남았습니다." : "팀 탈출 실패 · 다시 도전할 수 있습니다.";
                root.Q<Label>("hintLabel").text = "호스트가 재시작하거나 방을 나갈 수 있습니다.";
                root.Q<Label>("modalTitle").text = State.chapter == EscapeChapter.Won ? "두 사람 모두 탈출했습니다" : "탈출 실패";
                root.Q<Label>("modalBody").text = State.chapter == EscapeChapter.Won ? "서로의 목소리를 따라 지하실을 벗어났습니다.\n전기의자 → 증거실 → 협동 추격전 → 격리실 완료" : State.failure;
                root.Q<Button>("startButton").text = "처음부터 다시 도전";
                root.Q<Button>("startButton").RemoveFromClassList("hidden");
                root.Q<Button>("startButton").SetEnabled(game.Lan == null || game.Lan.CanStartRound);
            }
        }
        private string Evidence(int index, string title) => title + ": " + ((State.evidence & 1 << index) != 0 ? State.code[index].ToString() : "미발견");
    }
}
