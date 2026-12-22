using UnityEngine;using UnityEditor;using System.IO;
public static class FilmMonitor {public static string Main(){EditorApplication.isPaused=false;EditorApplication.isPlaying=false;return "stopped";}}
