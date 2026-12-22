using UnityEngine;
using UnityEditor;
using HollowCreek;
public static class CheckLab {
 public static string Main() { EditorApplication.isPaused=false;UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=null;EditorApplication.isPlaying=false;return "done"; }
}
