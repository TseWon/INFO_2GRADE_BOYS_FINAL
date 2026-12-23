using UnityEngine;using UnityEditor;
public class DoorState{public static string Main(){string s=Application.isPlaying+" pause="+EditorApplication.isPaused+" scale="+Time.timeScale+" frame="+Time.frameCount+" "+EditorWindow.focusedWindow;if(Application.isPlaying){EditorApplication.isPaused=false;EditorApplication.ExecuteMenuItem("Window/General/Game");}return s;}}
