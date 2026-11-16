using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FrameLaboratoryUpgrade
{
    public static string Solo2() => OpenAndFrame("Assets/Scene/SoloScene2.unity", new Vector3(0, 1.5f, -1), new Vector3(24, 135, 0), 35f);
    public static string Solo3B1() => OpenAndFrame("Assets/Scene/SoloScene3.unity", new Vector3(0, 1.2f, -23), new Vector3(26, 135, 0), 27f);
    public static string Solo3B2() => OpenAndFrame("Assets/Scene/SoloScene3.unity", new Vector3(83, 1.2f, 0), new Vector3(26, 135, 0), 30f);
    public static string Solo4B1() => OpenAndFrame("Assets/Scene/SoloScene4.unity", new Vector3(0, 1.2f, -23), new Vector3(26, 135, 0), 27f);
    public static string Solo4B2() => OpenAndFrame("Assets/Scene/SoloScene4.unity", new Vector3(83, 1.2f, 0), new Vector3(26, 135, 0), 30f);

    private static string OpenAndFrame(string path, Vector3 pivot, Vector3 euler, float size)
    {
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.pivot = pivot;
        view.rotation = Quaternion.Euler(euler);
        view.size = size;
        view.Repaint();
        return path + " framed at " + pivot;
    }
}
