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
        AnimatorOverrideController festivalController;

        void ApplyFestivalMotion()
        {
            var source = animator.runtimeAnimatorController;
            if (!source || source.name != "ProjectNullMonster" ||
                !gameObject.scene.path.StartsWith("Assets/Scene/SoloScene")) return;
            festivalController = new AnimatorOverrideController(source);
            foreach (var clip in source.animationClips)
            {
                if (clip.name != "Run" && clip.name != "VentCrawl" && clip.name != "Stagger") continue;
                var replacement = Resources.Load<AnimationClip>("D9/Null" + clip.name);
                if (replacement) festivalController[clip] = replacement;
            }
            animator.runtimeAnimatorController = festivalController;
            var skin = Resources.Load<Mesh>("D9/NullSkin");
            if (!skin) return;
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var original = renderer.sharedMesh;
                if (original && original.name == "output" && original.vertexCount == skin.vertexCount &&
                    original.bindposes.Length == skin.bindposes.Length)
                    renderer.sharedMesh = skin;
            }
        }

        void OnDestroy()
        {
            if (festivalController) Destroy(festivalController);
        }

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
                ApplyFestivalMotion();
                if (gameObject.scene.path.StartsWith("Assets/Scene/SoloScene"))
                    gameObject.AddComponent<MarrowVisual>().Bind();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;
            }
        }

        public void SetPursuit(HollowCreekCampaign owner) => campaign=owner;

        void OnEnable()
        {
            SoloActorReflections.RegisterCreature(this);
            lastPosition = transform.position;
            hasSample = true;
            attackArmed = true;
            if (animator != null && gameObject.scene.name!="SoloScene1") animator.SetTrigger(Roar);
        }

        void Update()
        {
            if (animator == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float rawSpeed = hasSample ? Vector3.Distance(transform.position, lastPosition) / dt : 0f;
            lastPosition = transform.position;
            hasSample = true;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, 1f - Mathf.Exp(-speedDamping * dt));

            bool vent = campaign != null && (campaign.Rules.stage == Stage.Vent || campaign.ExitStruggle);
            animator.SetFloat(Speed, smoothedSpeed, 0.08f, dt);
            animator.SetBool(IsVent, vent);

            float distance = campaign != null ? campaign.PursuerDistance : float.MaxValue;
            if (attackArmed && distance <= attackDistance && !campaign.SearchingShelf)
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

