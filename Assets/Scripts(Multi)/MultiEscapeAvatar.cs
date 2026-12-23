using UnityEngine;

namespace FacilityEscape
{
    internal enum HandAction { Push, Scan, Left, Right, Pull }

    public sealed class MultiEscapeAvatar : MonoBehaviour
    {
        [SerializeField] private MultiEscapePlayer player;
        [SerializeField] private Transform visualRoot, head, seatedLegs, standingLegs;
        private Vector3 restHead;
        private bool poseInitialized, wasFree;

        private void OnDestroy()
        {
            foreach(var cloth in garments) if(cloth!=null) Destroy(cloth.mesh);
        }
        private void Awake()
        {
            walk=player.GetComponent<MultiEscapeWalk>();
            if(visualRoot) restHead=head.localPosition;
        }

        private Transform suit;
        private readonly Transform[,] limbs = new Transform[2,6];
        private Vector3 previous;
        private float phase, weight;
        private bool walking;

        internal bool RemoteSprint;
        private float run, pace;
        private Vector3 heading=Vector3.forward;

        private Transform Crew(string id, Material[] materials, params int[] slots)
        {
            var part=new GameObject("Crew"+id,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(visualRoot,false);
            part.GetComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Foundry/Crew"+id);
            part.GetComponent<MeshRenderer>().sharedMaterials=System.Array.ConvertAll(slots,i=>materials[i]);
            return part.transform;
        }

        // One continuous tube per limb. Transport the cross-section along a rounded
        // joint so neither the outer seam nor the compressed inside opens on flexion.
        private sealed class Garment
        {
            const int Sides=20, Rows=37, Width=Sides+1;
            internal readonly Mesh mesh=new Mesh {name="Tailored cloth"};
            readonly Vector3[] points=new Vector3[Rows*Width], normals=new Vector3[Rows*Width];
            readonly Transform upper,lower;
            readonly bool sleeve;
            readonly GameObject surface;
            readonly Vector3[] radial=new Vector3[Width];

            internal Garment(Transform parent,Transform top,Transform bottom,bool arm,Material material)
            {
                upper=top;lower=bottom;sleeve=arm;
                surface=new GameObject(arm?"Sleeve":"Trouser",typeof(MeshFilter),typeof(MeshRenderer));
                surface.transform.SetParent(parent,false);
                surface.GetComponent<MeshFilter>().sharedMesh=mesh;
                surface.GetComponent<MeshRenderer>().sharedMaterial=material;
                var uv=new Vector2[points.Length];
                var triangles=new int[(Rows-1)*Sides*6];
                for(int j=0;j<Width;j++)
                {
                    float angle=2*Mathf.PI*j/Sides;
                    radial[j]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    for(int i=0;i<Rows;i++)
                    {
                        int k=i*Width+j;
                        uv[k]=new Vector2((float)j/Sides,i*(arm?.04f:.05f));
                        if(j==Sides || i==Rows-1) continue;
                        int n=(i*Sides+j)*6;
                        triangles[n]=k;triangles[n+1]=k+1;triangles[n+2]=k+Width;
                        triangles[n+3]=k+1;triangles[n+4]=k+Width+1;triangles[n+5]=k+Width;
                    }
                }
                mesh.MarkDynamic();mesh.vertices=points;mesh.uv=uv;mesh.triangles=triangles;
            }

            internal void Fit(bool firstPerson)
            {
                if(surface.activeSelf!=(!firstPerson || (sleeve && lower.gameObject.activeSelf))) surface.SetActive(!firstPerson || (sleeve && lower.gameObject.activeSelf));
                if(!surface.activeSelf)return;
                Vector3 joint=lower.localPosition;
                Vector3 a=upper.localPosition;
                Vector3 b=lower.localPosition+lower.localRotation*Vector3.up*lower.localScale.y;
                if(firstPerson)a=joint+(joint-b)*.15f;
                // Keep the trouser hem inside the high boot even when the foot pitches.
                if(!sleeve)b+=.032f*(b-joint).normalized;
                Vector3 u=(joint-a).normalized,v=(b-joint).normalized;
                float flex=(1-Vector3.Dot(u,v))*.5f;
                var frame=Quaternion.FromToRotation(Vector3.down,u);
                float round=Mathf.Min(sleeve?.118f:.155f,Mathf.Min((joint-a).magnitude,(b-joint).magnitude)*.55f);
                Vector3 start=joint-u*round,end=joint+v*round;
                for(int i=0;i<Rows;i++)
                {
                    float t=(i-18)/18f;
                    float f=Mathf.Clamp01((i-12)/12f);
                    Vector3 dir=Vector3.Slerp(u,v,f);
                    Vector3 center=i<12?Vector3.Lerp(a,start,(i-3)/9f):
                        i>24?Vector3.Lerp(end,b,(i-24)/12f):
                        Vector3.Lerp(Vector3.Lerp(start,joint,f),Vector3.Lerp(joint,end,f),f);
                    var rot=Quaternion.FromToRotation(u,dir)*frame;
                    float radius=sleeve?Mathf.Lerp(.083f,.065f,1+t):Mathf.Lerp(.109f,.083f,1+t);
                    if(t>0)radius=Mathf.Lerp(radius,sleeve?.046f:.062f,t)+.009f*Mathf.Sin(t*Mathf.PI);
                    if(i<4){
                        center-=u*radius*(1-i*.25f);
                        radius*=Mathf.Sqrt(1-Mathf.Pow(1-i*.25f,2));
                    }
                    if(i==Rows-1)radius*=.6f;
                    float crease=Mathf.Exp(-t*t*13);
                    for(int j=0;j<Width;j++)
                    {
                        Vector3 normal=rot*radial[j];
                        float inside=Mathf.Max(0,Vector3.Dot(normal,v-u)*.5f);
                        float fold=Mathf.Sin(32*t+radial[j].z*2+radial[j].x);
                        float r=radius*(1+crease*(fold*(.045f+.08f*flex)-inside*.24f)+.019f*Mathf.Sin(t*21+radial[j].x*3));
                        int k=i*Width+j;
                        points[k]=center+normal*r;
                        normals[k]=(normal-dir*(crease*.23f*Mathf.Cos(32*t+radial[j].z*2+radial[j].x))).normalized;
                    }
                }
                mesh.vertices=points;mesh.normals=normals;mesh.RecalculateBounds();
            }
        }
        private readonly Garment[] garments=new Garment[4];
        private readonly Transform[] collars=new Transform[2];
        private void FitClothing()
        {
            for(int i=0;i<2;i++)
            {
                var cuff=collars[i];
                if(cuff.gameObject.activeSelf==armsOnly)cuff.gameObject.SetActive(!armsOnly);
                if(armsOnly)continue;
                cuff.localPosition=limbs[i,2].localPosition;
                cuff.localRotation=Quaternion.FromToRotation(Vector3.up,limbs[i,1].localPosition-cuff.localPosition);
            }
            foreach(var cloth in garments) cloth.Fit(armsOnly);
        }

        private MeshRenderer faceRenderer;
        private readonly Texture[] lids=new Texture[3];
        private MaterialPropertyBlock expression;
        private double nextBlink;
        private int lastLid;

        private void UpdateEyes()
        {
            double now=Time.timeAsDouble;
            double t=now-nextBlink;
            int lid=t<0 || t>=.16 ? 0 : t<.035 || t>.096 ? 1 : 2;
            if(t>=.16) nextBlink=now+2.7+1.8*Mathf.PerlinNoise((float)now,player.Role==EscapeRole.HostA?1:8);
            if(lid==lastLid)return;
            lastLid=lid;
            // Only override facial skin. The hands share its base material.
            expression.SetTexture("_MainTex",lids[lid]);
            faceRenderer.SetPropertyBlock(expression,0);
        }

        private void BuildRig()
        {
            bool b=player.Role==EscapeRole.ParticipantB;
            var codes=new[]{"242226",b?"27777D":"B55029","384453","EAD59C",b?"A16C50":"C38B6D",b?"211F24":"372720"};
            var palette=System.Array.ConvertAll(codes,c=>Resources.Load<Material>("Foundry/Crew"+c));
            skin=Resources.Load<Material>(b?"Foundry/CrewSkin1":"Foundry/CrewSkin0");
            var face=Crew(b?"Face1":"Face0",new[]{skin,palette[5]},0,1);
            face.SetParent(head,false);
            faceRenderer=face.GetComponent<MeshRenderer>();
            expression=new MaterialPropertyBlock();
            lids[0]=skin.mainTexture;
            lids[1]=Resources.Load<Texture2D>(b?"Foundry/CrewLid1":"Foundry/CrewLid0");
            lids[2]=Resources.Load<Texture2D>(b?"Foundry/CrewBlink1":"Foundry/CrewBlink0");
            nextBlink=Time.timeAsDouble+(b?3.4:1.9);
            foreach(Transform t in head)
            {
                if(t.name=="Head" || t.name=="Face") t.gameObject.SetActive(false);
                if(t.name=="Blindfold" || t.name=="Visor"){
                    t.localPosition=new Vector3(0,.008f,.121f);
                    t.localScale=new Vector3(.264f,.073f,.05f);
                }
                if(t.name=="EarDefenders") t.localScale=Vector3.one*.81f;
            }
            suit=Crew("Coat",palette,0,1,2,3,4);
            for(int side=0;side<2;side++)
            {
                limbs[side,0]=Crew("Thigh",palette,0,2);
                if(side==0) limbs[side,0].localScale=new Vector3(-1,1,1);
                limbs[side,1]=Crew("Calf",palette,0);
                limbs[side,2]=Crew("Shoe",palette,0,2);
                collars[side]=Crew("Collar",palette,0,2);
                limbs[side,3]=Crew("Arm",palette,3);
                limbs[side,4]=Crew("Cuff",palette,0);
                limbs[side,5]=Crew("Palm",new[]{skin},0);
                if(side==0) limbs[side,5].localScale=new Vector3(-1,1,1);
                else
                {
                    rightHand=limbs[side,5].GetComponent<MeshFilter>();
                    relaxed=rightHand.sharedMesh;
                    pointing=Resources.Load<Mesh>("Foundry/CrewTap");
                    closed=Resources.Load<Mesh>("Foundry/CrewHold");
                }
                garments[side]=new Garment(visualRoot,limbs[side,0],limbs[side,1],false,palette[2]);
                garments[side+2]=new Garment(visualRoot,limbs[side,3],limbs[side,4],true,palette[1]);
            }
        }

        private void SeatedPose()
        {
            suit.localPosition=Vector3.up*.95f;
            suit.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                var knee=new Vector3(.14f*side,.64f,.389f);
                var foot=new Vector3(.14f*side,.092f,.474f);
                Segment(limbs[i,0],new Vector3(.114f*side,.95f,0),knee);
                Segment(limbs[i,1],knee,foot);
                limbs[i,2].localPosition=foot;
                limbs[i,2].localRotation=Quaternion.identity;
                var elbow=new Vector3(.31f*side,1.134f,.055f);
                var palm=new Vector3(.318f*side,1.088f,.409f);
                Segment(limbs[i,3],new Vector3(.24f*side,1.485f,0),elbow);
                Segment(limbs[i,4],elbow,palm);
                limbs[i,5].localPosition=palm;
                limbs[i,5].localRotation=Quaternion.Euler(-90,0,0);
            }
        }

