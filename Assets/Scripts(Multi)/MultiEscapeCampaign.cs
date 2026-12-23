using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace FacilityEscape
{
    [DefaultExecutionOrder(200)]
    public sealed partial class MultiEscapeCampaign : MonoBehaviour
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
        private Label roomPanel, roomTitle, roomHint, roomEntry, clearHint;
        private readonly Label[] cells = new Label[16];
        private static readonly Color[] keyColors = {new Color(.12f,.35f,.82f),new Color(1,.78f,.16f),
            new Color(.78f,.16f,.15f),new Color(.05f,.46f,.29f),Color.white};
        private Label RoomLabel(float top,float height)
        {
            var label = new Label();
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = 0;
            label.style.top = Length.Percent(top);
            label.style.height = Length.Percent(height);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.color = new Color(.96f,.89f,.75f);
            roomPanel.Add(label);
            return label;
        }
        private void ShowPuzzle(bool a, float width, float height)
        {
            int bit = a ? 1 : 2;
            bool open = (State.openedCases & bit) != 0;
            bool colors = !a && !open;
            string entry = a ? State.inputA : State.inputB;
            int errors = a ? State.mistakesA : State.mistakesB;
            float font = Mathf.Min(width/28f,height/36f);
            roomPanel.style.fontSize = font;
            roomTitle.style.fontSize = width/34f;
            clearHint.style.display = !folded && State.FinalBoard && game.HasAuthority
                ? DisplayStyle.Flex : DisplayStyle.None;
            if (folded) return;
            roomHint.text = !open ? (a ? "숫자 다이얼 상자   /   4자리" : "색깔 버튼 상자   /   5개") +
                "\n종이 매뉴얼에서 맞는 줄을 찾으세요." :
                a ? "상자 속 쪽지   /   숫자 빙고판\nB가 알려 주는 시작 칸부터 네 숫자를 읽으세요." :
                    "상자 속 쪽지   /   방향 지시도\nA에게 시작 칸과 읽는 방향을 알려 주세요.";
            float unit = Mathf.Min(width*.18f,height*.116f);
            for(int i=0;i<cells.Length;i++)
            {
                var cell=cells[i];
                int x=i%4,y=i/4;
                bool show = open || i < (colors ? 5 : 4);
                cell.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
                if(!show) continue;
                float size=open?unit:width/(colors?5.6f:5f);
                cell.style.left=width*.5f+(open?x-2:i-(colors?2.5f:2))*size;
                cell.style.top=open?height*.50f+(y-2)*unit:height*.47f-size*.5f;
                cell.style.width=cell.style.height=size-3;
                cell.style.fontSize=colors?font:size*.45f;
                cell.style.backgroundColor=colors?keyColors[i]:new Color(.82f,.87f,.85f);
                cell.style.color=colors && i!=1 && i!=4?Color.white:new Color(.065f,.1f,.13f);
                if (!open)
                    cell.text=colors?(i+1)+"\n"+MultiEscapeCampaignRules.ButtonLabels[i]:
                        i<entry.Length?entry[i].ToString():"_";
                else if (a) cell.text=MultiEscapeCampaignRules.Grid[i].ToString();
                else
                {
                    cell.text=i==4?"A →":i==2?"B ↓":"";
                    cell.style.fontSize=font*1.35f;
                    if(i==4 || i==2)cell.style.backgroundColor=new Color(1,.68f,.24f);
                }
            }
            roomEntry.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            if (!open)
            {
                string heading=colors?"버튼 번호":"다이얼";
                roomEntry.text=heading+"    "+entry.PadRight(colors?5:4,'_')+
                    "\n"+(colors?"1~5 키":"숫자 키")+"    ·    Backspace 지우기"+
                    (errors>0?"\n오답 "+errors+"회":"");
            }
        }
        private Label journal, prompt, stamina;
        private VisualElement overlay;
        private Vector3 doorClosed, gateClosed;
        private int appliedLifted;
        private double lastTick, nextHold, messageUntil;
        private readonly System.Random random = new System.Random();
        private MultiEscapeAtmosphere atmosphere;
        private Transform rope;
        private float payout;
        private void AnimateWinch()
        {
            if(!rope)return;
            float t=State.ropeDown?Mathf.Min(1,payout+Time.unscaledDeltaTime/.88f):0;
            if(t==payout)return;
            payout=t;
            float length=.25f+2.25f*Mathf.SmoothStep(0,1,t);
            var drum=rope.GetChild(1);
            drum.localRotation=Quaternion.Euler(-(length-.25f)*Mathf.Rad2Deg/.159f,0,0);
            for(int i=0;i<10;i++)
            {
                var segment=rope.GetChild(i+2);
                float top=Mathf.Min(0,-length+(i+1)*.25f);
                float exposed=Mathf.Clamp01((length-i*.25f)*4);
                segment.gameObject.SetActive(exposed>0);
                segment.localPosition=new Vector3(.145f,top,-.159f);
                segment.localScale=new Vector3(1,exposed,1);
            }
            rope.GetChild(12).localPosition=new Vector3(.145f,-length,-.159f);
        }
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
            journal.text = LocalPlayer.Role == EscapeRole.ParticipantB
                ? "참가자 B   /   왼쪽 제어판\nA에게 보이는 장치를 설명하세요.\n" +
                    (colors ? "안내받은 순서로 버튼을 누르세요." : "왼쪽부터 맞추고 레버를 당기세요.")
                : "호스트 A   /   오른쪽 좌석\nB의 설명을 듣고 종이 매뉴얼에서\n" +
                    (colors ? "버튼 순서를 찾아 알려 주세요." : "다이얼 순서를 찾아 알려 주세요.");
        }
        private Vector3 killerScale;
        public static bool AtVent(Vector3 p) => p.x < -13.1f && p.x > -24.9f && Mathf.Abs(p.z - 24) < 1.55f;
        public static float Prone(Vector3 p)
        {
            float along = Mathf.InverseLerp(6.35f,5.35f,Mathf.Abs(p.x+19));
            float across = Mathf.InverseLerp(1.58f,.84f,Mathf.Abs(p.z-24));
            return Mathf.SmoothStep(0,1,along*across);
        }
        private static bool AtBend(Vector3 p) => p.x < -9.7f && p.x > -14.3f && p.z < 29 && p.z > 16;
        public static float ShutterDrop(double age) => Mathf.Clamp01((float)age / .58f) * Mathf.Clamp01((float)age / .58f);
        private int seenFeedback;
        private float gateRouteDistance = float.PositiveInfinity;
        private Transform[] joints;
        private Mesh runnerMesh;
        private float previousDistance, motion, visualDistance;
        private float doorProgress, gateProgress;
        private AudioSource gateSound;
        private bool gateWasOpen;
        private BoneWeight[] chaseWeights, grabWeights;
        private readonly Vector3[] shoulderRest = new Vector3[2];
        private void RigRunner()
        {
            var model = killer.Find("Meshy_Killer_Visual");
            if(!model) return;
            var body=model.Find("Meshy_Killer_Body");
            var saw=model.Find("Meshy_Chainsaw_In_Hand");
            if(!body) return;
            var source=body.GetComponent<MeshFilter>().sharedMesh;
            if(!source.isReadable) return;
            runnerMesh=Instantiate(source);
            var original=body.GetComponent<MeshRenderer>();
            var skin=new GameObject("Pursuit skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(body,false);
            joints=new Transform[9];
            var bind=new Matrix4x4[joints.Length];
            void Bone(int n,int parent,string label,float x,float y)
            {
                var bone=joints[n]=new GameObject(label).transform;
                bone.SetParent(parent<0?model:joints[parent],false);
                bone.position=model.TransformPoint(x,y,0);
                bind[n]=bone.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            }
            Bone(0,-1,"Hips",0,.92f);
            Bone(1,0,"Spine",0,1.04f);
            Bone(2,1,"Neck",0,1.62f);
            for(int k=0;k<2;k++)
            {
                int side=k*2-1;
                Bone(3+k,0,"Thigh",side*.16f,.88f);
                Bone(5+k,3+k,"Shin",side*.16f,.49f);
                Bone(7+k,1,"Shoulder",side*.31f,1.47f);
            }
            var vertices=source.vertices;
            var weights=chaseWeights=new BoneWeight[vertices.Length];
            grabWeights=new BoneWeight[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 p=model.InverseTransformPoint(body.TransformPoint(vertices[i]));
                int side=p.x<0?0:1;
                int first=0,second=1;
                float t=Mathf.InverseLerp(.91f,1.15f,p.y);
                if(p.y>1.54f){first=1;second=2;t=Mathf.InverseLerp(1.54f,1.72f,p.y);}
                else if(p.y>.68f && Mathf.Abs(p.x)>.23f)
                {
                    first=p.y<1?0:1;second=7+side;
                    t=Mathf.InverseLerp(.23f,.325f,Mathf.Abs(p.x))*Mathf.InverseLerp(.68f,.84f,p.y);
                }
                else if(p.y<.68f){first=5+side;second=3+side;t=Mathf.InverseLerp(.39f,.6f,p.y);}
                else if(p.y<1){first=3+side;second=0;t=Mathf.InverseLerp(.72f,.97f,p.y);}
                weights[i]=new BoneWeight{boneIndex0=first,boneIndex1=second,weight0=1-t,weight1=t};
                grabWeights[i]=weights[i];
                // Raised arms need the lower sleeves to follow the shoulders instead of the hips.
                float x=Mathf.Abs(p.x);
                if(p.y<.68f || x<.20f || p.y>1.63f)continue;
                float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.224f,.324f,x))*Mathf.InverseLerp(1.63f,1.44f,p.y);
                float cuff=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.253f,.294f,x));
                float influence=Mathf.Lerp(shoulder,cuff,Mathf.InverseLerp(1.37f,1.05f,p.y));
                grabWeights[i]=new BoneWeight{boneIndex0=1,boneIndex1=7+side,weight0=1-influence,weight1=influence};
            }
            runnerMesh.bindposes=bind;runnerMesh.boneWeights=weights;
            skin.sharedMesh=runnerMesh;skin.bones=joints;skin.rootBone=joints[0];
            skin.sharedMaterials=original.sharedMaterials;skin.updateWhenOffscreen=true;
            original.enabled=false;
            if(saw) saw.SetParent(joints[8],true);
        }
        private void OnDestroy(){if(runnerMesh)Destroy(runnerMesh); foreach(var o in owned)if(o)Destroy(o);}
        private void AnimateRunner()
        {
            if(joints==null)return;
            float d=visualDistance;
            float dt=Mathf.Max(Time.unscaledDeltaTime,.001f);
            float rate=Mathf.Clamp01((d-previousDistance)/(dt*2.92f));
            if(!game.HasAuthority && State.chaseElapsed>MultiEscapeCampaignRules.PursuitHeadStart)
                rate=Rules.Distracted ? .18f : Rules.WindingUp ? .4f : Rules.Rushing ? 1 : .82f;
            previousDistance=d;
            motion=Mathf.Lerp(motion,rate,1-Mathf.Exp(-9*dt));
            float phase=d*3.54f, swing=Mathf.Sin(phase)*motion;
            float clock = (float)State.chaseElapsed;
            float breath = Mathf.Sin(clock * 4);
            float rush = Rules.Rushing ? 1 : 0;
            float wind = Rules.WindingUp ? Mathf.SmoothStep(0, 1, ((float)Rules.PursuitPhase - 4) / 1.5f) : 0;
            float lunge = rush * Mathf.Exp(-4 * Mathf.Max(0, (float)Rules.PursuitPhase - 5.5f));
            float scan = Rules.Distracted ? Mathf.Sin(clock * 4.5f) : 0;
            Vector3 ahead = RoutePosition(d + 1.6f) - RoutePosition(d);
            float bank = Mathf.Clamp(Vector3.SignedAngle(killer.forward, ahead, Vector3.up) / 60, -1, 1) * motion;
            float blend = 1 - Mathf.Exp(-22 * dt);
            void Turn(int n,float pitch,float yaw,float roll)
            {
                joints[n].localRotation=Quaternion.Slerp(joints[n].localRotation,Quaternion.Euler(pitch,yaw,roll),blend);
            }
            float lift = .92f + .032f * motion * Mathf.Cos(2 * phase) + .007f * breath - .085f * wind - .045f * lunge;
            joints[0].localPosition = Vector3.Lerp(joints[0].localPosition,
                new Vector3(.038f * swing, lift, .06f * lunge), blend);
            Turn(0, 0, 9*swing, 3*swing);
            Turn(1, 6+9*motion+10*rush+7*lunge-8*wind+breath, -20*swing-14*wind+9*scan, 4*swing-12*bank);
            Turn(2, -5-9*motion-8*rush+4*wind, 10*swing+19*scan+15*bank, -5*swing+6*bank);
            for(int k=0;k<2;k++)
            {
                float sign=k==0?1:-1;
                float recovery = Mathf.Max(0, sign*Mathf.Cos(phase+.32f));
                Turn(3+k,-sign*swing*(34+11*rush)-9*motion-24*wind,0,0);
                Turn(5+k,recovery*recovery*motion*(56+17*rush)+6*motion+42*wind,0,0);
            }
            Turn(7,39*Mathf.Sin(phase-.21f)*motion-10*motion-15*rush+20*wind,6*swing,-8*motion);
            Turn(8,-14-11*swing-52*wind-23*rush+27*lunge+1.7f*Mathf.Sin(clock*42),-9-8*rush+12*wind,7*motion);
        }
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
            if(!concrete) concrete=Resources.Load<Material>(PursuitArchitecture.Folder+"OxideEnamel");
            foreach(var c in bend.GetComponentsInChildren<BoxCollider>())
                if(c.transform != shutter && !c.TryGetComponent<MeshRenderer>(out _) && Lower(c.bounds.center))
                    c.transform.position += Vector3.back*6; // Shared renderer/collider transforms already moved above.
            foreach(var node in pursuitRoute)
                if(Lower(node.position)) node.position += Vector3.back*6;
            foreach(Transform lamp in bend.parent)
                if(lamp.name=="PracticalLight" && Lower(lamp.position)) lamp.position += Vector3.back*6;
            MeshRenderer Block(float x,float y,float z,float w,float h,float d,Material mat,bool solid=true)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.name="Switchback extension";
                o.transform.SetParent(bend,false);
                o.transform.position=new Vector3(x,y,z);
                o.transform.localScale=new Vector3(w,h,d);
                o.GetComponent<BoxCollider>().enabled=solid;
                if(mat) o.GetComponent<Renderer>().sharedMaterial=mat;
                if(d==6 && w==4) PursuitArchitecture.Fit(o,y>3?"RoofLong":"DeckLong");
                else if(d==6 && h>3) PursuitArchitecture.Fit(o,"WallExtension");
                else FacilityFixtures.Fit(o,FacilityFixtures.Panel(o.transform.localScale));
                return o.GetComponent<MeshRenderer>();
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
            StretchPassage(bend,steel,concrete);
            var installed = bend.parent.Find("Round culvert");
            var pipe = installed ? installed.gameObject : Instantiate(Resources.Load<GameObject>("Foundry/Culvert"),bend,false);
            pipe.transform.position = new Vector3(-16,.56f,24);
            foreach(var part in pipe.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterial = part.name.StartsWith("Face") ? concrete :
                    part.name.StartsWith("Lip") ? (installed ? part.sharedMaterial : paint) : steel;
                float x = part.bounds.center.x;
                if(part.name.StartsWith("Liner"))
                {
                    part.transform.localScale=Vector3.Scale(part.transform.localScale,new Vector3(2.5f,1,1));
                    part.transform.position+=Vector3.right*(-19-part.bounds.center.x);
                }
                else if(part.name.StartsWith("Rib")) part.transform.position+=Vector3.right*((x+16)*1.5f-3);
                else if(x < -16) part.transform.position+=Vector3.left*6;
            }
            foreach(int side in new[]{-1,1})
                Block(-19,.55f,24+side*.71f,10.46f,1.1f,.54f,steel).enabled=false;
        }

        private void Awake()
        {
            game.Campaign = this;
            InitializeBooths();
            shutter = transform.Find("03_Pursuit/Switchback/DropShutter");
            if(shutter) ExtendBend();
            foreach(var part in FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if(part.name == "ControlPanel" || part.name.StartsWith("Button_") ||
                    part.name.StartsWith("Dial_") || part.name=="ColorButtons_KeepLogicRoots")
                    foreach(var child in part.GetComponentsInChildren<Renderer>(true))
                        if(child.gameObject.layer != 30) child.gameObject.layer = 29;
            killerScale = killer.localScale * 1.19f;
            doorClosed = searchDoor.localPosition; gateClosed = teamGate.localPosition;
            atmosphere = gameObject.AddComponent<MultiEscapeAtmosphere>();
            atmosphere.campaign = this;
            rope = transform.Find("03_Pursuit/RescueWinch");
            RigRunner();
            FitHardware();
            InstallEffects();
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
            EndBreach();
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
            roomPanel.style.color = new Color(.94f,.95f,.94f);
            roomPanel.style.display = DisplayStyle.None;
            root.Add(roomPanel);
            roomTitle=RoomLabel(1,11); roomHint=RoomLabel(12,10); roomEntry=RoomLabel(80,17);
            clearHint = RoomLabel(79, 14);
            clearHint.text = "자물쇠를 풀 수 있다면 R키를 눌러주세요";
            clearHint.style.color = new Color(.59f, .88f, .82f);
            clearHint.style.display = DisplayStyle.None;
            for(int i=0;i<cells.Length;i++){cells[i]=RoomLabel(0,1);cells[i].style.right=StyleKeyword.Auto;}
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
            CreateResult(root);
            upperLid.style.top = lowerLid.style.bottom = 0;
            ResetCampaign();
        }
        private void ResetCampaign()
        {
            EndBreach();
            frightAt=-1; frightening=false;
            if(booths)booths.gameObject.SetActive(false);
            inBooth=false;
            Rules = new MultiEscapeCampaignRules();
            previousDistance = motion = visualDistance = doorProgress = gateProgress = 0;
            gateWasOpen = false;
            if (gateSound) gateSound.Stop();
            heldGate=null; appliedLifted = 0; nextHold = messageUntil = 0; Message = "";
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
            if(heldGate && (UnityEngine.Cursor.lockState!=CursorLockMode.Locked || !heldGate.LocalInput || !game.CanExplore))
                ReleaseGate();
            double now = Time.realtimeSinceStartupAsDouble;
            double dt = Math.Max(0, now - lastTick); lastTick = now;
            #if ENABLE_LEGACY_INPUT_MANAGER
            if (State.chapter == EscapeChapter.SafeRoom)
            {
                if(Input.GetKeyDown(KeyCode.Tab)) folded=!folded;
                int key = -1;
                
                if (Input.GetKeyDown(KeyCode.Backspace)) key = 22;
                for (int i = 0; i < 10; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i)) ||
                        Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+i))) key = 30+i;
                if (key >= 0 && !folded && (State.openedCases & (1 << (int)LocalPlayer.Role)) == 0)
                {
                    if (game.HasAuthority) Act(LocalPlayer.Role, key);
                    else game.Lan.SendCampaignAction(key);
                }
            }
