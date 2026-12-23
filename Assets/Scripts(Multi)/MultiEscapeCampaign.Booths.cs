using UnityEngine;

namespace FacilityEscape
{
    public sealed partial class MultiEscapeCampaign
    {
        [System.Serializable]
        private sealed class IsolationRoom
        {
            public Transform spawn, note, cut, sparks;
            public Light alarm;

            private Vector3 noteStart, cutStart, cutSize, sparkStart;
            private Quaternion noteRotation;
            private float baseIntensity, reveal;

            public void CaptureLayout()
            {
                if (note)
                {
                    noteStart = note.localPosition;
                    noteRotation = note.localRotation;
                }
                if (cut)
                {
                    cutStart = cut.localPosition;
                    cutSize = cut.localScale;
                }
                if (sparks)
                {
                    sparkStart = sparks.localPosition;
                    filings = sparks.GetComponentsInChildren<Renderer>(true);
                    tint = new MaterialPropertyBlock();
                    glow = new GameObject("Cut glow").AddComponent<Light>();
                    glow.transform.SetParent(sparks, false);
                    glow.transform.localPosition = Vector3.back * .14f;
                    glow.color = new Color(1, .38f, .07f);
                    glow.range = 1.35f;
                }
                if (alarm) baseIntensity = alarm.intensity;
            }

            public void Enter(MultiEscapePlayer player)
            {
                reveal = 0;
                player.GetComponent<MultiEscapeWalk>().Warp(spawn.position);
                player.FaceBooth(spawn.rotation);
            }

            public void Animate(bool opened, float progress)
            {
                if (note)
                {
                    note.gameObject.SetActive(opened);
                    reveal = Mathf.MoveTowards(reveal, opened ? 1 : 0, Time.unscaledDeltaTime * 1.6f);
                    float t = Mathf.SmoothStep(0, 1, reveal);
                    note.localPosition = noteStart + new Vector3(0, .46f, -.21f) * t;
                    note.localRotation = Quaternion.AngleAxis(-65 * t, Vector3.right) * noteRotation;
                }
                bool cutting = progress > 0;
                if (alarm) alarm.intensity = cutting ? 2.2f + 1.5f * Mathf.Sin(Time.unscaledTime * 9) : baseIntensity;
                float depth = cutSize.y * progress;
                if (cut)
                {
                    cut.gameObject.SetActive(cutting);
                    cut.localScale = new Vector3(cutSize.x, depth, cutSize.z);
                    cut.localPosition = cutStart + Vector3.down * (.5f * depth);
                }
                if (!sparks) return;
                sparks.gameObject.SetActive(cutting);
                if (!cutting) return;
                sparks.localPosition = sparkStart + Vector3.down * depth;
                // Staggered groups of hot filings. Use the room clock so both peers see the same bursts.
                float clock = progress * 60f;
                for (int j = 0; j < filings.Length; j++)
                {
                    var r = filings[j];
                    float cycle = clock * 2.1f - (j % 4) * .25f - .065f * Noise(j);
                    float seed = j * 37 + Mathf.Floor(cycle) * 127;
                    float age = Mathf.Repeat(cycle, 1) / 2.1f;
                    float life = .16f + .29f * Noise(seed + 3);
                    Vector3 v = new Vector3((Noise(seed + 1) - .5f) * 4.3f,
                        Noise(seed + 2) * 3.6f - 1.15f, -.5f - Noise(seed + 4) * 2.2f);
                    Vector3 p = v * age + Vector3.down * (5.6f * age * age);
                    r.enabled = cycle >= 0 && age < life && sparks.position.y + p.y > .04f;
                    if (!r.enabled) continue;
                    float heat = 1 - age / life;
                    v.y -= 11.2f * age;
                    var tr = r.transform;
                    tr.localPosition = p;
                    tr.localRotation = Quaternion.FromToRotation(Vector3.up, v);
                    float width = .003f + .008f * heat;
                    tr.localScale = new Vector3(width, (.014f + .025f * v.magnitude) * heat, width);
                    Color c = new Color(5f * heat, 2.6f * heat * heat, .72f * heat * heat * heat);
                    tint.SetColor("_Color", c);
                    tint.SetColor("_EmissionColor", c);
                    r.SetPropertyBlock(tint);
                }
                glow.intensity = 1.3f + 2.5f * Mathf.PerlinNoise(clock * 28, .3f);
            }

            private static float Noise(float seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.545f, 1);
            private Renderer[] filings;
            private MaterialPropertyBlock tint;
            private Light glow;
        }
        [Header("Isolation · 04")]
        [SerializeField] private Transform booths;
        [SerializeField] private IsolationRoom boothA = new IsolationRoom();
        [SerializeField] private IsolationRoom boothB = new IsolationRoom();
        private bool inBooth, folded;

        private void InitializeBooths()
        {
            if (!booths || !boothA.spawn || !boothB.spawn)
            {
                Debug.LogError("격리실 루트와 A/B Player Spawn 연결을 확인하세요.", this);
                return;
            }
            boothA.CaptureLayout();
            boothB.CaptureLayout();
            booths.gameObject.SetActive(false);
        }

        private void TickBooths()
        {
            if (State.chapter != EscapeChapter.SafeRoom || !booths || !boothA.spawn || !boothB.spawn) return;
            if (!inBooth)
            {
                booths.gameObject.SetActive(true);
                inBooth = true;
                folded = false;
                boothA.Enter(playerA);
                boothB.Enter(playerB);
            }
            float progress = State.FinalBoard ? 0 : Mathf.Clamp01(((float)State.roomTime - 120) / 60);
            boothA.Animate((State.openedCases & 1) != 0, progress);
            boothB.Animate((State.openedCases & 2) != 0, progress);
        }
    }
}
