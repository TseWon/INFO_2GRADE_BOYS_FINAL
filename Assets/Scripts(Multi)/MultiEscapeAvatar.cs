using UnityEngine;

namespace FacilityEscape
{
    // Replace the child meshes with your own character. Keep the head/pose references.
    public sealed class MultiEscapeAvatar : MonoBehaviour
    {
        [SerializeField] private MultiEscapePlayer player;
        [SerializeField] private Transform visualRoot, head, seatedLegs, standingLegs;
        private Vector3 restHead;
        private bool poseInitialized, wasFree;

        private readonly System.Collections.Generic.Dictionary<Material,Material> fades = new System.Collections.Generic.Dictionary<Material,Material>();
        private void OnDestroy(){foreach(var m in fades.Values) if(m) Destroy(m);}
        private void Awake()
        {
            if (visualRoot) {
                restHead = head.localPosition;
                foreach(var renderer in visualRoot.GetComponentsInChildren<Renderer>(true)){
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++){
                        var src=materials[i];
                        if(!src || src.shader.name!="Standard")continue;
                        if(!fades.TryGetValue(src,out var m)){
                            m=new Material(src); fades.Add(src,m);
                            var color=m.color;color.a=.75f;m.color=color;
                            m.SetOverrideTag("RenderType","Transparent");m.SetFloat("_Mode",2);
                            m.SetInt("_SrcBlend",5);m.SetInt("_DstBlend",10);m.SetInt("_ZWrite",0);
                            m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                            m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;
                        }
                        materials[i]=m;
                    }
                    renderer.sharedMaterials=materials;
                }
            }
        }

        private Transform suit;
        private readonly Transform[,] limbs = new Transform[2,6];
        private Vector3 previous;
        private float phase, weight;
        private bool walking;

        private void BuildRig()
        {
            var kit=player.Game.Campaign;
            suit=kit.Part("Jacket",visualRoot);
            for(int side=0;side<2;side++)
            {
                int n=0;
                foreach(string id in new[]{"Trouser","Trouser","Boot","Sleeve","Sleeve","Glove"})
                    limbs[side,n++]=kit.Part(id,visualRoot);
            }
        }

        private static void Segment(Transform bone,Vector3 a,Vector3 b)
        {
            bone.localPosition=a;
            bone.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            bone.localScale=new Vector3(1,(b-a).magnitude,1);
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
            weight=Mathf.MoveTowards(weight,Mathf.Clamp01(distance/Mathf.Max(.001f,dt*1.5f)),dt*8);
            float low=MultiEscapeCampaign.Prone(pos);
            // Keep the body aligned with the pipe even while the camera looks sideways.
            if(low>0)
            {
                float facing=visualRoot.forward.x>0 ? 90 : -90;
                visualRoot.rotation=Quaternion.Slerp(visualRoot.rotation,Quaternion.Euler(0,facing,0),low);
            }
            float direction=Vector3.Dot(travel,visualRoot.forward)<-.5f*distance?-1:1;
            phase+=direction*distance*Mathf.Lerp(4.2f,6.8f,low);
            float sway=Mathf.Sin(phase)*weight;
            float rise=Mathf.Cos(phase*2)*weight;
            float kneeDrop=.23f*Mathf.Sin(low*Mathf.PI);
            Vector3 pelvis=Vector3.Lerp(new Vector3(.032f*sway,.94f-.031f*rise-kneeDrop,0),
                new Vector3(.04f*sway,.275f+.018f*rise,-.33f),low);
            Quaternion spine=Quaternion.Euler(Mathf.Lerp(5*weight,83,low),-8*sway,2*sway);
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
                Vector3 ankle=Vector3.Lerp(new Vector3(.12f*side,.092f+.16f*lift,.34f*stride),
                    new Vector3(.135f*side,.115f+.08f*lift,-1.14f+.19f*stride),low);
                Vector3 mid=(hip+ankle)*.5f;
                Vector3 bend=Vector3.ProjectOnPlane(Vector3.forward,ankle-hip).normalized;
                Vector3 knee=Vector3.Lerp(mid+bend*Mathf.Sqrt(Mathf.Max(.001f,.2116f-(hip-mid).sqrMagnitude)),
                    new Vector3(side*(.185f+.11f*lift),.12f,-.735f+.18f*stride),low);
                Segment(limbs[i,0],hip,knee);
                Segment(limbs[i,1],knee,ankle);
                limbs[i,2].localPosition=ankle;
                limbs[i,2].localRotation=Quaternion.Euler(14*lift-75*low,0,0);
                Vector3 shoulder=pelvis+spine*new Vector3(.25f*side,.535f,0);
                Vector3 elbow=shoulder+Vector3.Lerp(new Vector3(.026f*side,-.292f,-.143f*stride),
                    new Vector3(.077f*side,-.206f,.128f-.093f*stride),low);
                Vector3 palm=elbow+Vector3.Lerp(new Vector3(-.04f*side,-.257f,.107f-.16f*stride),
                    new Vector3(-.095f*side,-.055f+.082f*reach,.271f-.115f*stride),low);
                Segment(limbs[i,3],shoulder,elbow);
                Segment(limbs[i,4],elbow,palm);
                limbs[i,5].localPosition=palm;
            }
        }

        private void LateUpdate()
        {
            if (!player || !visualRoot) return;
            var lan=player.Game.Lan;
            visualRoot.gameObject.SetActive(!player.LocalInput && (lan==null || lan.Connected));
            if(!visualRoot.gameObject.activeSelf) {walking=false;return;}
            bool free=player.IsReleased && player.Game.Campaign!=null;
            if(free && !suit) BuildRig();
            if(!poseInitialized || free!=wasFree)
            {
                poseInitialized=true;wasFree=free;
                if(suit) suit.gameObject.SetActive(free);
                foreach(Transform bone in limbs) if(bone) bone.gameObject.SetActive(free);
                foreach(Transform part in visualRoot)
                    if(part.name=="Coat" || part.name=="Torso" || part.name.StartsWith("UpperArm_") || part.name.StartsWith("Forearm_"))
                        part.gameObject.SetActive(!free);
                if(seatedLegs) seatedLegs.gameObject.SetActive(!free);
                if(standingLegs) standingLegs.gameObject.SetActive(false);
            }
            visualRoot.localRotation=free?Quaternion.Euler(0,player.ViewCamera.transform.eulerAngles.y,0):Quaternion.identity;
            if(free) AnimateBody();
            else {walking=false;weight=phase=0;head.localPosition=restHead;}
            head.rotation=player.ViewCamera.transform.rotation;
        }
    }
}