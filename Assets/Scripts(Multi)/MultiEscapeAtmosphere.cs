using System.Collections.Generic;
using UnityEngine;

namespace FacilityEscape
{
    [DefaultExecutionOrder(300)]
    public sealed class MultiEscapeAtmosphere : MonoBehaviour
    {
        public MultiEscapeCampaign campaign;
        private AudioSource breath, footsteps, saw, siren, swarm, impact, drone;
        private ParticleSystem insects;
        private Material insectMaterial;
        private Texture2D insectTexture;
        private readonly List<AudioClip> clips = new List<AudioClip>();
        private readonly Vector3[] cameraRest = new Vector3[2];
        private Vector3 previousPosition;
        private float footDistance;
        private int stepIndex;
        private bool hitPlayed;
        private AudioSource lure, gateImpact;
        private int lastBreachBeat;
        private bool shutterHit;
        private AudioSource shutterSlam;
        internal void GrilleImpact(Vector3 point)
        {
            if(shutterSlam && shutterSlam.clip) AudioSource.PlayClipAtPoint(shutterSlam.clip,point,.65f);
        }
        private Light flashlight;
        private Color searchFogColor = new Color(.105f, .13f, .15f, 1f);
        private Color chaseFogColor = new Color(.12f, .055f, .052f, 1f);

