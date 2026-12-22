using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using FacilityEscape;using UnityEngine.UIElements;
public static class BoothProbe {
 public static string Main() { EditorApplication.isPlaying=false;UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=null;return "done"; }
}
