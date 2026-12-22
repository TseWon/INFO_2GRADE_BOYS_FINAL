using UnityEngine;

namespace FacilityEscape
{
    /// <summary>기존 씬의 구속장치, 기호 다이얼, 하트 및 텍스트를 게임 상태에 연결합니다.</summary>
    public sealed class MultiEscapeView : MonoBehaviour
    {
        [SerializeField] private MultiEscapeGame game;
        [SerializeField] private GameObject[] wristRestraints = new GameObject[0];
        [SerializeField] private GameObject[] remainingRestraints = new GameObject[0];
        [SerializeField] private GameObject symbolPanel;
        [SerializeField] private GameObject panelLockedIndicator;
        [SerializeField] private GameObject successPanel;
        [SerializeField] private GameObject failurePanel;
        [SerializeField] private GameObject[] playerAHearts = new GameObject[3];
        [SerializeField] private GameObject[] playerBHearts = new GameObject[3];
        [SerializeField] private Transform[] dialVisuals = new Transform[3];
        [SerializeField] private Vector3 dialRotationAxis = Vector3.forward;
        [Tooltip("월드 공간 TextMesh. UI 패키지 없이 동작합니다.")]
        [SerializeField] private TextMesh timerText;
        [SerializeField] private TextMesh statusText;
        [SerializeField] private TextMesh[] dialTexts = new TextMesh[3];
        private Quaternion[] initialDialRotations;

        private readonly Transform[] buttons = new Transform[5];
        private readonly Transform[] numbers = new Transform[5];
        private readonly Transform[] roots = new Transform[5];
        private int shownColors, shownDials;

        private void PreparePanel()
        {
            var panel = GameObject.Find("ColorButtons_KeepLogicRoots").transform;
            for (int i = 0; i < 4; i++)
            {
                buttons[i] = panel.GetChild(i * 2);
                numbers[i] = panel.GetChild(i * 2 + 1);
            }
            buttons[4] = Instantiate(buttons[0], panel, false);
            buttons[4].name = "Button_5_White";
            buttons[4].GetComponent<MultiEscapeInteractable>().SetColor(LockColor.White);
            var cap = buttons[4].GetComponentInChildren<MeshRenderer>(true);
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_Color", Color.white);
            tint.SetColor("_EmissionColor", Color.white * .52f);
            cap.SetPropertyBlock(tint, cap.sharedMaterials.Length - 1);
            numbers[4] = Instantiate(numbers[0], panel, false);

            System.Array.Resize(ref dialVisuals, 5);
            System.Array.Resize(ref dialTexts, 5);
            for (int i = 0; i < 3; i++) roots[i] = dialVisuals[i].parent;
            for (int i = 3; i < 5; i++)
            {
                var root = Instantiate(roots[0], roots[0].parent, false);
                roots[i] = root;
                root.name = "Dial_" + i;
                dialVisuals[i] = root.Find("Rotor_Visual_ReplaceMesh");
                dialTexts[i] = root.Find("SelectedSymbol").GetComponent<TextMesh>();
                root.Find("DialNumber").GetComponent<TextMesh>().text = "D" + (i + 1);
                foreach (var key in root.GetComponentsInChildren<MultiEscapeInteractable>(true))
                    key.SetDial(i);
            }
        }

