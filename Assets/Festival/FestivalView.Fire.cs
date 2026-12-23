using UnityEngine;

namespace HollowCreek
{
    public sealed partial class FestivalView
    {
        const int Magazine = 30;
        const float ReloadTime = 1.65f;
        static int rounds = Magazine;
        float nextShot, reload, kick, flareUntil;
        bool trigger;
        AudioClip report;
        Light muzzle;
        ParticleSystem flame, chips;
        Material glow;
        readonly Transform[] holes = new Transform[48];
        int holeIndex;
        HollowCreekCampaign story;

        ParticleSystem Spray(Transform parent, string label, int layer, float lifetime, float size)
        {
            var go = new GameObject(label);
            go.layer = layer;
            go.transform.SetParent(parent,false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime*.5f,lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f,4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size*.35f,size);
            main.simulationSpace = layer == Layer ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.gravityModifier = layer == Layer ? 0 : .75f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = layer == Layer ? 22 : 65;
            shape.radius = .008f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.42f,.08f),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            fade.color = gradient;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = glow;
            return ps;
        }

        void SetupFire(MeshRenderer gun)
        {
            story = FindAnyObjectByType<HollowCreekCampaign>();
            glow = new Material(Shader.Find("Sprites/Default"));
            var tip = Child("Muzzle",root);
            // Average the front slice of the imported mesh in first-person space.
            var vertices = gun.GetComponent<MeshFilter>().sharedMesh;
            tip.localPosition = new Vector3(.023f,-.13f,.79f);
            if(vertices.isReadable){
                var points = vertices.vertices;
                float front = float.MinValue;
                for(int i=0;i<points.Length;i++){
                    points[i]=root.InverseTransformPoint(gun.transform.TransformPoint(points[i]));
                    front=Mathf.Max(front,points[i].z);
                }
                int count=0;
                Vector3 sum=Vector3.zero;
                foreach(var point in points) if(point.z>front-.012f){sum+=point;count++;}
                if(count>0)tip.localPosition=sum/count;
            }
            muzzle=tip.gameObject.AddComponent<Light>();
            muzzle.range=3.6f;
            muzzle.color=new Color(1,.54f,.16f);
            muzzle.intensity=2.8f;
            muzzle.enabled=false;
            flame=Spray(tip,"Flash",Layer,.054f,.085f);
            chips=Spray(transform,"Impact",0,.22f,.022f);
            var samples=new float[21168];
            var noise=new System.Random(303);
            float low=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/44100f;
                float n=(float)noise.NextDouble()*2-1;
                low=Mathf.Lerp(low,n,.24f);
                samples[i]=.35f*n*Mathf.Exp(-110*t)+.39f*Mathf.Sin(480*t+12*(1-Mathf.Exp(-85*t)))*Mathf.Exp(-25*t)
                    +low*(.72f*Mathf.Exp(-12*t)+.24f*Mathf.Exp(-40*Mathf.Abs(t-.087f)));
            }
            report=AudioClip.Create("Carbine report",samples.Length,1,44100,false);
            report.SetData(samples,0);
        }

        void FireControl(bool ready)
        {
            kick=Mathf.MoveTowards(kick,0,Time.deltaTime*8);
            muzzle.enabled=ready && Time.time<flareUntil;
            if(!ready){reload=kick=0;trigger=false;return;}
            if(Input.GetMouseButtonUp(0))trigger=false;
            if(Input.GetMouseButtonDown(0) && allowClick){
                trigger=true;
                if(rounds==0 && reload==0)switchSound.PlayOneShot(click);
            }
            if(reload>0){
                reload=Mathf.Max(0,reload-Time.deltaTime);
                if(reload==0){rounds=Magazine;switchSound.PlayOneShot(click);}
                return;
            }
            if(Input.GetKeyDown(KeyCode.R) && rounds<Magazine){
                reload=ReloadTime;
                switchSound.PlayOneShot(click);
                return;
            }
            if(!trigger || !Input.GetMouseButton(0) || rounds==0 || Time.time<nextShot)return;
            ShootRound();
        }

        void ShootRound()
        {
            rounds--;
            nextShot=Time.time+.115f;
            kick=1;
            flareUntil=Time.time+.045f;
            muzzle.enabled=true;
            flame.Emit(11);
            switchSound.PlayOneShot(report,.64f);
            Impact(player.viewCamera.ViewportPointToRay(new Vector3(.5f,.5f,0)));
            if(story)story.OnCarbineShot();
        }

        // Cosmetic only. Never send damage, movement or physics impulses.
        void Impact(Ray ray)
        {
            RaycastHit closest=default;
            float distance=120;
            foreach(var hit in Physics.RaycastAll(ray,distance,Physics.DefaultRaycastLayers & ~(1<<Layer),QueryTriggerInteraction.Ignore)){
                if(hit.collider.transform.IsChildOf(player.transform)||hit.distance>=distance)continue;
                closest=hit;
                distance=hit.distance;
            }
            if(!closest.collider)return;
            var surface=closest.collider.transform;
            var pos=closest.point+closest.normal*.003f;
            var rot=Quaternion.LookRotation(closest.normal);
            chips.transform.SetPositionAndRotation(pos,rot);
            chips.Emit(9);
            if(story && story.monster && surface.IsChildOf(story.monster))return;
            int slot=holeIndex++ % holes.Length;
            if(!holes[slot]){
                var mark=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mark.name="Scorch";
                var col=mark.GetComponent<Collider>();
                col.enabled=false;
                Destroy(col);
                var r=mark.GetComponent<Renderer>();
                r.sharedMaterial=glow;
                var tint=new MaterialPropertyBlock();
                tint.SetColor("_Color",new Color(.035f,.026f,.02f,.93f));
                r.SetPropertyBlock(tint);
                holes[slot]=mark.transform;
            }
            var hole=holes[slot];
            hole.SetParent(null,false);
            hole.SetPositionAndRotation(pos,rot);
            hole.localScale=new Vector3(.055f,.048f,.004f);
            hole.SetParent(surface,true);
        }

        void DrawAmmo()
        {
            if(!root || !root.gameObject.activeInHierarchy || selected || shown || Time.timeScale<=0)return;
            float scale=Mathf.Clamp(Screen.height/900f,.7f,2);
            float x=Screen.width-222*scale,y=Screen.height-111*scale;
            var old=GUI.color;
            GUI.color=new Color(.02f,.03f,.035f,.8f);
            GUI.DrawTexture(new Rect(x,y,192*scale,64*scale),Texture2D.whiteTexture);
            GUI.color=rounds<=5?new Color(1,.48f,.2f):Color.white;
            var style=new GUIStyle(GUI.skin.label){fontSize=(int)(19*scale),fontStyle=FontStyle.Bold};
            GUI.Label(new Rect(x+12*scale,y+5*scale,180*scale,34*scale),reload>0?"RELOADING":$"{rounds:00} / 30    [R]",style);
            for(int i=0;i<Magazine;i++){
                GUI.color=(reload>0?i<Magazine*(1-reload/ReloadTime):i<rounds)?
                    new Color(1,.74f,.36f):new Color(.27f,.29f,.29f);
                GUI.DrawTexture(new Rect(x+(13+i*5.6f)*scale,y+40*scale,3.7f*scale,12*scale),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }
    }
}
