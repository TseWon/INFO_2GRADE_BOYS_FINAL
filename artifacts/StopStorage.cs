using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;
public static class StopStorage{public static string Main(){EditorApplication.isPaused=false;UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=null;EditorApplication.isPlaying=false;return "done";}}
