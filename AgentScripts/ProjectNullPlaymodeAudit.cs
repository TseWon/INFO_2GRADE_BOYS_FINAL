using System.Collections.Generic;
using System.Linq;
using HollowCreek;
using UnityEngine;

public static class ProjectNullPlaymodeAudit
{
    static readonly string[] States = { "Idle", "Walk", "Run", "Attack", "VentCrawl", "Roar", "Stagger" };

    public static string Run()
    {
        var animator = Prepare();
        var results = new List<string>();
        foreach (string stateName in States)
        {
            animator.speed = 1f;
            animator.Play(stateName, 0, 0f);
            animator.Update(0.18f);
            var state = animator.GetCurrentAnimatorStateInfo(0);
            var clips = animator.GetCurrentAnimatorClipInfo(0).Select(info => info.clip.name).ToArray();
            results.Add($"{stateName}:active={state.IsName(stateName)} clips=[{string.Join(",", clips)}] normalized={state.normalizedTime:F2}");
        }
        animator.Play("Idle", 0, 0f);
        animator.Update(0f);
        animator.speed = 1f;
        return string.Join("\n", results);
    }

    public static string PoseAttack() => Pose("Attack", 0.42f);
    public static string PoseVentCrawl() => Pose("VentCrawl", 0.34f);
    public static string PoseRun() => Pose("Run", 0.28f);

    public static string ComparePoses()
    {
        var animator = Prepare();
        var bones = animator.GetComponentsInChildren<Transform>(true).Where(item => item != animator.transform).ToArray();
        Vector3[] basePositions = null;
        Quaternion[] baseRotations = null;
        var results = new List<string>();
        foreach (string stateName in States)
        {
            animator.speed = 1f;
            animator.Play(stateName, 0, 0.42f);
            animator.Update(1f / 60f);
            var positions = bones.Select(item => item.localPosition).ToArray();
            var rotations = bones.Select(item => item.localRotation).ToArray();
            if (basePositions == null)
            {
                basePositions = positions;
                baseRotations = rotations;
                results.Add($"{stateName}:baseline");
                continue;
            }
            float positionDelta = 0f;
            float rotationDelta = 0f;
            for (int i = 0; i < bones.Length; i++)
            {
                positionDelta += Vector3.Distance(basePositions[i], positions[i]);
                rotationDelta += Quaternion.Angle(baseRotations[i], rotations[i]);
            }
            results.Add($"{stateName}:positionDelta={positionDelta:F3} rotationDelta={rotationDelta:F1}");
        }
        return string.Join("\n", results);
    }

    static string Pose(string stateName, float normalizedTime)
    {
        var animator = Prepare();
        animator.speed = 1f;
        animator.Play(stateName, 0, normalizedTime);
        animator.Update(1f / 60f);
        animator.speed = 0f;
        FrameInCamera(animator.GetComponentInParent<ProjectNullAnimationDriver>().transform);
        return $"POSE {stateName} active={animator.GetCurrentAnimatorStateInfo(0).IsName(stateName)}";
    }

    static Animator Prepare()
    {
        var driver = Object.FindObjectsByType<ProjectNullAnimationDriver>(FindObjectsInactive.Include).FirstOrDefault();
        if (driver == null) throw new System.InvalidOperationException("PROJECT NULL driver not found");
        for (Transform current = driver.transform; current != null; current = current.parent)
            current.gameObject.SetActive(true);
        var animator = driver.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.runtimeAnimatorController == null)
            throw new System.InvalidOperationException("PROJECT NULL Animator/controller missing");
        animator.gameObject.SetActive(true);
        animator.enabled = true;
        animator.Rebind();
        animator.Update(0f);
        return animator;
    }

    static void FrameInCamera(Transform monsterRoot)
    {
        var camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (camera == null) return;
        var campaign = Object.FindAnyObjectByType<HollowCreekCampaign>();
        if (campaign != null) campaign.enabled = false;
        var renderers = monsterRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        var monsterRenderers = new HashSet<Renderer>(renderers);
        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            renderer.enabled = monsterRenderers.Contains(renderer);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float halfHeight = Mathf.Max(bounds.extents.y, bounds.extents.x / Mathf.Max(camera.aspect, 0.1f));
        float distance = halfHeight / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.35f;
        Vector3 viewDirection = monsterRoot.forward.sqrMagnitude > 0.01f ? -monsterRoot.forward : Vector3.back;
        camera.transform.position = bounds.center + viewDirection * Mathf.Max(distance, 2f);
        camera.transform.rotation = Quaternion.LookRotation(bounds.center - camera.transform.position, Vector3.up);
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 2000f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.03f, 0.035f);
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.22f);
        RenderSettings.ambientIntensity = 1f;
        foreach (var oldLight in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)
                     .Where(item => item.name.StartsWith("PROJECT NULL Verification")))
            Object.DestroyImmediate(oldLight.gameObject);

        var lightObject = new GameObject("PROJECT NULL Verification Light");
        lightObject.transform.SetParent(camera.transform, false);
        lightObject.transform.localPosition = new Vector3(1.5f, 2.2f, 0.8f);
        lightObject.transform.localRotation = Quaternion.Euler(25f, 190f, 0f);
        var key = lightObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.8f;
        key.color = new Color(0.78f, 0.86f, 1f);

        var fillObject = new GameObject("PROJECT NULL Verification Fill");
        fillObject.transform.position = bounds.center + viewDirection * Mathf.Max(distance * 0.55f, 1f) + Vector3.up * bounds.extents.y * 0.35f;
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = Mathf.Max(bounds.size.magnitude * 2f, 8f);
        fill.intensity = 1.35f;
        fill.color = new Color(1f, 0.62f, 0.5f);
    }
}
