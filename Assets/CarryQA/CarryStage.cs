using UnityEngine;

public class CarryStage : MonoBehaviour
{
    public Animator actor;
    
    public Camera lens;
    public Transform grid;
    public float walk=1.4f, run=3.6f;
    public static readonly string[] Names={"Idle","Walk","Armed Idle","Armed Walk"};
    int index;
    float angle, velocity;
    bool paused,  move=true;
    Vector3 origin;
    public Mesh gloves; Mesh relaxed; SkinnedMeshRenderer skin; void Start(){skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();relaxed=skin.sharedMesh;origin=transform.position; Select(0);}
    public void Select(int i)
    {
        filtered=false;
        index=i; skin.sharedMesh=i>=2?gloves:relaxed; prop.gameObject.SetActive(i>=2);
        
        actor.Play(Names[i],0,0);
        actor.Update(0);
    }
    void Update()
    {
        for(int i=0;i<4;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)) Select(i);
        if(Input.GetKeyDown(KeyCode.R)) Select(index);
        if(Input.GetKeyDown(KeyCode.Space)) paused=!paused;
        
        if(Input.GetKeyDown(KeyCode.M)) move=!move;
        if(Input.GetKeyDown(KeyCode.Q)) angle-=90;
        if(Input.GetKeyDown(KeyCode.E)) angle+=90;
        actor.speed=paused?0:1;
        if(paused)return;
        velocity=Mathf.MoveTowards(velocity,move?(index==3?walk*.86f:index==1?walk:0):0,Time.deltaTime*12);
        transform.position+=transform.forward*velocity*Time.deltaTime;
    }
    public Transform prop;
    public float sign=1;
    public Vector3 Contact(bool left)=>prop.TransformPoint(sign*(left?-.135f:.214f),left?.038f:-.04f,0);
    bool filtered;
    readonly HumanBodyBones[] joints={HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.LeftShoulder,HumanBodyBones.RightShoulder,HumanBodyBones.Chest};
    readonly Quaternion[] last=new Quaternion[9];
    Vector3 previous, pelvis;
    public void Follow(){
        if(index<2)return;
        prop.localScale=Vector3.one*1.3f;
        float blend=filtered?1-Mathf.Exp(-Time.deltaTime*24):1;
        for(int k=0;k<joints.Length;k++){
            if(index==2 && k<6)continue;
            var joint=actor.GetBoneTransform(joints[k]);
            if(joint)joint.localRotation=last[k]=filtered?Quaternion.Slerp(last[k],joint.localRotation,blend):joint.localRotation;
        }
        if(index==3){
            var root=actor.GetBoneTransform(HumanBodyBones.Hips);
            var raw=transform.InverseTransformPoint(root.position);
            pelvis=filtered?Vector3.Lerp(pelvis,raw,1-Mathf.Exp(-Time.deltaTime*6f)):raw;
            var shift=transform.TransformVector((pelvis-raw)*.82f);
            root.position+=shift;
            for(int n=0;n<2;n++){
                var hip=actor.GetBoneTransform(joints[n]);
                var knee=actor.GetBoneTransform(joints[n+2]);
                var ankle=actor.GetBoneTransform(joints[n+4]);
                var footRotation=ankle.rotation;
                var leg=ankle.position-hip.position;
                float reach=Vector3.Dot(leg,transform.forward);
                var goal=leg-shift-transform.forward*Mathf.Max(0,.035f+.19f*reach);
                float a=Vector3.Distance(hip.position,knee.position), b=Vector3.Distance(knee.position,ankle.position);
                float d=Mathf.Min(goal.magnitude,a+b-.001f);
                float x=(a*a-b*b+d*d)/(2*d);
                var bend=Vector3.ProjectOnPlane(knee.position-hip.position,leg).normalized;
                var mid=goal.normalized*x+Vector3.ProjectOnPlane(bend,goal).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
                hip.rotation=Quaternion.FromToRotation(knee.position-hip.position,mid)*hip.rotation;
                knee.rotation=Quaternion.FromToRotation(ankle.position-knee.position,hip.position+goal.normalized*d-knee.position)*knee.rotation;
                ankle.rotation=footRotation;
            }
        }
        var spine=actor.GetBoneTransform(HumanBodyBones.Spine);
        var axis=actor.GetBoneTransform(HumanBodyBones.Neck).position-spine.position;
        float pitch=Mathf.Atan2(Vector3.Dot(axis,transform.forward),Vector3.Dot(axis,transform.up))*Mathf.Rad2Deg;
        spine.rotation=Quaternion.AngleAxis(Mathf.Clamp((index==3?9f:5f)-pitch,-12,15),transform.right)*spine.rotation;
        var chest=actor.GetBoneTransform(HumanBodyBones.Chest);
        
        previous=Vector3.Lerp(previous,transform.InverseTransformPoint(chest.position),blend);
        filtered=true;
        prop.SetPositionAndRotation(transform.TransformPoint(previous+new Vector3(-.06f,-.095f,.36f)),transform.rotation*Quaternion.Euler(0,20,10));
        foreach(bool left in new[]{true,false}){
            var h=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            var e=h.parent;var u=e.parent;
            float side=Mathf.Sign(Vector3.Dot(u.position-chest.position,transform.right));
            bool outer=side<0;
            var rot=prop.rotation*Quaternion.Euler(90,0,0)*Quaternion.AngleAxis(outer?-90:15,Vector3.up);
            for(int pass=0;pass<(left?1:5);pass++){
            var target=Contact(outer)-rot*new Vector3(left?-.034f:.034f,.095f,0);
            Vector3 v=target-u.position;
            float a=Vector3.Distance(u.position,e.position),b=Vector3.Distance(e.position,h.position);
            float d=Mathf.Clamp(v.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            float x=(a*a-b*b+d*d)/(2*d);
            var pole=Vector3.ProjectOnPlane(transform.TransformDirection(new Vector3(side*.75f,-1,-.45f)),v).normalized;
            var elbow=v.normalized*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            u.rotation=Quaternion.FromToRotation(e.position-u.position,elbow)*u.rotation;
            e.rotation=Quaternion.FromToRotation(h.position-e.position,target-e.position)*e.rotation;
            if(!left)rot=Quaternion.FromToRotation(rot*Vector3.up,h.position-e.position)*rot;
            h.rotation=rot;
            }
        }
    }    void LateUpdate()
    {
        Follow();var center=transform.position+Vector3.up;
        lens.transform.position=center+Quaternion.AngleAxis(angle,Vector3.up)*transform.forward*4;
        lens.transform.LookAt(center);
        lens.orthographicSize=Mathf.Max(1.38f,1.15f/lens.aspect);
        grid.position=new Vector3(0,0,Mathf.Round(center.z));
    }
    void OnGUI()
    {
        GUI.Box(new Rect(12,12,285,105),Names[index]+"   "+(paused?"PAUSED":"PLAY")+"   "+velocity.ToString("F2")+" m/s");
        GUI.Label(new Rect(24,36,270,80),"1 Idle   2 Walk   3 Armed Idle\n4 Armed Walk   R Restart\nSpace Pause   Q/E Orbit\n     M Move "+move);
    }
}





