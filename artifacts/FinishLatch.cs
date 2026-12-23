using UnityEngine;using UnityEditor;public class FinishLatch{public static string Main(){if(Application.isPlaying)return "busy"; if(!System.IO.File.ReadAllText("artifacts/LatchLog.txt").Contains("end "))EditorApplication.UnlockReloadAssemblies();AssetDatabase.Refresh();return "refreshed";}}

