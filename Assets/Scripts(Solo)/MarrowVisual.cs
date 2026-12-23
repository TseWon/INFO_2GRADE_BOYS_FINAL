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
        Quaternion closedMandible;
        Vector3 mandibleRest;
        Vector3 restRoot, restTarget, arrivalHeadRest, arrivalChestRest;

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
                if(gameObject.scene.name=="SoloScene1"){
                    if(target.name=="Head")target.localScale*=.94f;
                    if(target.name=="ClawArm.Upper" || target.name=="FlowerArm.Upper")target.localScale*=1.24f;
                }
                if(target.name=="ClawArm.Hand")claw=target;
                if(target.name=="FlowerArm.Wrist")flower=target;
                if(target.name=="Chest"){chest=target;arrivalChestRest=chest.localPosition;}
                if(target.name=="Neck")neck=target;
                if(target.name=="Head"){head=target;arrivalHeadRest=head.localPosition;}
                if(target.name=="Jaw"){
                    jaw=target;
                    closedMandible=jaw.localRotation;
                    mandibleRest=jaw.localPosition;
                }
                if(target.name=="Leg.Massive.Foot")legA=target;
                if(target.name=="Leg.Thin.Foot")legB=target;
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

            if(gameObject.scene.name is "SoloScene1" or "SoloScene4" or "SoloScene5"){
                var split=Resources.Load<Mesh>(gameObject.scene.name=="SoloScene1" ? "D9/Marrow/ArrivalMandible" : "D9/Marrow/ArticulatedMarrow");
                if(split)skin.sharedMesh=split;
                var rig=skin.bones;
                int hi=System.Array.IndexOf(rig,head);
                int ji=System.Array.FindIndex(rig,t=>t.name=="Jaw");
                var meshFromModel=skin.transform.worldToLocalMatrix*instance.transform.localToWorldMatrix;
                upperToBone=skin.sharedMesh.bindposes[hi]*meshFromModel;
                lowerToBone=skin.sharedMesh.bindposes[ji]*meshFromModel;
                if(gameObject.scene.name=="SoloScene5"){
                BindVent(instance.transform);
                PrepareContacts();
                clawRest=Quaternion.Inverse(instance.transform.rotation)*claw.rotation;
                flowerRest=Quaternion.Inverse(instance.transform.rotation)*flower.rotation;
                }
            }
            surface = new Material(original.sharedMaterial);
            surface.mainTexture = color;
            surface.mainTextureScale = Vector2.one;
            surface.mainTextureOffset = Vector2.zero;
            surface.color = Color.white;
            surface.DisableKeyword("_NORMALMAP");
            if (surface.HasProperty("_Glossiness")) surface.SetFloat("_Glossiness", .31f);
            if(gameObject.scene.name=="SoloScene1"){
                surface.EnableKeyword("_EMISSION");
                surface.SetTexture("_EmissionMap",Resources.Load<Texture2D>("D9/Marrow/WhiteIris"));
                surface.SetColor("_EmissionColor",Color.white*2.1f);
                skullFill=new GameObject("Snow bounce").AddComponent<Light>();
                skullFill.transform.SetParent(transform,false);
                skullFill.range=2.6f;
                skullFill.color=new Color(.74f,.85f,1);
                skullFill.intensity=.84f;
            }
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
        Vector3[] palate=new Vector3[18];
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
                bool exterior=pursuit.sceneNumber==1;
                if(exterior)palate=new Vector3[49];
                cavity.vertices=palate;
                var tris=new List<int>();
                if(exterior){
                    var colors=new Color[49];
                    colors[0]=new Color(.013f,.006f,.009f);
                    for(int i=0;i<24;i++){
                        int a=1+i,b=1+(i+1)%24;
                        colors[a]=new Color(.044f,.014f,.018f);
                        colors[a+24]=new Color(.114f,.042f,.045f);
                        tris.AddRange(new[]{0,a,b,a,a+24,b+24,a,b+24,b});
                    }
                    cavity.colors=colors;
                }else for(int i=0;i<8;i++){
                    int a=i*2;
                    tris.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2,a+2,a+1,a,a+2,a+3,a+1});
                }
                cavity.SetTriangles(tris,0);
                inside.AddComponent<MeshFilter>().sharedMesh=cavity;
                if(exterior)lining=new Material(Shader.Find("Sprites/Default"));
                else{
                    lining=new Material(pupil){mainTexture=null,color=new Color(.048f,.009f,.012f)};
                    lining.DisableKeyword("_EMISSION");
                    lining.SetFloat("_Glossiness",0);
                }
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
            if(pursuit.sceneNumber==1){
                // Two curved rings recessed behind the tooth rows.
                palate[0]=mouth.InverseTransformPoint(mouth.position-mouth.forward*(unit*.11f));
                for(int i=0;i<24;i++){
                    float a=i*Mathf.PI/12;
                    float y=Mathf.Sin(a);
                    float x=Mathf.Cos(a);
                    for(int ring=0;ring<2;ring++){
                        float radius=ring==0?.7f:1;
                        var center=Vector3.Lerp(lower,upper,.5f+.5f*radius*y);
                        var inset=new Vector3(.068f*x*radius,.019f*y*radius,-.022f-.047f*(1-ring)-.015f*x*x);
                        palate[1+i+ring*24]=mouth.InverseTransformPoint(center+basis*inset*unit);
                    }
                }
            }else for(int i=0;i<=8;i++){
                float x=(i-4)*.25f;
                float halfWidth=.056f;
                var recess=unit*(basis*new Vector3(halfWidth*x,0,-.034f-.016f*(1-x*x)));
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
                var gaze=(pursuit.player.viewCamera.transform.position-eye.position).normalized;
                eye.rotation=Quaternion.LookRotation(gaze);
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

        // Exterior animation is evaluated after retargeting, in the creature's local axes.
        void ArrivalPose()
        {
            var body=pursuit.monster;
            float t=pursuit.ArrivalTime;
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float watch=1-Ease(.51f,.99f);

            var axis=body.forward;
            var ahead=body.right;
            float breath=Mathf.Sin(Time.time*1.7f);
            float twitch=Ease(.23f,.27f)-Ease(.51f,.7f);
            chest.localPosition=arrivalChestRest;
            head.localPosition=arrivalHeadRest;
            if(watch>0){
                // The shoulder girdle slides around the jamb. Keep the skull seated on the neck.
                float lean=Ease(.04f,.22f)-.28f*Ease(.36f,.46f);
                chest.rotation=Quaternion.AngleAxis((-8+2*breath)*watch,axis)*chest.rotation;
                neck.rotation=Quaternion.AngleAxis((8+4*twitch)*watch,axis)*neck.rotation;
                var peek=new Vector3(-7.94f-.25f*lean,3.06f+.025f*breath-.095f*lean,-61.25f-.16f*lean);
                chest.position+=(peek-head.position)*watch;
                float grip=1-Ease(.69f,.87f);
                PullBar(claw,pursuit.CornerWrist,grip,Vector3.left+Vector3.down*.4f);
                var nails=new Vector3(.88f,-.34f,.30f).normalized;
                claw.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(claw.up,nails),grip)*claw.rotation;
                PullBar(flower,body.position+new Vector3(-.32f,1.28f,.37f),watch,Vector3.back);

            }


            // Brace on the snow before driving the shoulders and skull toward the listener.
            float plant=Ease(1.77f,1.95f)*(1-Ease(3.17f,3.49f));
            if(plant>0){
                float lunge=Ease(1.96f,2.15f)*(1-Ease(3.04f,3.39f));
                var root=new Vector3(-3.25f,0,-63.82f);
                var f=Vector3.ProjectOnPlane(pursuit.player.transform.position-root,Vector3.up).normalized;
                var s=Vector3.Cross(f,Vector3.up);
                chest.rotation=Quaternion.AngleAxis(-plant*(23+14*lunge),axis)*chest.rotation;
                neck.rotation=Quaternion.AngleAxis(plant*(13+7*lunge),axis)*neck.rotation;
                var target=root+f*(1.37f+1.18f*lunge)+Vector3.up*(2.20f-.24f*lunge+.045f*Mathf.Sin(t*30));
                // Move the upper spine with the head so the neck retains its length.
                chest.position+=Vector3.ClampMagnitude(target-head.position,1.24f)*plant;
                PullBar(legA,root-f*1.28f+s*.85f+Vector3.up*.39f,plant,f+s*.35f);
                PullBar(legB,root-f*1.06f-s*.77f+Vector3.up*.36f,plant,f-s*.34f);
                PullBar(claw,root+f*1.55f+s*1.33f+Vector3.up*.44f,plant,s-f*.45f);
                PullBar(flower,root+f*1.32f-s*1.27f+Vector3.up*.44f,Ease(1.82f,1.97f)*(1-Ease(3.17f,3.49f)),-s-f*.45f);
            }

            float track=1-Ease(3.24f,3.65f);
            var aim=pursuit.player.viewCamera.transform.position-head.position;
            // Compensate for mip filtering when only a few pixels of the original iris are visible.
            float distanceFade=Mathf.InverseLerp(4,10,aim.magnitude);
            surface.SetColor("_EmissionColor",Color.white*Mathf.Lerp(.48f,2.1f,distanceFade));
            // Derive the face axes from the same bind matrix as the teeth, independent of the running pose.
            var skull=head.localToWorldMatrix*upperToBone;
            var face=Quaternion.LookRotation(skull.MultiplyVector(Vector3.right),skull.MultiplyVector(Vector3.up));
            var stare=Quaternion.LookRotation(aim,Vector3.up)*Quaternion.Euler(1.5f*watch-6*pursuit.ArrivalRoar,0,-watch*(7+11*twitch+1.5f*breath));
            var correction=stare*Quaternion.Inverse(face);
            head.rotation=Quaternion.Slerp(Quaternion.identity,correction,track*(1-.05f*pursuit.ArrivalRoar))*head.rotation;
            skullFill.transform.position=head.position+Vector3.Lerp(ahead,aim.normalized,track)*.86f+Vector3.up*.13f;

            float load=Ease(5.35f,5.68f)-Ease(5.74f,5.98f);
            float launch=Ease(5.72f,6.05f)-Ease(6.32f,6.78f);
            float fall=Ease(6.39f,6.93f);
            if(load+launch+fall>0){
                TakeOff(body,load,launch);
                Plunge(body,fall,Ease(6.95f,7.37f));
            }
            if(t>=3.68f && t<6.14f)MantleRoof(t,body);
            OpenArrivalJaw(t);
        }

        void OpenArrivalJaw(float t)
        {
            // Register the lower incisors to the skull every frame, cancelling any yaw from the run clip.
            var top=head.localToWorldMatrix*upperToBone;
            var up=top.MultiplyVector(Vector3.up);
            var front=top.MultiplyVector(Vector3.right);
            var hinge=Vector3.Cross(front,up).normalized;
            float gape=pursuit.ArrivalRoar*(.96f+.04f*Mathf.Cos(t*19));
            jaw.localPosition=mandibleRest;
            jaw.localRotation=closedMandible;
            jaw.rotation=Quaternion.AngleAxis(-19*gape,hinge)*jaw.rotation;
            var incisors=new Vector3(1.298f,2.136f,.043f);
            var lower=(jaw.localToWorldMatrix*lowerToBone).MultiplyPoint3x4(incisors);
            var goal=top.MultiplyPoint3x4(incisors)-gape*(up*.155f+front*.016f);
            jaw.position+=goal-lower;
            ArticulateJaw(Quaternion.LookRotation(Vector3.Cross(front,up),up),up.magnitude);
        }
        // Lock each wrist in world space while the torso moves over the sloping lip.
        void MantleRoof(float t,Transform body)
        {
            float S(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float hold=S(3.68f,4.06f)*(1-S(5.86f,6.08f));
            float fold=S(4.38f,5.17f)-S(5.71f,6.04f);
            var side=body.forward;
            var forward=body.right;
            chest.rotation=Quaternion.AngleAxis(hold*14-48*fold,side)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(hold*11+13*fold,side)*neck.rotation;
            float left=S(3.68f,4.12f)*(1-S(5.28f,5.55f));
            float right=S(3.91f,4.35f)*(1-S(5.12f,5.43f));
            var near=new Vector3(-5.35f,5.17f,-61.22f);
            var far=new Vector3(-3.55f,5.55f,-61.22f);
            PullBar(claw,near,left,side-forward*.45f);
            PullBar(flower,far,right,-side-forward*.45f);
            float planted=S(4.85f,5.31f)*(1-S(5.96f,6.13f));
            float trailing=S(5.12f,5.55f)*(1-S(5.87f,6.09f));
            PullBar(legA,new Vector3(-5.03f,5.48f,-60.95f),planted,forward+side*.36f);
            PullBar(legB,new Vector3(-3.94f,5.70f,-60.72f),trailing,forward-side*.33f);
        }


        void TakeOff(Transform body,float load,float push)
        {
            var up=Vector3.up;
            var forward=body.right;
            var side=body.forward;
            chest.rotation=Quaternion.AngleAxis(32*push-18*load,side)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(12*push+11*load,side)*neck.rotation;
            var reach=body.position+forward*1.15f+up*(.42f+3.25f*push);
            PullBar(claw,reach+side*.62f,Mathf.Clamp01(load+push),-forward+side);
            PullBar(flower,reach-side*.85f-forward*.68f-up*.32f,Mathf.Clamp01(load+push),-forward-side);
            PullBar(legA,body.position+side*.39f-forward*(.73f+.8f*push)+up*(.26f+.45f*load),Mathf.Clamp01(load+push),forward);
            PullBar(legB,body.position-side*.45f-forward*.49f+up*(.34f+.58f*load+1.04f*push),Mathf.Clamp01(load+push),forward);
        }

        void Plunge(Transform body,float weight,float dive)
        {
            if(weight<=0)return;
            var forward=body.right;
            var side=body.forward;
            chest.rotation=Quaternion.AngleAxis(-weight*(33+26*dive),side)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(13*weight,side)*neck.rotation;
            var contact=body.position+forward*1.24f+Vector3.up*(.18f-dive);
            PullBar(claw,contact+side*.73f,weight,side-forward);
            PullBar(flower,contact-side*.92f+Vector3.up*.29f,weight,-side-forward);
            // Extend behind the hips along the dive, allowing a little knee flexion.
            void StreamLeg(Transform foot,float spread,float rise,float extension){
                var knee=foot.parent;
                var hip=knee.parent;
                float length=Vector3.Distance(hip.position,knee.position)+Vector3.Distance(knee.position,foot.position);
                var trail=(-forward*(1-.63f*dive)+Vector3.up*(rise+1.22f*dive)+side*spread).normalized;
                PullBar(foot,hip.position+trail*(length*extension),weight,forward+Vector3.down);
            }
            StreamLeg(legA,.11f,.44f,.992f);
            StreamLeg(legB,-.09f,.26f,.975f);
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
            if(pursuit && pursuit.sceneNumber==1 && head && jaw){
                ArrivalPose();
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
