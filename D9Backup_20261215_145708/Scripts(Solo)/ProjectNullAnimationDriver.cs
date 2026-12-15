using UnityEngine;

namespace HollowCreek
{
    [DisallowMultipleComponent]
    public sealed class ProjectNullAnimationDriver : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] float speedDamping = 8f;
        [SerializeField] float attackDistance = 1.8f;

        HollowCreekCampaign campaign;
        Vector3 lastPosition;
        float smoothedSpeed;
        bool hasSample;
        bool attackArmed = true;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int IsVent = Animator.StringToHash("IsVent");
        static readonly int Attack = Animator.StringToHash("Attack");
        static readonly int Roar = Animator.StringToHash("Roar");
        static readonly int Stagger = Animator.StringToHash("Stagger");

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            campaign = GetComponentInParent<HollowCreekCampaign>();
            lastPosition = transform.position;
            hasSample = true;
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;
            }
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            hasSample = true;
            attackArmed = true;
            if (animator != null) animator.SetTrigger(Roar);
        }

        void Update()
        {
            if (animator == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float rawSpeed = hasSample ? Vector3.Distance(transform.position, lastPosition) / dt : 0f;
            lastPosition = transform.position;
            hasSample = true;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, 1f - Mathf.Exp(-speedDamping * dt));

            bool vent = campaign != null && campaign.Rules.stage == Stage.Vent;
            animator.SetFloat(Speed, smoothedSpeed, 0.08f, dt);
            animator.SetBool(IsVent, vent);

            float distance = campaign != null ? campaign.PursuerDistance : float.MaxValue;
            if (attackArmed && distance <= attackDistance)
            {
                attackArmed = false;
                animator.SetTrigger(Attack);
            }
            else if (distance > attackDistance + 0.8f)
            {
                attackArmed = true;
            }
        }

        public void PlayRoar()
        {
            if (animator != null) animator.SetTrigger(Roar);
        }

        public void PlayStagger()
        {
            if (animator != null) animator.SetTrigger(Stagger);
        }

        public void PlayAttack()
        {
            if (animator != null) animator.SetTrigger(Attack);
        }
    }
}
