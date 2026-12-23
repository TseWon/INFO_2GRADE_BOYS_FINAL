using UnityEngine;
using System.Collections;

namespace HollowCreek
{
    public sealed partial class HollowCreekCampaign
    {
        Transform coolantBank;
        ParticleSystem coldJet, frostChips;
        Light ruptureLight;
        bool ruptured;
        public bool ExitStruggle { get; private set; }

        ParticleSystem Frost(string label, Material material, Vector3 point, Vector3 area,
                             float rate, float life, float size, Color color, bool jet)
        {
            var node=new GameObject(label);
            node.transform.SetParent(escape,false);
            node.transform.localPosition=point;
            var ps=node.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.loop=true;main.prewarm=!jet;main.playOnAwake=false;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.65f*life,life);
            main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.45f*size,size);
            main.maxParticles=Mathf.CeilToInt(rate*life)+100;
            main.startColor=color;
            var emission=ps.emission;emission.rateOverTime=rate;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=area;
            var flow=ps.velocityOverLifetime;flow.enabled=true;
            flow.x=jet?new ParticleSystem.MinMaxCurve(1,6):new ParticleSystem.MinMaxCurve(-.5f,.1f);
            flow.y=jet?new ParticleSystem.MinMaxCurve(-2,3):new ParticleSystem.MinMaxCurve(-.015f,.065f);
            flow.z=jet?new ParticleSystem.MinMaxCurve(-3,3):new ParticleSystem.MinMaxCurve(-.16f,.16f);
            var swell=ps.sizeOverLifetime;swell.enabled=true;
            swell.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.38f,1,1));
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,jet?.08f:.22f),
                new GradientAlphaKey(.65f,.6f),new GradientAlphaKey(0,1)});
            fade.color=g;
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.maxParticleSize=2;
            if(!jet)ps.Play();
            return ps;
        }

        void BuildColdAisle()
        {
            ruptured=false;
            var mat=new Material(Resources.Load<Shader>("D9/StorageDust"));
            escape.gameObject.AddComponent<PropMaterialLifetime>().owned=mat;
            for(int x=40;x<=80;x+=10)
                Frost("Cold floor vapour",mat,new Vector3(x,.19f,-196),new Vector3(10,.35f,9),
                    32,6,3.2f,new Color(.55f,.83f,1,.105f),false);
            coldJet=Frost("Coolant discharge",mat,new Vector3(51.5f,2.65f,-196),new Vector3(.25f,.25f,.5f),
                155,1.2f,3.4f,new Color(.72f,.95f,1,.48f),true);
            frostChips=Frost("Ice fragments",mat,new Vector3(51.5f,2.6f,-196),Vector3.one*.35f,
                0,1.15f,.19f,Color.white,true);
            var chips=frostChips.main;chips.gravityModifier=.68f;
            coolantBank=new GameObject("Ruptured coolant pipes").transform;
            coolantBank.SetParent(escape,false);
            coolantBank.localPosition=new Vector3(51,3.64f,-194.25f);
            void Tube(float x,float z,float length,float radius,Color paint)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                part.transform.SetParent(coolantBank,false);
                part.transform.localPosition=new Vector3(x,0,z);
                part.transform.localRotation=Quaternion.Euler(90,0,0);
                part.transform.localScale=new Vector3(radius*2,length*.5f,radius*2);
                part.GetComponent<Collider>().enabled=false;
                part.GetComponent<Renderer>().sharedMaterial=Finish(paint);
            }
            foreach(float x in new[]{-.57f,0,.57f}){
                Tube(x,0,8.45f,.28f,new Color(.32f,.54f,.62f));
                foreach(float z in new[]{-3.8f,-2.6f,-1.7f,.6f,3.6f})
                    Tube(x,z,.16f,.33f,new Color(.83f,.41f,.07f));
            }
            var stop=coolantBank.gameObject.AddComponent<BoxCollider>();
            stop.size=new Vector3(1.69f,.61f,8.48f);
            Beacon(new Vector3(52,2.9f,-196),new Color(.44f,.82f,1),8);
            ruptureLight=practicals[practicals.Count-1];
            Beacon(new Vector3(51,2,-200),Signal,5);
        }

        IEnumerator Rupture()
        {
            ruptured=true;
            Say("냉각관 폭발! 왼쪽 탱크 사이로 돌아가!",3);
            Impact(1);if(atmosphere)atmosphere.Blast();
            coldJet.Play();frostChips.Play();frostChips.Emit(90);
            Chevron(53,-196.6f,180,Signal);
            Chevron(53,-200,-90,Signal);
            Chevron(49,-200,0,Signal);
            Chevron(49,-196,-90,Signal);
            for(float t=0;t<1.6f;t+=Time.deltaTime){
                var u=Mathf.Clamp01(t/.77f);
                float bounce=Mathf.Max(0,1-(t-.77f)*3);
                coolantBank.localPosition=new Vector3(51,3.64f-3.25f*u*u+
                    (t>.77f?.26f*bounce*Mathf.Abs(Mathf.Sin((t-.77f)*14)):0),-194.25f);
                coolantBank.localRotation=Quaternion.Euler(0,0,78*u);
                ruptureLight.intensity=1.2f+10*Mathf.Exp(-7*t);
                if(t>=.77f && coldJet.isEmitting){coldJet.Stop();Impact(.86f);}
                yield return null;
            }
            coolantBank.localPosition=new Vector3(51,.39f,-194.25f);
            ruptureLight.color=Alarm;ruptureLight.intensity=2;
        }
    }
}

