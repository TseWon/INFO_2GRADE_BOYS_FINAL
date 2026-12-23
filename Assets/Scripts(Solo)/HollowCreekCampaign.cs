using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowCreek
{
    [DefaultExecutionOrder(-50)]
    public sealed partial class HollowCreekCampaign : MonoBehaviour
    {
        public int sceneNumber = 1;
        public SnowFirstPerson player;
        public HollowCreekHud hud;
        public SoloCinematicSlot openingCinematic, finalEscapeCinematic;
        public SoloCinematicSlot chaseCinematic;
        public Transform start, upperSpawn, prisonSpawn, ventSpawn, endingSpawn;
        public GameObject[] labLeaves;
        public GameObject upperProps, prisonProps, passageBarrier, prisonBarrier, lowerLabDoor, sealDoor, collapsedExit;
        public Transform lift, cable, monster;
        public Transform[] teammates, chaseRoute, ventRoute, collapsePieces;
        public float rescueWindow = 2.5f;
        public float chaseSpeed = 3.7f;
        public HollowCreekRules Rules => HollowCreekSession.Rules;
        public bool Busy { get; private set; }
        public float PursuerDistance { get; private set; } = 30;
        public float ChaseProgress => pursuit;
        public float RescueRemaining => rescueRemaining;
        HollowCreekAtmosphere atmosphere;
        HollowCreekSpeech speech;
        SlidingPuzzle sliding;
        float rescueRemaining, pursuit, subtitleUntil, trauma, nextBang;
        bool loading, deathShown, ventReady;
        Vector3 monsterRestScale;
        string lastObjective;
        public const string Profile = "극비 임무 서류 / 12월 24일\n\n단독으로 시설에 진입해 연구원 N의 행방을 확인하고 PROJECT NULL 기록을 회수하라.\n\n연구자 N · 약리 및 행동 연구부\n시설 폐쇄 연도 1953년\n정문 암호는 폐쇄 연도 네 자리.\n\nJ 기록 열람 · F 장비 교체 · 좌클릭 손전등 전원 (60초) · Shift 달리기 · Space 점프";
        public static readonly string[] Notes = {
            "실험 기록 01 / 피험자 N\n\n신종 약물 투약 후 극심한 폭력성이 나타났다. 여러 명이 붙잡아 겨우 진정시켰으나, 의식을 잃은 뒤에도 근육 경련은 계속됐다.\n\n피험자 명부에서 연구원 N의 서명을 확인했다. 자원 동의서의 날짜는 실종 이틀 뒤였다.",
            "실험 기록 02 / 광과민 반응\n\n새로운 조합을 투약하자 N은 빛을 피하기 시작했다. 항상 어두운 구석에 웅크리고 음식과 물을 거부한다.\n\n강한 빛은 짧은 지연만 유발한다. 격리 장벽을 대신할 수 없다.",
            "실험 기록 03 / 철수 전날\n\n정부 조사단이 접근 중이다. 기록과 연구는 모두 폐쇄한다.\n남은 약물을 한꺼번에 투약해 마지막 반응을 관찰할 것이다.\n\n'아무 일도 일어나지 않을 것이다.'\n그 문장 아래에는 찢긴 손자국만 남아 있다.",
            "시설 충성 서약 / 통신 규정\n\n격리 실패. PROJECT NULL의 피험자는 연구원 N이다. N의 마지막 녹음이 비상 채널에서 반복된다.\n\n우리는 조국의 이름 아래 침묵한다. 별과 줄무늬가 우리를 지켜볼 것이다.\n\n그림을 복원하면 통신실로 가는 문이 열린다.\n철수일: 12월 24일.\n비상 무전 채널은 철수일의 월일 네 자리로 고정한다."
        };
        const string Acrostic = "O — Our nation watches over us.\nP — Preserve the silence below.\nE — Every subject serves the cause.\nN — Nothing leaves this place.\n\n벽에 새겨진 문구: '각 행의 첫 글자가 길을 연다.'";

        void Awake()
        {
            HollowCreekSession.Enter(sceneNumber);
            atmosphere = GetComponent<HollowCreekAtmosphere>();
            speech = GetComponent<HollowCreekSpeech>();
            hud.campaign = this;
            if (teammates != null) foreach (var npc in teammates) if (npc) npc.gameObject.SetActive(false);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var item in root.GetComponentsInChildren<HollowCreekTarget>(true)) {
                if (item.interaction == Interaction.Profile) {
                    item.label = "임무 수첩 조사";
                    var sheet = item.GetComponent<Renderer>();
                    if (sheet) { sheet.enabled = true; sheet.material.color = new Color(.98f,.88f,.62f); }
                }
                if (item.interaction == Interaction.Guide || item.interaction == Interaction.Wounded) item.gameObject.SetActive(false);
            }
            if (sceneNumber == 1) ArrivalMoon.Install(player.viewCamera);
            if (monster != null) { monsterRestScale = monster.localScale; monster.gameObject.SetActive(false); }
        }
        void Start()
        {
            sliding = new SlidingPuzzle(19531224);
            DressRoute();
            if(sceneNumber is 2 or 3) PrepareLabReview();
            if(sceneNumber is 2 or 3) WreckFacility();
            player.minimumY = -15; player.boundary = 230;
            ApplyWorld();
            if (sceneNumber == 1)
            {
                HollowCreekSession.NewGame(); ApplyWorld();
                if(monster)WatchEntrance();
                StartCoroutine(Opening());
            }
            else if (sceneNumber == 2 && Rules.stage == Stage.Lift)
            {

                StartCoroutine(LiftSequence());
            }
            else if (sceneNumber == 3)
            {

                Say("철창 너머에서 낡은 무전기의 잡음이 들린다.", 5);
            }
            else if (sceneNumber == 4)
            {
                StartEscape(true);
            }
            RefreshObjective();
        }
        void ApplyWorld()
        {
            bool upper = Rules.route != Route.Prison;
            if (upperProps != null) upperProps.SetActive(upper);
            if (prisonProps != null) prisonProps.SetActive(!upper);
            if (passageBarrier != null) passageBarrier.SetActive(!Rules.passageOpen);
            if (prisonBarrier != null) prisonBarrier.SetActive(!Rules.passageOpen);
            if (lowerLabDoor != null) lowerLabDoor.SetActive(!Rules.puzzleSolved);
            SetLabDoor();
            if (sealDoor != null) sealDoor.SetActive(Rules.stage == Stage.Vent || Rules.stage == Stage.Sealed);
            if (collapsedExit != null) collapsedExit.SetActive(Rules.stage == Stage.Vent || Rules.stage == Stage.Sealed);
            Transform spawn = start;
            if (sceneNumber == 2 && Rules.route != Route.Undecided && Rules.stage != Stage.Lift) spawn = upper ? upperSpawn : prisonSpawn;
            if (sceneNumber == 3) spawn = upper ? upperSpawn : prisonSpawn;
            if (Rules.stage == Stage.Vent && ventSpawn != null) spawn = ventSpawn;
            if(sceneNumber==3 && Rules.route==Route.Prison && HollowCreekSession.CorridorPose is Pose pose){
                HollowCreekSession.CorridorPose=null;
                player.Teleport(pose.position,Quaternion.Euler(0,pose.rotation.eulerAngles.y,0));
                player.RestorePitch(Mathf.DeltaAngle(0,pose.rotation.eulerAngles.x));
            } else if (spawn != null) player.Teleport(spawn.position, spawn.rotation);
            player.SetCrawling(Rules.stage == Stage.Vent);

            if (sceneNumber == 2 && Rules.stage == Stage.Acrostic && teammates != null)
                for (int i = 2; i < teammates.Length; i++) if (teammates[i] != null) teammates[i].gameObject.SetActive(false);
        }
        bool startled;
        internal float ArrivalTime { get; private set; } = -1;
        internal float ArrivalRoar { get; private set; }
        MarrowVisual watcher;
        readonly Vector3 doorway = new Vector3(0,0,-61.45f);

        void WatchEntrance()
        {
            if (!monster.gameObject.activeSelf)
            {
                monster.localScale=monsterRestScale*1.52f;
                monster.position = new Vector3(-8.24f,.04f,-58.69f);
                FaceTravel(Vector3.back);
                monster.gameObject.SetActive(true);
                watcher = monster.GetComponentInChildren<MarrowVisual>();
                if (watcher) watcher.pursuit = this;
            }

            var offset = player.transform.position-doorway;
            offset.y = 0;
            if (!Busy && !hud.IsOpen && !loading && offset.sqrMagnitude < 7.35f*7.35f)
                StartCoroutine(WindowScare());
        }

        IEnumerator ShatterDome(Vector3 point, Mesh breached)
        {
            MeshFilter panels=null;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if(filter.name.Contains("Hexagonal glass dome panels")) panels=filter;
            if(!panels || !breached) yield break;
            panels.sharedMesh=breached;
            if(panels.TryGetComponent<MeshCollider>(out var shell))shell.sharedMesh=breached;

            var debris=new GameObject("Dome | falling glass");
            var piece=new Mesh{name="Glass splinter"};
            piece.vertices=new[]{new Vector3(-.55f,-.38f,0),new Vector3(.49f,-.29f,0),
                new Vector3(.17f,.72f,0),new Vector3(.02f,-.09f,.056f)};
            piece.triangles=new[]{0,2,1,0,1,3,1,2,3,2,0,3};
            piece.RecalculateNormals();
            var glass=new Material(panels.GetComponent<Renderer>().sharedMaterial);
            glass.color=new Color(.47f,.76f,.93f,.94f);
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor",new Color(.065f,.135f,.19f));
            glass.SetFloat("_Glossiness",.94f);
            var random=new System.Random(479);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            try
            {
                for(int i=0;i<145;i++)
                {
                    float angle=Range(0,Mathf.PI*2);
                    var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.73f,Mathf.Sin(angle)*.68f);
                    var shard=new GameObject("Shard");
                    shard.transform.SetParent(debris.transform,false);
                    shard.transform.position=point+radial*Range(.2f,2.1f)+Vector3.back*.28f;
                    shard.transform.rotation=Quaternion.Euler(Range(0,360),Range(0,360),Range(0,360));
                    float size=i<32?Range(.33f,.86f):Range(.075f,.32f);
                    shard.transform.localScale=new Vector3(size*Range(.26f,.92f),size,size);
                    shard.AddComponent<MeshFilter>().sharedMesh=piece;
                    shard.AddComponent<MeshRenderer>().sharedMaterial=glass;
                    if(i<32){
                        var hit=shard.AddComponent<BoxCollider>();
                        hit.size=new Vector3(.65f,.8f,.075f);
                        Physics.IgnoreCollision(hit,player.GetComponent<CharacterController>());
                    }
                    var rb=shard.AddComponent<Rigidbody>();
                    rb.mass=.03f;
                    rb.linearVelocity=radial*Range(1,5)+new Vector3(Range(-2,2),Range(.3f,6.6f),Range(-8.5f,1));
                    rb.angularVelocity=new Vector3(Range(-8,8),Range(-8,8),Range(-8,8));
                }
                yield return new WaitForSeconds(4);
            }
            finally {Destroy(debris);Destroy(piece);Destroy(glass);}
        }

        // Shared timing for the hand, the torn paint, and the scrape transient.
        internal float ClawDrag => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.69f,ArrivalTime));
        internal Vector3 CornerWrist => new Vector3(-7.73f-.24f*ClawDrag,2.61f-.85f*ClawDrag,-61.47f);

        IEnumerator ScoreCorner()
        {
            var scars=new GameObject("West wall | claw furrows");
            scars.transform.SetParent(transform,false);
            var mat=new Material(Shader.Find("Sprites/Default"));
            scars.AddComponent<PropMaterialLifetime>().owned=mat;
            var lines=new LineRenderer[8];
            for(int i=0;i<lines.Length;i++){
                var line=lines[i]=new GameObject(i%2==0?"Exposed edge":"Gouge").AddComponent<LineRenderer>();
                line.transform.SetParent(scars.transform,false);
                line.sharedMaterial=mat;
                line.useWorldSpace=true;
                line.positionCount=0;
                line.alignment=LineAlignment.TransformZ;
                line.transform.rotation=Quaternion.Euler(0,180,0);
                line.widthCurve=new AnimationCurve(new Keyframe(0,.06f),new Keyframe(.19f,1),new Keyframe(.74f,.72f),new Keyframe(1,0));
                line.widthMultiplier=i%2==0?.046f:.034f;
                line.startColor=line.endColor=i%2==0?new Color(.39f,.42f,.45f):new Color(.045f,.024f,.018f);
            }
            int drawn=0;
            while(drawn<33){
                int end=1+Mathf.FloorToInt(32*ClawDrag);
                for(;drawn<end;drawn++){
                    float u=drawn/32f;
                    for(int i=0;i<lines.Length;i++){
                        int finger=i/2;
                        float x=-7.28f+.112f*finger-.24f*u+.032f*Mathf.Sin(4*u)+.006f*Mathf.Sin(53*u+finger);
                        float y=2.49f-.092f*finger-(.84f+.055f*Mathf.Sin(finger*4))*u;
                        lines[i].positionCount=drawn+1;
                        lines[i].SetPosition(drawn,new Vector3(x+.006f*(i%2),y,-61.132f-.005f*(i%2)));
                    }
                }
                yield return null;
            }
        }


        ParticleSystem PowderEmitter(string label,Vector3 origin,bool vapor)
        {
            var spray=new GameObject(label).AddComponent<ParticleSystem>();
            spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            spray.transform.position=origin;
            var main=spray.main;
            main.loop=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=900;
            main.gravityModifier=vapor?-.11f:.82f;
            var emission=spray.emission;emission.enabled=false;
            var shape=spray.shape;shape.enabled=false;
            var fade=spray.colorOverLifetime;
            fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.53f,.64f,.84f),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.69f,.33f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            var texture=new Texture2D(48,48,TextureFormat.RGBA32,false);
            for(int y=0;y<48;y++)for(int x=0;x<48;x++){
                float d=new Vector2(x-23.5f,y-23.5f).magnitude/24;
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(1-Mathf.Clamp01(d),1.6f)));
            }
            texture.Apply(false,true);
            var material=new Material(Shader.Find("Sprites/Default")){mainTexture=texture};
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
            if(vapor){
                var grow=spray.sizeOverLifetime;
                grow.enabled=true;
                grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.13f,1,1));
            }
            spray.Play();
            Destroy(spray.gameObject,2);Destroy(material,2);Destroy(texture,2);
            return spray;
        }

        void KickSnow(Vector3? palm=null)
        {
            bool hand=palm.HasValue;
            var spray=PowderEmitter(hand?"Hand impact powder":"Roof | snow kicked from eaves",
                palm??new Vector3(-4.5f,5.55f,-60.9f),false);
            var rng=new System.Random(618);
            float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            for(int i=0;i<(hand?390:820);i++){
                bool mist=i<(hand?56:115);
                var foot=i%2==0?new Vector3(-5.03f,5.29f,-60.96f):new Vector3(-3.94f,5.53f,-60.72f);
                if(hand)foot=palm.Value;
                float speed=(mist?.58f:1)*(hand?.78f:1);
                spray.Emit(new ParticleSystem.EmitParams{
                    position=foot+new Vector3(R(-.34f,.34f),.06f,R(-.22f,.2f)),
                    velocity=new Vector3(R(-5.8f,4.2f),R(1.4f,6.25f),hand?R(-4,4):R(-7.1f,-.5f))*speed,
                    startSize=mist?R(.62f,1.92f):R(.045f,.21f),
                    startLifetime=mist?R(.46f,.94f):R(.52f,1.56f),
                    startColor=new Color(.72f,.83f,1, mist?.16f:.94f)
                },1);
            }
        }

        void PalmSnow(bool claw)
        {
            var root=new Vector3(-3.25f,0,-63.82f);
            var f=Vector3.ProjectOnPlane(player.transform.position-root,Vector3.up).normalized;
            KickSnow(root+f*(claw?1.55f:1.32f)+Vector3.Cross(f,Vector3.up)*(claw?1.33f:-1.27f));
        }

        IEnumerator FrostBreath()
        {
            if(!DuctMaw)yield break;
            var vapor=PowderEmitter("Roar | condensation",DuctMaw.position,true);
            var rng=new System.Random(306);
            float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            int emitted=0;
            for(float t=0;t<.88f && DuctMaw;t+=Time.deltaTime){
                // Fast initial jet breaks into two slower billows, clear of the eyes.
                int count=Mathf.RoundToInt(56*Mathf.Min(1,t/.18f)+90*t);
                while(emitted<count){
                    float side=emitted++%2==0?1:-1;
                    float force=1-.55f*t;
                    vapor.Emit(new ParticleSystem.EmitParams{
                        position=DuctMaw.position+DuctMaw.forward*.065f,
                        velocity=(DuctMaw.forward*R(1.95f,3.15f)+DuctMaw.right*side*R(.2f,1.33f)+Vector3.up*R(-.67f,.21f))*force,
                        startSize=R(.62f,1.48f),startLifetime=R(.51f,.94f),
                        startColor=new Color(.78f,.88f,1,R(.045f,.105f)*force)
                    },1);
                }
                yield return null;
            }
        }
        IEnumerator WindowScare()
        {
            startled = Busy = player.InputBlocked = true;
            hud.SetCinematicHidden(true);
            bool third = player.thirdPerson;
            player.SetThirdPerson(false);
            var lens = player.viewCamera;
            var view = lens.transform;
            var startLook = view.rotation;
            var anchor = view.localPosition;
            player.DuctCameraLocked=true;
            var rim=new GameObject("Dome reflection").AddComponent<Light>();
            rim.range=6;rim.color=new Color(.53f,.76f,1);rim.intensity=0;
            float fov = lens.fieldOfView;
            var driver = monster.GetComponentInChildren<ProjectNullAnimationDriver>();
            var sound = view.gameObject.AddComponent<AudioSource>();
            sound.spatialBlend = 0;
            var rush = Resources.Load<AudioClip>("D9/GraspRush");
            var howl = Resources.Load<AudioClip>("D9/MarrowShriek");
            var strike = Resources.Load<AudioClip>("D9/DuctClaw");
            var thud = Resources.Load<AudioClip>("D9/DuctFoot");
            var crash = Resources.Load<AudioClip>("D9/DuctCaveIn");
            var shatter = Resources.Load<AudioClip>("D9/DomeFracture");
            var scratch = Resources.Load<AudioClip>("D9/CornerRake");
            var steps=new[]{Resources.Load<AudioClip>("D9/SnowStamp0"),Resources.Load<AudioClip>("D9/SnowStamp1")};
            float stepAge=1,stepStrength=0;
            var breached = Resources.Load<Mesh>("D9/BreachedDome");
            var peek = monster.position;
            var outside = new Vector3(-8.79f,.04f,-62.36f);
            var bend = new Vector3(-8.56f,.04f,-65.68f);
            var stop = new Vector3(-3.25f,0,-63.82f);
            stop.y = .04f;
            var roof = new Vector3(-4.24f,5.28f,-59.96f);
            var glass = new Vector3(-2.7f,11.2f,-55.25f);
            float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            Vector3 Arc(Vector3 a,Vector3 b,float u,float h) =>
                Vector3.Lerp(a,b,u)+Vector3.up*(4*h*u*(1-u));
            bool caught=false, latched=false, kicked=false;
            bool running=false, roaring=false, jumping=false, landed=false, broken=false;
            try
            {
                int nextStep=0;
                bool scratching=false, firstPalm=false, secondPalm=false;
                // Stretch the reveal and approach without slowing the climb or the glass impact.
                for(float elapsed=0;elapsed<13.53f;elapsed+=Time.deltaTime)
                {
                    float t=elapsed<1.55f ? .48f*elapsed/1.55f :
                        elapsed<3.55f ? Mathf.Lerp(.48f,1.06f,(elapsed-1.55f)/2f) :
                        elapsed<6.5f ? Mathf.Lerp(1.06f,2.08f,(elapsed-3.55f)/2.95f) : elapsed-4.42f;
                    ArrivalTime=t;
                    if(!scratching && t>=.42f){
                        scratching=true;
                        StartCoroutine(ScoreCorner());
                        if(scratch)sound.PlayOneShot(scratch,.54f);
                    }
                    if(!firstPalm && t>=1.92f){firstPalm=true;PalmSnow(true);if(thud)sound.PlayOneShot(thud,.71f);}
                    if(!secondPalm && t>=1.97f){secondPalm=true;PalmSnow(false);if(strike)sound.PlayOneShot(strike,.73f);}
                    stepAge+=Time.deltaTime;
                    if(nextStep<7 && elapsed>=2.18f+.58f*nextStep){
                        stepAge=0;
                        stepStrength=.32f+.102f*nextStep;
                        var footstep=steps[nextStep%2];
                        if(footstep)sound.PlayOneShot(footstep,stepStrength);
                        nextStep++;
                    }
                    float run = Mathf.InverseLerp(1.06f,1.91f,t);
                    float turn = Ease(3.36f,3.78f,t);

                    float vault = Mathf.InverseLerp(5.98f,6.96f,t);
                    ArrivalRoar = Ease(1.98f,2.15f,t)*(1-Ease(3.1f,3.45f,t));
                    if (t<1.06f)
                    {
                        monster.position=Vector3.Lerp(peek,outside,Ease(.48f,1.06f,t));
                        FaceTravel(Vector3.Lerp(Vector3.back,bend-outside,Ease(.8f,1.06f,t)),100);
                    }
                    else if(t<3.72f)
                    {
                        if(!running && t>1.86f){running=true;if(rush)sound.PlayOneShot(rush,.43f);}
                        // Sweep around the outside of the left corner, staying on the snow.
                        float u=run*run*(3-2*run);
                        var a=Vector3.Lerp(outside,bend,u);
                        var b=Vector3.Lerp(bend,stop,u);
                        monster.position=Vector3.Lerp(a,b,u)
                            -Vector3.up*(.82f*Ease(1.77f,1.95f,t)*(1-Ease(3.17f,3.45f,t))+.35f*Mathf.Sin(turn*Mathf.PI));
                        var forward=Vector3.Slerp(b-a,view.position-monster.position,Ease(1.61f,1.91f,t));
                        FaceTravel(Vector3.Slerp(forward,Vector3.forward,turn),540);
                        if(!roaring && t>=2.01f){
                            roaring=true;
                            StartCoroutine(FrostBreath());
                            if(driver)driver.PlayRoar();
                            if(howl){
                                sound.PlayOneShot(howl,1.18f);
                                var echo=view.gameObject.AddComponent<AudioSource>();
                                echo.clip=howl;echo.pitch=.72f;echo.volume=.48f;
                                echo.PlayDelayed(.074f);
                                Destroy(echo,howl.length/.72f+.3f);
                            }
                            Impact(.63f);
                        }
                    }
                    else
                    {
                        // Hold the shoulders below the eaves until each wrist has caught the lip.
                        if(!jumping){jumping=true;if(strike)sound.PlayOneShot(strike,.57f);}
                        var basePoint=new Vector3(-4.45f,.10f,-63.02f);
                        var hang=new Vector3(-4.45f,1.22f,-62.7f);
                        var mantle=new Vector3(-4.45f,3.52f,-62.03f);
                        var crouch=new Vector3(-4.45f,4.48f,-60.39f);
                        if(t<4.08f)
                            monster.position=Vector3.Lerp(stop,basePoint,Ease(3.72f,4.08f,t));
                        else if(t<4.54f)
                            monster.position=Vector3.Lerp(basePoint,hang,Ease(4.08f,4.54f,t));
                        else if(t<5.14f)
                            monster.position=Vector3.Lerp(hang,mantle,Ease(4.54f,5.14f,t));
                        else if(t<5.76f){
                            monster.position=Vector3.Lerp(mantle,crouch,Ease(5.14f,5.69f,t));
                            monster.position-=Vector3.up*.32f*Ease(5.57f,5.76f,t);
                        }
                        else if(t<5.98f)
                            monster.position=Vector3.Lerp(crouch-Vector3.up*.32f,roof,Mathf.Pow(Mathf.InverseLerp(5.76f,5.98f,t),2));
                        else monster.position=Arc(roof,glass,vault,2.74f);
                        FaceTravel(Vector3.Lerp(Vector3.forward,glass-roof,Ease(5.34f,5.97f,t)),410);
                        if(!caught && t>=4.12f){caught=true;if(strike)sound.PlayOneShot(strike,.87f);}
                        if(!latched && t>=4.35f){latched=true;if(thud)sound.PlayOneShot(thud,.72f);}
                        if(!landed && t>=5.34f){landed=true;if(thud)sound.PlayOneShot(thud,.81f);}
                        if(!kicked && t>=5.94f){
                            kicked=true;
                            KickSnow();
                            if(thud)sound.PlayOneShot(thud,.98f);
                            if(rush)sound.PlayOneShot(rush,.39f);
                        }

                        if(t>=6.96f){
                            if(!broken){
                                broken=true;
                                StartCoroutine(ShatterDome(glass,breached));
                                if(shatter)sound.PlayOneShot(shatter,.92f);
                                if(crash)sound.PlayOneShot(crash,.34f);
                                Impact(.32f);
                            }
                            float drop=Mathf.InverseLerp(6.96f,7.44f,t);
                            monster.position=glass+Vector3.forward*(drop*3)+Vector3.down*(drop*drop*6);
                        }
                    }
                    float wide=Ease(3.38f,5.61f,t)*(1-Ease(8.42f,9.11f,t));
                    view.localPosition=anchor;
                    view.position+=new Vector3(0,4.66f,-2.95f)*wide;
                    view.position+=new Vector3(1.9f,1.4f,0)*Ease(3.4f,4.86f,t)*(1-Ease(5.53f,6.8f,t));
                    rim.transform.position=monster.position+new Vector3(1.1f,2.3f,-1.6f);
                    rim.intensity=wide*(2.1f+7*Mathf.Exp(-13*Mathf.Abs(t-6.98f)));
                    var focus=monster.position+Vector3.up*(3.12f-1.14f*wide);
                    focus=Vector3.Lerp(new Vector3(-8.08f,2.76f,-61.3f),focus,Ease(.58f,1.06f,t));
                    float brace=Ease(1.76f,1.96f,t)*(1-Ease(3.16f,3.49f,t));
                    focus=Vector3.Lerp(focus,stop+Vector3.up*1.95f,brace);
                    if(t>6.96f)focus=glass+Vector3.up*(1-2.1f*Ease(7.06f,8.30f,t));
                    if(t>=6.96f)rim.transform.position=glass+new Vector3(.3f,1,-3);
                    var look=Quaternion.LookRotation(focus-view.position);
                    float pulse=stepStrength*Mathf.Exp(-12*stepAge)*Mathf.Sin(34*stepAge);
                    view.position-=Vector3.up*(.048f*pulse);
                    look*=Quaternion.Euler(.83f*pulse,0,(nextStep%2==0?1:-1)*.38f*pulse);
                    float shake=ArrivalRoar*(.52f+2.2f*Mathf.Exp(-8*Mathf.Max(0,t-2.07f)));
                    if(t>=5.96f)shake+=.94f*Mathf.Exp(-9*(t-5.96f));
                    if(t>=6.96f)shake+=2.65f*Mathf.Exp(-5.8f*(t-6.96f));
                    look*=Quaternion.Euler(shake*Mathf.Sin(t*53),shake*Mathf.Cos(t*41),shake*Mathf.Sin(t*33));
                    view.rotation=Quaternion.Slerp(startLook,look,Ease(0,.33f,t)*(1-Ease(8.42f,9.11f,t)));
                    float framing=fov-29*Ease(0,.32f,t)*(1-Ease(.68f,1.22f,t))-14*Ease(4.08f,5.1f,t)*(1-Ease(8.42f,9.11f,t));
                    lens.fieldOfView=Mathf.Lerp(framing,32,ArrivalRoar);
                    yield return null;
                }
            }
            finally
            {
                ArrivalRoar=0;
                if(monster)monster.gameObject.SetActive(false);
                if(sound)Destroy(sound,2f);
                if(rim)Destroy(rim.gameObject);
                if(lens){lens.fieldOfView=fov;view.rotation=startLook;view.localPosition=anchor;}
                if(player)player.DuctCameraLocked=false;
                if(player){player.SetThirdPerson(third);player.InputBlocked=false;}
                Busy=false;
                if(hud)hud.SetCinematicHidden(false);
            }
        }

        void DressRoute(){
            void Place(GameObject model,Vector3 center,Vector3 size,float yaw){
                if(!model)return;
                var mount=new GameObject(model.name+" mount").transform;
                model.transform.SetParent(mount,false);
                model.transform.Rotate(Vector3.up,yaw,Space.World);
                var parts=model.GetComponentsInChildren<Renderer>();
                var b=parts[0].bounds;
                foreach(var r in parts)b.Encapsulate(r.bounds);
                model.transform.position-=b.center;
                mount.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
                mount.position=center;
            }
            if(sceneNumber==1){
                var plant=Instantiate(Resources.Load<GameObject>("D9/DistantPlant"));
                var silhouette=new Material(Resources.Load<Shader>("D9/PlantSilhouette"));
                plant.AddComponent<PropMaterialLifetime>().owned=silhouette;
                foreach(var r in plant.GetComponentsInChildren<Renderer>()){
                    if(r.name.StartsWith("Sphere"))r.gameObject.SetActive(false);
                    r.sharedMaterial=silhouette;
                }
                Place(plant,new Vector3(-69,16,37),new Vector3(21,36,21),0);
                Place(ReviewedProps.Create("ShatteredLamp",null),new Vector3(0,3.95f,-61.48f),new Vector3(1.6f,.43f,.34f),0);
                foreach(int sign in new[]{-1,1}){
                    var side=new GameObject("Snow boundary").AddComponent<BoxCollider>();
                    side.center=new Vector3(sign*31,2,-65);side.size=new Vector3(1,12,130);
                    var end=new GameObject("Snow boundary").AddComponent<BoxCollider>();
                    end.center=new Vector3(0,2,-65+sign*61);end.size=new Vector3(64,12,1);
                }
                return;
            }
            if(sceneNumber!=2 && sceneNumber!=3)return;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                string n=t.name;
                var pos=t.position;
                if(t.TryGetComponent<TextMesh>(out var text) && System.Text.RegularExpressions.Regex.IsMatch(text.text,"[A-Za-z]{3}"))text.gameObject.SetActive(false);
                // Use authored identifiers even when Unity has combined static mesh bounds.
                if((n.EndsWith("| ceiling") && !n.Contains("hexagonal")) ||
                    n is "Ceiling panel · 7" or "Ceiling panel · 9" or "Ceiling panel · 13" or "Ceiling panel · 20"
                    or "Ceiling panel · 33" or "Ceiling panel · 35" or "Ceiling panel · 40" or "Ceiling panel · 49" or "Ceiling panel · 55")
                    t.gameObject.SetActive(false);
                if(n=="Resin floor tile · 43" || n=="Resin floor tile · 42" || n=="Resin floor tile · 46" ||
                   n=="Ceramic wall tile · 44" || n=="Ceramic wall tile · 45" || n=="Ceramic wall tile · 29" || n=="Ceramic wall tile · 30")
                    t.gameObject.SetActive(false);
                if(n.EndsWith("| lower walkway floor") && t.TryGetComponent<Renderer>(out var walk)){
                    // Replace the combined floor with a recessed slab even in statically batched builds.
                    var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slab.name="Recessed perimeter floor";
                    slab.transform.position=walk.bounds.center+Vector3.down*.11f;
                    slab.transform.localScale=new Vector3(walk.bounds.size.x,.12f,walk.bounds.size.z);
                    slab.GetComponent<Renderer>().sharedMaterial=walk.sharedMaterial;
                    t.gameObject.SetActive(false);
                }
                if(n=="DeconPartition · 32" || n=="Resin floor tile · 32" || n.StartsWith("NextArea · 감옥"))t.gameObject.SetActive(false);
                if((n.StartsWith("B2 Unity-sized") || n.StartsWith("B2 widened cage") || n.StartsWith("B2 experiment room")) && (n.EndsWith("wall 0") || n.EndsWith("outer wall")) &&
                    t.TryGetComponent<MeshRenderer>(out var pane) && pane.bounds.size.x>4)
                    ObservationWindow(pane);
                if(n=="Indicator anchor" && Mathf.Abs(pos.x-94)<.1f && Mathf.Abs(pos.z-1.3f)<.1f)
                    t.position=new Vector3(94,2.72f,2.3f);
                if(n.StartsWith("Sliding ·") && hud.flagPreview){
                    t.position=new Vector3(94,1.65f,2.38f);
                    t.rotation=Quaternion.Euler(0,0,180);t.localScale=new Vector3(3.4f,1.79f,.075f);
                    var flag=new Material(Resources.Load<Material>("D9/Sleeve"));
                    flag.mainTextureScale=Vector2.one;flag.mainTextureOffset=Vector2.zero;flag.color=Color.white;flag.mainTexture=hud.flagPreview;
                    t.GetComponent<Renderer>().sharedMaterial=flag;t.gameObject.AddComponent<PropMaterialLifetime>().owned=flag;
                }
                if(!t.parent)continue;
                string parent=t.parent.name;
                if(parent=="CASE 2 search objects"){
                    if(pos.x>77.3f && pos.x<91)t.position+=new Vector3(-11.5f,0,.5f);
                    if(Mathf.Abs(pos.x-62)<1 && Mathf.Abs(pos.z)<.6f)t.position+=new Vector3(-7.3f,0,1.85f);
                }
                if(pos.x<56 || pos.x>91)continue;
                if(parent=="Laboratory Prop Expansion" && pos.x>77.3f && Mathf.Abs(pos.z)<7)
                    t.gameObject.SetActive(false);
                if(parent=="Laboratory Fixtures & Missing Props" && (n.StartsWith("ModularLabBench") ||
                   n.StartsWith("MobileInstrumentCart") || n.StartsWith("FloorDrain") || n.StartsWith("CleanroomAirFilter")))
                    t.gameObject.SetActive(false);
                if(parent.StartsWith("Lab Props") || parent.StartsWith("LabProps_")){
                    t.position=new Vector3(pos.x,pos.y,8.65f);
                }
                if(parent=="Laboratory Prop Expansion" && n.Contains(" · ") && pos.y<1 && pos.z>6 && pos.x<77){
                    bool meshy=System.Array.Exists(t.GetComponentsInChildren<Transform>(true),child=>child.name.Contains("Meshy"));
                    if(!meshy)t.position=new Vector3(pos.x,pos.y,-8.7f);
                }
            }
            foreach(int side in new[]{-1,1}){
                var center=new Vector3(114.2f,1.35f,side*1.8f);
                Place(ReviewedProps.Create("BentBulkhead",null),center,new Vector3(2.23f,2.7f,.29f),side>0?180:0);
                var barrier=new GameObject("Damaged bulkhead").AddComponent<BoxCollider>();
                barrier.center=center;barrier.size=new Vector3(2.23f,2.7f,.29f);
            }
        }
        // Use the original wall as the collision envelope. Frame the transparent middle band.
        void ObservationWindow(MeshRenderer wall){
            var b=wall.bounds;
            Vector3 axis;
            if(wall.name=="Original wall side panel")axis=Vector3.forward;
            else if(wall.name.StartsWith("B2 Unity-sized")){
                float sign=(b.center.x-106)*b.center.z>0?-1:1;
                axis=new Vector3(5.4f,0,sign*2.35f).normalized;
            }else axis=Vector3.right;
            float length=axis==Vector3.forward?b.size.z:Mathf.Abs(axis.z)>.01f?5.9f:b.size.x;
            var frame=new GameObject("Observation window").transform;
            frame.position=new Vector3(b.center.x,0,b.center.z);
            frame.rotation=Quaternion.FromToRotation(Vector3.right,axis);
            var glass=new Material(Resources.Load<Material>("D9/Sleeve"));
            glass.mainTexture=null;glass.color=new Color(.44f,.72f,.8f,.18f);
            glass.SetFloat("_Mode",2);glass.SetInt("_SrcBlend",5);glass.SetInt("_DstBlend",10);
            glass.SetInt("_ZWrite",0);glass.EnableKeyword("_ALPHABLEND_ON");glass.renderQueue=3000;
            frame.gameObject.AddComponent<PropMaterialLifetime>().owned=glass;
            void Section(float x,float y,float w,float h,float thickness,Material mat){
                var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.GetComponent<Collider>().enabled=false;
                o.transform.SetParent(frame,false);o.transform.localPosition=new Vector3(x,y,0);
                o.transform.localScale=new Vector3(w,h,thickness);o.GetComponent<Renderer>().sharedMaterial=mat;
            }
            wall.enabled=false;
            Section(0,.45f,length,.9f,.3f,wall.sharedMaterial);
            Section(0,3.25f,length,1.1f,.3f,wall.sharedMaterial);
            Section(0,1.8f,length,1.8f,.035f,glass);
            int panes=Mathf.CeilToInt(length/2.6f);
            var metal=Resources.Load<Material>("D9/Sleeve");
            for(int i=0;i<=panes;i++)Section(length*((float)i/panes-.5f),1.8f,.095f,1.8f,.17f,metal);
            foreach(float y in new[]{.9f,2.7f})Section(0,y,length,.075f,.32f,metal);
        }
        void Update()
        {
            if(sceneNumber==1 && !startled && monster && !loading) WatchEntrance();
            if (loading) return;
            if(sceneNumber==2 && Rules.route==Route.Prison && Rules.passageOpen && !Busy && !hud.IsOpen && player.transform.position.x<117.5f){
                HollowCreekSession.CorridorPose=new Pose(player.transform.position,player.viewCamera.transform.rotation);
                Load(3);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape) && !Busy && Rules.stage != Stage.Ending && Rules.stage != Stage.Dead) hud.Pause();
            if (Input.GetKeyDown(KeyCode.J) && !hud.IsOpen && !Busy && !InPursuit && Rules.stage!=Stage.Sealed && Rules.stage!=Stage.Dead && Rules.stage!=Stage.Ending) hud.Journal(Rules);
            player.InputBlocked = Busy || hud.IsOpen || Rules.stage == Stage.Dead || Rules.stage == Stage.Ending || Rules.stage == Stage.Rescue;
            if(duct && escape){ UpdateBendAlarms(); MixVentMusic(); }
            if (hud.Paused) return;
            trauma = Mathf.MoveTowards(trauma, 0, Time.deltaTime * .65f); hud.Flash(trauma);
            if (Time.time > subtitleUntil) hud.Subtitle("");
            if (Rules.stage == Stage.Rescue && !Busy && rescueRemaining > 0)
            {
                rescueRemaining = Mathf.Max(0, rescueRemaining - Time.deltaTime);
                hud.Rescue(rescueRemaining, rescueWindow);
                if (Input.GetKeyDown(KeyCode.X)) ResolveRescue(true);
                else if (rescueRemaining <= 0) ResolveRescue(false);
            }
            if (!Busy && !hud.IsOpen && InPursuit) {
                if(escape) EscapeTick(); else UpdatePursuit();
            }
            if(escape && Rules.stage==Stage.Sealed && (remaining-=Time.deltaTime)<=0) Die();
            RefreshObjective();
            UpdateInteraction();
        }
        bool InPursuit => Rules.stage == Stage.Chase || Rules.stage == Stage.Vent;
        void UpdateInteraction()
        {
            hud.SetPrompt("");
            if (Busy || hud.IsOpen || Rules.stage == Stage.Rescue || Rules.stage == Stage.Dead || Rules.stage == Stage.Ending) return;
            var cam = player.viewCamera;
            if(escape && InPursuit && NearbyTrip() is TripSwitch trip){
                hud.SetPrompt("E  비상 철창 내리기");
                if(Input.GetKeyDown(KeyCode.E))PullTrip(trip);
                return;
            }
            if(Rules.stage==Stage.Chase && NearRelay){
                hud.SetPrompt("E  비상 전원 차단기 올리기");
                if(Input.GetKeyDown(KeyCode.E))PowerRelay();
                return;
            }
            // Third-person places the camera up to 2.8 m behind the player.
            // Preserve the player's 3.5 m interaction reach by compensating for
            // that camera offset instead of forcing the player into the target.
            float interactionDistance = player.thirdPerson ? 6.3f : 3.5f;
            Collider focused = null;
            float focusedDistance = float.MaxValue;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, interactionDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                focused = hit.collider;
                focusedDistance = hit.distance;
            }

            // Several scene targets use a very thin marker collider. Keep the
            // crosshair interaction precise, but allow a small amount of aim
            // tolerance so a visible marker does not feel unresponsive.
            foreach (var candidate in Physics.SphereCastAll(cam.transform.position, .25f, cam.transform.forward,
                         interactionDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                var candidateDocument = candidate.collider.GetComponentInParent<HollowCreekDocument>();
                var candidateTarget = candidate.collider.GetComponentInParent<HollowCreekTarget>();
                if ((candidateDocument == null || !candidateDocument.Available) &&
                    (candidateTarget == null || !candidateTarget.Available)) continue;
                if (candidate.distance >= focusedDistance) continue;
                if (Physics.Linecast(cam.transform.position, candidate.point, out var barrier, ~0, QueryTriggerInteraction.Ignore)
                    && barrier.collider != candidate.collider) continue;
                focused = candidate.collider;
                focusedDistance = candidate.distance;
            }

            if (focused == null) return;
            var document = focused.GetComponentInParent<HollowCreekDocument>();
            if (document != null && document.Available)
            {
                hud.SetPrompt("E  " + document.interactionLabel);
                if (Input.GetKeyDown(KeyCode.E)) document.Use();
                return;
            }
            var target = focused.GetComponentInParent<HollowCreekTarget>();
            if (target == null || !target.Available) return;
            hud.SetPrompt("E  " + (target.interaction==Interaction.Entrance ? (Rules.stage==Stage.Entrance?"연구소 문 열기":"비밀번호 누르기") : target.label));
            if (Input.GetKeyDown(KeyCode.E)) target.Use();
        }
        public bool IsAvailable(HollowCreekTarget target)
        {
            if (loading || Rules.stage == Stage.Dead || Rules.stage == Stage.Ending) return false;
            // The original scene also contains exit markers for the retired chase layout.
            if (escape && (target.interaction == Interaction.Exit || target.interaction == Interaction.Vent ||
                target.interaction == Interaction.SealDoor) && !target.transform.IsChildOf(escape)) return false;
            if (target.route != Route.Undecided && target.route != Rules.route) return false;
            switch (target.interaction)
            {
                case Interaction.Profile: return Rules.stage == Stage.Arrival;
                case Interaction.Entrance: return Rules.stage == Stage.Arrival || Rules.stage == Stage.Entrance;
                case Interaction.Lift: return Rules.stage == Stage.Lift;
                case Interaction.Acrostic: return Rules.stage == Stage.Acrostic && !Rules.passageOpen;
                case Interaction.WeakWall: return Rules.stage == Stage.WeakWall && !Rules.passageOpen;
                case Interaction.NextArea: return Rules.passageOpen && sceneNumber == 2;
                case Interaction.Wounded: return Rules.stage == Stage.WeakWall && !Rules.passageOpen;
                case Interaction.Digits: return Rules.stage == Stage.Search && Rules.route == Route.Upper;
                case Interaction.Sliding: return Rules.stage == Stage.Search && Rules.route == Route.Prison;
                case Interaction.Radio: return Rules.stage == Stage.Search || Rules.stage == Stage.Radio;
                case Interaction.SealDoor: return Rules.stage == Stage.Chase;
                case Interaction.Vent: return Rules.stage == Stage.Sealed && ventReady;
                case Interaction.Exit: return !duct && Rules.stage == Stage.Vent;
                case Interaction.Cabinet: return sceneNumber == 3 && !Rules.cabinetOpened;
                default: return sceneNumber == 3 || target.interaction == Interaction.Guide;
            }
        }
        public bool IsAvailable(HollowCreekDocument document)
        {
            if (document == null || loading || Busy || InPursuit || hud.IsOpen) return false;
            if (Rules.stage == Stage.Rescue || Rules.stage == Stage.Dead || Rules.stage == Stage.Ending) return false;
            if (sceneNumber < document.minimumScene || sceneNumber > document.maximumScene) return false;
            return document.route == Route.Undecided || document.route == Rules.route;
        }
        public void ReadDocument(HollowCreekDocument document)
        {
            if (!IsAvailable(document)) return;
            hud.ResearchDocument(document.heading, document.metadata, document.pages);
        }
        public void Interact(HollowCreekTarget target)
        {
            if (Busy || hud.IsOpen || !IsAvailable(target)) return;
            switch (target.interaction)
            {
                case Interaction.Profile: Rules.ReadProfile(); hud.Document("극비 · 단독 조사 명령", Profile); break;
                case Interaction.Entrance:
                    if(sceneNumber==1 && monster && !startled){StartCoroutine(WindowScare());break;}
                    if (Rules.stage == Stage.Entrance) LoadLaboratory();
                    else if (!Rules.profileRead) Say("군용차 앞 임무 수첩을 먼저 읽으세요.");
                    else hud.Keypad("연구소 출입 인증", "힌트: 연구자 프로필에 기록된 시설 폐쇄 연도.\n프로필은 J 키로 다시 읽을 수 있습니다.", true, Rules.UnlockEntrance);
                    break;
                case Interaction.Lift: StartCoroutine(LiftSequence()); break;
                case Interaction.Acrostic: hud.Keypad("잠긴 정비실 · 벽면 서약", Acrostic, false, Rules.OpenPassage); break;
                case Interaction.WeakWall: StartCoroutine(BreakWall()); break;
                case Interaction.Wounded: hud.Document("움직일 수 없는 동료", "콜: 갈비뼈가… 숨을 쉴 수가 없어. 먼저 나갈 길을 찾아.\n\n옆의 동료는 이미 숨을 멈췄다. 철창 옆 벽에는 깊은 균열이 나 있다."); break;
                case Interaction.NextArea: Load(3); break;
                case Interaction.Digits:
                    hud.Keypad("연구실 전원 복구", "켜진 막대의 개수를 다음 숫자로 적으세요.\n시설 메모: 이 표시기의 7은 왼쪽 위 막대도 켜집니다.\n화면에 실제로 켜진 막대를 기준으로 세세요.", true, Rules.SolveDigits, true); break;
                case Interaction.Sliding: hud.Sliding(sliding, () => { Rules.SolveSliding(sliding.Tiles); AfterPuzzle(); }); break;
                case Interaction.Cabinet: StartCoroutine(CabinetScare()); break;
                case Interaction.Radio:
                    if (!Rules.puzzleSolved) { Say("통신 전원이 끊겼습니다. 연구실 잠금장치를 먼저 해결하세요."); return; }
                    if (!Rules.HasNote(3)) { Say("채널 규정이 필요합니다. 시설 충성 서약 문서를 찾아보세요."); return; }
                    hud.Keypad("노트북 옆 비상 무전기", "채널 네 자리를 입력하세요.\n힌트: 시설 충성 서약의 '통신 규정'.", true, answer => { radioEntered = Rules.TuneRadio(answer); return radioEntered; }); break;
                case Interaction.SealDoor:
                    if (Rules.Seal()) StartCoroutine(SealSequence()); break;
                case Interaction.Vent:
                    if(escape && Rules.EnterVent()){RestoreLighting();Load(4);break;}
                    if (Rules.EnterVent()) { player.Teleport(ventSpawn.position, ventSpawn.rotation); player.SetCrawling(true); BeginPursuit(true); Say("환풍구 안에서는 자동으로 몸을 낮춥니다. 빛이 보이는 출구로 이동하세요.", 7); } break;
                case Interaction.Exit: if (!duct && Rules.Escape()) StartCoroutine(Ending()); break;
                case Interaction.Guide: Say(Rules.route == Route.Upper ? "리드: 문서부터 읽어. 숫자의 값이 아니라 표시기에 켜진 막대를 세는 거야." : "밀러: 통신 규정은 벽에 붙은 서약서에 있을 거야."); break;
                default:
                    int index = (int)target.interaction - (int)Interaction.Note1;
                    if (index >= 0 && index < 4) { Rules.ReadNote(index); hud.Document("연구일지 " + (index + 1), Notes[index]); }
                    break;
            }
        }
        public void AfterPuzzle()
        {
            AudioCue(true);
            if (Rules.stage == Stage.Entrance) { Say("인증 완료. 연구소 문을 여세요.", 7); }
            else if (sceneNumber == 2 && Rules.passageOpen) { if (passageBarrier != null) passageBarrier.SetActive(false); Say("잠금 해제. 열린 통로 끝으로 이동하세요."); }
            else if (sceneNumber == 3 && Rules.stage == Stage.Radio)
            {
                if (lowerLabDoor != null) lowerLabDoor.SetActive(false);
                SetLabDoor();
                // The radio validator is read-only; keypad completion is distinguished by the active objective.
                if (radioEntered) { radioEntered = false; StartCoroutine(RadioSequence()); }
                else { Say("전원 복구. 연구일지를 확인하고 무전 채널을 맞추세요."); }
            }
        }
        bool radioEntered;
        void SetLabDoor() { if (labLeaves != null) foreach (var leaf in labLeaves) if (leaf != null) leaf.SetActive(!Rules.puzzleSolved); }
        // Prefab children cannot be reparented persistently in the editor.
        // The car and its suspension share one coordinate frame during the fall.
        IEnumerator CableBreak(Transform car, TextMesh display, Action<Vector3> moveCab)
        {
            var cam=player.viewCamera;
            var eye=cam.transform;
            var sound=cam.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.spatialBlend=0;
            var strain=Resources.Load<AudioClip>("D9/GrilleStrain");
            var tear=Resources.Load<AudioClip>("D9/GrilleTear");
            var rush=Resources.Load<AudioClip>("D9/GraspRush");
            var crash=Resources.Load<AudioClip>("D9/DuctCaveIn");
            Transform Part(string label,PrimitiveType type,Vector3 at,Vector3 size,Color tint)
            {
                var o=GameObject.CreatePrimitive(type);
                o.name=label;
                o.GetComponent<Collider>().enabled=false;
                o.transform.SetParent(car,false);
                o.transform.localPosition=at;
                o.transform.localScale=size;
                var mat=o.GetComponent<Renderer>().material;
                mat.color=tint;
                mat.SetFloat("_Metallic",.48f);
                o.AddComponent<PropMaterialLifetime>().owned=mat;
                return o.transform;
            }
            var steel=new Color(.43f,.48f,.52f);
            var amber=new Color(1,.55f,.075f);
            var iron=new Color(.12f,.15f,.18f);
            const float rise=StationPanels.RoofRise;
            var high=new Vector3(-.69f,3.43f+rise,-20.79f);
            var low=new Vector3(-.69f,.25f,-20.79f);
            var cut=new Vector3(-.69f,2.57f+rise,-20.79f);
            Part("Ceiling cross member",PrimitiveType.Cube,new Vector3(0,3.44f+rise,-20.79f),new Vector3(3.6f,.19f,.3f),iron);
            Part("Grip rail",PrimitiveType.Cube,new Vector3(.92f,3.22f+rise,-21.22f),new Vector3(1.46f,.09f,.11f),steel);
            foreach(float x in new[]{1.55f,.31f})
                Part("Rail fixing",PrimitiveType.Cube,new Vector3(x,3.37f+rise,-21.22f),new Vector3(.09f,.39f,.11f),iron);
            foreach(var anchor in new[]{high,low}){
                Part("Cable shoe",PrimitiveType.Cylinder,anchor,new Vector3(.38f,.16f,.38f),iron);
                Part("Lock ring",PrimitiveType.Cylinder,anchor+Vector3.up*(anchor==high?-.16f:.16f),new Vector3(.24f,.05f,.24f),amber);
            }
            var strands=new Transform[2,9];
            for(int k=0;k<2;k++)
            for(int i=0;i<9;i++)
                strands[k,i]=Part("Hoist cable",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,i==0?steel:iron);
            void Segment(int k,Vector3 a,Vector3 b){
                var v=b-a;
                var rot=Quaternion.FromToRotation(Vector3.up,v.normalized);
                for(int i=0;i<9;i++){
                    var t=strands[k,i];
                    float offset=i==0?0:.062f;
                    float angle=i*Mathf.PI*.25f;
                    t.localPosition=(a+b)*.5f+rot*new Vector3(offset*Mathf.Cos(angle),0,offset*Mathf.Sin(angle));
                    t.localRotation=rot;
                    float w=i==0?.129f:.024f;
                    t.localScale=new Vector3(w,v.magnitude*.5f,w);
                }
            }
            var spark=new GameObject("Cable arc").AddComponent<Light>();
            spark.transform.SetParent(car,false);spark.transform.localPosition=cut+Vector3.back*.42f;
            spark.range=4;spark.color=new Color(1,.63f,.22f);spark.intensity=0;
            var fill=new GameObject("Inspection light").AddComponent<Light>();
            fill.transform.SetParent(car,false);fill.transform.localPosition=new Vector3(-.25f,2.9f+rise,-22.3f);
            fill.range=4.3f;fill.color=new Color(.7f,.83f,1);fill.intensity=2;
            var sparks=new Transform[22];
            for(int i=0;i<sparks.Length;i++){
                var shard=Part("Wire spark",PrimitiveType.Cube,cut,new Vector3(.008f,.043f+.017f*(i%5),.008f),amber);
                var mat=shard.GetComponent<Renderer>().sharedMaterial;
                mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",amber*4);
                sparks[i]=shard;shard.gameObject.SetActive(false);
            }
            Segment(0,high,cut);
            Segment(1,low,cut);
            fill.intensity=0;
            for(float elapsed=0;elapsed<3;elapsed+=Time.deltaTime){
                moveCab(Vector3.down*Mathf.SmoothStep(0,1.2f,elapsed/2));
                yield return null;
            }
            var initial=eye.position-car.position;
            var facing=eye.rotation;
            float fov=cam.fieldOfView;
            player.DuctCameraLocked=true;
            var start=car.position;
            var actorStart=monster.position;
            var actorRotation=monster.rotation;
            var actorScale=monster.localScale;
            monster.localScale=actorScale*1.15f;
            monster.SetPositionAndRotation(start+new Vector3(-.55f,5.18f+rise,-19.72f),Quaternion.Euler(0,-87,180));
            monster.gameObject.SetActive(true);
            var rig=monster.GetComponentInChildren<MarrowVisual>(true);
            if(rig)rig.liftCar=car;
            const float snap=3.15f,fall=3.74f,land=4.76f;
            bool creak=false,rip=false,wind=false,landed=false;
            float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            for(float t=0;t<land+.82f;t+=Time.deltaTime){
                if(!creak && t>=1.62f){creak=true;if(strain)sound.PlayOneShot(strain,.64f);}
                if(!rip && t>=2.7f){rip=true;if(tear)sound.PlayOneShot(tear,.79f);}
                if(!wind && t>=fall){wind=true;if(rush)sound.PlayOneShot(rush,.77f);}
                if(!landed && t>=land){landed=true;if(crash)sound.PlayOneShot(crash,.95f);trauma=.75f;}
                float free=Mathf.Clamp01((t-fall)/(land-fall));
                float hit=Mathf.Max(0,t-land);
                float recoil=Mathf.Max(0,t-snap);
                float jolt=landed?Mathf.Exp(-hit*5.3f):0;
                car.position=start+Vector3.down*(5.1f*free*free-.13f*jolt*Mathf.Sin(hit*24));
                float reach=Ease(1.15f,1.94f,t);
                float yank=Ease(2.05f,2.94f,t);
                var grip=cut+new Vector3(.46f,.16f,-.31f)*yank;
                var split=Ease(snap,snap+.23f,t);
                var top=Vector3.Lerp(grip,cut+new Vector3(.42f*Mathf.Sin(18*recoil)*Mathf.Exp(-2*recoil),.77f,0),split);
                var tail=Vector3.Lerp(grip,low+new Vector3(.61f,.08f,-.62f),Ease(snap,snap+.74f,t));
                Segment(0,high,top);Segment(1,low,tail);
                // Release both wrists before the leap. Bank the entire body through the arc.
                float push=Ease(snap+.12f,snap+.32f,t);
                float leap=Mathf.Clamp01((recoil-.32f)/.65f);
                float bank=Ease(.01f,.65f,leap);
                monster.rotation=Quaternion.AngleAxis(65*bank-9*push*(1-bank),Vector3.forward)*
                    Quaternion.Euler(0,-87+30*bank,180);
                if(rig){
                    rig.liftTime=t;
                    float creep=Ease(0,1.26f,t);
                    rig.liftHead=new Vector3(.45f-.19f*yank+.06f*Mathf.Sin(t*5),
                        4.19f-.23f*creep+.045f*Mathf.Sin(t*4)-.12f*yank+.14f*split,-21.37f-.62f*creep);
                    rig.liftHead+=new Vector3(-.13f*push+1.25f*(1-Mathf.Pow(1-leap,3)),
                        -.27f*push+.33f*Mathf.Sin(Mathf.PI*leap)-.84f*leap*leap,-3.75f*leap);
                    rig.liftRelease=Ease(snap+.20f,snap+.38f,t);
                    rig.liftHand=Vector3.Lerp(new Vector3(-.72f,3.22f+rise,-21.55f),grip,reach)+new Vector3(.96f,.17f,0)*split;
                }
                if(leap>=1 && monster.gameObject.activeSelf)monster.gameObject.SetActive(false);
                if(t>=snap)display.text="!";
                spark.intensity= t>=snap?11*Mathf.Exp(-recoil*17):0;
                fill.intensity=landed?.45f:2*Ease(0,.55f,t)-free*1.3f;
                for(int i=0;i<sparks.Length;i++){
                    var shard=sparks[i];
                    bool on=t>=snap && recoil<.22f+i%6*.042f;
                    if(shard.gameObject.activeSelf!=on)shard.gameObject.SetActive(on);
                    if(!on)continue;
                    var velocity=new Vector3(Mathf.Cos(i*2.4f)*(1.1f+i%5*.63f),Mathf.Sin(i*2.4f)*(1.4f+i%7*.4f),-.35f-i%4*.39f);
                    shard.localPosition=grip+velocity*recoil+Vector3.down*(6*recoil*recoil);
                    shard.localRotation=Quaternion.FromToRotation(Vector3.up,velocity+Vector3.down*12*recoil);
                }
                float sway=landed?jolt:free*.31f+(t>=snap?.18f*Mathf.Exp(-recoil*8):0);
                float pan=Ease(0,1.07f,t);
                var focus=new Vector3(.02f+.48f*Mathf.Sin(leap*Mathf.PI),2.94f+rise-.14f*yank-(1.24f+rise)*Ease(snap+.46f,land,t),-20.74f);
                var pos=Vector3.Lerp(initial,new Vector3(.04f,1.67f,-24.58f),pan);
                pos+=new Vector3(.105f*Mathf.Sin(49*t),.15f*Mathf.Sin(67*t)-.26f*jolt,.09f*Mathf.Cos(51*t))*sway;
                eye.position=car.position+pos;
                eye.rotation=Quaternion.Slerp(facing,Quaternion.LookRotation(focus-pos),pan)*
                    Quaternion.Euler(7*sway*Mathf.Sin(t*43)+10*jolt,3*sway*Mathf.Sin(t*64),sway*8*Mathf.Cos(t*35)-4*free);
                cam.fieldOfView=Mathf.Lerp(fov,53,pan)+free*14-6*jolt;
                yield return null;
            }
            if(rig)rig.liftCar=null;
            monster.gameObject.SetActive(false);
            monster.SetPositionAndRotation(actorStart,actorRotation);monster.localScale=actorScale;
            cam.fieldOfView=fov;
            player.DuctCameraLocked=false;
            Destroy(sound,2.6f);
        }

        IEnumerator LiftSequence()
        {
            if (!Rules.StartLift()) yield break;
            Busy = true; player.InputBlocked = true;
            Say("지하 격리 구역으로 내려간다.", 2);
            if(lift)lift.gameObject.SetActive(false);
            if(cable)cable.gameObject.SetActive(false);
            foreach(var target in GetComponentsInChildren<HollowCreekTarget>(true))
                if(target.interaction==Interaction.Lift)target.gameObject.SetActive(false);

            var car=StationPanels.CreateCar(HollowCreekSession.CarHeight,out _,out var display,out _,out _,out _);
            display.text="B"+HollowCreekSession.CarFloor+" ▼";
            // Keep the full-size moving interior clear of both static shaft floors.
            var origin=new Vector3(175,0,22.4f);
            var boarding=HollowCreekSession.BoardingPose ??
                new Pose(new Vector3(.12f,.12f,-22.55f),Quaternion.Euler(2,-12,0));
            HollowCreekSession.BoardingPose=null;
            var facing=Quaternion.Euler(0,boarding.rotation.eulerAngles.y,0);
            void MoveCab(Vector3 offset)
            {
                car.position=origin+offset;
                player.Teleport(car.position+boarding.position,facing);
                player.RestorePitch(Mathf.DeltaAngle(0,boarding.rotation.eulerAngles.x));
            }
            yield return CableBreak(car,display,MoveCab);
            // Hide the change between the two authored shaft levels during impact.
            var cam=player.viewCamera;
            var mask=cam.cullingMask;
            var flags=cam.clearFlags;
            var color=cam.backgroundColor;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.black;
            cam.cullingMask=0;
            yield return new WaitForSeconds(.32f);


            Busy = false;
            ResolveRescue(false);
            Destroy(car.gameObject);
            cam.cullingMask=mask;
            cam.clearFlags=flags;
            cam.backgroundColor=color;
            Cursor.lockState=CursorLockMode.Locked;
            player.InputBlocked = false;
        }
        public bool ResolveRescue(bool success)
        {
            if (Busy || !Rules.ResolveRescue(success)) return false;
            rescueRemaining = 0; hud.Rescue(0, rescueWindow);
            if (monster != null) monster.gameObject.SetActive(false);
            ApplyWorld(); Impact();
            Say("지하 2층에 추락했다. 정면의 금이 간 벽을 E로 밀어 탈출하세요.", 7);
            return true;
        }
        void PoseLowerTeam()
        {
            if (teammates == null) return;
            for (int i = 0; i < teammates.Length; i++) {
                if (teammates[i] == null) continue;
                if (i < 2) { teammates[i].gameObject.SetActive(false); continue; }
                teammates[i].position = prisonSpawn.position + new Vector3(i == 2 ? 1.5f : -1.5f, .35f, 1.2f);
                teammates[i].rotation = Quaternion.Euler(0, 0, 80);
                if (i == 3 && Rules.passageOpen) teammates[i].gameObject.SetActive(false);
            }
        }
        IEnumerator BreakWall()
        {
            Busy = true; Say("균열이 난 벽을 밀고 있습니다…", 2); Impact();
            yield return new WaitForSeconds(1.2f);
            Rules.OpenPassage("PUSH"); if (passageBarrier != null) passageBarrier.SetActive(false);
            if (prisonBarrier != null) prisonBarrier.SetActive(false);
            if (teammates != null && teammates.Length > 3 && teammates[3] != null) teammates[3].gameObject.SetActive(false);
            Impact(); Say("벽이 무너졌다. 복도를 따라 육각형 격리실로 이동하세요.",5);
            Busy = false;
        }
        IEnumerator CabinetScare()
        {
            Rules.cabinetOpened = true; Busy = true;
            if (monster != null) { monster.position = player.transform.position + player.transform.forward * 1.4f; monster.LookAt(player.transform.position); monster.gameObject.SetActive(true); }
            Impact(); yield return new WaitForSeconds(.55f);
            if (monster != null) monster.gameObject.SetActive(false);
            Busy = false; Rules.ReadNote(0); hud.Document("넘어진 벽장 안의 기록", Notes[0]);
        }
        IEnumerator RadioSequence()
        {
            Busy = true;
            Say("[반복 송신] 연구원 N입니다. 격리실을 열지 마세요.", 5);
            AudioCue(false); yield return new WaitForSeconds(Mathf.Max(4, speech != null ? speech.Duration : 0));
            Impact(); Say("[녹음 종료] 바로 뒤에서 같은 목소리가 들린다.", 4);
            yield return new WaitForSeconds(Mathf.Max(3, speech != null ? speech.Duration : 0));
            StartEscape(false);
        }
        IEnumerator FinalArrival()
        {
            Busy = true;
            hud.Dialogue("격리 구역 · PROJECT NULL", new[] {
                "격리실은 비어 있다.\n바닥에서 N의 출입증을 발견했다.\n\n천장에서 무언가 내려온다.",
                "SHIFT로 달리고 SPACE로 장애물을 넘으세요.\n복도 끝의 문을 E로 잠그세요."
            }, () => StartCoroutine(Ambush()));
            yield return null;
        }
        IEnumerator Ambush()
        {
            // Both CASE routes converge here before the shared pursuit begins.
            player.InputBlocked = true;
            hud.SetCinematicHidden(true);
            if (chaseCinematic != null) yield return chaseCinematic.Play();
            hud.SetCinematicHidden(false);
            if (monster != null) { monster.position = start.position + Vector3.forward * 4; monster.gameObject.SetActive(true); }
            Impact(); Say("도망쳐! 복도 끝 문을 잠가야 한다.", 4);
            yield return new WaitForSeconds(1.5f);
            Busy = false; BeginPursuit(false);
        }
        void BeginPursuit(bool vent)
        {
            pursuit = 0;
            if (monster != null) { monster.localScale = monsterRestScale * (vent ? .4f : 1); monster.position = Point(vent ? ventRoute : chaseRoute, 0); monster.gameObject.SetActive(true); }
        }
        void UpdatePursuit()
        {
            var route = Rules.stage == Stage.Vent ? ventRoute : chaseRoute;
            if (monster == null || route == null || route.Length < 2) return;
            pursuit += Time.deltaTime * (Rules.stage == Stage.Vent ? 1.95f : chaseSpeed);
            var p = Point(route, pursuit); var next = Point(route, pursuit + .4f);
            monster.position = p;
            if ((next - p).sqrMagnitude > .001f) monster.rotation = Quaternion.LookRotation(next - p);
            PursuerDistance = Vector3.Distance(player.transform.position, p);
            if (PursuerDistance < 1.2f) Die();
            else if (PursuerDistance < 6 && Time.time >= nextBang) { nextBang = Time.time + 2; Impact(.4f); Say("바로 뒤에서 금속을 긁는 소리가 들린다!", 1.5f); }
        }
        public static Vector3 Point(Transform[] route, float distance)
        {
            if (route == null || route.Length == 0) return Vector3.zero;
            for (int i = 1; i < route.Length; i++) {
                float length = Vector3.Distance(route[i - 1].position, route[i].position);
                if (distance <= length) return Vector3.Lerp(route[i - 1].position, route[i].position, length > 0 ? distance / length : 1);
                distance -= length;
            }
            return route[route.Length - 1].position;
        }
        IEnumerator SealSequence()
        {
            Busy = true;
            if (sealDoor != null) sealDoor.SetActive(true);
            if (collapsedExit != null) collapsedExit.SetActive(true);
            Say("문은 잠겼다. 하지만 비상구는 잔해로 막혀 있다. 환풍구를 찾아라.", 7);
            for (int i = 0; i < 3; i++) { Impact(); yield return new WaitForSeconds(1); }
            if (monster != null) monster.gameObject.SetActive(false);
            ventReady = true; Busy = false;
        }
        public Vector3 ClawGrip {get;private set;}
        public Vector3 FlowerGrip {get;private set;}
        public float ExitReach {get;private set;}
        public float GrateGrip {get;private set;}
        Mesh grilleMesh;

        // Both ends stay welded to the rails. Each pull leaves a permanent bend.
        sealed class GrilleBars
        {
            const int Segments=32, Sides=8;
            readonly Mesh mesh;
            readonly Vector3[] vertices=new Vector3[7*(Segments+1)*Sides];
            readonly float[] spread={0,.025f,.66f,.54f,.39f,.235f,.078f};
            readonly float[] gripHeight={0,.07f,.16f,.14f,.09f,.04f,0};
            readonly Vector2[] profile={
                new Vector2(.042f,-.019f),new Vector2(.042f,.019f),
                new Vector2(.034f,.027f),new Vector2(-.034f,.027f),
                new Vector2(-.042f,.019f),new Vector2(-.042f,-.019f),
                new Vector2(-.034f,-.027f),new Vector2(.034f,-.027f)};
            float set, strain;

            public GrilleBars(Mesh target)
            {
                mesh=target;
                mesh.MarkDynamic();
                var indices=new int[7*Segments*Sides*6];
                int k=0;
                for(int b=0;b<7;b++)
                for(int j=0;j<Segments;j++)
                for(int s=0;s<Sides;s++){
                    int ring=(b*(Segments+1)+j)*Sides;
                    int a=ring+s, next=ring+(s+1)%Sides;
                    indices[k++]=a;indices[k++]=a+Sides;indices[k++]=next;
                    indices[k++]=next;indices[k++]=a+Sides;indices[k++]=next+Sides;
                }
                mesh.vertices=vertices;
                mesh.triangles=indices;
                Bend(0,0);
            }

            public Vector3 Centre(int bar,float y)
            {
                float h=gripHeight[bar];
                float u=Mathf.Clamp01((y+.76f)/1.52f);
                float envelope=4*u*(1-u);
                float offset=(y-h)/(y>h?.76f-h:.76f+h);
                float arc=Mathf.SmoothStep(1,0,Mathf.Abs(offset));
                float bow=arc*.74f+envelope*.26f;
                float pull=Mathf.Abs(spread[bar]);
                float depth=-(.08f+pull*.46f)*(set*.8f+strain*.45f)*bow;
                float kink=.065f*set*envelope*Mathf.Sin(offset*6+bar*.78f);
                return new Vector3(depth+kink,y,(bar-3)*.29f+spread[bar]*bow*(set+.14f*strain));
            }

            public void Bend(float cycle,float heave)
            {
                float phase=cycle/.9f;
                set=(Mathf.Floor(phase)+Mathf.SmoothStep(0,1,Mathf.Clamp01((phase%1)*2)))/3;
                strain=heave;
                int k=0;
                for(int b=0;b<7;b++)
                for(int j=0;j<=Segments;j++){
                    float y=1.52f*j/Segments-.76f;
                    Vector3 p=Centre(b,y);
                    var tangent=Centre(b,y+.003f)-Centre(b,y-.003f);
                    var rotate=Quaternion.FromToRotation(Vector3.up,tangent);
                    foreach(var v in profile)vertices[k++]=p+rotate*new Vector3(v.x,0,v.y);
                }
                mesh.vertices=vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
        }

        public float Pinned { get; private set; }
        public float CryWeight { get; private set; }

        ParticleSystem CollapseCloud()
        {
            var node=new GameObject("Concrete dust");
            node.transform.SetParent(escape,false);
            node.transform.localPosition=new Vector3(55.04f,-3.44f,-50);
            var dust=node.AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.playOnAwake=false;main.loop=false;main.startSpeed=0;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.74f,2.14f);
            main.startColor=new Color(.67f,.62f,.55f,.23f);
            main.startSize=new ParticleSystem.MinMaxCurve(.48f,1.38f);
            var emission=dust.emission;emission.enabled=false;
            var shape=dust.shape;shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(.34f,.42f,1.6f);
            var flow=dust.velocityOverLifetime;flow.enabled=true;
            flow.x=new ParticleSystem.MinMaxCurve(-.25f,1.48f);
            flow.y=new ParticleSystem.MinMaxCurve(-.31f,.96f);
            flow.z=new ParticleSystem.MinMaxCurve(-1.3f,1.3f);
            var size=dust.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.1f),new Keyframe(.24f,1),new Keyframe(1,1.6f)));
            var fade=dust.colorOverLifetime;fade.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.68f,.32f),new GradientAlphaKey(0,1)});
            fade.color=g;
            var mat=new Material(Resources.Load<Shader>("D9/StorageDust"));
            node.AddComponent<PropMaterialLifetime>().owned=mat;
            var r=dust.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=mat;r.maxParticleSize=2;
            return dust;
        }

        IEnumerator DuctCollapse()
        {
            ExitStruggle=true;
            player.SetThirdPerson(false);
            var from=player.transform.position;
            var safe=Origin+new Vector3(56.75f,from.y-Origin.y,-50);
            var cam=player.viewCamera.transform;
            var look=cam.rotation;
            var grate=new GameObject("Emergency grille").transform;
            grate.SetParent(escape,false);
            var metal=new Color(.32f,.42f,.44f);
            grilleMesh=new Mesh { name="Bent exit grille" };
            var bars=new GrilleBars(grilleMesh);
            grate.gameObject.AddComponent<MeshFilter>().sharedMesh=grilleMesh;
            grate.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Finish(metal);
            foreach(int sign in new[]{-1,1}){
                Box("Grille jamb",new Vector3(0,0,sign*1.02f),new Vector3(.17f,1.8f,.11f),metal,false).transform.SetParent(grate,false);
                for(int j=0;j<6;j++)
                    Box("Grille louvre",new Vector3(0,-.7f+j*.28f,sign*1.55f),new Vector3(.12f,.22f,.97f),metal,false).transform.SetParent(grate,false);
            }
            foreach(int side in new[]{-1,1})
                Box("Grille edge",new Vector3(0,side*.76f,0),new Vector3(.13f,.12f,4.1f),new Color(.55f,.22f,.085f),false)
                    .transform.SetParent(grate,false);
            var end=new Vector3(55.38f,-3.2f,-50);
            var slab=Equipment("BrokenSlab",new Vector3(54.42f,-1.16f,-50),new Vector3(1.15f,1.48f,2.08f));
            slab.GetComponent<BoxCollider>().enabled=false;
            Beacon(new Vector3(55.64f,-2.75f,-49.6f),new Color(1,.47f,.24f),3.2f);
            var lamp=practicals[practicals.Count-1];
            var strike=Origin+new Vector3(54.8f,-3.98f,-50);
            var steel=grate.gameObject.AddComponent<AudioSource>();
            steel.playOnAwake=false;
            steel.spatialBlend=.55f;steel.minDistance=2;
            var strain=Resources.Load<AudioClip>("D9/GrilleStrain");
            var rip=Resources.Load<AudioClip>("D9/GrilleTear");
            var rush=Resources.Load<AudioClip>("D9/GraspRush");
            var dust=CollapseCloud();
            var cry=Resources.Load<AudioClip>("D9/NullCrushCry");
            var boom=Resources.Load<AudioClip>("D9/DuctCaveIn");
            Vector3 trappedClaw=default,trappedFlower=default;
            bool secondary=false;
            bool lunging=false;
            bool slammed=false,landed=false;
            int blows=0;
            Impact(.45f);
            for(float t=0;t<7.08f;t+=Time.deltaTime){
                exitTrip.elapsed=t+.001f;
                exitTrip.pivot.localRotation=Quaternion.Euler(Mathf.SmoothStep(-57,59,t/.29f),0,0);
                var turn=Mathf.SmoothStep(0,1,(t-.24f)/.58f);
                if(t<.75f)player.transform.position=Vector3.Lerp(from,safe,turn);
                var focus=Origin+end+Vector3.left*.7f;
                cam.rotation=Quaternion.Slerp(look,Quaternion.LookRotation(focus-cam.position),turn);
                float dropGate=Mathf.Clamp01((t-.24f)/.52f);
                grate.localPosition=end+Vector3.up*(1-dropGate*dropGate)*1.7f;
                if(t>=.76f&&!slammed){slammed=true;Impact(.65f);}
                if(t<1.1f){
                    var goal=monster.position.z>Origin.z-49.85f?Origin+new Vector3(54,-3.98f,-50):strike;
                    monster.position=Vector3.MoveTowards(monster.position,goal,7*Time.deltaTime);
                    FaceTravel(goal-monster.position,540);
                }else if(!landed){
                    float cycle=Mathf.Clamp(t-1.1f,0,2.7f);
                    float heave=Mathf.Sin(Mathf.PI*Mathf.Repeat(cycle,.9f)/.9f);
                    if(blows<3 && cycle>=blows*.9f){
                        steel.pitch=blows==0?.91f:blows==1?1.09f:1;
                        steel.PlayOneShot(blows==2?rip:strain,.76f);
                        // The dedicated vent rig drives the working hand.
                        Impact(.7f+blows*.1f);blows++;
                    }
                    if(t>=3.84f&&!lunging){lunging=true;steel.PlayOneShot(rush,.86f);}
                    ExitReach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.82f,4.39f,t));
                    monster.position=Vector3.MoveTowards(monster.position,strike+Vector3.right*(-.25f-.16f*heave+.46f*ExitReach),6*Time.deltaTime);
                    FaceTravel(Vector3.right);
                    bars.Bend(cycle,heave);
                    grate.localRotation=Quaternion.Euler(0,heave*1.6f,0);
                    GrateGrip=Mathf.SmoothStep(0,1,cycle/.23f);
                    // Brace with the bare claw on the positive-Z side. The flower
                    // stays folded behind the bars until the last pull has settled.
                    ClawGrip=grate.TransformPoint(bars.Centre(3,.14f));
                    var folded=strike+new Vector3(-.46f,.46f,-.61f);
                    var opening=grate.TransformPoint(new Vector3(-.17f,-.04f,-.135f));
                    var grab=cam.position+cam.forward*1.03f-cam.right*.23f-Vector3.up*.12f;
                    FlowerGrip=Vector3.Lerp(Vector3.Lerp(folded,opening,Mathf.SmoothStep(0,1,ExitReach*2.5f)),
                        grab,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1,ExitReach)));
                    lamp.intensity=1.7f+heave+ExitReach*.6f;
                }
                PursuerDistance=Vector3.Distance(monster.position,player.transform.position);
                // The leading edge contacts the shoulders just as the flower reaches the camera.
                float hit=t-4.41f;
                float fall=Mathf.Clamp01((hit+.34f)/.55f);
                float settle=Mathf.Max(0,hit-.21f);
                float bounce=.065f*Mathf.Exp(-9*settle)*Mathf.Abs(Mathf.Sin(26*settle));
                slab.transform.localPosition=new Vector3(54.72f,-1.46f-1.38f*fall*fall+bounce,-50);
                slab.transform.localRotation=Quaternion.Euler(-7*fall,0,-10*fall);
                if(hit>=0){
                    if(!landed){
                        landed=true;Impact(.64f);
                        steel.PlayOneShot(boom,.46f);
                        steel.PlayOneShot(cry,.64f);
                        trappedClaw=ClawGrip;trappedFlower=FlowerGrip;
                        dust.Play();dust.Emit(118);
                    }
                    Pinned=Mathf.SmoothStep(0,1,hit/.26f);
                    CryWeight=Mathf.Clamp01(1-hit/1.34f);
                    monster.position=strike+Vector3.right*(.21f-.34f*Pinned);
                    cam.rotation*=Quaternion.Euler(20*Mathf.SmoothStep(0,1,hit/.68f),0,0);
                    float twitch=.07f*CryWeight*Mathf.Sin(22*hit);
                    ClawGrip=Vector3.Lerp(trappedClaw,Origin+new Vector3(55.56f,-3.81f+twitch,-49.72f),
                        Mathf.SmoothStep(0,1,hit/.56f));
                    FlowerGrip=Vector3.Lerp(trappedFlower,Origin+new Vector3(55.21f,-3.69f,-50.54f),Pinned);
                    float shock=Mathf.Exp(-3.55f*hit)+.36f*Mathf.Exp(-14*Mathf.Abs(hit-.24f));
                    cam.rotation*=Quaternion.Euler(shock*5.2f*Mathf.Cos(49*hit),shock*3.3f*Mathf.Sin(73*hit),
                        shock*4.6f*Mathf.Sin(35*hit));
                    lamp.intensity=.9f+shock*(1.4f+Mathf.Cos(49*hit));
                    if(hit>.23f&&!secondary){secondary=true;dust.Emit(66);}
                }
                yield return null;
            }
            ExitStruggle=false;
        }
        IEnumerator Ending()
        {
            Busy = true; player.InputBlocked = true;
            hud.SetCinematicHidden(true);
            if (finalEscapeCinematic != null) yield return finalEscapeCinematic.Play();
            if(duct && escape) yield return DuctCollapse();
            else {
                if (endingSpawn != null) player.Teleport(endingSpawn.position, endingSpawn.rotation);
                player.SetCrawling(false); Impact();
                Say("N이 출구를 뜯어낸다. 그 순간, 연구소 아래의 지반이 무너지기 시작했다.", 6);
                for (float t = 0; t < 4; t += Time.deltaTime) {
                    if (collapsePieces != null) foreach (var piece in collapsePieces) if (piece != null) { piece.position += Vector3.down * Time.deltaTime * (1 + t); piece.Rotate(0, 0, Time.deltaTime * 7); }
                    if (monster != null) monster.position += Vector3.down * Time.deltaTime * 2;
                    yield return null;
                }
            }
            if (monster != null && Pinned==0) monster.gameObject.SetActive(false);
            hud.SetCinematicHidden(false);
            FacilityEscape.ClearMonitor.SoloClear();
            Busy = false; hud.EndScreen(true, Retry, ReturnToStart);
        }
        IEnumerator Opening()
        {
            Busy = true; player.InputBlocked = true;
            hud.SetCinematicHidden(true);
            if (openingCinematic != null) yield return openingCinematic.Play();
            hud.SetCinematicHidden(false);
            Busy = false; hud.Capture(true);
        }
        public float DuctGrab { get; private set; }
        public float DuctBite { get; private set; }
        internal Transform DuctMaw;

        internal bool shelterCaught { get; private set; }

        internal void OnCarbineShot()
        {
            if(!escape || duct || !finalRun || Busy || deathShown || Rules.stage!=Stage.Chase)return;
            if(cooling!=CoolingPhase.Hide && cooling!=CoolingPhase.Search)return;
            var pos=player.transform.position-Origin;
            if(!InsideBay(pos))return;
            shelterCaught=deathShown=Busy=player.InputBlocked=true;
            shelfLight.intensity=0;
            storeLamp.color=Alarm;
            storeLamp.intensity=3;
            trail.Clear();
            StartCoroutine(RushShelter(Mathf.Sign(pos.x-64)));
        }

        IEnumerator RushShelter(float side)
        {
            var cam=player.viewCamera.transform;
            player.DuctCameraLocked=true;
            var cry=Resources.Load<AudioClip>("D9/MarrowShriek");
            if(cry)AudioSource.PlayClipAtPoint(cry,monster.position,.75f);
            // Round the shelf guard before turning into the bay.
            var corner=Origin+new Vector3(64+side*1.15f,0,-151.67f);
            var entry=Origin+new Vector3(64+side*3.44f,0,-151.78f);
            var target=player.transform.position;
            target.y=Origin.y;
            float speed=5;
            foreach(var goal in new[]{corner,entry,target}){
                while(Vector3.Distance(monster.position,goal)>.025f &&
                      Vector3.Distance(monster.position,target)>1.7f){
                    float dt=Time.deltaTime;
                    speed=Mathf.MoveTowards(speed,12,dt*16);
                    FaceTravel(goal-monster.position,640);
                    monster.position=Vector3.MoveTowards(monster.position,goal,speed*dt);
                    var aim=monster.position+Vector3.up*2.29f-cam.position;
                    cam.rotation=Quaternion.RotateTowards(cam.rotation,Quaternion.LookRotation(aim),290*dt);
                    yield return null;
                }
            }
            yield return CaughtInDuct();
        }

        IEnumerator CaughtInDuct()
        {
            Busy=true;
            hud.SetCinematicHidden(true);
            var cam=player.viewCamera.transform;
            var look=cam.rotation;
            var start=monster.position;
            var toward=Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up);
            if(toward.sqrMagnitude<.001f)toward=monster.right;
            toward.Normalize();
            FaceTravel(toward);
            var eyes=Quaternion.LookRotation(-toward);
            var sound=cam.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.spatialBlend=0;
            var rush=Resources.Load<AudioClip>("D9/GraspRush");
            var claw=Resources.Load<AudioClip>("D9/DuctClaw");
            if(rush)sound.PlayOneShot(rush,.63f);
            var howl=Resources.Load<AudioClip>("D9/MarrowShriek");
            sound.pitch=1.03f;
            var lens=player.viewCamera;
            float baseFov=lens.fieldOfView;
            var eyeOrigin=cam.localPosition;
            player.DuctCameraLocked=true;
            float near=lens.nearClipPlane;
            lens.nearClipPlane=Mathf.Min(.025f,near);
            bool hit=false;
            for(float t=0;t<2.04f;t+=Time.deltaTime){
                DuctGrab=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.66f,t));
                DuctBite=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.74f,1.17f,t));
                float pull=Mathf.SmoothStep(0,1,t/.55f);
                monster.position=Vector3.Lerp(start,player.transform.position-toward*(1.65f-.29f*DuctBite),pull);
                float shake=Mathf.Exp(-7*Mathf.Abs(t-.76f))+.28f*DuctBite;
                float drag=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.38f,2.05f,t));
                lens.fieldOfView=Mathf.Lerp(baseFov,46,DuctBite)+6*shake-9*drag;
                cam.localPosition=eyeOrigin;
                cam.position+=toward*(.09f*DuctBite+.26f*drag*drag)+Vector3.down*(.055f*DuctBite+.115f*drag);
                float roll=-13*Mathf.Sin(DuctGrab*Mathf.PI)+9*DuctBite-17*drag;
                cam.rotation=Quaternion.Slerp(look,eyes,Mathf.SmoothStep(0,1,t/.33f))
                    *Quaternion.Euler(3+10*drag+shake*5*Mathf.Sin(t*51),shake*3*Mathf.Sin(t*37),roll+shake*7*Mathf.Cos(t*42));
                if(shelterCaught){
                    var focus=DuctMaw ? DuctMaw.position : monster.position+Vector3.up*2.36f;
                    cam.position+=Vector3.up*(.48f*DuctGrab)-toward*(.88f*DuctGrab);
                    cam.rotation=Quaternion.LookRotation(focus-cam.position)*Quaternion.Euler(0,0,roll);
                }
                if(DuctMaw && drag>0){
                    var mouth=DuctMaw.position;
                    var close=mouth+DuctMaw.forward*.094f;
                    float snap=drag*drag;
                    cam.position=Vector3.Lerp(cam.position,close,snap);
                    cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(mouth-cam.position)*Quaternion.Euler(0,0,-12),drag);
                }
                if(!hit && t>.44f){
                    hit=true;Impact(.83f);
                    if(claw)sound.PlayOneShot(claw,.68f);
                    if(howl)sound.PlayOneShot(howl,.92f);
                }
                yield return null;
            }
            sound.Stop();
            Destroy(sound);
            player.DuctCameraLocked=false;
            lens.fieldOfView=baseFov;
            lens.nearClipPlane=near;
            hud.SetCinematicHidden(false);
            Busy=false;
            FinishDeath();
        }

        public void Die()
        {
            if ((!InPursuit && Rules.stage!=Stage.Sealed) || deathShown) return;
            deathShown = true;
            player.InputBlocked = true;
            if(duct && Rules.stage==Stage.Vent && monster){
                StartCoroutine(CaughtInDuct());
                return;
            }
            FinishDeath();
        }
        void FinishDeath()
        {
            Rules.stage=Stage.Dead;
            Impact();
            hud.EndScreen(false, Retry, ReturnToStart);
        }
        void Retry() {
            if(sceneNumber==3 && escape){
                StopAllCoroutines();RestoreLighting();Destroy(escape.gameObject);escape=null;coatings.Clear();practicals.Clear();
                shelterCaught=false;DuctBite=DuctGrab=0;
                deathShown=falling=burst=sealedRoom=slidingUnder=ventReady=false;
                Time.timeScale=1;
                StartEscape(false);
            }else Load(4,false);
        }
        public void ReturnToStart() { HollowCreekSession.NewGame(); Load(1, false); }
        void LoadLaboratory()
        {
            if (loading) return;
            if (SoloSceneRoutes.BuildIndex(SoloSceneRoutes.Laboratory) < 0)
            {
                Say("씬이 빌드 목록에 없습니다: " + SoloSceneRoutes.Laboratory, 8);
                Debug.LogError("Missing solo scene: " + SoloSceneRoutes.Laboratory, this);
                return;
            }
            loading = true; Time.timeScale = 1; player.InputBlocked = true;
            StartCoroutine(EnterLab());
        }
        IEnumerator EnterLab(){
            hud.SetPrompt("");
            OutwardResearchGate.PlayHinge(gameObject);
            yield return StationPanels.EntryMotion();
            yield return LoadScene(SoloSceneRoutes.Laboratory);
        }
        void Load(int scene, bool advance = true)
        {
            if (loading) return;
            string name = SoloSceneRoutes.CampaignScene(scene);
            if (SoloSceneRoutes.BuildIndex(name) < 0) { Say("씬이 빌드 목록에 없습니다: " + name, 8); Debug.LogError("Missing solo scene: " + name, this); return; }
            if (advance) HollowCreekSession.Enter(scene);
            loading = true; Time.timeScale = 1; player.InputBlocked = true;
            StartCoroutine(LoadScene(name));
        }
        IEnumerator LoadScene(string name) { var operation = SceneManager.LoadSceneAsync(SoloSceneRoutes.BuildIndex(name)); while (!operation.isDone) yield return null; }
        public float Speak(string text) => speech != null ? speech.Speak(text) : 0;
        public void StopSpeech() { if (speech != null) speech.Stop(); }
        public void Say(string text, float seconds = 5) { hud.Subtitle(text); subtitleUntil = Time.time + Mathf.Max(seconds, Speak(text)); }
        public void AudioCue(bool success) { if (atmosphere != null) atmosphere.Cue(success); }
        void Impact(float amount = 1) { trauma = amount; if (atmosphere != null) atmosphere.Impact(amount); }
        void RefreshObjective()
        {
            string text;
            switch (Rules.stage) {
                case Stage.Arrival: text = Rules.profileRead ? "정문 인증기 · 연구자 프로필로 출입 암호 찾기" : "군용차 앞 임무 수첩을 조사하세요  [E]"; break;
                case Stage.Entrance: text = "인증 완료 · 연구소 문 열기  [E]"; break;
                case Stage.Lift: text = "지하 격리 구역으로 이동 중"; break;
                case Stage.Rescue: text = "승강기 케이블 이상"; break;
                case Stage.Acrostic: text = Rules.passageOpen ? "열린 정비 통로로 이동" : "벽면 서약으로 정비실 잠금 해제"; break;
                case Stage.WeakWall: text = Rules.passageOpen ? "복도를 따라 육각형 격리실로 이동" : "추락한 승강기에서 탈출 · 균열 난 벽 밀기"; break;
                case Stage.Search: text = Rules.route == Route.Upper ? "실종자 수색 · 디지털 표시기 규칙으로 전원 복구" : "지하 연구실 · 성조기 조각을 복원해 문 열기"; break;
                case Stage.Radio: text = "연구일지 수집 / 통신 규정을 찾아 무전 채널 입력"; break;
                case Stage.Chase:
                    text = finalRun ? CoolingObjective :
                        inPumps ? "펌프실 · 초록 화살표를 따라 탈출" :
                        gateClock>0 ? (gatePassed || bypass ? "정비 통로 끝에서 왼쪽 펌프실로" :
                            gateClock<3.55f ? $"셔터 폐쇄 {3.55f-gateClock:0.0}초 · 오른쪽 우회 가능" : "오른쪽 정비 통로로 우회") :
                        "SHIFT 달리기 · CTRL / C 슬라이딩"; break;
                case Stage.Sealed: text = $"정전 · 환풍구 진입 [E]   {Mathf.CeilToInt(remaining)}초"; break;
                case Stage.Vent: text = "환풍구 탈출 · 끝에서 비상 철창 레버 내리기 [E]"; break;
                case Stage.Ending: text = "SIGNAL : ZERO · 지반 붕괴"; break;
                default: text = "수색 신호 소실"; break;
            }
            if (text == lastObjective) return;
            lastObjective = text;
            hud.SetMission(text);
        }
        void OnDestroy() { if(grilleMesh)Destroy(grilleMesh); RestoreLighting(); Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
