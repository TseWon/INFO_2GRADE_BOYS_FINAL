using UnityEngine;

namespace HollowCreek
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class SoldierAnimationDriver : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] GameObject clipboardPrefab;
        [SerializeField] float speedDamping = 9f;

        HollowCreekCampaign campaign;
        SoldierLocomotion proceduralLocomotion;
        Transform clipboard;
        Transform leftGrip;
        Transform rightGrip;
        Vector3 lastPosition;
        float speed;
        bool hasSample;
        bool holdingDocument;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int IsRunning = Animator.StringToHash("IsRunning");
        static readonly int IsHoldingDocument = Animator.StringToHash("IsHoldingDocument");
        static readonly int IsInspecting = Animator.StringToHash("IsInspecting");
        static readonly int IsLookingAround = Animator.StringToHash("IsLookingAround");

        public void Configure(GameObject documentPrefab)
        {
            clipboardPrefab = documentPrefab;
        }

        void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            campaign = GetComponentInParent<HollowCreekCampaign>();
            proceduralLocomotion = GetComponentInParent<SoldierLocomotion>();
            if (proceduralLocomotion != null) proceduralLocomotion.enabled = false;
            lastPosition = transform.position;
            hasSample = true;
            BuildClipboard();
        }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float targetSpeed = hasSample ? Vector3.Distance(transform.position, lastPosition) / dt : 0f;
            lastPosition = transform.position;
            hasSample = true;
            speed = Mathf.Lerp(speed, targetSpeed, 1f - Mathf.Exp(-speedDamping * dt));

            holdingDocument = ShouldHoldDocument();
            float cycle = Mathf.Repeat(Time.time + Mathf.Abs(transform.name.GetHashCode() % 17), 10f);
            bool inspecting = holdingDocument && cycle > 3.4f && cycle < 6.8f;
            bool looking = !holdingDocument && speed < 0.08f && cycle > 6.5f && cycle < 9.4f;

            animator.SetFloat(Speed, speed, 0.1f, dt);
            animator.SetBool(IsRunning, speed > 2.6f);
            animator.SetBool(IsHoldingDocument, holdingDocument);
            animator.SetBool(IsInspecting, inspecting);
            animator.SetBool(IsLookingAround, looking);

            if (clipboard != null)
            {
                clipboard.gameObject.SetActive(holdingDocument);
                if (holdingDocument) PositionClipboard(inspecting);
            }
        }

        bool ShouldHoldDocument()
        {
            if (campaign == null || campaign.sceneNumber != 1 || campaign.Rules.stage != Stage.Arrival)
                return false;
            for (Transform current = transform; current != null; current = current.parent)
                if (current.name.StartsWith("Miller", System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void BuildClipboard()
        {
            if (clipboardPrefab == null) return;
            var instance = Instantiate(clipboardPrefab, transform);
            instance.name = "Research Clipboard (Held)";
            clipboard = instance.transform;
            leftGrip = clipboard.Find("Left Grip");
            rightGrip = clipboard.Find("Right Grip");
            clipboard.gameObject.SetActive(false);
        }

        void PositionClipboard(bool inspecting)
        {
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null) return;
            Vector3 up = transform.up;
            // Miller is the only companion that holds this document and his visual forward
            // matches the Animator transform's +Z in the installed scene.
            Vector3 forward = transform.forward;
            clipboard.position = chest.position + forward * (inspecting ? 0.34f : 0.29f) - up * (inspecting ? 0.17f : 0.25f);
            clipboard.rotation = Quaternion.LookRotation(forward, up) * Quaternion.Euler(inspecting ? 55f : 64f, 0f, 0f);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (!holdingDocument || clipboard == null || leftGrip == null || rightGrip == null) return;
            SetHandIK(AvatarIKGoal.LeftHand, leftGrip, -1f);
            SetHandIK(AvatarIKGoal.RightHand, rightGrip, 1f);
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest != null)
            {
                Vector3 lookTarget = clipboard.position + transform.up * 0.04f;
                animator.SetLookAtWeight(0.8f, 0.18f, 0.78f, 0.35f, 0.55f);
                animator.SetLookAtPosition(lookTarget);
            }
        }

        void SetHandIK(AvatarIKGoal goal, Transform grip, float side)
        {
            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKRotationWeight(goal, 0.58f);
            animator.SetIKPosition(goal, grip.position);
            animator.SetIKRotation(goal, grip.rotation * Quaternion.Euler(0f, side * 12f, side * 90f));
            AvatarIKHint hint = side < 0 ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
            animator.SetIKHintPositionWeight(hint, 0.94f);
            // Keep the elbow in front of the torso and slightly out from the rib cage.
            // The previous negative-forward hint pulled both shoulders and elbows behind him.
            animator.SetIKHintPosition(hint, grip.position + transform.right * side * 0.18f + transform.forward * 0.14f - transform.up * 0.08f);
        }
    }
}
