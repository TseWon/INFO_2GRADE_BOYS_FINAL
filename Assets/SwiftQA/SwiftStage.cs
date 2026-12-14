using UnityEngine;

public class SwiftStage : MonoBehaviour
{
    public Animator actor;
    public Transform board;
    public Camera lens;
    public Transform grid;
    public float walk=1.4f, run=3.6f;
    public static readonly string[] Names={"Idle","Walk","Run","DocumentIdle","DocumentInspect","LookAround"};
    int index;
    float angle, velocity;
    bool paused, ik=true, move=true;
    Vector3 origin;
    void Start(){origin=transform.position; Select(0);}
    public void Select(int i)
    {
        index=i;
        board.gameObject.SetActive(i==3||i==4);
        actor.Play(Names[i],0,0);
        actor.Update(0);
    }
    void Update()
    {
        for(int i=0;i<6;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)) Select(i);
        if(Input.GetKeyDown(KeyCode.R)) Select(index);
        if(Input.GetKeyDown(KeyCode.Space)) paused=!paused;
        if(Input.GetKeyDown(KeyCode.I)) ik=!ik;
        if(Input.GetKeyDown(KeyCode.M)) move=!move;
        if(Input.GetKeyDown(KeyCode.Q)) angle-=90;
        if(Input.GetKeyDown(KeyCode.E)) angle+=90;
        actor.speed=paused?0:1;
        if(paused)return;
        velocity=Mathf.MoveTowards(velocity,move?(index==1?walk:index==2?run:0):0,Time.deltaTime*12);
        transform.position+=transform.forward*velocity*Time.deltaTime;
    }
    void LateUpdate()
    {
        var center=transform.position+Vector3.up;
        lens.transform.position=center+Quaternion.AngleAxis(angle,Vector3.up)*transform.forward*4;
        lens.transform.LookAt(center);
        lens.orthographicSize=Mathf.Max(1.38f,1.15f/lens.aspect);
        grid.position=new Vector3(0,0,Mathf.Round(center.z));
    }
    void OnAnimatorIK(int layer)
    {
        if(!board.gameObject.activeSelf)return;
        var chest=actor.GetBoneTransform(HumanBodyBones.Chest)??actor.GetBoneTransform(HumanBodyBones.UpperChest);
        if(!chest)return;
        bool inspect=index==4;
        board.position=chest.position+transform.forward*(inspect?.34f:.29f)-transform.up*(inspect?.17f:.25f);
        board.rotation=transform.rotation*Quaternion.Euler(inspect?55:64,0,0);
        if(!ik)return;
        for(int side=-1;side<=1;side+=2){
            var grip=board.Find(side<0?"Left Grip":"Right Grip");
            var goal=side<0?AvatarIKGoal.LeftHand:AvatarIKGoal.RightHand;
            var hint=side<0?AvatarIKHint.LeftElbow:AvatarIKHint.RightElbow;
            actor.SetIKPositionWeight(goal,1);
            actor.SetIKRotationWeight(goal,.58f);
            actor.SetIKPosition(goal,grip.position);
            actor.SetIKRotation(goal,grip.rotation*Quaternion.Euler(0,side*12,side*90));
            actor.SetIKHintPositionWeight(hint,.94f);
            actor.SetIKHintPosition(hint,grip.position+transform.right*side*.18f+transform.forward*.14f-transform.up*.08f);
        }
        actor.SetLookAtWeight(.8f,.18f,.78f,.35f,.55f);
        actor.SetLookAtPosition(board.position+transform.up*.04f);
    }
    void OnGUI()
    {
        GUI.Box(new Rect(12,12,285,105),Names[index]+"   "+(paused?"PAUSED":"PLAY")+"   "+velocity.ToString("F2")+" m/s");
        GUI.Label(new Rect(24,36,270,80),"1 Idle   2 Walk   3 Run   4 Hold\n5 Inspect   6 Look   R Restart\nSpace Pause   Q/E Orbit\nI IK "+ik+"     M Move "+move);
    }
}
