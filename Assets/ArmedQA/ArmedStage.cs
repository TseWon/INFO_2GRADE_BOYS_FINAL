using UnityEngine;

public class ArmedStage : MonoBehaviour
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
    void Start(){origin=transform.position; Select(0);}
    public void Select(int i)
    {
        index=i; prop.gameObject.SetActive(i>=2);
        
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
        velocity=Mathf.MoveTowards(velocity,move?(index%2==1?walk:0):0,Time.deltaTime*12);
        transform.position+=transform.forward*velocity*Time.deltaTime;
    }
    public Transform prop;
    public void Follow(){
        if(index<2)return;
        var l=actor.GetBoneTransform(HumanBodyBones.LeftHand).position;
        var r=actor.GetBoneTransform(HumanBodyBones.RightHand).position;
        var x=(l-r).normalized;
        var up=Vector3.ProjectOnPlane(transform.up,x).normalized;
        prop.SetPositionAndRotation((l+r)*.5f+transform.forward*.045f+up*.04f,Quaternion.LookRotation(Vector3.Cross(x,up),up));
    }
    void LateUpdate()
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


