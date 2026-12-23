using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace HollowCreek
{
    public sealed partial class FestivalView : MonoBehaviour
    {
        SnowFirstPerson player;
        Camera view;
        Transform root;
        Transform[] joints;
        Quaternion[] rest;
        GameObject field, torch;
        Light beam;
        float phase, speed, swap, landing;
        bool airborne;
        bool shown;
        static bool selected, powered;
        const float Capacity=60f;
        static float remaining=Capacity;
        internal static void EmergencyReserve()=>remaining=Mathf.Max(remaining,17f);
        float sprint, withdraw, switchTime;
        Transform support;
        Vector3 supportRest;
        AudioSource switchSound;
        AudioClip click;
        CharacterController motor;
        bool allowClick;
        static void ResetLamp(){
            selected=powered=false; rounds=Magazine;
            remaining=Capacity;
        }
        internal static float Lighting(Scene scene) =>
            scene.name is "SoloScene2" or "SoloScene3" or "SoloScene4" or "SoloScene5" ? .5f : 1f;
        static void Dim(Scene scene){
            if(Lighting(scene)==1f)return;
            foreach(var go in scene.GetRootGameObjects())
                foreach(var light in go.GetComponentsInChildren<Light>(true))
                    light.intensity*=.5f;
        }
        const int Layer=30;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            ResetLamp();
            SceneManager.sceneLoaded-=Install;
            SceneManager.sceneLoaded+=Install;
        }
        static void Install(Scene scene,LoadSceneMode mode)
        {
            if(!scene.path.StartsWith("Assets/Scene/SoloScene"))return;
            if(scene.name=="SoloScene1")ResetLamp();
            Dim(scene);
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
            motor=player.GetComponent<CharacterController>();
            switchSound=gameObject.AddComponent<AudioSource>();
            switchSound.playOnAwake=false;
            click=AudioClip.Create("Lamp switch",3360,1,48000,false);
            var samples=new float[3360];
            var noise=new System.Random(17);
            for(int i=0;i<samples.Length;i++){
                float seconds=i/48000f;
                float decay=Mathf.Exp(-seconds*210)+.5f*Mathf.Exp(-Mathf.Abs(seconds-.024f)*280);
                samples[i]=decay*(.42f*Mathf.Sin(13200*seconds)+.8f*((float)noise.NextDouble()-.5f));
            }
            click.SetData(samples,0);
            var cam=player.viewCamera;
            var t=Child("Viewmodel Camera",cam.transform);
            view=t.gameObject.AddComponent<Camera>();
            view.CopyFrom(cam);view.clearFlags=CameraClearFlags.Depth;view.depth=cam.depth+1;
            view.cullingMask=1<<Layer;cam.cullingMask &= ~(1<<Layer);
            view.nearClipPlane=.012f;view.farClipPlane=3;view.fieldOfView=57;view.useOcclusionCulling=false;
            root=Child("Viewmodel",t);
            var arms=ReviewedProps.Create("Hands",root);
            var skin=arms.GetComponentInChildren<SkinnedMeshRenderer>();
            joints=skin.bones;
            var holder=Child("Arm pose",root);
            arms.transform.SetParent(holder,false);
            holder.localRotation=Quaternion.Euler(-65,0,0);
            holder.localScale=Vector3.one*1.45f;
            holder.localPosition=new Vector3(.035f,-.245f,.41f);
            // The imported armature uses mirrored side suffixes in camera space.
            foreach(var bone in joints){
                if(!bone.name.StartsWith("Forearm"))continue;
                var palm=System.Array.Find(bone.GetComponentsInChildren<Transform>(),t0=>t0.name.StartsWith("Palm"));
                if(!palm)continue;
                bool left=bone.name.EndsWith(".R");
                bone.RotateAround(palm.position,root.forward,left?52f:-42f);
                bone.RotateAround(palm.position,root.up,left?18f:-8f);
                var target=left?new Vector3(.018f,-.19f,.555f):new Vector3(.129f,-.205f,.36f);
                bone.position+=root.TransformPoint(target)-palm.position;
                if(left){support=bone;supportRest=root.InverseTransformPoint(bone.position);}
            }
            skin.updateWhenOffscreen=true;
            rest=System.Array.ConvertAll(joints,b=>b.localRotation);
            field=ReviewedProps.Create("Carbine",root);
            var renderer=field.GetComponentInChildren<MeshRenderer>();
            var pivot=Child("Field pivot",root);
            field.transform.SetParent(pivot,false);
            field.transform.localRotation=Quaternion.Euler(4,-100,0)*field.transform.localRotation;
            field.transform.localScale*=.68f/renderer.GetComponent<MeshFilter>().sharedMesh.bounds.size.magnitude/
                Mathf.Max(.0001f,field.transform.lossyScale.x);
            field.transform.position+=pivot.position-renderer.bounds.center;
            pivot.localPosition=new Vector3(.078f,-.155f,.48f);
            field=pivot.gameObject; SetupFire(renderer);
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
            beam.type=LightType.Spot;beam.range=17;beam.intensity=2.4f;beam.spotAngle=46;
            beam.color=new Color(1,.9f,.71f);beam.shadows=LightShadows.Soft;beam.cullingMask=~(1<<Layer);
            var fill=Child("Sleeve fill",t).gameObject.AddComponent<Light>();
            fill.type=LightType.Point;fill.range=1.5f;fill.intensity=.7f;fill.cullingMask=1<<Layer;
            shown=selected;
            withdraw=shown?1:0;
            beam.enabled=false;
            root.localScale=new Vector3(1.08f,1,1);
        }
        void OnDestroy(){if(click)Destroy(click); if(report)Destroy(report); if(glow)Destroy(glow); foreach(var h in holes)if(h)Destroy(h.gameObject);}
        static void Drain(float dt){
            if(!powered)return;
            remaining=Mathf.Max(0,remaining-dt);
            if(remaining<=0)powered=false;
        }
        void Switch(){
            switchSound.PlayOneShot(click,.65f);
            powered=!powered && remaining>0;
            switchTime=.32f;
        }
        void OnGUI(){ DrawAmmo();
            if(!beam || !selected || !shown || player.InputBlocked || player.thirdPerson || Time.timeScale<=0)return;
            if(!powered)return;
            float u=Mathf.Clamp(Screen.height/900f,.7f,2.5f);
            float h=156*u, x=30*u, bottom=Screen.height*.58f;
            var old=GUI.color;
            GUI.color=new Color(.04f,.045f,.04f,.8f);
            GUI.DrawTexture(new Rect(x-4*u,bottom-h-4*u,18*u,h+8*u),Texture2D.whiteTexture);
            GUI.color=new Color(1,.79f,.12f);
            for(int i=0;i<12;i++){
                float amount=Mathf.Clamp01(remaining/5f-i);
                float height=11*u*amount;
                if(height>0)GUI.DrawTexture(new Rect(x,bottom-i*13*u-height,10*u,height),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }
        void LateUpdate()
        {
            if(!root)return;
            bool visible=!player.thirdPerson&&!player.InputBlocked&&!player.IsCrawling;
            view.enabled=visible;root.gameObject.SetActive(visible);
            bool control=!player.thirdPerson && !player.InputBlocked && Time.timeScale>0 && Cursor.lockState==CursorLockMode.Locked;
            if(control && Input.GetKeyDown(KeyCode.F)){
                selected=!selected;
                powered=false;
                switchTime=0;
            }else if(control && allowClick && selected && Input.GetMouseButtonDown(0))Switch();
            FireControl(visible && control && !selected && !shown && swap==0); allowClick=control;
            // Only the switch requires mouse focus. Charge follows the actual beam.
            bool emitting=shown && selected && powered && !player.thirdPerson && !player.InputBlocked;
            if(emitting) Drain(Time.deltaTime);
            switchTime=Mathf.Max(0,switchTime-Time.deltaTime);
            swap=Mathf.MoveTowards(swap,shown==selected?0:1,Time.deltaTime*5);
            if(swap>=1)shown=selected;
            field.SetActive(!shown);torch.SetActive(shown);
            beam.enabled=emitting && powered;
            if(beam.enabled){
                var ray=beam.transform;
                float distance=Physics.Raycast(ray.position,ray.forward,out var hit,4f,~(1<<Layer),QueryTriggerInteraction.Ignore)?hit.distance:4f;
                float gain=Mathf.SmoothStep(.32f,2.4f,Mathf.InverseLerp(.6f,3.8f,distance));
                beam.intensity=Mathf.Lerp(beam.intensity,gain,1-Mathf.Exp(-18*Time.deltaTime));
            }
            float pulse=remaining>0?Mathf.Sin(Mathf.PI*switchTime/.32f):0;
            withdraw=Mathf.MoveTowards(withdraw,selected?1:0,Time.deltaTime*3.8f);
            float away=Mathf.SmoothStep(0,1,withdraw)*(1-.86f*pulse);
            if(support) support.position=root.TransformPoint(supportRest+new Vector3(-.66f*away,-.49f*away,-.14f*away)
                +new Vector3(.08f,.055f,-.16f)*pulse);
            torch.transform.localPosition=new Vector3(.129f,-.182f-.006f*pulse,.365f);
            if(!motor.isGrounded && motor.velocity.y < -3f)airborne=true;
            if(airborne && motor.isGrounded){landing=.018f;airborne=false;}
            landing=Mathf.MoveTowards(landing,0,.105f*Time.deltaTime);
            float movement=Vector3.ProjectOnPlane(motor.velocity,Vector3.up).magnitude;
            float run=selected||shown||trigger||reload>0 ? 0 : Mathf.InverseLerp(player.walkSpeed+.15f,player.runSpeed,movement);
            sprint=Mathf.MoveTowards(sprint,run,Time.deltaTime*4);
            speed=Mathf.Lerp(speed,Mathf.Clamp01(movement/4.5f),Time.deltaTime*9);
            phase+=Time.deltaTime*(1.9f+speed*9);
            root.localPosition=new Vector3(.012f*speed*Mathf.Sin(phase),-landing-.42f*Mathf.SmoothStep(0,1,swap)+(.002f+.008f*speed)*Mathf.Sin(phase*2),0);
            root.localRotation=Quaternion.Euler(5*speed+swap*18,0,1.7f*speed*Mathf.Sin(phase));
            // Rotate both grips and weapon together about the rear grip.
            float tuck=Mathf.SmoothStep(0,1,sprint);
            var grip=Vector3.Scale(root.localScale,new Vector3(.129f,-.205f,.36f));
            var before=root.localRotation;
            root.localRotation*=Quaternion.Euler((3+1.5f*Mathf.Sin(phase*2))*tuck,-27*tuck,(12+3*Mathf.Sin(phase))*tuck);
            root.localPosition+=before*grip-root.localRotation*grip+
                tuck*new Vector3(.008f+.017f*Mathf.Sin(phase),.073f+.006f*Mathf.Sin(phase*2),-.082f);
            float dip=Mathf.Sin(Mathf.PI*reload/ReloadTime);
            root.localPosition+=new Vector3(0,-.17f*dip,-.04f*kick);
            root.localRotation*=Quaternion.Euler(-3.6f*kick+16*dip,0,-22*dip);
            for(int i=0;i<joints.Length;i++){
                var joint=joints[i];
                var n=joint.name;
                float angle=n.StartsWith("Wrist")?2*Mathf.Sin(phase)+tuck*2.5f*Mathf.Sin(phase-.55f):
                    n.StartsWith("Palm")||n.StartsWith("Twist")||n.StartsWith("Forearm")?0:
                    (shown?15:12)+2*Mathf.Sin(phase);
                joint.localRotation=rest[i]*Quaternion.Euler(angle,0,0);
            }
        }
    }
}
