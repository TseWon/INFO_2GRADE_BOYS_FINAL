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
            // Preserve the horizontal rest pose before retargeting the ground locomotion.
            if(gameObject.scene.name=="SoloScene3"){
                foreach(var bone in instance.GetComponentsInChildren<Transform>(true)){
                    if(bone.name=="Leg.Massive.Foot")roofFootA=bone;
                    if(bone.name=="Leg.Thin.Foot")roofFootB=bone;
                    if(bone!=instance.transform)
                        roofPose.Add((bone,Quaternion.Inverse(instance.transform.rotation)*bone.rotation));
                }
            }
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

            if(gameObject.scene.name is "SoloScene4" or "SoloScene5"){
                var split=Resources.Load<Mesh>("D9/Marrow/ArticulatedMarrow");
                if(split)skin.sharedMesh=split;
                var rig=skin.bones;
                int hi=System.Array.IndexOf(rig,head);
                int ji=System.Array.FindIndex(rig,t=>t.name=="Jaw");
                var meshFromModel=skin.transform.worldToLocalMatrix*instance.transform.localToWorldMatrix;
                upperToBone=skin.sharedMesh.bindposes[hi]*meshFromModel;
                lowerToBone=skin.sharedMesh.bindposes[ji]*meshFromModel;
                jaw=rig[ji];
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
        float phase,runBlend,stridePair;
        readonly Transform[] eyes=new Transform[2];
        Material iris, pupil;
        Light skullFill;
        Vector3 flowerSize;
        Matrix4x4 upperToBone,lowerToBone;
        Transform lowerArch, upperArch;
        Mesh cavity;
        Material enamel, lining;
        readonly Vector3[] palate=new Vector3[18];
        Transform MakeArch(int row,Transform anchor)
        {
            var rng=new System.Random(482+row);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var verts=new List<Vector3>();var indices=new List<int>();
            for(int i=-5;i<=5;i++){
                if(row<0 && i==2)continue;
                float a=(i+R(-.12f,.12f))*.201f;
                float length=R(.021f,.05f)+(Mathf.Abs(i)==3?.026f:0);
                float lean=R(-.011f,.011f),hook=R(.009f,.024f),width=R(.004f,.0068f);
                int first=verts.Count;
                for(int k=0;k<=4;k++){
                    float t=k/4f;
                    float r=width*(1-.98f*Mathf.Pow(t,1.55f));
                    for(int j=0;j<8;j++){
                        float b=j*Mathf.PI/4;
                        verts.Add(new Vector3(.052f*Mathf.Sin(a)+r*Mathf.Cos(b)+lean*t,
                            -row*length*t,
                            .047f*(Mathf.Cos(a)-1)+r*Mathf.Sin(b)+.013f*t-hook*t*t));
                        if(k==4)continue;
                        int v=first+k*8+j,w=first+k*8+(j+1)%8;
                        if(row>0)indices.AddRange(new[]{v,w,v+8,w,w+8,v+8});
                        else indices.AddRange(new[]{v,v+8,w,w,v+8,w+8});
                    }
                }
            }
            var mesh=new Mesh{name="Marrow teeth"};
            mesh.SetVertices(verts);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            var teeth=new GameObject(row>0?"Maxillary teeth":"Mandibular teeth");
            teeth.transform.SetParent(anchor,false);
            teeth.AddComponent<MeshFilter>().sharedMesh=mesh;
            teeth.AddComponent<MeshRenderer>().sharedMaterial=enamel;
            return teeth.transform;
        }

        void ArticulateJaw(Quaternion skull,float unit)
        {
            if(!upperArch){
                enamel=new Material(surface){mainTexture=null,color=new Color(.44f,.38f,.31f)};
                enamel.SetFloat("_Glossiness",.18f);
                upperArch=MakeArch(1,head);
                lowerArch=MakeArch(-1,jaw);
                var inside=new GameObject("Oral cavity");
                inside.transform.SetParent(pursuit.monster,false);
                pursuit.DuctMaw=inside.transform;
                cavity=new Mesh{name="Inner jaw lining"};
                cavity.MarkDynamic();
                cavity.vertices=palate;
                var tris=new List<int>();
                for(int i=0;i<8;i++){
                    int a=i*2;
                    tris.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2,a+2,a+1,a,a+2,a+3,a+1});
                }
                cavity.SetTriangles(tris,0);
                inside.AddComponent<MeshFilter>().sharedMesh=cavity;
                lining=new Material(pupil ? pupil : surface){mainTexture=null,color=new Color(.048f,.009f,.012f)};
                lining.SetFloat("_Glossiness",0);
                inside.AddComponent<MeshRenderer>().sharedMaterial=lining;
            }
            var front=skull*Vector3.right;
            var up=skull*Vector3.up;
            var basis=Quaternion.LookRotation(front,up);
            var top=head.localToWorldMatrix*upperToBone;
            var bottom=jaw.localToWorldMatrix*lowerToBone;
            var upper=top.MultiplyPoint3x4(new Vector3(1.298f,2.154f,.043f));
            var lower=bottom.MultiplyPoint3x4(new Vector3(1.298f,2.136f,.043f));
            basis=Quaternion.LookRotation(top.MultiplyVector(Vector3.right),top.MultiplyVector(Vector3.up));
            upperArch.SetPositionAndRotation(upper,basis);
            lowerArch.SetPositionAndRotation(lower,Quaternion.LookRotation(bottom.MultiplyVector(Vector3.right),bottom.MultiplyVector(Vector3.up)));
            upperArch.localScale=Vector3.one*(unit/head.lossyScale.x);
            lowerArch.localScale=Vector3.one*(unit/jaw.lossyScale.x);
            var mouth=pursuit.DuctMaw;
            mouth.SetPositionAndRotation((upper+lower)*.5f,basis);
            for(int i=0;i<=8;i++){
                float x=(i-4)*.25f;
                var recess=unit*(basis*new Vector3(.056f*x,0,-.034f-.016f*(1-x*x)));
                palate[2*i]=mouth.InverseTransformPoint(upper+recess+up*(.021f*unit));
                palate[2*i+1]=mouth.InverseTransformPoint(lower+recess-up*(.024f*unit));
            }
            cavity.vertices=palate;
            cavity.RecalculateNormals();
            cavity.RecalculateBounds();
        }


        void VentEyes(Transform body,Quaternion headBind)
        {
            if(!jaw)return;
            if(!iris){
                skullFill=new GameObject("Vent face bounce").AddComponent<Light>();
                skullFill.transform.SetParent(body,false);
                skullFill.range=2.45f;
                var bounce=new GameObject("Duct reflected light").AddComponent<Light>();
                bounce.transform.SetParent(body,false);
                bounce.transform.position=body.position+body.right*.95f+Vector3.up*.93f;
                bounce.color=new Color(.71f,.83f,1);
                bounce.range=3.6f;
                bounce.intensity=.72f;
                bounce.shadows=LightShadows.None;
                skullFill.color=new Color(.94f,.84f,.74f);
                iris=new Material(surface){mainTexture=null,color=new Color(.68f,.72f,.74f)};
                iris.EnableKeyword("_EMISSION");
                pupil=new Material(iris){color=Color.black};
                pupil.DisableKeyword("_EMISSION");
                for(int i=0;i<2;i++){
                    var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name="Socket iris";eye.GetComponent<Collider>().enabled=false;
                    eye.GetComponent<Renderer>().sharedMaterial=iris;
                    eyes[i]=eye.transform;eyes[i].SetParent(body,true);
                    var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dot.name="Pupil";dot.GetComponent<Collider>().enabled=false;
                    dot.GetComponent<Renderer>().sharedMaterial=pupil;
                    dot.transform.SetParent(eyes[i],false);
                    dot.transform.localPosition=Vector3.forward*.455f;
                    dot.transform.localScale=new Vector3(.35f,.63f,.18f);
                }
            }
            iris.SetColor("_EmissionColor",new Color(.89f,.96f,1)*(.37f*(1-pursuit.Pinned)));
            skullFill.transform.position=head.position+body.right*.81f+Vector3.up*.1f;
            skullFill.intensity=.61f*(1-pursuit.Pinned);
            float unit=Vector3.Distance(head.position,jaw.position)/.164f;
            var skull=head.rotation*Quaternion.Inverse(headBind)*body.rotation;
            var side=skull*Vector3.forward;
            var front=skull*Vector3.right;
            var up=skull*Vector3.up;
            for(int i=0;i<2;i++){
                var eye=eyes[i];
                eye.position=head.position+unit*(front*.217f-up*.01f+side*(i==0?-.049f:.091f));
                // The second socket sits farther out on the asymmetric skull.
                if(i==1)eye.position+=unit*(side*.035f+Vector3.Cross(Vector3.up,side).normalized*.048f+Vector3.up*.01f);
                eye.rotation=Quaternion.LookRotation(pursuit.player.viewCamera.transform.position-eye.position);
                eye.localScale=Vector3.one*(unit*.032f/body.lossyScale.x)*(1-pursuit.DuctGrab);
            }
            if(pursuit.DuctGrab>0)ArticulateJaw(skull,unit);
        }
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
            if(pursuit.Pinned>0 || previous<0 || cycle>=previous || runBlend<.35f || pursuit.ExitStruggle)return;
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
            stridePair=Mathf.Repeat(stridePair+travel/2.95f,2);
            phase=Mathf.Repeat(stridePair,1);
            foreach(var joint in ventBind)joint.bone.rotation=body.rotation*joint.bind;
            Vector3 P(float x,float y,float z)=>body.position+forward*x+Vector3.up*y+lateral*z;
            float breath=Mathf.Sin(Time.time*3.65f)*(1-pursuit.Pinned);
            float reach=pursuit.ExitReach;
            var headBind=head.rotation;
            Idle_추격전(breath,reach);
            float sway=Mathf.Sin(phase*Mathf.PI*2)*runBlend;
            float pinned=pursuit.Pinned;
            float lift=Mathf.Max(runBlend,Mathf.Clamp01(3*pursuit.DuctGrab))*(1-pinned);
            pelvis.position=P(-.72f+.18f*reach,Mathf.Lerp(.51f+.20f*lift+.035f*breath+.07f*Mathf.Abs(sway),
                .17f,pinned),sway*.085f+.08f*pinned);
            // Lift the shoulder girdle but tuck the chin down towards the runner.
            chest.rotation=Quaternion.AngleAxis(16*lift-22*pinned,body.forward)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(10*lift-13*pinned,body.forward)*neck.rotation;
            head.rotation=Quaternion.AngleAxis(-29*lift+21*pinned,body.forward)*head.rotation;
            head.rotation=Quaternion.AngleAxis(pinned*(31+7*pursuit.CryWeight*Mathf.Sin(Time.time*28)),forward)*head.rotation;
            if(jaw){
                float gape=25*pursuit.DuctBite+24*pursuit.CryWeight;
                jaw.rotation=Quaternion.AngleAxis(-gape,body.forward)*jaw.rotation;
            }
            chest.rotation=Quaternion.AngleAxis(sway*11+reach*12,Vector3.up)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(-sway*8,Vector3.up)*head.rotation;
            chest.rotation=Quaternion.AngleAxis(12*lift*Mathf.Sin(stridePair*Mathf.PI),forward)*chest.rotation;
            VentEyes(body,headBind);
            if(flower){
                if(flowerSize==Vector3.zero)flowerSize=flower.localScale;
                flower.localScale=flowerSize*Mathf.Lerp(.62f,.54f,pursuit.GrateGrip);
            }
            추격전_따라오기(legA,1,.32f,false);
            추격전_따라오기(legB,-1,.82f,false);
            추격전_따라오기(claw,1,0,true);
            추격전_따라오기(flower,-1,.5f,true);

            void 추격전_따라오기(Transform tip,int side,float offset,bool arm)
            {
                if(!tip)return;
                float cycle=Mathf.Repeat(phase+offset,1);
                float swing=Mathf.Clamp01((cycle-.48f)/.52f);
                float swingLift=Mathf.Sin(swing*Mathf.PI);
                float step=cycle<.48f?.5f-cycle/.48f:Mathf.SmoothStep(-.5f,.5f,swing);
                float pair=Mathf.Repeat(stridePair+offset,2);
                float roof=pair<1?Mathf.SmoothStep(0,1,swing):Mathf.SmoothStep(1,0,swing);
                float x=arm?.46f:-.94f;
                float y=arm?(side>0?.23f:.43f):.16f;
                float z=arm?(side>0?.69f:.53f):.45f;
                var target=P(x+step*runBlend*(arm?1.14f:.78f),y+swingLift*runBlend*(arm?.56f:.26f),
                    side*(z+.06f*swingLift*runBlend));
                float brace=lift*(1-pursuit.GrateGrip);
                float clearance=side>0?.11f:.19f;
                float height=arm?Mathf.Lerp(.61f,1.65f-clearance,roof):.19f;
                float width=arm?Mathf.Lerp(1-clearance,side>0?.38f:.57f,roof):.76f;
                var plant=P(x+step*1.416f,height+swingLift*(arm?-.28f:.29f),
                    side*(width-(side>0?.15f:.055f)*swingLift));
                target=Vector3.Lerp(target,plant,brace);
                if(arm && pursuit.DuctGrab>0){
                    var camera=pursuit.player.viewCamera.transform;
                    float bite=pursuit.DuctBite;
                    var grip=camera.position+camera.forward*(side>0?.47f:.65f)+lateral*side*Mathf.Lerp(.78f,side>0?.44f:.71f,bite)
                        +Vector3.up*Mathf.Lerp(.22f,-.19f,bite);
                    target=Vector3.Lerp(target,grip,pursuit.DuctGrab);
                }
                if(arm && (pursuit.ExitStruggle || pinned>0)){
                    var grip=side>0?pursuit.ClawGrip:pursuit.FlowerGrip;
                    target=Vector3.Lerp(target,grip,pursuit.GrateGrip);
                }
                var pole=arm?lateral*side*.43f-forward*.84f+Vector3.up*(.35f-.59f*roof*brace):
                    forward*.53f+lateral*side*.6f+Vector3.down*.1f;
                PullBar(tip,target,1,pole);
                Contact((arm?0:2)+(side>0?0:1),cycle,tip.position);
                if(arm){
                    var bind=side>0?clawRest:flowerRest;
                    var line=side>0?new Vector3(.2f,-.8f,.1f):new Vector3(.21f,-.37f,0);
                    var aim=forward*.82f+Vector3.down*.43f;
                    aim=Vector3.Lerp(aim,forward+Vector3.up*(1-roof)*.42f-lateral*side*roof*.35f,brace);
                    if(pursuit.ExitStruggle || pinned>0)aim=Vector3.Lerp(aim,forward+Vector3.down*.08f,pursuit.GrateGrip);
                    aim=Vector3.Lerp(aim,forward*.72f-lateral*side*.08f+Vector3.down*.31f,pursuit.DuctGrab);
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
            if(jaw)jaw.rotation=Quaternion.AngleAxis(Mathf.Lerp(-10-6*breath-17*reach,-9,pursuit.DuctGrab),axis)*jaw.rotation;
        }

        internal Transform liftCar;
        internal Vector3 liftHead,liftHand;
        internal float liftRelease, liftTime;
        readonly List<(Transform bone,Quaternion bind)> roofPose=new();
        Transform roofFootA,roofFootB;

        void ClingToRoof()
        {
            float t=liftTime;
            float Step(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            // Brace opposite feet in succession. Knees and elbows fold down into the cabin.
            Vector3 Plant(float x,float z,float start){
                float u=Step(start,start+.47f);
                return liftCar.TransformPoint(new Vector3(x,4.82f-.22f*Mathf.Sin(u*Mathf.PI),z-.46f*u));
            }
            var body=GetComponentInParent<ProjectNullAnimationDriver>().transform;
            foreach(var joint in roofPose)joint.bone.rotation=body.rotation*joint.bind;
            float pull=Step(2.05f,2.96f)-Step(3.16f,3.43f);
            float weight=1-liftRelease;
            chest.rotation=Quaternion.AngleAxis(7*pull-3*Mathf.Sin(t*4),body.right)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(-18-9*pull,Vector3.right)*head.rotation;
            targetRoot.position+=liftCar.TransformPoint(liftHead)-head.position;
            PullBar(roofFootA,Plant(-.96f,-19.68f,.15f),weight,new Vector3(-1,-1,0));
            PullBar(roofFootB,Plant(1.25f,-19.62f,.64f),weight,new Vector3(1,-1,0));
            PullBar(flower,liftCar.TransformPoint(new Vector3(1.17f,4.72f,-21.22f)),weight,new Vector3(1,-1,0));
            PullBar(claw,liftCar.TransformPoint(liftHand),weight,new Vector3(-1,-1,0));
        }
        void LateUpdate()
        {
            if (!targetRoot) return;
            targetRoot.localPosition = restTarget + targetRoot.parent.InverseTransformVector(
                sourceRoot.parent.TransformVector(sourceRoot.localPosition - restRoot));
            foreach (var joint in joints)
                joint.target.rotation = joint.source.rotation * joint.offset;
            if(liftCar && head){
                ClingToRoof();
                return;
            }
            if(pursuit && pursuit.shelterCaught && pursuit.DuctGrab>0 && jaw && head){
                var body=pursuit.monster;
                float reach=pursuit.DuctGrab;
                chest.rotation=Quaternion.AngleAxis(-14*reach,body.forward)*chest.rotation;
                jaw.rotation=Quaternion.AngleAxis(-30*pursuit.DuctBite,body.forward)*jaw.rotation;
                ArticulateJaw(body.rotation,Vector3.Distance(head.position,jaw.position)/.164f);
                var grip=pursuit.player.transform.position+Vector3.up*1.47f-body.right*.32f;
                PullBar(claw,grip+body.forward*.43f,reach);
                PullBar(flower,grip-body.forward*.43f,reach);
                return;
            }
            if(pelvis && pursuit && (pursuit.Rules.stage==Stage.Vent || pursuit.ExitStruggle || pursuit.Pinned>0 || pursuit.DuctGrab>0)){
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
            if(upperArch)Destroy(upperArch.GetComponent<MeshFilter>().sharedMesh);
            if(lowerArch)Destroy(lowerArch.GetComponent<MeshFilter>().sharedMesh);
            if(cavity)Destroy(cavity);
            if(lining)Destroy(lining);
            if(enamel)Destroy(enamel);
            if(iris)Destroy(iris);if(pupil)Destroy(pupil);
            if (surface) Destroy(surface);
        }
    }
}
