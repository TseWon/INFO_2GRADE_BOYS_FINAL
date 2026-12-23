using UnityEngine;

namespace FacilityEscape
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MultiEscapeWalk : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private MultiEscapePlayer player;
        [SerializeField] private Transform standUpPoint;
        [SerializeField] private float speed = 2.5f;
        private CharacterController motor;
        private float normalHeight;
        private Vector3 normalCenter;
        private bool crawling;
        private Vector3 seatedPosition;
        private EscapeStage previous = EscapeStage.Ready;
        private float verticalSpeed;
        public float Stamina { get; private set; } = 1;
        public bool Sprinting { get; private set; }
        public bool Exhausted { get; private set; }
        public bool IsClimbing { get; private set; }
        public const float ClimbDuration = 1.4f;
        private Vector3 climbStart, climbEnd;
        private float climbTime;
        public const float RopeDuration=3.78f;
        public bool OnRope => IsClimbing && useRope;
        private bool useRope;
        internal float RopeTime => climbTime;
        internal Vector3 Line { get; private set; }
        private Quaternion entryView;
        internal static float Ease(float t,float start,float end)
            => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        // Pull in three strokes, move right of the drum, then clear the coping and drop.
        internal Vector3 RopePosition(float t)
        {
            var approach=Line+new Vector3(0,.035f,-.434f);
            Vector3 p=Vector3.Lerp(climbStart,approach,Ease(t,0,.49f));
            p.y+=.31f*Ease(t,.54f,.91f)+.32f*Ease(t,.86f,1.24f)+.37f*Ease(t,1.19f,1.62f);
            p.x+=.19f*Ease(t,1.22f,1.65f)+.435f*Ease(t,1.61f,2.21f);
            p.z+=.28f*Ease(t,1.74f,2.38f);
            p.y+=1.615f*Ease(t,1.58f,2.59f);
            p.z+=1.08f*Ease(t,2.27f,2.99f);
            p.x=Mathf.Lerp(p.x,climbEnd.x,Ease(t,2.69f,3.47f));
            p.z=Mathf.Lerp(p.z,climbEnd.z,Ease(t,2.9f,3.55f));
            float fall=Mathf.InverseLerp(2.88f,3.49f,t);
            p.y=Mathf.Lerp(p.y,climbEnd.y,fall*fall);
            return p;
        }
        internal static float Tuck(float t)=>Ease(t,1.87f,2.45f)*(1-Ease(t,2.66f,3.03f));
        internal static float Land(float t)=>Ease(t,3.4f,3.53f)*(1-Ease(t,3.53f,3.78f));

        internal void FrameClimb(Camera cam)
        {
            float t=climbTime;
            var eye=cam.transform;
            float focus=Ease(t,0,.48f);
            float pitch=-7+24*Ease(t,.67f,1.39f)+33*Ease(t,1.55f,2.35f)-35*Ease(t,2.53f,3.08f)-13*Ease(t,3.24f,3.78f);
            float sway=Mathf.Sin((t-.5f)*9.1f)*focus*(1-Ease(t,1.44f,1.88f));
            eye.rotation=Quaternion.Slerp(entryView,Quaternion.Euler(pitch,0,1.7f*sway),focus);
            eye.localPosition+=new Vector3(.023f*sway,-.1f*focus*(1-Ease(t,2.83f,3.2f))-.83f*Tuck(t)-.23f*Land(t),-.155f*focus*(1-Ease(t,2.3f,2.94f)));
        }


        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            normalHeight = motor.height; normalCenter = motor.center;
            seatedPosition = transform.position;
            motor.enabled = false;
        }
        private void OnEnable()
        {
            if (game != null)
            {
                game.StateChanged += Refresh;
                game.onRoundStarted.AddListener(ResetPose);
            }
        }
        private void OnDisable()
        {
            if (game != null)
            {
                game.StateChanged -= Refresh;
                game.onRoundStarted.RemoveListener(ResetPose);
            }
            if (motor != null) motor.enabled = false;
            IsClimbing = false;
        }
        private void Refresh()
        {
            if (game == null || game.Rules == null) return;
            var stage = game.Rules.Stage;
            if (stage == EscapeStage.Escaped && previous != EscapeStage.Escaped)
            {
                motor.enabled = false;
                if (standUpPoint != null) transform.position = standUpPoint.position;
                motor.enabled = true;
            }
            previous = stage;
        }
        private void ResetPose()
        {
            motor.enabled = false;
            transform.position = seatedPosition;
            verticalSpeed = 0;
            Stamina = 1;
            Exhausted = IsClimbing = Sprinting = false;
            previous = EscapeStage.Ready;
            if (player != null) player.ResetView();
        }
        private void Update()
        {
            Sprinting = false;
            if (IsClimbing)
            {
                if (!game.CanExplore) return;
                climbTime += Time.deltaTime;
                transform.position = useRope ? RopePosition(climbTime) : ClimbPosition(climbStart, climbEnd, climbTime / ClimbDuration);
                if (climbTime >= (useRope?RopeDuration:ClimbDuration))
                {
                    IsClimbing = false;
                    if(useRope && player.LocalInput) player.FaceForward();
                    motor.enabled = player.LocalInput;
                }
                return;
            }
            bool low = MultiEscapeCampaign.AtVent(transform.position);
            if (crawling != low)
            {
                crawling = low;
                motor.height = low ? .92f : normalHeight;
                motor.center = low ? Vector3.up * .51f : normalCenter;
            }
            if (!motor.enabled || player == null || !player.LocalInput || player.ViewCamera == null ||
                !game.CanExplore || Cursor.lockState != CursorLockMode.Locked ||
                (game.Campaign != null && game.Campaign.Rules.Swarming)) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1);
            TickStamina(Time.deltaTime, input.sqrMagnitude > .01f && Input.GetKey(KeyCode.LeftShift));
            Vector3 forward = Vector3.ProjectOnPlane(player.ViewCamera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (motor.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            verticalSpeed = Mathf.Max(-20, verticalSpeed - 20 * Time.deltaTime);
            Vector3 travel=forward*input.y+right*input.x;
            if(crawling) travel=GuideVent(transform.position,travel);
            motor.Move((travel*(crawling?1.65f:Sprinting?speed*1.85f:speed)+Vector3.up*verticalSpeed)*Time.deltaTime);
#endif
        }
        public static Vector3 GuideVent(Vector3 pos,Vector3 wish)
        {
            // Ease into the bore only while moving inward. Backing out stays free.
            float side=pos.x+19,offset=pos.z-24;
            if(Mathf.Abs(offset)>.88f || Mathf.Abs(wish.x)<.4f ||
                (Mathf.Abs(side)>5.2f && side*wish.x>0))return wish;
            float lateral=Mathf.Clamp(-offset*5,-.84f,.84f);
            return new Vector3(wish.x,0,lateral).normalized*wish.magnitude;
        }
        public void Warp(Vector3 position)
        {
            IsClimbing = false;
            motor.enabled = false;
            transform.position = position;
            verticalSpeed = 0;
            motor.enabled = player.LocalInput;
        }
        public void BeginClimb(Vector3 destination,Transform winch=null)
        {
            if (IsClimbing) return;
            useRope=winch!=null;
            if(useRope)
            {
                var eye=winch.Find("Eye");
                Line=new Vector3(eye.position.x,winch.position.y-2.85f,eye.position.z);
                entryView=player.ViewCamera.transform.rotation;
            }
            climbStart = transform.position; climbEnd = destination; climbTime = 0;
            IsClimbing = true; Sprinting = false; verticalSpeed = 0; motor.enabled = false;
        }
        public static Vector3 ClimbPosition(Vector3 from, Vector3 to, float progress)
        {
            float top = Mathf.Max(from.y, to.y) + 2.85f;
            Vector3 up = new Vector3(from.x, top, from.z);
            Vector3 across = new Vector3(to.x, top, to.z);
            if (progress < .35f) return Vector3.Lerp(from, up, Mathf.SmoothStep(0, 1, progress / .35f));
            if (progress < .7f) return Vector3.Lerp(up, across, Mathf.SmoothStep(0, 1, (progress - .35f) / .35f));
            return Vector3.Lerp(across, to, Mathf.SmoothStep(0, 1, (progress - .7f) / .3f));
        }
        public void TickStamina(float dt, bool wantsSprint)
        {
            if (Exhausted && Stamina >= .3f) Exhausted = false;
            Sprinting = !crawling && wantsSprint && !Exhausted && Stamina > 0;
            Stamina = Mathf.Clamp01(Stamina + Mathf.Max(0, dt) * (Sprinting ? -.18f : .12f));
            if (Stamina <= 0) { Exhausted = true; Sprinting = false; }
        }
    }
}