#endif
            if (game.Unlocking || !game.HasAuthority || State.chapter == EscapeChapter.Chair || Rules.Terminal) return;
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
                Rules.Fail((player.Role == EscapeRole.HostA ? "A" : "B") + "가 살인마에게 붙잡혔습니다. 동료와 보조를 맞춰 다시 도전하세요.");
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
                player.GetComponent<MultiEscapeWalk>().BeginClimb(player.Role == EscapeRole.HostA ? landingA.position : landingB.position,
                    State.ropeClimber==(int)player.Role ? rope : null);
            }
            appliedLifted = State.lifted;
        }
        private MultiEscapePlayer heldGate;
        private void ReleaseGate()
        {
            if(!heldGate)return;
            if(game.HasAuthority)Rules.Act(heldGate.Role,17);
            else if(game.Lan!=null)game.Lan.SendCampaignAction(17);
            heldGate=null;
            nextHold=0;
        }

        private const float UseDistance = 2.35f;
        private const float AimDistance = 3.6f;
        private bool InReach(MultiEscapePlayer player, int id, float allowance = 0)
        {
            if (id == 10)
                return Vector3.ProjectOnPlane(player.transform.position - targets[id].transform.position, Vector3.up).magnitude <= 2.1f + allowance;
            return (!HandButton(id) && id != 9) ||
                Vector3.Distance(player.ViewCamera.transform.position, ButtonFace(id)) <= UseDistance + allowance;
        }

        private string ActionHint(int id)
        {
            if (WrongSide(LocalPlayer.Role,id)) return id == 7 || id == 13 ? "A 전용 장치" : "B 전용 장치";
            if (id < 3) return (State.evidence & (1 << id)) == 0 ? "[E]  증거 조사하기" : "조사 완료";
            if (id < 6) return "[E]  숫자 바꾸기";
            if (id == 6) return "[E]  암호 확인 버튼 누르기";
            if (id == 7 || id == 8)
                return State.gateOpen ? "철문 개방 완료" : State.powerRelays != 3 ? "A와 B의 전원 복구 필요" : "[E 유지]  철문 버튼 함께 누르기 · 2초";
            if (id == 9) return State.lifted == 0 ? "[E 유지]  동료 받쳐 주기" : "발판 사용 완료";
            if (id == 10) return State.ropeDown ? "[E]  밧줄 타기" : "[E]  동료의 도움으로 담장 넘기";
            if (id == 11) return State.ropeDown ? "밧줄 설치 완료" : "[E]  밧줄 내리기";
            if (id == 12) return State.lifted != 3 ? "동료가 담장을 넘을 때까지 대기" :
                (State.exited & (1 << (int)LocalPlayer.Role)) != 0 ? "동료의 탈출 대기" : "[E]  출구 버튼 누르기";
            if (id == 13 || id == 14)
                return (State.powerRelays & (1 << (id-13))) != 0 ? "전원 복구 완료" : "[E]  전원 버튼 누르기";
            if (id == 15 || id == 16)
                return (State.distractions & (1 << (id-15))) != 0 ? "소음 장치 사용 완료" :
                    Rules.Distracted ? "소음 장치 작동 중" : "[E]  소음 버튼 누르기 · 5초 지연";
            return "";
        }

        private VisualElement resultPanel;
        private Button retry;
        internal bool PlayingScare => frightening;

        private void CreateResult(VisualElement root)
        {
            resultPanel = new VisualElement { name = "campaignResult" };
            resultPanel.AddToClassList("campaign-result");
            resultPanel.AddToClassList("blocks-world");
            resultPanel.style.display = DisplayStyle.None;
            retry = new Button(() => hud.GetComponent<MultiEscapeLocalSession>().Retry()) { name = "retryCampaign" };
            retry.AddToClassList("control");
            retry.AddToClassList("result-retry");
            resultPanel.Add(retry);
            root.Add(resultPanel);
        }

        private void ShowResult(VisualElement root)
        {
            root.Q("hudRoot").style.display = DisplayStyle.None;
            roomPanel.style.display = journal.style.display = stamina.style.display = prompt.style.display = DisplayStyle.None;
            overlay.style.backgroundColor = Color.clear;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            bool canRetry = game.Lan == null || game.Lan.CanStartRound;
            resultPanel.style.display = DisplayStyle.Flex;
            resultPanel.BringToFront();
            retry.text = canRetry ? "다시하기" : "다시하기 · 호스트 대기";
            if (game.TeamDeaths >= 2) retry.text = "게임 오버";
            retry.SetEnabled(canRetry && game.TeamDeaths < 2);
        }

        private Vector3 ButtonFace(int id)
        {
            if(id<3)return scanKeys[id].TransformPoint(Vector3.back*.013f);
            if(id<6)return counters[id].TransformPoint(Vector3.back*.005f);
            return plungers[id].TransformPoint(Vector3.back*.052f);
        }
        private static bool HandButton(int id)=>id>=0 && id<=16 && id!=9 && id!=10;
        private static bool WrongSide(EscapeRole role,int id)=>
            (role==EscapeRole.HostA && (id==8 || id==14)) ||
            (role==EscapeRole.ParticipantB && (id==7 || id==13));

        public void CheckInteraction(MultiEscapePlayer player, bool held, bool pressed)
        {
            if (Rules.Terminal || !game.CanExplore || !player.LocalInput) return;
            MultiEscapeCampaignTarget target=null;
            if(Physics.Raycast(player.InteractionRay,out var hit,AimDistance,~0,QueryTriggerInteraction.Ignore))
                target=hit.collider.GetComponentInParent<MultiEscapeCampaignTarget>();
            int id=target?target.action:-1;
            if(id>=0 && (id<=6 ? State.chapter!=EscapeChapter.Search : State.chapter!=EscapeChapter.Chase))id=-1;
            bool gate=id==7 || id==8;
            bool close=id >= 0 && InReach(player,id);
            if(heldGate && (!gate || !held || !close || heldGate!=player || WrongSide(player.Role,id))) ReleaseGate();
            if(id<0 || !(pressed || ((target.hold || gate) && held && Time.unscaledTimeAsDouble>=nextHold)))return;
            nextHold=Time.unscaledTimeAsDouble+.12;
            if(WrongSide(player.Role,id)){if(pressed)Tell("동료 전용 장치입니다.");return;}
            if(!close){Tell("장치에 더 가까이 다가가세요.");messageUntil=Time.realtimeSinceStartupAsDouble+.28;return;}
            if(gate){
                if(!held || State.gateOpen)return;
                if(State.powerRelays!=3){Tell("A와 B의 배전반부터 복구하세요.");return;}
                heldGate=player;
            }
            if(HandButton(id)){
                var avatar=player.GetComponentInChildren<MultiEscapeAvatar>(true);
                if(avatar)avatar.Reach(ButtonFace(id),id<3 ? HandAction.Scan : HandAction.Push);
            }
            if(game.HasAuthority)Act(player.Role,id);
            else game.Lan.SendCampaignAction(id);
        }
        public bool Act(EscapeRole role, int action)
        {
            if (game.HasAuthority && (State.chapter == EscapeChapter.SafeRoom || action==17)) return Rules.Act(role, action);
            if (!game.HasAuthority || !game.CanExplore || action < 0 || action >= targets.Length ||
                (role != EscapeRole.HostA && role != EscapeRole.ParticipantB)) return false;
            var player = role == EscapeRole.HostA ? playerA : playerB;
            if (player.GetComponent<MultiEscapeWalk>().IsClimbing) return false;
            var target = targets[action];
            if (target == null || Vector3.Distance(player.ViewCamera.transform.position, target.transform.position) > 4.2f) return false;
            // Small allowance for movement between the client pose and the host tick.
            if (!InReach(player, action, .25f)) return false;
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
            float dt = Time.unscaledDeltaTime;
            doorProgress = Mathf.MoveTowards(doorProgress, afterSearch ? 1 : 0, dt * 3 / 3.8f);
            gateProgress = Mathf.MoveTowards(gateProgress, State.gateOpen ? 1 : 0, dt * 4 / 3.8f);
            searchDoor.localPosition = doorClosed + Vector3.up * Mathf.SmoothStep(0, 3.8f, doorProgress);
            teamGate.localPosition = gateClosed + Vector3.up * Mathf.SmoothStep(0, 3.8f, gateProgress);
            if (State.gateOpen && !gateWasOpen && gateSound && gateSound.clip && State.chapter == EscapeChapter.Chase)
                gateSound.Play();
            gateWasOpen = State.gateOpen;
            if (gateSound && gateSound.isPlaying)
            {
                // Fade the long recording as the gate settles.
                gateSound.volume = Mathf.SmoothStep(.48f, 0, (gateSound.time - .86f) / .42f);
                if (gateSound.time >= 1.28f) gateSound.Stop();
            }
            if (!State.gateOpen && State.gateBreach > 0)
                teamGate.localPosition = gateClosed + Vector3.right * Mathf.Sin((float)State.chaseElapsed * 45) * .035f;
            if(!breachCamera)killer.gameObject.SetActive(State.chapter == EscapeChapter.Chase);
            AnimateWinch();
            if (!breachCamera && killer.gameObject.activeSelf)
            {
                float distance = State.killerDistance;
                visualDistance = game.HasAuthority || Mathf.Abs(distance - visualDistance) > 1f
                    ? distance : Mathf.Lerp(visualDistance, distance, 1 - Mathf.Exp(-22 * dt));
                killer.position = RoutePosition(visualDistance);
                killer.localScale = Vector3.Scale(killerScale, new Vector3(1, Mathf.Lerp(.48f,1,Mathf.SmoothStep(0,1,(Mathf.Max(Mathf.Abs(killer.position.x+19)-5.32f,Mathf.Abs(killer.position.z-24)-.85f))/.72f)), 1));
                Vector3 direction = RoutePosition(visualDistance + .2f) - killer.position;
                direction.y=0;
                if(direction.sqrMagnitude>.001f) killer.rotation=Quaternion.Slerp(killer.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-13*Time.unscaledDeltaTime));
                AnimateRunner();
            }
            foreach (var light in alarmLights)
                light.intensity = afterSearch ? 1.5f + Mathf.Sin(Time.unscaledTime * 5) * 1.1f :
                    State.chapter == EscapeChapter.Search && Rules.Remaining < 60 ? .25f + Mathf.PerlinNoise(Time.unscaledTime * 17, light.transform.position.z) * .7f : .7f;
            TickCounters();
            TickButtons();
            TickBooths();
            TickEffects();
            UpdateHud();
        }
        private void UpdateHud()
        {
            if (journal == null) return;
            var root = hud.rootVisualElement;
            if (Rules.Terminal && !frightening && !game.Unlocking)
            {
                ShowResult(root);
                return;
            }
            resultPanel.style.display = DisplayStyle.None;
            if(game.Unlocking || frightening)
            {
                root.Q("hudRoot").style.display=DisplayStyle.None;
                root.Q("modal").EnableInClassList("hidden",true);
                journal.style.display=stamina.style.display=prompt.style.display=DisplayStyle.None;
                roomPanel.style.display=DisplayStyle.None;
                root.Q("crosshair").EnableInClassList("hidden",true);
                return;
            }
            bool chair = State.chapter == EscapeChapter.Chair;
            bool room = State.chapter == EscapeChapter.SafeRoom;
            root.Q("hudRoot").style.display = room ? DisplayStyle.None : DisplayStyle.Flex;
            roomPanel.style.display = room ? DisplayStyle.Flex : DisplayStyle.None;
            if (room)
            {
                roomPanel.BringToFront();
                journal.style.display=stamina.style.display=prompt.style.display=DisplayStyle.None;
                root.Q("crosshair").EnableInClassList("hidden",true);
                float w=root.resolvedStyle.width,h=root.resolvedStyle.height;
                float pw=Mathf.Min(w*.52f,h*.87f),ph=h*.88f;
                roomPanel.style.left=w-pw-w*.025f;
                roomPanel.style.right=roomPanel.style.bottom=StyleKeyword.Auto;
                roomPanel.style.width=pw;
                roomPanel.style.top=h*.06f;
                roomPanel.style.height=folded?h*.09f:ph;
                roomTitle.style.height=folded?h*.09f:ph*.11f;
                roomHint.style.display=roomEntry.style.display=folded?DisplayStyle.None:DisplayStyle.Flex;
                foreach(var cell in cells)cell.style.display=folded?DisplayStyle.None:DisplayStyle.Flex;
                int roomSeconds = (int)Math.Ceiling(Rules.Remaining);
                bool cutting = !State.FinalBoard && State.roomTime >= 120;
                
                roomPanel.style.fontSize = Mathf.Clamp(root.resolvedStyle.width / 47f, 14, 32);
                roomPanel.style.backgroundColor = new Color(.035f,.05f,.057f,.96f);
                roomTitle.style.color = cutting ? new Color(1,.47f,.36f) : new Color(.59f,.88f,.82f);
                bool a = LocalPlayer.Role == EscapeRole.HostA;
                roomTitle.text = State.FinalBoard
                    ? $"{(a ? "A" : "B")}  ·  4 × 4 단서   Tab {(folded ? "펼치기" : "접기")}"
                    : $"{(a ? "A" : "B")} 부스      {roomSeconds/60:00}:{roomSeconds%60:00}        Tab  {(folded ? "펼치기" : "접기")}";
                ShowPuzzle(a,pw,ph);
                return;
            }
            // Keep microphone settings available with Esc, but give the room back to the player during movement.
            root.Q("voicePanel").style.display = UnityEngine.Cursor.lockState == CursorLockMode.Locked ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q("crosshair").EnableInClassList("hidden", Rules.Terminal);
            journal.style.display = chair || Rules.Terminal ? DisplayStyle.None : DisplayStyle.Flex;
            stamina.style.display = chair || Rules.Terminal ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q("connectionControls").EnableInClassList("hidden", !chair || game.Rules.Stage != EscapeStage.Ready || (game.Lan != null && game.Lan.Connected));
            root.Q("connectionLabel").EnableInClassList("hidden", !chair || game.Rules.Stage != EscapeStage.Ready);
            prompt.text = "";
            overlay.style.backgroundColor = State.swarmHit && State.elapsed < 140.2 && State.chapter == EscapeChapter.Search
                ? new Color(.5f, .025f, .015f, (float)(140.2 - State.elapsed) * .3f) : Color.clear;
            if (chair)
            {
                ChairGuide();
                if (game.Rules.IsRunning && game.IsOperator(LocalPlayer))
                {
                    var control = LocalPlayer.AimedControl(LocalPlayer.InteractionRay);
                    if (control) prompt.text = control.ActionHint;
                }
                prompt.style.display = prompt.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                var chairTimer = root.Q<Label>("timerLabel");
                chairTimer.style.translate = new Translate(0, 0); chairTimer.style.color = Color.white;
                if (game.Rules.Stage == EscapeStage.Ready)
                {
                    root.Q<Label>("modalTitle").text = game.Result == TeamResult.GameOver ? "게임 오버" :
                        game.Result == TeamResult.Clear ? "탈출 성공" :
                        game.TeamDeaths == 1 ? "마지막 기회" : "연쇄살인마의 집";
                    root.Q<Label>("modalBody").text = "A는 매뉴얼을 읽고 B는 장치를 조작합니다. 서로 대화하며 함께 탈출하세요.\nWASD 이동    Shift 달리기    E / 클릭 조작    Esc 커서";
                    root.Q<Label>("statusLabel").text = "게임 시작 전 역할과 조작법을 확인하세요";
                }
                else if (game.Rules.Stage == EscapeStage.Failed)
                {
                    root.Q<Label>("modalTitle").text = game.TeamDeaths >= 2 ? "게임 오버" : "전기의자에서 사망했습니다";
                    root.Q<Label>("modalBody").text = "오답 세 번 또는 제한 시간 초과입니다. A가 종이 매뉴얼로 안내하고 B가 입력하세요.";
                }
                root.Q<Label>("hintLabel").text = "E / 왼쪽 클릭: 조작  |  마우스: 시점  |  Esc: 커서  |  R: 재시작";
                return;
            }
            var walk = LocalPlayer.GetComponent<MultiEscapeWalk>();
            stamina.text = walk.IsClimbing ? "담장을 넘는 중…" : walk.Exhausted ? "숨 고르는 중…  " + Mathf.RoundToInt(walk.Stamina * 100) + "%"
                : "달리기 " + Mathf.RoundToInt(walk.Stamina * 100) + "%  ·  Shift";
            journal.text = "증거 수첩\n" + Evidence(0, "심장") + "\n" + Evidence(1, "눈") + "\n" + Evidence(2, "손") +
                "\n입력 순서: 심장 → 눈 → 손";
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
            root.Q<Label>("roleLabel").text = (LocalPlayer.Role == EscapeRole.HostA ? "A" : "B") + " / " +
                (State.chapter == EscapeChapter.Search ? "02  증거실" : State.chapter == EscapeChapter.Won || State.roomTime > 0 ? "04  격리실" : "03  추격전");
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
            if (Physics.Raycast(LocalPlayer.InteractionRay, out var hit, AimDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<MultiEscapeCampaignTarget>();
                if (target && target.action >= 0 && target.action < targets.Length &&
                    (target.action <= 6 ? State.chapter == EscapeChapter.Search : State.chapter == EscapeChapter.Chase))
                    prompt.text = InReach(LocalPlayer,target.action) ? ActionHint(target.action) : "조금 더 가까이 이동하세요";
            }
            if (Time.realtimeSinceStartupAsDouble < messageUntil)
            {
                if (prompt.text.Length == 0) prompt.text = Message;
                else root.Q<Label>("statusLabel").text = Message;
            }
            prompt.style.display = prompt.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if(State.chapter==EscapeChapter.Chase && State.shutterAt>=0){
                var pos=LocalPlayer.transform.position;
                if(pos.z<32 && pos.x < -10 && pos.x > -28)
                    root.Q<Label>("statusLabel").text = AtVent(pos) ? "청록색 화살표를 따라 계속 전진하세요." :
                        pos.x > -15 ? "셔터 앞에서 오른쪽 청록색 통로로 이동하세요. 자동으로 몸을 숙입니다." : "통로에서 나와 오른쪽으로 이동하세요. 왼쪽 벽에 B 전원이 있습니다.";
            }
            root.Q("modal").EnableInClassList("hidden", true);
        }
        private string Evidence(int index, string title) => title + ": " + ((State.evidence & 1 << index) != 0 ? State.code[index].ToString() : "미발견");
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        private readonly Material[] pulses = new Material[6];
        private AudioSource score, sting;
        private Light scareLight;
        private float frightAt = -1;
        private bool frightening;
        private Material Glow(Color color)
        {
            var m = new Material(Shader.Find("Standard"));
            owned.Add(m); m.color=color; m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color); return m;
        }

        private void StretchPassage(Transform bend, Material steel, Material concrete)
        {
            // Insert six metres between the two existing portal frames.
            var delta=Vector3.left*6;
            foreach(Transform t in bend.parent)
            {
                if(t==bend || !t.gameObject.activeSelf) continue;
                if(t.name=="ExpandedChase")
                {
                    foreach(Transform item in t) if(item.position.x < -17.99f) item.position+=delta;
                }
                else if(t.position.x < -17.99f)t.position+=delta;
            }
            foreach(Transform t in bend)
            {
                if(t==shutter)continue;
                if(t.name=="Shell"||t.name=="Route")
                {
                    foreach(Transform item in t)if(item.position.x < -17.99f)item.position+=delta;
                }
                else if(t.position.x < -17.99f)t.position+=delta;
            }
            void Panel(string name,Vector3 pos,Vector3 size, Material mat,bool solid)
            {
                var p=GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name=name;p.transform.SetParent(bend,false);p.transform.position=pos;
                p.transform.localScale=size;p.GetComponent<Renderer>().sharedMaterial=mat;
                p.GetComponent<Collider>().enabled=solid;
                PursuitArchitecture.Fit(p,name=="Duct floor"?"DeckVent":"WallSide");
            }

            Panel("Duct floor",new Vector3(-21,-.12f,24),new Vector3(6,.24f,4),concrete,true);
            Panel("Seal service bay",new Vector3(-18,1.8f,20),new Vector3(.22f,3.6f,4),steel,true);
            Panel("Seal return bay",new Vector3(-24,1.8f,20),new Vector3(.22f,3.6f,4),steel,true);
            foreach(var t in bend.GetComponentsInChildren<MeshRenderer>())
                if(t.name=="Direction")t.enabled=false;
            var arrow = new Mesh { name="Bevel chevron" };
            owned.Add(arrow);
            arrow.vertices=new[]{new Vector3(-.46f,0,-.22f),new Vector3(-.46f,0,.02f),new Vector3(0,0,.32f),
                new Vector3(.46f,0,.02f),new Vector3(.46f,0,-.22f),new Vector3(0,0,.06f)};
            arrow.triangles=new[]{0,1,2,0,2,5,5,2,3,5,3,4};arrow.RecalculateNormals();
            for(int i=0;i<6;i++)pulses[i]=Glow(i<3?new Color(1,.57f,.045f):new Color(.08f,1,.78f));
            int count=0;
            for(int i=3;i<pursuitRoute.Length-1;i++)
            {
                Vector3 a=pursuitRoute[i].position,b=pursuitRoute[i+1].position;
                if(a.y+b.y>.1f)continue;
                var dir=(b-a).normalized;
                float length=Vector3.Distance(a,b);
                int groups=Mathf.Max(1,Mathf.RoundToInt(length/1.6f));
                for(int step=0;step<groups;step++)
                {
                    // Centre each pair between the two bends, leaving the junction free.
                    float d=(step+.5f)*length/groups+.12f;
                    Vector3 p=a+dir*d;
                    bool vent=p.x<=-10 && p.x>=-27 && p.z<30;
                    for(int j=0;j<2;j++){
                        var go=new GameObject("Route chevron",typeof(MeshFilter),typeof(MeshRenderer));
                        go.transform.SetParent(bend,false);go.transform.position=p-dir*j*.31f+Vector3.up*.035f;
                        go.transform.rotation=Quaternion.LookRotation(dir);
                        float scale=vent ? .63f : .83f;
                        go.transform.localScale=Vector3.one*scale;
                        go.GetComponent<MeshFilter>().sharedMesh=arrow;
                        go.GetComponent<MeshRenderer>().sharedMaterial=pulses[(vent?3:0)+count%3];
                    }
                    count++;
                }
            }
            Physics.SyncTransforms();
        }

        private void InstallEffects()
        {
            string[] ids={"RelicHeart","RelicEye","RelicHand"};
            for(int i=0;i<3;i++)
            {
                var f=Resources.Load<GameObject>(ids[i]); if(!f)continue;
                var anchor=new GameObject(ids[i]+" pivot").transform;
                anchor.SetParent(targets[i].transform,true);
                anchor.position=targets[i].transform.position+new Vector3(0,.02f,.31f);
                anchor.localRotation=Quaternion.Euler(0,i==1?180:0,0);
                var obj=Instantiate(f,anchor,false);
                var r=obj.GetComponentInChildren<Renderer>();
                obj.transform.localScale*=.49f/Mathf.Max(.001f,r.bounds.size.magnitude);
                obj.transform.position+=anchor.position-r.bounds.center;
                var stand=targets[i].transform.Find("SpecimenCase");
                anchor.position+=Vector3.up*(stand.position.y+.325f-r.bounds.min.y);
                var m=Glow(Color.white);m.mainTexture=Resources.Load<Texture2D>(ids[i]);
                m.SetTexture("_EmissionMap",m.mainTexture);m.SetColor("_EmissionColor",Color.white*.36f);
                m.SetFloat("_Glossiness",.42f);r.sharedMaterial=m;
            }
            gateSound = teamGate.gameObject.AddComponent<AudioSource>();
            gateSound.playOnAwake = false;
            gateSound.clip = Resources.Load<AudioClip>("D9/SteelGate");
            gateSound.spatialBlend = 1;
            gateSound.minDistance = 5;
            gateSound.volume = .48f;
            score=gameObject.AddComponent<AudioSource>();score.loop=true;score.playOnAwake=false;
            score.clip=Resources.Load<AudioClip>("SunoChase") ?? Resources.Load<AudioClip>("PursuitPulse");
            score.volume=0;
            sting=gameObject.AddComponent<AudioSource>();sting.playOnAwake=false;
            sting.clip=Resources.Load<AudioClip>("FinalSting");sting.volume=.67f;
            scareLight=new GameObject("Breach flash").AddComponent<Light>();
            scareLight.transform.SetParent(transform,false);scareLight.color=new Color(1,.28f,.12f);
            scareLight.range=3;scareLight.enabled=false;
        }

        // Isolate the live rig during the breach so booth geometry cannot occlude it.
        const int FrightLayer=28;
        private Camera breachCamera;
        private Transform previousParent;
        private Vector3 previousPosition, previousScale;
        private Quaternion previousRotation;
        private int previousMask;
        private float previousFov,previousNear;
        private Color previousBackground;
        private CameraClearFlags previousClear;
        private Renderer[] breachParts;
        private int[] previousLayers;
        private Quaternion[] previousBones;
        private Vector3[] previousBoneScales;
        private Vector3 previousHip;

        void EndBreach()
        {
            if(!breachCamera)return;
            breachCamera.cullingMask=previousMask;
            breachCamera.fieldOfView=previousFov;
            breachCamera.nearClipPlane=previousNear;
            breachCamera.clearFlags=previousClear;
            breachCamera.backgroundColor=previousBackground;
            breachCamera=null;
            if(breachSaw)breachSaw.gameObject.SetActive(sawShown);
            if(!killer)return;
            killer.SetParent(previousParent,false);
            killer.localPosition=previousPosition;
            killer.localRotation=previousRotation;
            killer.localScale=previousScale;
            for(int i=0;i<breachParts.Length;i++)
                if(breachParts[i])breachParts[i].gameObject.layer=previousLayers[i];
            if(joints!=null){
                joints[0].localPosition=previousHip;
                for(int i=0;i<2;i++)joints[7+i].localPosition=shoulderRest[i];
                runnerMesh.boneWeights=chaseWeights;
                for(int i=0;i<joints.Length;i++){
                    joints[i].localRotation=previousBones[i];
                    joints[i].localScale=previousBoneScales[i];
                }
            }
            killer.gameObject.SetActive(false);
            scareLight.enabled=false;
            scareLight.cullingMask=~0;
        }

        private Transform breachSaw;
        private bool sawShown;

        // The killer is parented to the lens. Shake the whole shot around its
        // optical centre after posing, without disturbing the player's look input.
        private static Quaternion BreachShake(float age)
        {
            if(age<=.105f || age>=.82f)return Quaternion.identity;
            float catchTime=age-.105f;
            float tugTime=Mathf.Max(0,age-.222f);
            float tap=.52f*Mathf.Exp(-catchTime*17)*Mathf.Sin(catchTime*79);
            float decay=Mathf.Exp(-tugTime*6.4f)*(1-Mathf.SmoothStep(0,1,(age-.64f)/.18f));
            float vertical=decay*Mathf.Sin(tugTime*69);
            float lateral=decay*Mathf.Sin(tugTime*51);
            return Quaternion.Euler(2.25f*(vertical+tap),1.85f*(lateral-tap),
                2.4f*decay*Mathf.Sin(tugTime*43)-tap);
        }

        void FrameBreach(Camera lens,float age)
        {
            if(breachCamera!=lens)
            {
                EndBreach();
                breachCamera=lens;
                previousMask=lens.cullingMask;
                previousFov=lens.fieldOfView;
                previousNear=lens.nearClipPlane;
                previousClear=lens.clearFlags;
                previousBackground=lens.backgroundColor;
                previousParent=killer.parent;
                previousPosition=killer.localPosition;
                previousRotation=killer.localRotation;
                previousScale=killer.localScale;
                breachParts=killer.GetComponentsInChildren<Renderer>(true);
                previousLayers=Array.ConvertAll(breachParts,r=>r.gameObject.layer);
                foreach(var r in breachParts)r.gameObject.layer=FrightLayer;
                if(joints!=null){
                    previousHip=joints[0].localPosition;
                    for(int i=0;i<2;i++)shoulderRest[i]=joints[7+i].localPosition;
                    runnerMesh.boneWeights=grabWeights;
                    previousBones=Array.ConvertAll(joints,j=>j.localRotation);
                    previousBoneScales=Array.ConvertAll(joints,j=>j.localScale);

                    joints[0].localPosition=Vector3.up*.92f;
                    foreach(var joint in joints)joint.localRotation=Quaternion.identity;
                }
                if(joints!=null)breachSaw=joints[8].Find("Meshy_Chainsaw_In_Hand");
                if(breachSaw){sawShown=breachSaw.gameObject.activeSelf;breachSaw.gameObject.SetActive(false);}
                killer.SetParent(lens.transform,false);
                lens.clearFlags=CameraClearFlags.SolidColor;
                lens.backgroundColor=new Color(.034f,.005f,.008f);
                lens.nearClipPlane=.026f;
            }
            lens.cullingMask=1<<FrightLayer;
            scareLight.cullingMask=lens.cullingMask;
            scareLight.enabled=true;
            killer.gameObject.SetActive(true);
            killer.localScale=killerScale;
            // The palms land outside the lens at the temples. The impact drives the view.
            float grab=Mathf.SmoothStep(0,1,age/.135f);
            float pull=Mathf.SmoothStep(0,1,(age-.142f)/.105f);
            float impact=Mathf.Max(0,age-.24f);
            float shock=pull*Mathf.Exp(-impact*8);
            float lockIn=Mathf.SmoothStep(0,1,(age-.25f)/.28f);
            float roll=grab*8-13*pull+6*lockIn;
            lens.fieldOfView=71-9*grab-10*pull+3*lockIn;
            killer.localRotation=Quaternion.Euler(0,180,roll);
            if(joints!=null){
                joints[1].localRotation=Quaternion.Euler(-6+9*grab+5*pull,0,0);
                joints[2].localRotation=Quaternion.Euler(2-6*grab-10*pull,3-4*grab,-4+5*grab);
            }
            var eye=joints!=null?joints[2].TransformPoint(0,.156f,.087f):killer.TransformPoint(0,1.78f,.09f);
            var focus=new Vector3(.022f+.033f*pull,
                .064f+.033f*grab-.066f*pull,
                .91f-.23f*grab-.14f*pull+.014f*lockIn-.025f*Mathf.Sin(age*9)*lockIn);
            killer.localPosition+=focus-lens.transform.InverseTransformPoint(eye);
            if(joints!=null)for(int i=0;i<2;i++){
                var shoulder=joints[7+i];
                float side=i==0?-1:1;
                shoulder.localPosition=shoulderRest[i]+Vector3.up*(.056f*grab+.045f*pull);
                var rest=new Vector3(side*.063f,-.591f,i==0?.16f:.048f);
                var ear=lens.transform.TransformPoint(-side*(.23f-.065f*pull),.106f+.02f*pull,.028f);
                var target=shoulder.parent.InverseTransformPoint(ear)-shoulder.localPosition;
                float reach=Mathf.Clamp(target.magnitude/rest.magnitude,.95f,1.24f);
                shoulder.localScale=Vector3.Lerp(Vector3.one,new Vector3(1,reach,reach),grab);
                shoulder.localRotation=Quaternion.Slerp(Quaternion.Euler(-64-side*8,0,side*4),
                    Quaternion.FromToRotation(rest,target),Mathf.SmoothStep(0,1,(age-i*.014f)/.12f));
            }
            Quaternion shake=BreachShake(age);
            killer.localPosition=shake*killer.localPosition;
            killer.localRotation=shake*killer.localRotation;
            scareLight.transform.position=lens.transform.TransformPoint(shake*new Vector3(-.19f,.12f,.015f));
            scareLight.color=new Color(1,.39f,.26f);
            scareLight.intensity=.95f-.425f*pull+.22f*shock;
            if(age>.91f){lens.cullingMask=0;lens.backgroundColor=Color.black;}
        }

        private void TickEffects()
        {
            float t=Time.unscaledTime;

            bool chase=State.chapter==EscapeChapter.Chase;
            if(chase && !score.isPlaying && score.clip)score.Play();
            score.volume=Mathf.MoveTowards(score.volume,chase ? .3f*(Rules.Rushing ? .47f : .33f):0,Time.unscaledDeltaTime*.42f);
            if(!chase && score.volume==0 && score.isPlaying)score.Stop();
            if(chase)for(int j=0;j<6;j++)if(pulses[j])
                pulses[j].SetColor("_EmissionColor",pulses[j].color*(.62f+.73f*(1+Mathf.Cos(7*t-j*2.0944f))));
            bool breach = State.chapter == EscapeChapter.Failed && (State.chaseElapsed > 0 || State.roomTime >= 180);
            bool scare = breach || (State.chapter == EscapeChapter.Failed && State.elapsed >= MultiEscapeCampaignRules.SearchDuration);
            if (!scare) frightAt = -1;
            if (scare && frightAt < 0) { frightAt = t; sting.Play(); }
            float age = t - frightAt;
            frightening = scare && age < (breach ? 1.06f : 1.18f);
            if (breach && frightening) { FrameBreach(LocalPlayer.ViewCamera, age); return; }
            EndBreach();
            scareLight.enabled=frightening;
            if(!frightening)return;
            scareLight.color=new Color(1,.28f,.12f);
            var cam=LocalPlayer.ViewCamera.transform;
            var rot=Quaternion.LookRotation(-cam.forward,cam.up);
            killer.gameObject.SetActive(true);
            killer.localScale=killerScale;
            killer.rotation=rot*Quaternion.Euler(0,0,Mathf.Sin(age*26)*4);
            killer.position=cam.position+cam.forward*Mathf.Lerp(2.2f,.83f,Mathf.SmoothStep(0,1,age/.32f))-killer.up*1.91f;
            scareLight.transform.position=cam.position+cam.up*.18f;
            scareLight.intensity=2.5f+3*Mathf.Exp(-age*7);
            if(joints!=null){
                joints[8].localRotation=Quaternion.Euler(-62+46*Mathf.SmoothStep(0,1,age/.53f),-15,12);
                joints[2].localRotation=Quaternion.Euler(6,0,12*Mathf.Sin(age*13));
            }
        }
    }
}
