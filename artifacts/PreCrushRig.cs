using System.Collections.Generic;
using UnityEngine;

namespace HollowCreek
{
    [DefaultExecutionOrder(9000)]
    public sealed class MarrowVisual : MonoBehaviour
    {
        readonly List<(Transform source, Transform target, Quaternion offset)> joints = new();
        Material surface;
        public HollowCreekCampaign pursuit;
        Transform chest,neck,head,claw,flower;
        Transform sourceRoot, targetRoot;
        Vector3 restRoot, restTarget;

        public void Bind()
        {
            var original = GetComponentInChildren<SkinnedMeshRenderer>(true);
            var model = Resources.Load<GameObject>("D9/Marrow/Marrow");
            var color = Resources.Load<Texture2D>("D9/Marrow/Albedo");
            if (!original || !model || !color || !original.sharedMaterial)
            {
                Debug.LogWarning("Marrow assets unavailable. Keeping original visual.", this);
                return;
            }

            var parent = original.transform.parent;
            var bones = new Dictionary<string, Transform>();
            foreach (var bone in parent.GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;

            var instance = Instantiate(model, parent, false);
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
            foreach (var target in instance.GetComponentsInChildren<Transform>(true))
            {
                if (!bones.TryGetValue(target.name, out var source)) continue;
                if(target.name=="ClawArm.Hand")claw=target;
                if(target.name=="FlowerArm.Wrist")flower=target;
                if(target.name=="Chest")chest=target;
                if(target.name=="Neck")neck=target;
                if(target.name=="Head")head=target;
                if (target.name == "Root")
                {
                    sourceRoot = source;
                    targetRoot = target;
                    restRoot = source.localPosition;
                    restTarget = target.localPosition;
                }
                // Transfer rotations in world space while keeping the new limb lengths.
                joints.Add((source, target, Quaternion.Inverse(source.rotation) * target.rotation));
            }
            if (!skin || !targetRoot || joints.Count < 27)
            {
                Debug.LogWarning($"Marrow binding incomplete ({joints.Count}). Keeping original visual.", this);
                joints.Clear();
                targetRoot = null;
                instance.SetActive(false);
                Destroy(instance);
                return;
            }

            if(gameObject.scene.name=="SoloScene5"){
                BindVent(instance.transform);
                PrepareContacts();
                clawRest=Quaternion.Inverse(instance.transform.rotation)*claw.rotation;
                flowerRest=Quaternion.Inverse(instance.transform.rotation)*flower.rotation;
            }
            surface = new Material(original.sharedMaterial);
            surface.mainTexture = color;
            surface.mainTextureScale = Vector2.one;
            surface.mainTextureOffset = Vector2.zero;
            surface.color = Color.white;
            surface.DisableKeyword("_NORMALMAP");
            if (surface.HasProperty("_Glossiness")) surface.SetFloat("_Glossiness", .31f);
            skin.sharedMaterial = surface;
            skin.updateWhenOffscreen = true;
            original.forceRenderingOff = true;
        }

        // Dedicated vent poses, evaluated after the normal animation driver.
        Transform pelvis,legA,legB,jaw;
        readonly List<(Transform bone, Quaternion bind)> ventBind=new();
        Vector3 lastVent;
        float phase,runBlend;
        bool ventSample;

        readonly AudioSource[] contacts=new AudioSource[4];
        readonly float[] previousCycle=new float[4];

        void PrepareContacts()
        {
            var hand=Resources.Load<AudioClip>("D9/DuctClaw");
            var foot=Resources.Load<AudioClip>("D9/DuctFoot");
            for(int i=0;i<4;i++){
                var node=new GameObject((i<2?"Claw contact ":"Foot contact ")+i);
                node.transform.SetParent(transform,false);
                var source=contacts[i]=node.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.clip=i<2?hand:foot;
                source.spatialBlend=.87f;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Logarithmic;
                source.minDistance=2.4f;
                source.maxDistance=18;
                previousCycle[i]=-1;
            }
        }

        void Contact(int limb,float cycle,Vector3 point)
        {
            float previous=previousCycle[limb];
            previousCycle[limb]=cycle;
            if(previous<0 || cycle>=previous || runBlend<.35f || pursuit.ExitStruggle)return;
            var audio=contacts[limb];
            if(!audio || !audio.clip)return;
            audio.transform.position=point;
            audio.pitch=(limb%2==0?.92f:1.04f)+.046f*Mathf.Sin(Time.time*17);
            audio.volume=(limb<2?.55f:.36f)*runBlend;
            audio.Play();
        }

        void BindVent(Transform model)
        {
            foreach(var t in model.GetComponentsInChildren<Transform>(true)){
                if(t==model)continue;
                ventBind.Add((t,Quaternion.Inverse(model.rotation)*t.rotation));
                switch(t.name){
                    case "Pelvis": pelvis=t; break;
                    case "Leg.Massive.Foot": legA=t; break;
                    case "Leg.Thin.Foot": legB=t; break;
                    case "Jaw": jaw=t; break;
                    case "Head": t.localScale*=1.39f;break;
                    case "ClawArm.Upper": t.localScale*=1.24f;break;
                    case "FlowerArm.Upper": t.localScale*=1.12f;break;
                }
            }
        }

        void CrawlInVent()
        {
            var body=pursuit.monster;
            var forward=body.right;
            var lateral=body.forward;
            float dt=Time.deltaTime;
            float travel=ventSample?Vector3.Distance(lastVent,body.position):0;
            lastVent=body.position;ventSample=true;
            if(travel>1)travel=0;
            float velocity=travel/Mathf.Max(.001f,dt);
            runBlend=Mathf.MoveTowards(runBlend,pursuit.ExitStruggle?0:Mathf.InverseLerp(.12f,1.6f,velocity),dt*6);
            phase=Mathf.Repeat(phase+travel/2.45f,1);
            foreach(var joint in ventBind)joint.bone.rotation=body.rotation*joint.bind;
            Vector3 P(float x,float y,float z)=>body.position+forward*x+Vector3.up*y+lateral*z;
            float breath=Mathf.Sin(Time.time*3.65f);
            float reach=pursuit.ExitReach;
            Idle_추격전(breath,reach);
            float sway=Mathf.Sin(phase*Mathf.PI*2)*runBlend;
            pelvis.position=P(-.72f+.18f*reach,.51f+.035f*breath+.07f*Mathf.Abs(sway),sway*.085f);
            chest.rotation=Quaternion.AngleAxis(sway*11+reach*12,Vector3.up)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(-sway*8,Vector3.up)*head.rotation;
            추격전_따라오기(legA,1,.32f,false);
            추격전_따라오기(legB,-1,.82f,false);
            추격전_따라오기(claw,1,0,true);
            추격전_따라오기(flower,-1,.5f,true);

            void 추격전_따라오기(Transform tip,int side,float offset,bool arm)
            {
                if(!tip)return;
                float cycle=Mathf.Repeat(phase+offset,1);
                float swing=Mathf.Clamp01((cycle-.48f)/.52f);
                float lift=Mathf.Sin(swing*Mathf.PI);
                float step=cycle<.48f?.5f-cycle/.48f:Mathf.SmoothStep(-.5f,.5f,swing);
                float x=arm?.53f:-1.1f;
                float y=arm?(side>0?.23f:.43f):.16f;
                float z=arm?(side>0?.69f:.53f):.45f;
                var target=P(x+step*runBlend*(arm?1.14f:.78f),y+lift*runBlend*(arm?.56f:.26f),
                    side*(z+.06f*lift*runBlend));
                if(arm && pursuit.ExitStruggle){
                    var grip=side>0?pursuit.ClawGrip:pursuit.FlowerGrip;
                    target=Vector3.Lerp(target,grip,pursuit.GrateGrip);
                }
                var pole=arm?lateral*side*.62f-forward*.5f+Vector3.up*.35f:
                    forward*.53f+lateral*side*.6f+Vector3.down*.1f;
                PullBar(tip,target,1,pole);
                Contact((arm?0:2)+(side>0?0:1),cycle,tip.position);
                if(arm){
                    var bind=side>0?clawRest:flowerRest;
                    var line=side>0?new Vector3(.2f,-.8f,.1f):new Vector3(.21f,-.37f,0);
                    var aim=forward*.82f+Vector3.down*.43f;
                    if(pursuit.ExitStruggle)aim=Vector3.Lerp(aim,forward+Vector3.down*.08f,pursuit.GrateGrip);
                    tip.rotation=Quaternion.FromToRotation(body.rotation*line,aim)*body.rotation*bind;
                }
            }
        }

        Quaternion clawRest,flowerRest;
        void Idle_추격전(float breath,float reach)
        {
            float weight=1-runBlend;
            var up=Vector3.up;
            var axis=pursuit.monster.forward;
            chest.rotation=Quaternion.AngleAxis(-6+weight*breath*3,axis)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(6+4*reach,axis)*neck.rotation;
            head.rotation=Quaternion.AngleAxis(weight*4*Mathf.Sin(Time.time*1.72f),up)*head.rotation;
            if(jaw)jaw.rotation=Quaternion.AngleAxis(-10-6*breath-17*reach,axis)*jaw.rotation;
        }

        void LateUpdate()
        {
            if (!targetRoot) return;
            targetRoot.localPosition = restTarget + targetRoot.parent.InverseTransformVector(
                sourceRoot.parent.TransformVector(sourceRoot.localPosition - restRoot));
            foreach (var joint in joints)
                joint.target.rotation = joint.source.rotation * joint.offset;
            if(pelvis && pursuit && (pursuit.Rules.stage==Stage.Vent || pursuit.ExitStruggle)){
                CrawlInVent();
                return;
            }
            if(pursuit && pursuit.ExitStruggle && pursuit.GrateGrip>0){
                PullBar(claw,pursuit.ClawGrip,pursuit.GrateGrip);
                PullBar(flower,pursuit.FlowerGrip,pursuit.GrateGrip);
            }
            float weight=pursuit?pursuit.InspectionWeight:0;
            if(weight<=0)return;
            var axis=Vector3.Cross(Vector3.up,pursuit.monster.right);
            if(chest)chest.rotation=Quaternion.AngleAxis(weight*22,axis)*chest.rotation;
            if(neck)neck.rotation=Quaternion.AngleAxis(weight*8,axis)*neck.rotation;
            if(head)head.rotation=Quaternion.AngleAxis(weight*13*Mathf.Sin(Time.time*2.35f),Vector3.up)*
                Quaternion.AngleAxis(-weight*12,axis)*head.rotation;
        }

        // Solve the two arm chains after retargeting, keeping the animated elbow bend.
        static void PullBar(Transform wrist,Vector3 goal,float blend,Vector3 hint=default)
        {
            if(!wrist)return;
            var elbow=wrist.parent;
            var shoulder=elbow.parent;
            var delta=goal-shoulder.position;
            var axis=delta.normalized;
            float upper=Vector3.Distance(shoulder.position,elbow.position);
            float lower=Vector3.Distance(elbow.position,wrist.position);
            float reach=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
            float along=(upper*upper-lower*lower+reach*reach)/(2*reach);
            var pole=Vector3.ProjectOnPlane(hint==Vector3.zero?elbow.position-shoulder.position:hint,axis).normalized;
            var bend=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var start=shoulder.rotation;
            var flex=elbow.localRotation;
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,bend)*start;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,axis*reach-bend)*elbow.rotation;
            shoulder.rotation=Quaternion.Slerp(start,shoulder.rotation,blend);
            elbow.localRotation=Quaternion.Slerp(flex,elbow.localRotation,blend);
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
        }
    }
}
