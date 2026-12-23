using System.Collections.Generic;
using UnityEngine;

namespace HollowCreek
{
    public sealed class HollowCreekAtmosphere : MonoBehaviour
    {
        public HollowCreekCampaign campaign;
        public Light[] practicalLights;
        AudioSource ambience, musicBox, footsteps, threat, impact, feedback, relief, pulse, blast;
        readonly List<AudioClip> clips = new List<AudioClip>();
        Vector3 previous;
        float walked;
        bool snowTrack;
        AudioSource staticNoise, alarm;
        Color[] original;
        AudioSource heavyStep, closeBreath;
        Vector3 lastHunter;
        float stride;
        bool wasSearching;
        void HunterSound(bool chasing)
        {
            if(!heavyStep)return;
            var hunter=campaign.monster;
            if(!hunter || !chasing || !hunter.gameObject.activeInHierarchy){
                if(closeBreath.isPlaying)closeBreath.Stop();
                wasSearching=false;
                closeBreath.volume=0;stride=0;lastHunter=Vector3.zero;return;
            }
            bool inDuct=campaign.Rules.stage==Stage.Vent || campaign.ExitStruggle;
            bool breathing=campaign.SearchingShelf || (inDuct && campaign.PursuerDistance<6);
            float focus=campaign.InspectionWeight;
            var pos=hunter.position;
            var ear=campaign.player.viewCamera.transform.position;
            float distance=Vector3.Distance(pos,ear);
            float near=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,14,distance));
            heavyStep.transform.position=pos+Vector3.up*.14f;
            closeBreath.transform.position=pos+hunter.right*(.72f+.4f*focus)+Vector3.up*(inDuct?.63f:2.15f-.34f*focus);
            closeBreath.volume=Mathf.MoveTowards(closeBreath.volume,
                breathing?.24f+.32f*near+.36f*focus:0,Time.deltaTime*1.3f);
            // Keep the swallow aligned with the inspection, even across a pause.
            if(breathing && !wasSearching)closeBreath.Play();
            wasSearching=breathing;
            if(closeBreath.volume==0 && closeBreath.isPlaying)closeBreath.Stop();
            if(inDuct)return; // Vent impacts follow each animated limb.
            float travel=Vector3.Distance(pos,lastHunter);lastHunter=pos;
            if(travel>2){stride=0;return;}
            stride+=travel;
            float spacing=campaign.SearchingShelf?1.38f:1.88f;
            if(stride<spacing)return;
            stride-=spacing;
            heavyStep.pitch=(campaign.SearchingShelf?.81f:.96f)+.055f*Mathf.Sin(Time.time*11f);
            heavyStep.volume=.18f+.6f*near;
            heavyStep.Play();
        }

        void Start()
        {
            original = System.Array.ConvertAll(practicalLights ?? new Light[0], x => x ? x.color : Color.white);
            for (int i=0;i<original.Length;i++)
                if (campaign.sceneNumber>1 && original[i].r <= original[i].g*1.15f)
                    original[i]=Color.Lerp(original[i],new Color(.54f,.84f,.87f),.32f);
            staticNoise = Make("Receiver", 6, 1, false);
            alarm = Make("Containment", 7, 2, true);
            ambience = Make("Facility ventilation", 0, 4, true);
            blast=Make("Pipe rupture",12,1.45f,false);blast.panStereo=-.75f;
            relief=Make("Airlock release",10,1.6f,false);
            pulse=Make("Heartbeat",11,.78f,true); pulse.volume=0;
            musicBox = Make("Winter", campaign.sceneNumber==1?9:1, 12, true);
            footsteps = Make("Footstep", campaign.sceneNumber==1?8:2, .3f, false);
            if(campaign.sceneNumber==1){
                var snow=Resources.Load<AudioClip>("D9/SnowSteps");
                if(snow){snowTrack=true;footsteps.clip=snow;footsteps.loop=true;}
            }
            threat = Make("N breathing", 3, 3, true);
            if(campaign.sceneNumber==3 || campaign.sceneNumber==4){
                heavyStep=Make("N heavy footfall",13,.49f,false);
                var breathObject=new GameObject("N close rasp");
                breathObject.transform.SetParent(transform,false);
                closeBreath=breathObject.AddComponent<AudioSource>();
                closeBreath.playOnAwake=false;
                closeBreath.volume=0;
                closeBreath.clip=Resources.Load<AudioClip>("D9/NullShelfBreath");
                foreach(var sound in new[]{heavyStep,closeBreath}){
                    sound.spatialBlend=1;sound.minDistance=3.3f;sound.maxDistance=20;
                    sound.dopplerLevel=0;sound.rolloffMode=AudioRolloffMode.Linear;
                }
                heavyStep.volume=1;
            }
            impact = Make("Metal crash", 4, 1.1f, false);
            feedback = Make("Terminal tone", 5, .15f, false);
            ambience.volume = campaign.sceneNumber == 1 ? .07f : .12f;
            musicBox.volume = .05f; previous = campaign.player.transform.position;
        }
        AudioSource Make(string name, int kind, float seconds, bool loop)
        {
            const int rate = 22050;
            float[] samples = new float[Mathf.CeilToInt(seconds * rate)];
            var random = new System.Random(981 + kind); float filtered = 0;
            // Original winter music-box motif, detuned against a slow sub-harmonic.
            int[] notes = { 64, 67, 71, 67, 62, 65, 69, 65, 60, 64, 67, 63, 59, 62, 65, 58 };
            for (int i = 0; i < samples.Length; i++) {
                float t = i / (float)rate, noise = (float)random.NextDouble() * 2 - 1;
                filtered = Mathf.Lerp(filtered, noise, .045f);
                float wave;
                switch (kind) {
                    case 13:
                        wave=(.65f*Mathf.Sin(2*Mathf.PI*(83*t-54*t*t))+filtered*2.3f)*Mathf.Exp(-t*11)
                            +(.24f*noise+.45f*Mathf.Sin(t*765))*Mathf.Exp(-Mathf.Abs(t-.082f)*37);
                        break;
                    case 12:
                        wave=(noise*.72f*Mathf.Exp(-t*12)+filtered*2.6f+.63f*Mathf.Sin(260*t+14*Mathf.Sin(12*t)))*Mathf.Exp(-t*3.7f);
                        break;
                    case 9:
                        float phase=t*2*Mathf.PI;
                        wave=(.28f*Mathf.Sin(110*phase)+.16f*Mathf.Sin(165*phase)+.09f*Mathf.Sin(220*phase))*(.74f+.24f*Mathf.Sin(phase/12));
                        break;
                    case 10:
                        wave=(filtered*3.8f*Mathf.Exp(-t*1.9f)+noise*.23f*Mathf.Exp(-t*2.4f)+.56f*Mathf.Sin(2*Mathf.PI*(80*t+38*t*t))*Mathf.Exp(-t*2))*Mathf.Clamp01(t*60);
                        break;
                    case 11:
                        wave=.8f*Mathf.Sin(345*t)*(Mathf.Exp(-Mathf.Abs(t-.09f)*32)+.65f*Mathf.Exp(-Mathf.Abs(t-.29f)*35));
                        break;
                    case 8: wave=(filtered*1.7f+noise*.075f)*(Mathf.Exp(-t*18)+.52f*Mathf.Exp(-Mathf.Abs(t-.105f)*31)); break;
                    case 6: wave = noise * .18f + filtered * .4f; break;
                    case 7: wave = Mathf.Sin(t * 2 * Mathf.PI * (t<1 ? 392 : 494)) * Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 2)) * .23f; break;
                    case 5: wave = noise*.32f*Mathf.Exp(-t*90) + Mathf.Sin(t*2*Mathf.PI*730)*.34f*Mathf.Exp(-t*20); break;
                    case 0: wave = filtered * .5f + Mathf.Sin(t * 2 * Mathf.PI * 47) * .13f; break;
                    case 1:
                        float pitch = 440 * Mathf.Pow(2, (notes[(int)(t / .75f) % notes.Length] - 69) / 12f);
                        float beat = t % .75f;
                        wave = (Mathf.Sin(t * 2 * Mathf.PI * pitch) + .3f * Mathf.Sin(t * 2 * Mathf.PI * pitch * 2.007f)) * Mathf.Exp(-beat * 6) * .32f; break;
                    case 2: wave = (noise * .3f + Mathf.Sin(t * 1200) * .5f) * Mathf.Exp(-t * 23); break;
                    case 3: wave = (filtered + Mathf.Sin(t * 350) * .1f) * (.3f + .7f * Mathf.Pow(Mathf.Sin(t * Mathf.PI / 3), 2)); break;
                    case 4: wave = (noise * .4f + Mathf.Sin(t * 220) * .5f) * Mathf.Exp(-t * 7); break;
                    default: wave = Mathf.Sin(t * 2 * Mathf.PI * 660) * .25f; break;
                }
                samples[i] = Mathf.Clamp(wave, -.8f, .8f) * Mathf.Min(1, t * 80) * Mathf.Min(1, (seconds - t) * 80);
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); clips.Add(clip);
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>(); source.playOnAwake = false; source.clip = clip; source.loop = loop;
            source.volume = 0; if (loop) source.Play(); return source;
        }
        void Update()
        {
            if (ambience == null) return;
            bool paused = campaign.hud.Paused;
            if(paused)footsteps.Pause();
            if(heavyStep){
                if(paused){heavyStep.Pause();closeBreath.Pause();}
                else{heavyStep.UnPause();closeBreath.UnPause();}
            }
            pulse.volume=paused?0:campaign.Urgency*.65f;
            pulse.pitch=1+campaign.Urgency*.42f;
            if (paused) { alarm.Pause(); staticNoise.Pause(); ambience.Pause(); musicBox.Pause(); threat.Pause(); return; }
            alarm.UnPause(); staticNoise.UnPause(); ambience.UnPause(); musicBox.UnPause(); threat.UnPause();
            bool chasing = campaign.Rules.stage == Stage.Chase || campaign.Rules.stage == Stage.Vent;
            alarm.volume = Mathf.MoveTowards(alarm.volume, chasing ? (campaign.Rules.stage==Stage.Vent ? 0f : .22f) : 0, Time.deltaTime*.55f);
            HunterSound(chasing || campaign.ExitStruggle);
            float baseBreath=chasing ? Mathf.Lerp(.38f, .025f, Mathf.Clamp01(campaign.PursuerDistance / 28)) : 0;
            threat.volume=baseBreath*(closeBreath?1f-closeBreath.volume:1f);
            if (campaign.monster != null) threat.transform.position = campaign.monster.position + Vector3.up;
            threat.spatialBlend = 1; threat.minDistance = 2; threat.maxDistance = 35;
            musicBox.volume = campaign.sceneNumber==4?0f:campaign.sceneNumber==1?.12f:chasing ? .018f : .05f;
            var position = campaign.player.transform.position;
            float delta = Vector3.Distance(previous, position); previous = position;
            if(snowTrack){
                float speed=Vector3.ProjectOnPlane(position-previousStep,Vector3.up).magnitude/Mathf.Max(.001f,Time.deltaTime);
                previousStep=position;
                bool moving=speed>.25f && speed<10 && !campaign.player.InputBlocked && campaign.player.GetComponent<CharacterController>().isGrounded;
                footsteps.volume=Mathf.MoveTowards(footsteps.volume,moving?.215f:0,Time.deltaTime*1.2f);
                footsteps.pitch=Mathf.Lerp(.95f,1.24f,Mathf.InverseLerp(2.8f,4.5f,speed));
                if(moving&&!footsteps.isPlaying){footsteps.UnPause();if(!footsteps.isPlaying)footsteps.Play();}
                if(!moving&&footsteps.volume==0)footsteps.Pause();
            }
            else if (delta < 1 && !campaign.player.InputBlocked) walked += delta;
            if (walked > (campaign.player.IsCrawling ? 1.2f : 1.6f)) { walked = 0; footsteps.volume = .075f; footsteps.pitch = (chasing ? 1.08f : .94f)+.07f*Mathf.Sin(Time.time*7); footsteps.Play(); }
            if (practicalLights != null) for (int i = 0; i < practicalLights.Length; i++) {
                var light = practicalLights[i]; if (light == null) continue;
                // Low amplitude flicker retains navigable lighting without full-screen strobing.
                light.color = chasing && i % 3 == 0 ? new Color(1,.17f,.09f) : original[i];
                light.intensity = (campaign.sceneNumber is 2 or 3 ? .5f : 1f) * FestivalView.Lighting(gameObject.scene) * (1.7f + Mathf.Sin(Time.time * (chasing ? 7 : 2) + i * 3.2f) * (chasing ? .45f : .12f));
            }
        }
        public void Blast(){if(blast){blast.volume=.95f;blast.Play();}}
        public void Cue(bool success) { if(success && campaign.sceneNumber==1 && relief){relief.volume=1;relief.Play();return;} if (!success && campaign.Rules.stage == Stage.Radio && staticNoise) { staticNoise.volume=.36f; staticNoise.Play(); } if (feedback != null) { feedback.pitch = success ? 1.2f : .55f; feedback.volume = .22f; feedback.Play(); } }
        Vector3 previousStep;
        public void Impact(float amount) { if (impact != null) { impact.volume = Mathf.Clamp01(amount) * .55f; impact.Play(); } }
        void OnDestroy() { foreach (var clip in clips) if (clip != null) Destroy(clip); }
    }
}
