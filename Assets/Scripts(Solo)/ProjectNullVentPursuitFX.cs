using UnityEngine;

namespace HollowCreek
{
    [DisallowMultipleComponent]
    public sealed class ProjectNullVentPursuitFX : MonoBehaviour
    {
        [SerializeField] Color warningColor = new(0.48f, 0.025f, 0.015f, 1f);
        [SerializeField] float maximumAudibleDistance = 13f;

        HollowCreekCampaign campaign;
        AudioSource breathSource;
        AudioSource impactSource;
        Light warningLight;
        ParticleSystem debris;
        AudioClip scrapeClip;
        float nextScrape;
        float baseLightIntensity;

        void Awake()
        {
            campaign = GetComponentInParent<HollowCreekCampaign>();
            BuildAudio();
            BuildLight();
            BuildDebris();
        }

        void OnEnable()
        {
            nextScrape = Time.time + 0.8f;
        }

        void Update()
        {
            bool active = campaign != null && campaign.Rules.stage == Stage.Vent;
            float distance = campaign != null ? campaign.PursuerDistance : maximumAudibleDistance;
            float proximity = active ? 1f - Mathf.Clamp01(distance / maximumAudibleDistance) : 0f;

            breathSource.volume = 0.08f + proximity * 0.34f;
            breathSource.pitch = 0.82f + proximity * 0.16f;
            if (active && !breathSource.isPlaying) breathSource.Play();
            if (!active && breathSource.isPlaying) breathSource.Stop();

            warningLight.enabled = active;
            if (active)
            {
                float pulse = 0.72f + Mathf.PerlinNoise(Time.time * 9.4f, 0.37f) * 0.55f;
                warningLight.intensity = baseLightIntensity * pulse * (0.45f + proximity * 0.8f);
                if (Time.time >= nextScrape)
                {
                    impactSource.pitch = Random.Range(0.84f, 1.08f);
                    impactSource.volume = 0.2f + proximity * 0.48f;
                    if(campaign.sceneNumber!=4 && scrapeClip)impactSource.PlayOneShot(scrapeClip);
                    debris.Emit(Mathf.RoundToInt(3 + proximity * 5));
                    nextScrape = Time.time + Random.Range(1.35f, 2.45f);
                }
            }
        }

        void BuildAudio()
        {
            breathSource = gameObject.AddComponent<AudioSource>();
            breathSource.playOnAwake = false;
            breathSource.loop = true;
            breathSource.spatialBlend = 1f;
            breathSource.minDistance = 1.2f;
            breathSource.maxDistance = maximumAudibleDistance;
            breathSource.rolloffMode = AudioRolloffMode.Logarithmic;
            breathSource.clip = CreateBreathClip();

            impactSource = gameObject.AddComponent<AudioSource>();
            impactSource.playOnAwake = false;
            impactSource.spatialBlend = 1f;
            impactSource.minDistance = 1f;
            impactSource.maxDistance = maximumAudibleDistance + 4f;
            impactSource.rolloffMode = AudioRolloffMode.Logarithmic;
            scrapeClip = CreateScrapeClip();
        }

        void BuildLight()
        {
            var lightObject = new GameObject("Vent Threat Light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.25f, -0.3f);
            warningLight = lightObject.AddComponent<Light>();
            warningLight.type = LightType.Point;
            warningLight.color = warningColor;
            warningLight.range = 5.5f;
            warningLight.shadows = LightShadows.Soft;
            warningLight.shadowStrength = 0.45f;
            warningLight.intensity = baseLightIntensity = 1.45f * FestivalView.Lighting(gameObject.scene);
            warningLight.enabled = false;
        }

        void BuildDebris()
        {
            debris = gameObject.AddComponent<ParticleSystem>();
            var main = debris.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.045f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.52f, 0.32f, 0.2f, 0.75f), new Color(0.18f, 0.12f, 0.08f, 0.35f));
            main.gravityModifier = 0.32f;
            main.maxParticles = 48;
            var emission = debris.emission;
            emission.enabled = false;
            var shape = debris.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.8f, 0.25f, 0.8f);
            var size = debris.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = debris.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null) renderer.material = new Material(shader) { name = "Runtime Vent Debris" };
        }

        static AudioClip CreateBreathClip()
        {
            const int rate = 22050;
            const float length = 4f;
            int count = Mathf.RoundToInt(rate * length);
            var data = new float[count];
            float brown = 0f;
            var random = new System.Random(3217);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.022f, -1f, 1f);
                float swell = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.PI), 2.2f);
                float throat = Mathf.Sin(2f * Mathf.PI * 54f * t) * 0.055f;
                data[i] = (brown * 0.12f + throat) * (0.25f + swell * 0.75f);
            }
            ApplyEdgeFade(data, rate, 0.02f);
            var clip = AudioClip.Create("Project Null Vent Breathing", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateScrapeClip()
        {
            const int rate = 22050;
            const float length = 0.72f;
            int count = Mathf.RoundToInt(rate * length);
            var data = new float[count];
            var random = new System.Random(9221);
            float filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                filtered = Mathf.Lerp(filtered, noise, 0.24f);
                float ring = Mathf.Sin(2f * Mathf.PI * (310f - t * 140f) * t) * Mathf.Exp(-t * 5.4f);
                float envelope = Mathf.Sin(Mathf.Clamp01(t / length) * Mathf.PI);
                data[i] = (filtered * 0.24f + ring * 0.34f) * envelope;
            }
            ApplyEdgeFade(data, rate, 0.008f);
            var clip = AudioClip.Create("Project Null Vent Scrape", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void ApplyEdgeFade(float[] data, int sampleRate, float seconds)
        {
            int fade = Mathf.Min(data.Length / 2, Mathf.RoundToInt(sampleRate * seconds));
            for (int i = 0; i < fade; i++)
            {
                float gain = i / (float)Mathf.Max(1, fade - 1);
                data[i] *= gain;
                data[data.Length - 1 - i] *= gain;
            }
        }
    }
}
