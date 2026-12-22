using UnityEngine;using UnityEditor;using System.IO;
public static class FilmMonitor {public static string Main(){return Application.isPlaying+" "+EditorApplication.isCompiling+" "+EditorUtility.scriptCompilationFailed+" "+Application.unityVersion;}}
