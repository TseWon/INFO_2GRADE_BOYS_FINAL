using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace HollowCreek
{
    public sealed class FestivalView : MonoBehaviour
    {
        SnowFirstPerson player;
        Camera view;
        Transform root, left, right;
        GameObject field, torch;
        Light beam;
        float phase, speed, swap;
        bool shown;
        static bool selected;
        const int Layer=30;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            selected=false;
            SceneManager.sceneLoaded-=Install;
            SceneManager.sceneLoaded+=Install;
        }
        static void Install(Scene scene,LoadSceneMode mode)
        {
            if(!scene.path.StartsWith("Assets/Scene/SoloScene"))return;
            if(scene.name=="SoloScene1")selected=false;
            foreach(var go in scene.GetRootGameObjects()){
                var p=go.GetComponentInChildren<SnowFirstPerson>();
                if(p && p.viewCamera && !p.GetComponent<FestivalView>()){
                    p.gameObject.AddComponent<FestivalView>().player=p;
                    break;
                }
            }
        }
        Transform Child(string label,Transform parent)
        {
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);
            t.gameObject.layer=Layer;
            return t;
        }
        Transform Arm(string side)
        {
            var t=Child(side,root);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("D9/"+side);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("D9/Sleeve");
            return t;
        }
        void Start()
        {
            var cam=player.viewCamera;
            var t=Child("Viewmodel Camera",cam.transform);
            view=t.gameObject.AddComponent<Camera>();
            view.CopyFrom(cam);view.clearFlags=CameraClearFlags.Depth;view.depth=cam.depth+1;
            view.cullingMask=1<<Layer;cam.cullingMask &= ~(1<<Layer);
            view.nearClipPlane=.012f;view.farClipPlane=3;view.fieldOfView=57;view.useOcclusionCulling=false;
            root=Child("Viewmodel",t);
            left=Arm("Left");right=Arm("Right");
            field=Instantiate(Resources.Load<GameObject>("D9/Field"),root);
            var renderer=field.GetComponentInChildren<MeshRenderer>();
            var paint=new Material(Resources.Load<Material>("D9/Sleeve"));
            paint.mainTexture=Resources.Load<Texture2D>("D9/Patina");paint.color=Color.white;
            renderer.sharedMaterial=paint;
            var pivot=Child("Field pivot",root);
            field.transform.SetParent(pivot,false);
            // Reverse the imported prop around its vertical axis before centering it.
            field.transform.localRotation=Quaternion.Euler(0,72f+180f,0)*field.transform.localRotation;
            field.transform.localScale*=.68f/renderer.GetComponent<MeshFilter>().sharedMesh.bounds.size.magnitude/
                Mathf.Max(.0001f,field.transform.lossyScale.x);
            field.transform.position+=pivot.position-renderer.bounds.center;
            pivot.localPosition=new Vector3(.078f,-.155f,.48f);
            field=pivot.gameObject;
            torch=Child("Inspection lamp",root).gameObject;
            torch.transform.localPosition=new Vector3(.124f,-.118f,.35f);
            for(int i=0;i<5;i++){
                var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                var col=part.GetComponent<Collider>();col.enabled=false;Destroy(col);
                part.transform.SetParent(torch.transform,false);
                part.transform.localRotation=Quaternion.Euler(90,0,0);
                part.transform.localPosition=Vector3.forward*(i==0?0:.065f+i*.013f);
                float width=i==0?.054f:i==4?.084f:.064f+i*.004f;
                part.transform.localScale=new Vector3(width,i==0?.095f:.007f,width);
                var mat=part.GetComponent<Renderer>().material;
                mat.color=i==4?new Color(.53f,.43f,.23f):new Color(.16f,.19f,.12f);
                mat.SetFloat("_Metallic",.55f);
            }
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
                r.gameObject.layer=Layer;r.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(var light in player.GetComponentsInChildren<Light>(true))
                if(light.name=="Player flashlight")light.enabled=false;
            beam=Child("Warm beam",cam.transform).gameObject.AddComponent<Light>();
            beam.type=LightType.Spot;beam.range=22;beam.intensity=4;beam.spotAngle=56;
            beam.color=new Color(1,.9f,.71f);beam.shadows=LightShadows.Soft;beam.cullingMask=~(1<<Layer);
            var fill=Child("Sleeve fill",t).gameObject.AddComponent<Light>();
            fill.type=LightType.Point;fill.range=1.5f;fill.intensity=.7f;fill.cullingMask=1<<Layer;
            shown=selected;
        }
        void LateUpdate()
        {
            if(!root)return;
            bool visible=!player.thirdPerson&&!player.InputBlocked&&!player.IsCrawling;
            view.enabled=visible;root.gameObject.SetActive(visible);
            if(visible&&Input.GetKeyDown(KeyCode.F))selected=!selected;
            swap=Mathf.MoveTowards(swap,shown==selected?0:1,Time.deltaTime*5);
            if(swap>=1)shown=selected;
            field.SetActive(!shown);torch.SetActive(shown);
            beam.enabled=(shown||player.IsCrawling)&&!player.thirdPerson;
            float movement=player.GetComponent<CharacterController>().velocity.magnitude;
            speed=Mathf.Lerp(speed,Mathf.Clamp01(movement/4.5f),Time.deltaTime*9);
            phase+=Time.deltaTime*(1.9f+speed*9);
            root.localPosition=new Vector3(.012f*speed*Mathf.Sin(phase),-.42f*Mathf.SmoothStep(0,1,swap)+(.002f+.008f*speed)*Mathf.Sin(phase*2),0);
            root.localRotation=Quaternion.Euler(5*speed+swap*18,0,1.7f*speed*Mathf.Sin(phase));
            right.localPosition=shown?new Vector3(.133f,-.17f,.255f):new Vector3(.16f,-.205f,.27f);
            left.localPosition=shown?new Vector3(-.16f,-.25f,.31f):new Vector3(-.085f,-.215f,.43f);
            left.localRotation=Quaternion.Euler(74,23,-85);
            right.localRotation=Quaternion.Euler(76,-16,5);
        }
    }
}