        private static void Segment(Transform bone,Vector3 a,Vector3 b)
        {
            bone.localPosition=a;
            bone.localRotation=Quaternion.FromToRotation(Vector3.down,b-a)*Quaternion.Euler(180,0,0);
            bone.localScale=new Vector3(Mathf.Sign(bone.localScale.x),(b-a).magnitude,1);
        }

        private void AnimateBody()
        {

            float dt=Time.unscaledDeltaTime;
            Vector3 pos=player.transform.position;
            Vector3 travel=Vector3.ProjectOnPlane(pos-previous,Vector3.up);
            previous=pos;
            if(!walking || travel.sqrMagnitude>1) travel=Vector3.zero;
            walking=true;
            float distance=travel.magnitude;
            // Smooth packet interpolation before driving the stride clock.
            pace=Mathf.Lerp(pace,Mathf.Min(6,distance/Mathf.Max(.001f,dt)),1-Mathf.Exp(-18*dt));
            weight=Mathf.MoveTowards(weight,Mathf.InverseLerp(.08f,1.5f,pace),dt*9);
            float low=MultiEscapeCampaign.Prone(pos);
            // Keep the body aligned with the pipe even while the camera looks sideways.
            if(low>0)
            {
                float facing=visualRoot.forward.x>0 ? 90 : -90;
                visualRoot.rotation=Quaternion.Slerp(visualRoot.rotation,Quaternion.Euler(0,facing,0),low);
            }
            float direction=Vector3.Dot(travel,visualRoot.forward)<-.5f*distance?-1:1;
            if(distance>.0001f)
                heading=Vector3.Slerp(heading,visualRoot.InverseTransformDirection(travel.normalized)*direction,1-Mathf.Exp(-22*dt));
            bool sprint=player.LocalInput ? walk && walk.Sprinting : RemoteSprint;
            run=Mathf.MoveTowards(run,sprint && low==0 ? weight : 0,dt*5);
            phase+=direction*pace*dt*Mathf.Lerp(Mathf.Lerp(3.94f,2.38f,run),6.8f,low);
            float sway=Mathf.Sin(phase)*weight;
            float rise=Mathf.Cos(phase*2)*weight;
            float kneeDrop=.23f*Mathf.Sin(low*Mathf.PI);
            Vector3 pelvis=Vector3.Lerp(new Vector3(.032f*sway,.94f-.037f*run+(.028f+.023f*run)*rise-kneeDrop,0),
                new Vector3(.04f*sway,.275f+.018f*rise,-.33f),low);
            Quaternion spine=Quaternion.Euler(Mathf.Lerp(4*weight+12*run,83,low),(8+5*run)*sway,2*sway);
            suit.localPosition=pelvis;
            suit.localRotation=spine;
            head.localPosition=pelvis+spine*new Vector3(0,.806f,-.085f*low);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                float stride=sway*side;
                float lift=Mathf.Max(0,side*Mathf.Cos(phase))*weight;
                float reach=Mathf.Max(0,-side*Mathf.Cos(phase))*weight;
                Vector3 hip=pelvis+new Vector3(.11f*side,0,0);
                // A linear stance keeps the boot planted. Shorter ground contact creates a flight phase.
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+.25f+.5f*i,1);
                float air=.5f+.15f*run;
                float swing=Mathf.Clamp01(cycle/air);
                float ground=Mathf.InverseLerp(air,1,cycle);
                float step=cycle<air ? Mathf.SmoothStep(-1,1,swing) : 1-2*ground;
                float height=Mathf.Sin(swing*Mathf.PI)*weight;
                float kick=height*(.11f+run*(.19f+.08f*Mathf.Cos(swing*Mathf.PI)));
                Vector3 ankle=Vector3.Lerp(new Vector3(.114f*side,.092f+kick,0)+
                    heading*((.398f+.064f*run)*step*weight-.23f*run*height),
                    new Vector3(.135f*side,.115f+.08f*lift,-1.14f+.19f*stride),low);
                Vector3 mid=(hip+ankle)*.5f;
                Vector3 bend=Vector3.ProjectOnPlane(Vector3.forward,ankle-hip).normalized;
                Vector3 knee=Vector3.Lerp(mid+bend*Mathf.Sqrt(Mathf.Max(.001f,.2116f-(hip-mid).sqrMagnitude)),
                    new Vector3(side*(.185f+.11f*lift),.12f,-.735f+.18f*stride),low);
                Segment(limbs[i,0],hip,knee);
                Segment(limbs[i,1],knee,ankle);
                limbs[i,2].localPosition=ankle;
                limbs[i,2].localRotation=Quaternion.Euler(Mathf.Lerp(height*(12+27*run)*Mathf.Cos(swing*Mathf.PI),14*lift-75,low),0,0);
                Vector3 shoulder=pelvis+spine*new Vector3(.25f*side,.535f,0);
                float pump=-stride*(24+27*run);
                var upper=Quaternion.Euler(-pump+run*14,0,0)*new Vector3(.026f*side,-.31f,0);
                var lower=Quaternion.Euler(-pump-17-51*run,0,0)*new Vector3(-.035f*side,-.273f,0);
                Vector3 elbow=shoulder+Vector3.Lerp(upper,
                    new Vector3(.077f*side,-.206f,.128f-.093f*stride),low);
                Vector3 palm=elbow+Vector3.Lerp(lower,
                    new Vector3(-.095f*side,-.055f+.082f*reach,.271f-.115f*stride),low);
                Segment(limbs[i,3],shoulder,elbow);
                Segment(limbs[i,4],elbow,palm);
                limbs[i,5].localPosition=palm;
                limbs[i,5].localRotation=Quaternion.FromToRotation(Vector3.down,palm-elbow);
            }
        }

        private MultiEscapeWalk walk;
        private readonly Transform[] grips=new Transform[2];
        private bool wasRope,armsOnly;

        private void MakeGrips()
        {
            var mesh=Resources.Load<Mesh>("Foundry/CrewHold");
            var finishes=new[]{skin};
            for(int i=0;i<2;i++)
            {
                var g=new GameObject("Climbing hand",typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(visualRoot,false);
                g.GetComponent<MeshFilter>().sharedMesh=mesh;
                g.GetComponent<MeshRenderer>().sharedMaterials=finishes;
                g.transform.localScale=new Vector3(i==0?-1:1,1,1)*1.04f;
                grips[i]=g.transform;
            }
        }
        private static float Ease(float t,float a,float b)=>MultiEscapeWalk.Ease(t,a,b);

        // Pin the supporting hand to its world-space hold while the other hand travels.
        internal static Vector3 GripPoint(float t,int side,Vector3 line,Vector3 rest,out bool gripping)
        {
            bool left=side<0;
            float close=Ease(t,left?.22f:.31f,left?.49f:.56f);
            float reach=Ease(t,left?.64f:.98f,left?.94f:1.28f);
            float edge=Ease(t,left?1.29f:1.63f,left?1.62f:2.01f);
            float release=Ease(t,left?2.28f:2.38f,left?2.63f:2.73f);
            float level=Mathf.Lerp(left?1.64f:1.91f,left?2.18f:2.46f,reach);
            var point=line+Vector3.up*level;
            point+=new Vector3(side*.108f,0,-.087f)*Mathf.Sin(reach*Mathf.PI);
            var ledge=line+new Vector3(left?.37f:.86f,2.66f,.235f);
            point=Vector3.Lerp(point,ledge,edge)+Vector3.up*(.13f*Mathf.Sin(edge*Mathf.PI));
            gripping=close>.01f && release<.99f;
            return Vector3.Lerp(Vector3.Lerp(rest,point,close),rest,release);
        }

        private void ClimbPose()
        {
            if(!grips[0])MakeGrips();
            float t=walk.RopeTime;
            float load=Ease(t,0,.5f)*(1-Ease(t,2.55f,3.11f));
            float tuck=MultiEscapeWalk.Tuck(t),land=MultiEscapeWalk.Land(t);
            float pull=Mathf.Sin((t-.51f)*9.2f)*load*(1-Ease(t,1.38f,1.86f));
            Vector3 hips=new Vector3(.04f*pull,.94f-.08f*load-.49f*tuck-.25f*land,-.075f*load-.1f*land);
            Quaternion spine=Quaternion.Euler(8*load+44*tuck+19*land,-7*pull,3*pull);
            suit.localPosition=hips;
            suit.localRotation=spine;
            head.localPosition=hips+spine*Vector3.up*.806f;
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                var hip=hips+Vector3.right*(side*.115f);
                float lift=load*(.5f+.5f*side*pull);
                var ankle=new Vector3(side*(.12f+.055f*tuck),.093f+.27f*lift+.18f*tuck,
                    .19f*load+.094f*lift+.115f*tuck);
                float pinch=Ease(t,.41f,.78f)*(1-Ease(t,1.44f,1.76f));
                ankle.x=Mathf.Lerp(ankle.x,side*.099f,pinch);
                ankle.z=Mathf.Lerp(ankle.z,.318f,pinch);
                float clear=Ease(t,1.6f,2.1f)*(1-Ease(t,2.43f,2.63f));
                ankle.z-=clear*(.36f+side*.092f);
                ankle.y+=clear*(.09f+side*.063f);
                var mid=(hip+ankle)*.5f;
                var pole=Vector3.ProjectOnPlane(new Vector3(side*.52f,0,1),ankle-hip).normalized;
                var knee=mid+pole*Mathf.Sqrt(Mathf.Max(.002f,.205f-(hip-mid).sqrMagnitude));
                Segment(limbs[i,0],hip,knee);
                Segment(limbs[i,1],knee,ankle);
                limbs[i,2].localPosition=ankle;
                limbs[i,2].localRotation=Quaternion.Euler(19*lift,0,0);
                var shoulder=hips+spine*new Vector3(side*.24f,.535f,0);
                var rest=shoulder+new Vector3(side*(.03f+.36f*load),-.55f+.34f*load,.12f+.14f*load);
                var world=GripPoint(t,side,walk.Line,visualRoot.TransformPoint(rest),out bool gripping);
                var palm=visualRoot.InverseTransformPoint(world);
                float brace=Ease(t,i==0?1.29f:1.63f,i==0?1.62f:2.01f);
                float transfer=Ease(t,i==0?.64f:.98f,i==0?.94f:1.28f);
                float spread=Mathf.Sin(transfer*Mathf.PI);
                var gloveRotation=Quaternion.Euler(-21f*brace,side*(-31f+15f*brace),side*spread*18);
                var wrist=palm+(gripping?gloveRotation*new Vector3(.046f*side,-.019f,-.105f):Vector3.back*.05f);
                var arm=wrist-shoulder;
                var axis=Vector3.ProjectOnPlane(new Vector3(side*1.25f,-1,-.57f),arm).normalized;
                var elbow=(shoulder+wrist)*.5f+axis*Mathf.Sqrt(Mathf.Max(.003f,.1089f-arm.sqrMagnitude*.25f));
                if(armsOnly)
                {
                    // Keep the elbows below the lens as the chest pivots over the edge.
                    var lens=player.ViewCamera.transform;
                    var low=lens.TransformPoint(new Vector3(side*.33f,-.34f,.105f));
                    elbow=visualRoot.InverseTransformPoint(low);
                }
                Segment(limbs[i,3],shoulder,elbow);
                Segment(limbs[i,4],elbow,wrist);
                limbs[i,4].localScale=Vector3.Scale(limbs[i,4].localScale,new Vector3(.79f,1,.79f));
                limbs[i,5].gameObject.SetActive(!gripping);
                limbs[i,5].localPosition=palm;
                limbs[i,5].localRotation=Quaternion.FromToRotation(Vector3.down,palm-elbow);
                grips[i].gameObject.SetActive(gripping);
                grips[i].localPosition=palm;
                grips[i].localRotation=gloveRotation;
            }
            previous=player.transform.position;
            weight=phase=pace=run=0;
            walking=true;
        }

        Material skin;
        MeshFilter rightHand;
        Mesh relaxed,pointing,closed;
        internal HandAction Gesture {get;private set;}
        Vector3 pressTarget;
        double pressStart,releaseAt;
        int pressRound;
        bool pressing;
        internal bool PressHeld => Reaching && Time.unscaledTimeAsDouble<releaseAt;
        internal Vector3 PressTarget => pressTarget;
        internal bool Reaching => pressing && pressRound==player.Game.RoundNumber &&
            Time.unscaledTimeAsDouble<releaseAt+.22 && !(walk && walk.IsClimbing);

        internal void Reach(Vector3 target,HandAction gesture=HandAction.Push)
        {
            double now=Time.unscaledTimeAsDouble;
            if(!Reaching || Gesture!=gesture || (pressTarget-target).sqrMagnitude>.012f) pressStart=now;
            Gesture=gesture;
            pressTarget=target;
            pressRound=player.Game.RoundNumber;
            pressing=true;
            releaseAt=now+(gesture==HandAction.Push?.245:.415);
        }

        internal void RemoteReach(bool active,Vector3 target,HandAction gesture)
        {
            if(active && (target-transform.position).sqrMagnitude<36)
                Reach(target,gesture);
            else if(pressing) releaseAt=System.Math.Min(releaseAt,Time.unscaledTimeAsDouble);
        }

        void PressPose(float elapsed,float released)
        {
            float extension=Ease(elapsed,0,.175f)*(1-Ease(released,0,.22f));
            float operate=Ease(elapsed,.165f,.355f)*(1-Ease(released,0,.18f));
            float turn=Gesture==HandAction.Left?-1:Gesture==HandAction.Right?1:0;
            bool pull=Gesture==HandAction.Pull;
            Transform lens=player.ViewCamera.transform;
            Vector3 shoulder=limbs[1,3].localPosition;
            Vector3 goal=visualRoot.InverseTransformPoint(pressTarget);
            if(!armsOnly && player.IsReleased)
            {
                // Pivot at the hips and carry both shoulders and the neck with the jacket.
                float lean=Mathf.Clamp01(((goal-shoulder).magnitude-.64f)/.48f)*extension;
                var twist=Quaternion.Euler(21*lean,-14*lean,0);
                var origin=suit.localPosition;
                suit.localRotation=twist*suit.localRotation;
                head.localPosition=origin+twist*(head.localPosition-origin);
                var left=limbs[0,3];
                Segment(left,origin+twist*(left.localPosition-origin),limbs[0,4].localPosition);
                shoulder=origin+twist*(shoulder-origin);
            }
            Vector3 dir=(goal-shoulder).normalized;
            if(armsOnly)
            {
                // Preserve the projected target when the interaction ray exceeds arm length.
                var aim=lens.InverseTransformPoint(pressTarget);
                aim=Vector3.ClampMagnitude(aim,1.12f);
                Vector3 rest=new Vector3(.29f,-.39f,.26f);
                goal=visualRoot.InverseTransformPoint(lens.TransformPoint(Vector3.Lerp(rest,aim,extension)));
                dir=visualRoot.InverseTransformDirection(lens.TransformDirection(new Vector3(-.38f,.29f,1).normalized));
            }
            if(pull)goal+=new Vector3(0,-.125f,-.046f)*operate;
            if(turn!=0)goal+=new Vector3(-turn*.035f,-.054f,0)*operate;
            if(Gesture==HandAction.Scan)goal+=dir*(.012f*operate);
            Vector3 up=Vector3.ProjectOnPlane(Vector3.up,dir);
            if(up.sqrMagnitude<.01f)up=Vector3.forward;
            float roll=32+turn*(24-57*operate)+(Gesture==HandAction.Scan?12*operate:0);
            Quaternion rotation=Quaternion.LookRotation(dir,up)*(pull?Quaternion.Euler(-20*operate,0,86):
                Quaternion.Euler(0,0,roll)*Quaternion.Euler(-90,0,0));
            // Index pad in the Blender pointing mesh, measured from the wrist pivot.
            Vector3 wrist=pull?goal+rotation*new Vector3(.045f,0,-.11f):
                goal-rotation*new Vector3(-.0046f,-.178f,.036f);
            Vector3 elbow;
            if(armsOnly)
                elbow=visualRoot.InverseTransformPoint(lens.TransformPoint(new Vector3(.32f,-.34f,.115f)));
            else
            {
                var arm=Vector3.ClampMagnitude(wrist-shoulder,.66f);
                wrist=Vector3.Lerp(limbs[1,5].localPosition,shoulder+arm,extension);
                arm=wrist-shoulder;
                var bend=Vector3.ProjectOnPlane(new Vector3(.62f,-1,-.32f),arm).normalized;
                elbow=Vector3.Lerp(limbs[1,4].localPosition,shoulder+arm*.5f+
                    bend*Mathf.Sqrt(Mathf.Max(.001f,.109f-arm.sqrMagnitude*.25f)),extension);
                rotation=Quaternion.Slerp(limbs[1,5].localRotation,rotation,extension);
                Segment(limbs[1,3],shoulder,elbow);
            }
            Segment(limbs[1,4],elbow,wrist);
            limbs[1,5].localPosition=pull?wrist-rotation*new Vector3(.045f,0,-.11f):wrist;
            limbs[1,5].localRotation=rotation;
        }

        private void LateUpdate()
        {
            if (!player || !visualRoot) return;
            var lan=player.Game.Lan;
            bool climbing=walk && walk.OnRope;
            bool reach=Reaching;
            bool localArms=player.LocalInput && (climbing || reach);
            visualRoot.gameObject.SetActive(localArms || (!player.LocalInput && (lan==null || lan.Connected)));
            if(!visualRoot.gameObject.activeSelf) {walking=false;poseInitialized=false;return;}
            bool free=player.IsReleased && player.Game.Campaign!=null;
            if(!suit) BuildRig();
            if(!poseInitialized || free!=wasFree || localArms!=armsOnly || wasRope!=climbing)
            {
                poseInitialized=true;wasFree=free;
                armsOnly=localArms;
                wasRope=climbing;
                head.gameObject.SetActive(!localArms);
                if(suit)suit.gameObject.SetActive(!localArms);
                foreach(var grip in grips)if(grip)grip.gameObject.SetActive(false);
                for(int i=0;i<2;i++)
                    for(int j=0;j<6;j++)if(limbs[i,j])limbs[i,j].gameObject.SetActive(!localArms || (j>=4 && (climbing || i==1)));
                foreach(Transform part in visualRoot)
                    if(part.name=="Coat" || part.name=="Torso" || part.name.StartsWith("UpperArm_") || part.name.StartsWith("Forearm_"))
                        part.gameObject.SetActive(false);
                if(seatedLegs) seatedLegs.gameObject.SetActive(false);
                if(standingLegs) standingLegs.gameObject.SetActive(false);
            }
            visualRoot.localRotation=free?Quaternion.Euler(0,player.ViewCamera.transform.eulerAngles.y,0):Quaternion.identity;
            if(climbing && free)
            {
                visualRoot.rotation=Quaternion.identity;
                ClimbPose();
            }
            else if(free) AnimateBody();
            else {SeatedPose();walking=false;weight=phase=pace=run=0;head.localPosition=restHead-Vector3.up*.044f;}
            var shape=reach?(Gesture==HandAction.Pull?closed:pointing):relaxed;
            if(rightHand.sharedMesh!=shape) rightHand.sharedMesh=shape;
            if(reach)PressPose((float)(Time.unscaledTimeAsDouble-pressStart),(float)(Time.unscaledTimeAsDouble-releaseAt));
            FitClothing();
            if(!localArms) UpdateEyes();
            head.rotation=player.ViewCamera.transform.rotation;
        }
    }
}