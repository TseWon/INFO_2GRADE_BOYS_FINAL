using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class CaptureSoldierAnimationAudit
{
    static readonly (string state, float time)[] Poses =
    {
        ("Idle", 0.25f),
        ("Walk", 0.25f),
        ("Run", 0.25f),
        ("DocumentIdle", 0.31f),
        ("DocumentInspect", 0.30f),
        ("LookAround", 0.64f),
    };

    public static string Run()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before running the soldier audit capture.");

        Animator animator = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(item => item.runtimeAnimatorController != null &&
                item.runtimeAnimatorController.name.IndexOf("CompanionSoldiers", StringComparison.OrdinalIgnoreCase) >= 0);
        if (animator == null)
            throw new InvalidOperationException("No Animator using CompanionSoldiers.controller was found.");

        for (Transform current = animator.transform; current != null; current = current.parent)
            current.gameObject.SetActive(true);
        animator.enabled = true;
        var driver = animator.GetComponent<MonoBehaviour>();
        foreach (var behaviour in animator.GetComponents<MonoBehaviour>())
            if (behaviour.GetType().Name == "SoldierAnimationDriver") behaviour.enabled = false;

        animator.transform.position = Vector3.zero;
        animator.transform.rotation = Quaternion.identity;
        foreach (var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.updateWhenOffscreen = true;

        Renderer[] subjectRenderers = animator.GetComponentsInChildren<Renderer>(true)
            .Where(item => item is SkinnedMeshRenderer || item is MeshRenderer).ToArray();
        if (subjectRenderers.Length == 0)
            throw new InvalidOperationException("The soldier Animator has no renderers.");
        var subjectSet = new HashSet<Renderer>(subjectRenderers);
        foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            renderer.enabled = subjectSet.Contains(renderer);

        Camera camera = BuildCamera();
        BuildLights(camera.transform);
        string output = Path.Combine(Application.dataPath, "Verification", "AnimationQualityAudit", "Current", "SoldiersUnity");
        Directory.CreateDirectory(output);
        var results = new List<string>();

        foreach (var pose in Poses)
        {
            animator.Rebind();
            animator.Update(0f);
            animator.Play(pose.state, 0, pose.time);
            animator.Update(1f / 60f);
            animator.speed = 0f;
            bool active = animator.GetCurrentAnimatorStateInfo(0).IsName(pose.state);
            Bounds bounds = CalculateBounds(subjectRenderers);
            foreach (string view in new[] { "front", "side", "rear" })
            {
                Frame(camera, animator.transform, bounds, view);
                string path = Path.Combine(output, pose.state, pose.state + "_" + view + ".png");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                Render(camera, path);
            }
            results.Add(pose.state + ": active=" + active + " bounds=" + bounds.size.ToString("F3"));
        }

        return string.Join("\n", results) + "\nOutput=" + output;
    }

    public static string CaptureMillerDocumentScene()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before capturing Miller.");
        Animator animator = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(item => item.runtimeAnimatorController != null &&
                item.runtimeAnimatorController.name.IndexOf("CompanionSoldiers", StringComparison.OrdinalIgnoreCase) >= 0 &&
                HasNamedParent(item.transform, "Miller"));
        if (animator == null) throw new InvalidOperationException("Miller's soldier Animator was not found.");
        Renderer[] renderers = animator.GetComponentsInChildren<Renderer>(true);
        var set = new HashSet<Renderer>(renderers);
        foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            renderer.enabled = set.Contains(renderer);
        Camera camera = BuildCamera();
        BuildLights(camera.transform);
        Bounds bounds = CalculateBounds(renderers.Where(item => item.gameObject.activeInHierarchy).ToArray());
        string output = Path.Combine(Application.dataPath, "Verification", "AnimationQualityAudit", "Current", "SoldiersInScene", "MillerDocument");
        Directory.CreateDirectory(output);
        foreach (string view in new[] { "front", "side", "rear" })
        {
            Frame(camera, animator.transform, bounds, view);
            Render(camera, Path.Combine(output, "MillerDocument_" + view + ".png"));
        }
        var state = animator.GetCurrentAnimatorStateInfo(0);
        Transform clipboard = animator.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(item => item.name == "Research Clipboard (Held)");
        Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.UpperChest);
        float clipboardForward = clipboard != null && chest != null
            ? Vector3.Dot(clipboard.position - chest.position, animator.transform.forward) : float.NaN;
        return "Miller captured; DocumentIdle=" + state.IsName("DocumentIdle") +
               " DocumentInspect=" + state.IsName("DocumentInspect") +
               " clipboardForward=" + clipboardForward.ToString("F3") + " Output=" + output;
    }

    static bool HasNamedParent(Transform transform, string prefix)
    {
        for (Transform current = transform; current != null; current = current.parent)
            if (current.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    static Camera BuildCamera()
    {
        var go = new GameObject("Soldier Animation Audit Camera");
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 500f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.018f, 0.022f, 0.03f, 1f);
        camera.allowHDR = true;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.27f, 0.3f, 0.36f);
        RenderSettings.ambientIntensity = 1.2f;
        return camera;
    }

    static void BuildLights(Transform camera)
    {
        var keyObject = new GameObject("Soldier Animation Audit Key");
        keyObject.transform.SetParent(camera, false);
        keyObject.transform.localRotation = Quaternion.Euler(24f, 198f, 0f);
        var key = keyObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.25f;
        key.color = new Color(1f, 0.78f, 0.62f);

        var rimObject = new GameObject("Soldier Animation Audit Rim");
        rimObject.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
        var rim = rimObject.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.intensity = 0.85f;
        rim.color = new Color(0.38f, 0.56f, 1f);
    }

    static Bounds CalculateBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static void Frame(Camera camera, Transform subject, Bounds bounds, string view)
    {
        // TacticalSoldier's authored visual forward is opposite the Animator transform's +Z.
        Vector3 direction = view == "side" ? -subject.right : view == "rear" ? -subject.forward : subject.forward;
        float halfHeight = Mathf.Max(bounds.extents.y, bounds.extents.x / 1f);
        float distance = halfHeight / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.32f;
        camera.transform.position = bounds.center + direction.normalized * Mathf.Max(distance, 2f);
        camera.transform.rotation = Quaternion.LookRotation(bounds.center - camera.transform.position, Vector3.up);
    }

    static void Render(Camera camera, string path)
    {
        var texture = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32);
        texture.antiAliasing = 4;
        var image = new Texture2D(900, 900, TextureFormat.RGBA32, false);
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = texture;
        camera.Render();
        RenderTexture.active = texture;
        image.ReadPixels(new Rect(0, 0, 900, 900), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = previous;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(texture);
    }
}