        private void Start()
        {
            ApplyVisualPolish();
            DressLights();
            CreateFlashlight();
            ApplyBrickWallMaterial();
            breath = Source("Breathing", 0, 3, true);
            footsteps = Source("ConcreteSole", 1, .36f, false);
            saw = Source("Chainsaw", 2, 2, true);
            siren = Source("Alarm", 3, 4, true);
            swarm = Source("InsectSwarm", 4, 2, true);
            impact = Source("TableImpact", 5, .6f, false);
            drone = Source("BasementDrone", 6, 4, true);
            lure = Source("NoiseLure", 3, 1, true);
            lure.spatialBlend = 1; lure.minDistance = 3; lure.maxDistance = 30; lure.pitch = 1.7f;
            shutterSlam = Source("ShutterSlam", 5, .7f, false);
            shutterSlam.transform.position = new Vector3(-12,1,21.8f);
            shutterSlam.spatialBlend = .85f; shutterSlam.minDistance = 5; shutterSlam.volume = .85f;
            gateImpact = Source("GateImpact", 5, .6f, false);
            gateImpact.spatialBlend = 1; gateImpact.minDistance = 3; gateImpact.maxDistance = 30;
            cameraRest[0] = campaign.playerA.ViewCamera.transform.localPosition;
            cameraRest[1] = campaign.playerB.ViewCamera.transform.localPosition;
            var obj = new GameObject("InsectSwarm_PooledParticles");
            obj.transform.SetParent(transform, false);
            insects = obj.AddComponent<ParticleSystem>();
            insects.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = insects.main;
            main.playOnAwake = false; main.loop = true; main.duration = 4;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.3f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.maxParticles = 4000; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(.12f, .065f, .025f, 1);
            var emission = insects.emission; emission.rateOverTime = 3200;
            var shape = insects.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.8f, 1.2f, .4f);
            var noise = insects.noise; noise.enabled = true; noise.strength = .35f; noise.frequency = 7;
            insectTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float dx = x - 16, dy = y - 16;
                bool body = dx * dx / 20 + dy * dy / 90 < 1;
                bool legs = Mathf.Abs(dx) < 12 && (Mathf.Abs(dy - dx * .4f) < 1.2f || Mathf.Abs(dy + dx * .4f) < 1.2f || Mathf.Abs(dy) < 1);
                insectTexture.SetPixel(x, y, body || legs ? Color.white : Color.clear);
            }
            insectTexture.Apply();
            var insectTemplate = Resources.Load<Material>("MultiEscapeInsects");
            insectMaterial = insectTemplate != null ? new Material(insectTemplate) : new Material(Shader.Find("Particles/Standard Unlit"));
            insectMaterial.SetFloat("_Mode", 2); insectMaterial.SetFloat("_SrcBlend", 5); insectMaterial.SetFloat("_DstBlend", 10);
            insectMaterial.SetFloat("_ZWrite", 0); insectMaterial.EnableKeyword("_ALPHABLEND_ON"); insectMaterial.renderQueue = 3000;
            insectMaterial.mainTexture = insectTexture;
            insects.GetComponent<ParticleSystemRenderer>().sharedMaterial = insectMaterial;
        }

        private readonly List<Light> pools = new List<Light>();
        private Light shadowPool;

        private void DressLights()
        {
            foreach (var p in new[] { campaign.playerA, campaign.playerB })
            {
                var cam = p.ViewCamera;
                if (!cam.GetComponent<FacilityLens>()) cam.gameObject.AddComponent<FacilityLens>();
            }
            if (QualitySettings.GetQualityLevel() < 2) return;
            foreach (var lamp in campaign.transform.root.GetComponentsInChildren<Light>(true))
            {
                if (lamp.type != LightType.Point) continue;
                bool chair = lamp.name == "RoomFill";
                bool booth = lamp.name == "Practical" && lamp.transform.parent.name == "Lighting";
                bool hall = lamp.name == "PracticalLight" && lamp.transform.position.z > 21;
                bool exhibit = lamp.name == "PracticalLight" && lamp.transform.position.z < 21;
                if (lamp.name == "FrontFill") lamp.intensity *= .68f;
                if (!chair && !hall && !exhibit && !booth) continue;
                if (booth && lamp.transform.localPosition.y < 2.65f) continue;
                if (lamp.transform.position.y < 2.3f) continue;
                var pool = new GameObject("Downlight").AddComponent<Light>();
                pool.transform.SetParent(lamp.transform, false);
                pool.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                pool.type = LightType.Spot;
                pool.range = lamp.transform.position.y + 3.2f;
                pool.spotAngle = chair ? 104 : exhibit ? 82 : 96;
                pool.innerSpotAngle = pool.spotAngle * .52f;
                pool.color = hall ? new Color(.52f,.8f,1) : exhibit ? new Color(1,.84f,.63f) :
                    booth ? new Color(.62f,.88f,1) : new Color(1,.9f,.77f);
                pool.intensity = chair ? 4.4f : hall ? 3.8f : booth ? 1.65f : 2.35f;
                pool.shadowStrength = .76f;
                pool.shadowBias = .018f;
                pool.shadowNormalBias = .24f;
                pool.shadowNearPlane = .12f;
                pool.shadowCustomResolution = 1024;
                pools.Add(pool);
                if (chair || exhibit || booth) lamp.intensity *= .64f;
            }
        }

        // Only the nearest overhead fixture needs a real-time shadow map.
        private void UpdateDownlight(Vector3 eye)
        {
            if (QualitySettings.GetQualityLevel() < 3) return;
            float best = 64;
            Light nearest = null;
            foreach (var l in pools)
            {
                if (!l || !l.gameObject.activeInHierarchy) continue;
                float d = (l.transform.position - eye).sqrMagnitude;
                if (l == shadowPool) d *= .83f;
                if (d >= best) continue;
                best = d;
                nearest = l;
            }
            if (nearest == shadowPool) return;
            if (shadowPool) shadowPool.shadows = LightShadows.None;
            shadowPool = nearest;
            if (nearest) nearest.shadows = LightShadows.Soft;
        }

        private void CreateFlashlight()
        {
            var camera = campaign.LocalPlayer.ViewCamera.transform;
            var lightObject = new GameObject("Player_Flashlight");
            lightObject.transform.SetParent(camera, false);
            lightObject.transform.localPosition = new Vector3(0, -.08f, .18f);
            flashlight = lightObject.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.color = new Color(.78f, .87f, 1f);
            flashlight.intensity = 2.8f;
            flashlight.range = 13f;
            flashlight.spotAngle = 52f;
            flashlight.innerSpotAngle = 34f;
            flashlight.shadows = QualitySettings.GetQualityLevel() >= 3 && SystemInfo.graphicsShaderLevel >= 40
                ? LightShadows.Soft : LightShadows.None;
            flashlight.shadowStrength = .72f;
            flashlight.shadowBias = .04f;
            flashlight.renderMode = LightRenderMode.ForcePixel;
            flashlight.enabled = campaign.LocalPlayer != campaign.playerA;
        }

        private static void ApplyBrickWallMaterial()
        {
            var brick = Resources.Load<Material>("MultiEscapeBrickWall");
            if (brick == null) return;

            var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var wall in renderers)
            {
                string name = wall.gameObject.name;
                if (name == "LeftWall" || name == "RightWall" || name == "BackWall" ||
                    name == "OuterWall" || name == "Wall_L" || name == "Wall_R" ||
                    name == "DoorWall" || name == "TurnWall_1" || name == "TurnWall_2" ||
                    name == "TurnWall_3" || name == "EndWall" || name == "05_ObserverWall" ||
                    name == "BoostWall" && wall.GetComponent<MeshFilter>()?.sharedMesh?.name!="WallClimb")
                    wall.sharedMaterial = brick;
            }
        }

        private static void ApplyVisualPolish()
        {
            // Give the industrial corridors a little depth while keeping nearby
            // clues and player silhouettes readable.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.105f, .13f, .15f, 1f);
            RenderSettings.fogDensity = .012f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.29f, .34f, .38f, 1f);
            RenderSettings.ambientEquatorColor = new Color(.12f, .14f, .15f, 1f);
            RenderSettings.ambientGroundColor = new Color(.045f, .04f, .035f, 1f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = .8f;
            RenderSettings.reflectionBounces = 2;
        }
        private AudioSource Source(string name, int kind, float length, bool loop)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(length * rate)];
            var random = new System.Random(kind * 47 + 11);
            float filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float n = (float)random.NextDouble() * 2 - 1;
                filtered = Mathf.Lerp(filtered, n, .1f);
                float wave;
                switch (kind)
                {
                    case 0: wave = filtered * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t / length * Mathf.PI * 2)), 1.3f); break;
                    case 1:
                        float toe = Mathf.Max(0,t-.072f);
                        float heel = Mathf.Sin(6.283f*(64*t+.82f*(1-Mathf.Exp(-54*t))));
                        wave = (heel*.68f+filtered*.82f)*Mathf.Exp(-t*24)
                            + (Mathf.Sin(toe*343)*.41f+filtered*.58f)*Mathf.Min(1,toe*140)*Mathf.Exp(-toe*22)
                            + n*.055f*Mathf.Exp(-Mathf.Abs(t-.113f)*28);
                        break;
                    case 2:
                        float crank=2*Mathf.PI*89*t+4*Mathf.Sin(2*Mathf.PI*t)+.25f*Mathf.Sin(37.699f*t);
                        float chain=Mathf.Sin(15*crank+.7f*n)*.09f+n*.13f;
                        wave=.31f*Mathf.Sin(crank)+.17f*Mathf.Sin(2*crank)+.12f*Mathf.Sin(5*crank)
                            +chain*(1+.55f*Mathf.Cos(crank));
                        break;
                    case 3: wave = Mathf.Sin(2 * Mathf.PI * 460 * t - 170 * Mathf.Cos(Mathf.PI * t)) * .35f; break;
                    case 4: wave = n * .35f + Mathf.Sin(t * 1450) * Mathf.Sin(t * 91) * .24f; break;
                    case 7: wave = (n-filtered)*(.24f+.55f*Mathf.Pow(Mathf.Abs(n),12)); break;
                    case 8:
                        float bass = Mathf.Sin(280*t+16*(1-Mathf.Exp(-29*t)));
                        float crack = n*.78f*Mathf.Exp(-t*38);
                        float rumble = (filtered*2.1f + bass*.48f)*Mathf.Exp(-t*3.7f);
                        float tail = i>3370 ? samples[i-3371]*.27f + samples[i-2287]*.18f : 0;
                        wave = Mathf.Clamp(crack+rumble+tail,-.96f,.96f);
                        break;
                    case 5: wave = (Mathf.Sin(t * 260) * .65f + n * .25f) * Mathf.Exp(-t * 10); break;
                    default: wave = Mathf.Sin(2 * Mathf.PI * 48 * t) * .25f + filtered * .15f; break;
                }
                float envelope = Mathf.Min(1, t * (kind == 8 ? 1100 : kind == 1 ? 260 : 60)) * Mathf.Min(1, (length - t) * 60);
                samples[i] = wave * envelope;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); clips.Add(clip);
            var audioObject = new GameObject(name + "_Audio"); audioObject.transform.SetParent(transform, false);
            var source = audioObject.AddComponent<AudioSource>(); source.clip = clip; source.loop = loop;
            source.playOnAwake = false; source.volume = 0;
            if (loop) source.Play();
            return source;
        }
        // Each client sees the ambush when they reach the corner, even when separated.
        private static readonly Vector3[] traps = {
            new Vector3(-1.87f, 2.12f, 26.95f),
            new Vector3(-10.13f, 1.62f, 34.85f),
            new Vector3(-33.08f, 1.65f, 39.87f)
        };
        private int nextTrap;
        private float trapStart;
        private Transform[] bundles;
        private readonly Vector3[] inward = { Vector3.right, Vector3.left, Vector3.back };
        private readonly List<Transform>[] tiles = {new List<Transform>(),new List<Transform>(),new List<Transform>()};
        private Material plaster;
        private void WallFace(int index)
        {
            var normal = inward[index];
            var face = new GameObject("Fractured lining").transform;
            face.SetParent(transform,false);
            face.SetPositionAndRotation(traps[index],Quaternion.LookRotation(normal));
            for(int y=-2;y<=2;y++) for(int x=-2;x<=2;x++)
            {
                var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.GetComponent<Collider>().enabled=false;
                piece.transform.SetParent(face,false);
                piece.transform.localPosition=new Vector3(.32f*x,.30f*y,.08f);
                piece.transform.localScale=new Vector3(.32f,.30f,.17f);
                piece.GetComponent<Renderer>().sharedMaterial=plaster;
                FacilityFixtures.Fit(piece,"Plaster");
                if(x*x+y*y<=5 && (x!=2 || y!=1)) tiles[index].Add(piece.transform);
            }
            var scar=GameObject.CreatePrimitive(PrimitiveType.Cube);
            scar.GetComponent<Collider>().enabled=false;
            scar.transform.SetParent(face,false);
            scar.transform.localScale=new Vector3(1.59f,1.49f,.018f);
            scar.GetComponent<Renderer>().sharedMaterial=strap;
            FacilityFixtures.Fit(scar,"Plate");
        }
        private void BreakFace(int index)
        {
            int i=0;
            foreach(var tile in tiles[index])
            {
                tile.gameObject.SetActive(false);
                var fragment=Instantiate(tile.gameObject,tile.position,tile.rotation);
                fragment.transform.localScale=tile.localScale*(.54f+.09f*(i%5));
                fragment.SetActive(true);
                var body=fragment.AddComponent<Rigidbody>();
                body.AddForce(inward[index]*(2+i%4)+Vector3.up*(i%6)+tile.right*Mathf.Sin(i*7)*3,ForceMode.VelocityChange);
                body.angularVelocity=new Vector3(i%5,6,-4);
                Destroy(fragment,1.1f);
                i++;
            }
        }
        private Light flare;
        private AudioSource fuse, boom;
        private ParticleSystem fire, dust, sparks;
        private Material blastSprite, redPaper, strap;
        private Texture2D puff;
        private float recoil;
        private bool armed;

        private ParticleSystem Plume(string label, float life, float speed, float size, float gravity, Color hot, Color cold)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .5f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .25f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .55f, size);
            main.gravityModifier = gravity;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .09f;
            var tint = ps.colorOverLifetime; tint.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{new GradientColorKey(hot,0),new GradientColorKey(cold,.7f)},
                new[]{new GradientAlphaKey(hot.a,0),new GradientAlphaKey(cold.a,.55f),new GradientAlphaKey(0,1)});
            tint.color = g;
            var scale = ps.sizeOverLifetime; scale.enabled = true;
            scale.size = new ParticleSystem.MinMaxCurve(1, gravity > 0 ? AnimationCurve.Linear(0,1,1,.1f) : AnimationCurve.Linear(0,.23f,1,1.6f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = blastSprite;
            if (gravity > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .025f; r.lengthScale = 2; }
            return ps;
        }

        private void PrepareBlasts()
        {
            puff = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++) for(int x=0;x<64;x++)
            {
                float radius = Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31;
                float a = Mathf.SmoothStep(1,0,radius) * (.55f + .45f*Mathf.PerlinNoise(x*.14f,y*.14f));
                puff.SetPixel(x,y,new Color(1,1,1,a));
            }
            puff.Apply(false,true);
            blastSprite = new Material(Shader.Find("Sprites/Default")) { mainTexture = puff };
            redPaper = new Material(Shader.Find("Standard")) { color = new Color(.82f,.046f,.018f) };
            strap = new Material(redPaper) { color = new Color(.085f,.07f,.055f) };
            plaster = new Material(redPaper) {color=new Color(.39f,.365f,.32f)};
            bundles = new Transform[traps.Length];
            for(int i=0;i<traps.Length;i++)
            {
                var root = bundles[i] = new GameObject("Dynamite_"+i).transform;
                root.SetParent(transform,false);
                root.position = traps[i] - inward[i]*.67f;
                WallFace(i);
                root.rotation = Quaternion.Euler(0,0,12*Mathf.Sign(traps[i].x));
                void Tube(Vector3 pos,float width,float height,Material mat)
                {
                    var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    var col = tube.GetComponent<Collider>(); col.enabled = false; Destroy(col);
                    tube.transform.SetParent(root,false);
                    tube.transform.localPosition = pos;
                    tube.transform.localScale = new Vector3(width,height*.5f,width);
                    tube.GetComponent<Renderer>().sharedMaterial = mat;
                    FacilityFixtures.Fit(tube,"Charge");
                }
                Tube(Vector3.zero,.12f,.58f,redPaper);
                for(int j=0;j<6;j++)
                    Tube(Quaternion.Euler(0,60*j,0)*Vector3.forward*.116f,.117f,.56f,redPaper);
                foreach(float h in new[]{-.15f,.15f}) Tube(Vector3.up*h,.36f,.061f,strap);
                Tube(Vector3.up*.36f,.024f,.16f,strap);
            }
            flare = new GameObject("BlastFlash").AddComponent<Light>();
            flare.transform.SetParent(transform,false);
            flare.range = 12; flare.intensity = 0;
            flare.renderMode = LightRenderMode.ForcePixel;
            dust = Plume("Smoke",1.85f,2.65f,2.2f,-.12f,new Color(.34f,.29f,.24f,.44f),new Color(.09f,.08f,.07f,.24f));
            fire = Plume("Fireball",.49f,5.1f,1.85f,-.25f,new Color(1,.96f,.65f),new Color(1,.22f,.015f,.85f));
            sparks = Plume("Embers",.72f,8,.065f,1.25f,new Color(1,1,.75f),new Color(1,.35f,.02f));
            fuse = Source("Fuse",7,.34f,false);
            boom = Source("Blast",8,1.85f,false);
            fuse.volume = .16f; boom.volume = .41f;
            fuse.minDistance = boom.minDistance = 3;
            fuse.spatialBlend = boom.spatialBlend = .8f;
        }

        private void UpdateAmbush(bool chasing)
        {
            if (!chasing)
            {
                if (bundles != null && (armed || nextTrap > 0 || bundles[0].gameObject.activeSelf))
                {
                    foreach(var b in bundles) b.gameObject.SetActive(false);
                    foreach(var wall in tiles) foreach(var tile in wall) tile.gameObject.SetActive(true);
                    flare.intensity = recoil = 0;
                    fuse.Stop(); boom.Stop(); fire.Clear(); dust.Clear(); sparks.Clear();
                }
                nextTrap = 0; armed = false;
                return;
            }
            if (bundles == null) PrepareBlasts();
            if (!armed && nextTrap == 0 && !bundles[0].gameObject.activeSelf)
                foreach(var b in bundles) b.gameObject.SetActive(true);
            float elapsed = Time.time - trapStart - .31f;
            if (!armed)
            {
                if (nextTrap > 0)
                {
                    flare.intensity = 14 * Mathf.Exp(-elapsed*16);
                    recoil = .092f * Mathf.Exp(-elapsed*8);
                }
                if (nextTrap >= traps.Length) return;
                var p = campaign.LocalPlayer.transform.position;
                var delta = traps[nextTrap] - p;
                if ((nextTrap == 0 && p.z > 28) || (nextTrap == 1 && p.x < -14) || (nextTrap == 2 && p.x < -36)) { bundles[nextTrap++].gameObject.SetActive(false); trapStart = Time.time-3; return; }
                if (delta.z*delta.z + delta.x*delta.x > 21.16f) return;
                trapStart = Time.time; armed = true;
                flare.transform.position = fuse.transform.position = traps[nextTrap]+Vector3.up*.44f;
                flare.color = new Color(1,.19f,.025f);
                fuse.Play();
            }
            float t = Time.time - trapStart;
            flare.intensity = 1.5f + Mathf.Sin(t*77);
            sparks.transform.position = flare.transform.position;
            if (t < .31f) { sparks.Emit(1); return; }
            BreakFace(nextTrap);
            Vector3 point = traps[nextTrap]+inward[nextTrap]*.26f;
            bundles[nextTrap++].gameObject.SetActive(false);
            armed = false;
            flare.transform.position = boom.transform.position = point;
            flare.color = new Color(1,.61f,.26f); flare.intensity = 14;
            recoil = .092f;
            dust.transform.position = fire.transform.position = sparks.transform.position = point;
            dust.Emit(24); fire.Emit(43); sparks.Emit(87);
            boom.Play();
        }

        private Transform doll;
        private AudioSource call, thud;
        private readonly AudioClip[] lines = new AudioClip[3];
        private bool crossed, dropped;
        private float fall;
        private int line;
        private double nextCall;

        private void PrepareScare()
        {
            call = new GameObject("Hunter voice").AddComponent<AudioSource>();
            call.transform.SetParent(transform,false);
            call.spatialBlend=.55f;
            call.minDistance=5;
            call.maxDistance=32;
            call.volume=.85f;
            for(int i=0;i<lines.Length;i++) lines[i]=Resources.Load<AudioClip>("Foundry/Call"+i);
            thud=Source("Porcelain knock",5,.55f,false);
            thud.pitch=1.6f;
            thud.volume=.8f;
            doll=new GameObject("Discarded doll").transform;
            doll.SetParent(transform,false);
            doll.gameObject.SetActive(false);
            void Part(string label,Vector3 p,Vector3 scale,Material mat,float roll=0)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                obj.GetComponent<Collider>().enabled=false;
                obj.name=label;
                obj.transform.SetParent(doll,false);
                obj.transform.localPosition=p;
                obj.transform.localScale=scale;
                obj.transform.localRotation=Quaternion.Euler(0,0,roll);
                obj.GetComponent<Renderer>().sharedMaterial=mat;
                FacilityFixtures.Fit(obj,label);
            }
            Part("Smock",Vector3.zero,new Vector3(.38f,.5f,.3f),redPaper);
            Part("Porcelain",new Vector3(0,.38f,0),Vector3.one*.48f,plaster);
            Part("Hair",new Vector3(0,.48f,-.04f),new Vector3(.51f,.37f,.47f),strap);
            for(int s=-1;s<=1;s+=2)
            {
                Part("Bun",new Vector3(s*.24f,.53f,0),Vector3.one*.19f,strap);
                Part("Button",new Vector3(s*.09f,.38f,.22f),Vector3.one*.093f,strap);
                Part("Glint",new Vector3(s*.09f,.39f,.264f),Vector3.one*.022f,redPaper);
                Part("Arm",new Vector3(s*.25f,.02f,0),new Vector3(.11f,.39f,.12f),plaster,s*32);
                Part("Leg",new Vector3(s*.11f,-.32f,0),new Vector3(.14f,.32f,.14f),plaster,s*13);
                Part("Shoe",new Vector3(s*.14f,-.46f,.03f),new Vector3(.16f,.14f,.21f),strap);
                Part("Smile",new Vector3(s*.04f,.287f,.219f),new Vector3(.1f,.018f,.023f),strap,s*18);
            }
        }

        private void UpdateScare(bool chase,Vector3 p,float distance)
        {
            if(!chase)
            {
                crossed=dropped=false;
                doll.gameObject.SetActive(false);
                line=0;
                nextCall=MultiEscapeCampaignRules.PursuitHeadStart;
                if(call.isPlaying) call.Stop();
                return;
            }
            if(Mathf.Abs(p.z-24)<.85f && Mathf.Abs(p.x+16)<.6f) crossed=true;
            if(crossed && p.x>-13.1f) crossed=false;
            if(crossed && !dropped && p.x<=-24.9f && Mathf.Abs(p.z-24)<1.55f)
            {
                dropped=true;
                fall=0;
                doll.gameObject.SetActive(true);
                call.Stop();
                nextCall=campaign.State.chaseElapsed+4;
                thud.pitch=1.6f; thud.Play();
            }
            if(doll.gameObject.activeSelf)
            {
                float last=fall;
                fall+=Time.unscaledDeltaTime;
                if(last<.5f && fall>=.5f) { thud.pitch=.72f; thud.Play(); }
                float bounce=Mathf.Max(0,fall-.5f);
                float y=Mathf.Max(.54f,3.24f-10.8f*fall*fall)+.19f*Mathf.Abs(Mathf.Sin(16*bounce))*Mathf.Exp(-6*bounce);
                float tip=Mathf.SmoothStep(0,1,bounce*3);
                doll.SetPositionAndRotation(new Vector3(-26.45f,y-.27f*tip,24),
                    Quaternion.Euler(-85*tip,90,18*Mathf.Cos(fall*10)));
                if(fall>3) doll.gameObject.SetActive(false);
            }
            call.transform.position=campaign.killer.position+Vector3.up*1.5f;
            if(distance<22 && campaign.State.chaseElapsed>=nextCall && !call.isPlaying)
            {
                call.clip=lines[line];
                call.Play();
                line=(line+1)%lines.Length;
                nextCall=campaign.State.chaseElapsed+13;
            }
        }

        private void LateUpdate()
        {
            if (breath == null) return;
            var state = campaign.State;
            bool search = state.chapter == EscapeChapter.Search;
            bool chase = state.chapter == EscapeChapter.Chase;
            if (!chase || state.shutterAt < 0) shutterHit = false;
            else if (!shutterHit && state.chaseElapsed - state.shutterAt >= .58)
            { shutterHit = true; shutterSlam.Play(); }
            UpdateAmbush(chase);
            float tension = search ? Mathf.Clamp01((60 - (float)campaign.Rules.Remaining) / 20) : 0;
            bool bugs = campaign.Rules.Swarming;
            breath.volume = search && !campaign.Rules.Silent && !bugs && !state.swarmHit ? tension * .65f : 0;
            drone.volume = (search || chase) && !campaign.Rules.Silent && !bugs ? .17f : 0;
            siren.volume = chase ? .16f : 0;
            float distance = Vector3.Distance(campaign.LocalPlayer.transform.position, campaign.killer.position);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, chase ? chaseFogColor : searchFogColor, Time.unscaledDeltaTime * 1.8f);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor,
                chase ? new Color(.22f, .12f, .12f, 1f) : new Color(.29f, .34f, .38f, 1f), Time.unscaledDeltaTime * 1.4f);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor,
                chase ? new Color(.105f, .055f, .052f, 1f) : new Color(.12f, .14f, .15f, 1f), Time.unscaledDeltaTime * 1.4f);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor,
                chase ? new Color(.032f, .022f, .022f, 1f) : new Color(.045f, .04f, .035f, 1f), Time.unscaledDeltaTime * 1.4f);
            RenderSettings.ambientIntensity = Mathf.Lerp(RenderSettings.ambientIntensity, chase ? .88f : 1.05f, Time.unscaledDeltaTime * 1.4f);
            if (flashlight != null)
            {
                var eye = campaign.LocalPlayer.ViewCamera.transform;
                if (flashlight.transform.parent != eye) flashlight.transform.SetParent(eye, false);
                UpdateDownlight(eye.position);
                bool flashlightOn = campaign.LocalPlayer != campaign.playerA || state.chapter != EscapeChapter.Chair;
                flashlight.enabled = flashlightOn;
                if (flashlightOn)
                {
                    float threat = chase ? 1f - Mathf.Clamp01((distance - 3f) / 18f) : 0f;
                    float flicker = chase && threat > .12f
                        ? Mathf.Lerp(1f, .52f, threat * Mathf.Pow(Mathf.PerlinNoise(Time.unscaledTime * 19f, 4.7f), 5f))
                        : 1f;
                    flashlight.intensity = 2.8f * flicker;
                }
            }
            saw.volume = .3f * (state.chapter == EscapeChapter.SafeRoom && !state.FinalBoard && state.roomTime >= 120 ? .65f : chase ? Mathf.Lerp(.55f, .05f, Mathf.Clamp01(distance / 25)) : 0);
            saw.transform.position = campaign.killer.position + Vector3.up;
            saw.spatialBlend = state.chapter == EscapeChapter.SafeRoom ? 0 : 1; saw.minDistance = 2; saw.maxDistance = 35;
            saw.pitch = chase ? campaign.Rules.WindingUp ? 1.5f : campaign.Rules.Rushing ? 1.8f : campaign.Rules.Distracted ? .75f : 1 + Mathf.Sin(Time.unscaledTime * 2) * .08f : 1;
            lure.volume = chase && campaign.Rules.Distracted ? .65f : 0;
            if (state.activeDistraction >= 0 && state.activeDistraction < campaign.targets.Length)
                lure.transform.position = campaign.targets[state.activeDistraction].transform.position;
            int breachBeat = Mathf.CeilToInt((float)state.gateBreach);
            if (chase && breachBeat > lastBreachBeat)
            { gateImpact.transform.position = campaign.teamGate.position; gateImpact.volume = .8f; gateImpact.Play(); }
            lastBreachBeat = breachBeat;
            swarm.volume = bugs ? .7f : 0;
            if (bugs)
            {
                var camera = campaign.LocalPlayer.ViewCamera.transform;
                insects.transform.SetPositionAndRotation(camera.position + camera.forward * .8f, camera.rotation);
                if (!insects.isPlaying) insects.Play();
            }
            else if (insects.isPlaying) insects.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (state.swarmHit && !hitPlayed) { impact.volume = .7f; impact.Play(); hitPlayed = true; }
            if (state.chapter == EscapeChapter.Chair) { hitPlayed = false; footDistance = 0; }
            var position = campaign.LocalPlayer.transform.position;
            if(!doll) PrepareScare();
            UpdateScare(chase,position,distance);
            if(call.isPlaying) saw.volume*=.45f;
            float delta = Vector3.Distance(position, previousPosition);
            if ((search || chase) && !campaign.LocalPlayer.GetComponent<MultiEscapeWalk>().IsClimbing && delta < 1) footDistance += delta;
            previousPosition = position;
            // Approaching footsteps continue while the player is still during the final minute.
            bool sprint = campaign.LocalPlayer.GetComponent<MultiEscapeWalk>().Sprinting;
            bool crawl = MultiEscapeCampaign.AtVent(position);
            if (footDistance > (crawl ? .62f : sprint ? 1.24f : .88f) || search && tension > 0 && !campaign.Rules.Silent && !bugs &&
                Mathf.Repeat(Time.unscaledTime, Mathf.Lerp(1.1f, .4f, tension)) < Time.unscaledDeltaTime)
            {
                stepIndex++;
                footsteps.volume = .3f * (crawl ? .19f : sprint ? .48f : .34f);
                footsteps.pitch = (sprint ? 1.06f : .96f) + .046f*Mathf.Sin(stepIndex*2.4f);
                footsteps.panStereo = stepIndex%2==0 ? -.09f : .09f;
                footsteps.Play(); footDistance = 0;
            }
            for (int i = 0; i < 2; i++)
            {
                var player = i == 0 ? campaign.playerA : campaign.playerB;
                float chaseTension = chase ? 1f - Mathf.Clamp01((distance - 3f) / 18f) : 0f;
                float trauma = bugs ? .055f : search && state.swarmHit && state.elapsed < 140
                    ? .1f * (float)(140 - state.elapsed) : chaseTension * .016f;
                if (player == campaign.LocalPlayer) {
                    trauma += recoil;
                    if(chase && shutterHit) trauma += .17f*Mathf.Exp(-9f*(float)(state.chaseElapsed-state.shutterAt-.58));
                }
                player.ViewCamera.transform.localPosition = cameraRest[i] - Vector3.up * (1.25f * MultiEscapeCampaign.Prone(player.transform.position)) + new Vector3(
                    Mathf.Sin(Time.unscaledTime * 47) * trauma, Mathf.Cos(Time.unscaledTime * 39) * trauma, 0);
                var walk=player.GetComponent<MultiEscapeWalk>();
                if(walk.OnRope) walk.FrameClimb(player.ViewCamera);
            }
        }
        private void OnDestroy()
        {
            if (blastSprite) Destroy(blastSprite);
            if (plaster) Destroy(plaster);
            if (redPaper) Destroy(redPaper);
            if (strap) Destroy(strap);
            if (puff) Destroy(puff);
            foreach (var clip in clips) if (clip != null) Destroy(clip);
            if (insectMaterial != null) Destroy(insectMaterial);
            if (insectTexture != null) Destroy(insectTexture);
        }
    }
}

