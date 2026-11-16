using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureLaboratoryUpgrade
{
    public static string Run()
    {
        Capture("Assets/Scene/SoloScene2.unity", "Assets/Verification/LabUpgrade_Solo2_Interior.png", new Vector3(0, 1.8f, -19), new Vector3(0, 1.5f, 4));
        Capture("Assets/Scene/SoloScene3.unity", "Assets/Verification/LabUpgrade_Solo3_B1.png", new Vector3(0, 2.0f, -36), new Vector3(0, 1.5f, -17));
        Capture("Assets/Scene/SoloScene3.unity", "Assets/Verification/LabUpgrade_Solo3_B2.png", new Vector3(79, 1.8f, -4.5f), new Vector3(86, 1.35f, 2));
        Capture("Assets/Scene/SoloScene4.unity", "Assets/Verification/LabUpgrade_Solo4_B1.png", new Vector3(0, 2.0f, -36), new Vector3(0, 1.5f, -17));
        Capture("Assets/Scene/SoloScene4.unity", "Assets/Verification/LabUpgrade_Solo4_B2.png", new Vector3(79, 1.8f, -4.5f), new Vector3(86, 1.35f, 2));
        EditorSceneManager.OpenScene("Assets/Scene/SoloScene2.unity", OpenSceneMode.Single);
        AssetDatabase.Refresh();
        return "Captured 5 laboratory verification views.";
    }

    private static void Capture(string scenePath, string output, Vector3 position, Vector3 target)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var go = new GameObject("Temporary verification camera");
        var camera = go.AddComponent<Camera>();
        camera.transform.position = position;
        camera.transform.LookAt(target);
        camera.fieldOfView = 68f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 250f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.allowHDR = false;

        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(output), tex.EncodeToPNG());

        camera.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
