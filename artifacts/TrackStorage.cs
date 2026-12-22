using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;
public static class TrackStorage{public static string Main(){EditorApplication.isPaused=false;return Application.isPlaying+" "+Time.time+" "+EditorUtility.scriptCompilationFailed+" "+File.Exists("artifacts/store-build.txt");}}
