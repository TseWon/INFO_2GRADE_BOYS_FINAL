using System.Linq;
using HollowCreek;
using UnityEngine;

public static class PlaymodeAnimationAudit
{
    public static string Run()
    {
        var soldiers = Object.FindObjectsByType<SoldierAnimationDriver>(FindObjectsInactive.Include)
            .Select(driver =>
            {
                var animator = driver.GetComponent<Animator>();
                var state = animator.GetCurrentAnimatorStateInfo(0);
                var clipboard = driver.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(item => item.name == "Research Clipboard (Held)");
                var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                float handDistance = leftHand != null && rightHand != null
                    ? Vector3.Distance(leftHand.position, rightHand.position)
                    : -1f;
                return $"SOLDIER {driver.transform.parent?.name}/{driver.name} active={driver.gameObject.activeInHierarchy} " +
                       $"avatarValid={animator.avatar != null && animator.avatar.isValid} stateHash={state.shortNameHash} " +
                       $"normalized={state.normalizedTime:F2} clipboard={clipboard != null && clipboard.gameObject.activeInHierarchy} " +
                       $"handDistance={handDistance:F2}";
            });

        var monsters = Object.FindObjectsByType<ProjectNullAnimationDriver>(FindObjectsInactive.Include)
            .Select(driver =>
            {
                var animator = driver.GetComponentInChildren<Animator>(true);
                if (animator == null)
                    return $"MONSTER {driver.name} active={driver.gameObject.activeInHierarchy} animator=MISSING";
                var state = animator.GetCurrentAnimatorStateInfo(0);
                return $"MONSTER {driver.name} active={driver.gameObject.activeInHierarchy} " +
                       $"controller={animator.runtimeAnimatorController?.name ?? "none"} stateHash={state.shortNameHash} " +
                       $"normalized={state.normalizedTime:F2} speed={animator.GetFloat("Speed"):F2} " +
                       $"vent={animator.GetBool("IsVent")}";
            });

        return $"playMode={Application.isPlaying}\n" + string.Join("\n", soldiers.Concat(monsters));
    }
}