        private void LayoutPanel(int colors, int dials)
        {
            if (shownColors == colors && shownDials == dials) return;
            shownColors = colors;
            shownDials = dials;
            int slot = 0;
            for (int i = 0; i < 5; i++)
            {
                // Blue, yellow, red, green, white. The shortest row omits yellow.
                bool visible = (i != 1 || colors >= 4) && (i != 4 || colors == 5);
                buttons[i].gameObject.SetActive(visible);
                numbers[i].gameObject.SetActive(visible);
                if (visible)
                {
                    float x = -1.45f + (slot - (colors - 1) * .5f) * (colors == 5 ? .39f : .48f);
                    buttons[i].localPosition = new Vector3(x, 1.46f, .08f);
                    buttons[i].localScale = Vector3.one * (colors == 5 ? .81f : 1f);
                    numbers[i].localPosition = new Vector3(x, 1.267f, -.015f);
                    numbers[i].GetComponent<TextMesh>().text = (++slot).ToString();
                }

                roots[i].gameObject.SetActive(i < dials);
                if (i >= dials) continue;
                // The scene stores each rotor offset in its children. Scale around its own pivot.
                float scale = 3f / dials;
                float center = -1.57f + (i - (dials - 1) * .5f) * .58f * scale;
                roots[i].localScale = new Vector3(scale, scale, 1);
                roots[i].localPosition = new Vector3(center - dialVisuals[i].localPosition.x * scale,
                    .88f * (1 - scale), 0);
            }
        }

        private void Awake()
        {
            PreparePanel();
            initialDialRotations = new Quaternion[dialVisuals.Length];
            for (int i = 0; i < dialVisuals.Length; i++)
                initialDialRotations[i] = dialVisuals[i] != null ? dialVisuals[i].localRotation : Quaternion.identity;
        }

        private void OnEnable()
        {
            if (game != null) game.StateChanged += Refresh;
            Refresh();
        }

        private void Start() => Refresh();
        private void OnDisable() { if (game != null) game.StateChanged -= Refresh; }

        private void Refresh()
        {
            if (game == null || game.Rules == null) return;
            var rules = game.Rules;
            LayoutPanel(rules.ColorCount, rules.DialCount);
            bool escaped = rules.Stage == EscapeStage.Escaped;
            // 시간 종료 후에도 이미 풀린 손목은 다시 잠그지 않습니다.
            bool wristReleased = rules.ColorProgress == rules.ColorCount;
            SetAll(wristRestraints, !wristReleased);
            SetAll(remainingRestraints, !escaped);
            SetActive(symbolPanel, wristReleased);
            SetActive(panelLockedIndicator, rules.Stage == EscapeStage.ColorLock && rules.ColorLockoutSeconds > 0);
            SetActive(successPanel, escaped);
            SetActive(failurePanel, rules.Stage == EscapeStage.Failed);
            SetHearts(playerAHearts, rules.HeartsA);
            SetHearts(playerBHearts, rules.HeartsB);
            if (timerText != null)
            {
                SetActive(timerText.gameObject, !escaped);
                timerText.text = Mathf.CeilToInt((float)rules.RemainingSeconds).ToString("00");
            }
            if (statusText != null) statusText.text = Status(rules);
            for (int i = 0; i < rules.DialCount; i++)
            {
                int value = (int)rules.GetDial(i);
                if (i < dialVisuals.Length && dialVisuals[i] != null)
                    dialVisuals[i].localRotation = initialDialRotations[i] * Quaternion.AngleAxis(-60 * value, dialRotationAxis);
                if (i < dialTexts.Length && dialTexts[i] != null)
                    dialTexts[i].text = MultiEscapeClueBoard.SymbolText((DialSymbol)value);
            }
        }

        private static string Status(MultiEscapeRules rules)
        {
            switch (rules.Stage)
            {
                case EscapeStage.ColorLock:
                    return rules.ColorLockoutSeconds > 0
                        ? $"LOCKED {rules.ColorLockoutSeconds:0.0}s" : $"LOCK 1: {rules.ColorProgress}/{rules.ColorCount}";
                case EscapeStage.SymbolLock: return "LOCK 2: SET DIALS / PULL LEVER";
                case EscapeStage.Escaped: return "ESCAPED";
                case EscapeStage.Failed: return "FAILED";
                default: return "READY";
            }
        }

        private static void SetHearts(GameObject[] hearts, int count)
        {
            for (int i = 0; i < hearts.Length; i++) SetActive(hearts[i], i < count);
        }
        private static void SetAll(GameObject[] objects, bool active)
        {
            foreach (var item in objects) SetActive(item, active);
        }
        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active) target.SetActive(active);
        }
    }
}
