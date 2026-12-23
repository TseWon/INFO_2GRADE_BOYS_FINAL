using UnityEngine;

namespace FacilityEscape
{
    public sealed class MultiEscapeFeedback : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private Transform exitDoor;

        [SerializeField] private Transform leverHandle;
        [SerializeField] private Light[] chairShockLights = new Light[0];

        private Quaternion leverRest;
        private double flashUntil;
        private bool escaped;
        public int ShockCount { get; private set; }

        private Transform left, right, latch, shackle;
        private Light spill;
        private Material signal;
        private Camera shot;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private float savedFov, age;
        private const float Duration=3.25f;
        private static readonly Color Locked=new Color(1,.012f,.006f), Released=new Color(.012f,1,.18f);

        private void Awake()
        {
            game.Feedback=this;
            if(leverHandle)leverRest=leverHandle.localRotation;
            var gate=exitDoor ? exitDoor.Find("TwinVault") : null;
            if(!gate)return;
            left=gate.Find("Left");
            right=gate.Find("Right");
            latch=left.Find("Escutcheon");
            shackle=latch.Find("Shackle");
            spill=latch.Find("Spill").GetComponent<Light>();
            signal=latch.Find("Signal").GetComponent<Renderer>().material;
            Present(0);
        }
        private void OnDestroy()
        {
            if(signal)Destroy(signal);
        }

        public bool Showing => left && escaped && age<Duration;
        private static float Ease(float t,float a,float b)
            =>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        private void Present(float t)
        {
            if(!left)return;
            float open=Ease(t,1.75f,2.97f);
            left.localRotation=Quaternion.Euler(0,-90*open,0);
            right.localRotation=Quaternion.Euler(0,90*open,0);
            latch.localPosition=new Vector3(1.19f-.422f*Ease(t,1.38f,1.75f),.035f,-.169f);
            shackle.localPosition=new Vector3(-.022f,.058f,0)*Ease(t,1.04f,1.32f)+Vector3.back*.183f;
            Color tint=Color.Lerp(Locked,Released,Ease(t,1.02f,1.25f));
            spill.color=tint;
            spill.intensity=2.2f+.75f*Mathf.Sin(Mathf.PI*Ease(t,.98f,1.54f));
            signal.color=tint;
            signal.SetColor("_EmissionColor",tint*1.65f);
        }

        // Limit the dolly to rendering, so neither LAN poses nor movement inherit the shot.
        private void Frame(Camera cam)
        {
            if(!Showing || !game.Campaign || shot)return;
            if(cam!=game.Campaign.playerA.ViewCamera && cam!=game.Campaign.playerB.ViewCamera)return;
            shot=cam;
            savedPosition=cam.transform.position;
            savedRotation=cam.transform.rotation;
            savedFov=cam.fieldOfView;
            float push=Ease(age,0,1.02f), pull=Ease(age,1.37f,Duration);
            float blend=push*(1-pull);
            Vector3 center=exitDoor.position+Vector3.up*.035f;
            Vector3 close=center-exitDoor.forward*1.88f;
            cam.transform.position=Vector3.Lerp(savedPosition,close,blend);
            var aim=Quaternion.LookRotation(center-cam.transform.position,Vector3.up);
            cam.transform.rotation=Quaternion.Slerp(savedRotation,aim,Ease(age,0,.65f)*(1-Ease(age,2.5f,Duration)));
            cam.fieldOfView=Mathf.Lerp(savedFov,40,blend);
        }
        private void Restore(Camera cam)
        {
            if(!shot || shot!=cam)return;
            shot.transform.SetPositionAndRotation(savedPosition,savedRotation);
            shot.fieldOfView=savedFov;
            shot=null;
        }

        private void OnEnable()
        {
            if (game == null) return;
            Camera.onPreCull+=Frame;
            Camera.onPostRender+=Restore;
            game.onRoundStarted.AddListener(ResetFeedback);
            game.onElectricShock.AddListener(Shock);
            game.onEscaped.AddListener(Escape);
        }
        private void OnDisable()
        {
            Camera.onPreCull-=Frame;
            Camera.onPostRender-=Restore;
            Restore(shot);
            if (game != null)
            {
                game.onRoundStarted.RemoveListener(ResetFeedback);
                game.onElectricShock.RemoveListener(Shock);
                game.onEscaped.RemoveListener(Escape);
            }
            foreach (var light in chairShockLights) if (light != null) light.enabled = false;
        }
        private void ResetFeedback()
        {
            escaped = false;
            Restore(shot);
            age=0;
            Present(0);
            ShockCount = 0;
            flashUntil = 0;

            if (leverHandle != null) leverHandle.localRotation = leverRest;
        }
        private void Shock() { ShockCount++; flashUntil = Time.realtimeSinceStartupAsDouble + 0.4; }
        private void Escape()
        {
            escaped = true;
            age=game.Campaign!=null && (game.Campaign.State.elapsed>1 || game.Campaign.State.chapter>EscapeChapter.Search) ? Duration : 0;
            Present(age);
            if (leverHandle != null) leverHandle.localRotation = leverRest * Quaternion.Euler(40, 0, 0);
        }
        private void Update()
        {
            if(Showing)
            {
                age=Mathf.Min(Duration,age+Time.unscaledDeltaTime);
                Present(age);
            }
            foreach (var light in chairShockLights)
                if (light != null) light.enabled = Time.realtimeSinceStartupAsDouble < flashUntil;
        }
    }
}
