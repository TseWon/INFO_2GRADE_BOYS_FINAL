using UnityEngine;
using FacilityEscape;
using System.Threading.Tasks;
public class VerifyHostCode {
 public static async Task<string> Run(){
 var s=Object.FindFirstObjectByType<MultiEscapeLanSession>();
 if(!Application.isPlaying||!s)return "no session";
 if(!s.IsBusy)s.Host();
 for(int i=0;i<100&&s.IsBusy&&!s.IsHost;i++)await Task.Delay(100);
 return "host="+s.IsHost+" digits="+s.RoomCode?.Length+" copy="+(s.RoomCode!=null&&GUIUtility.systemCopyBuffer.EndsWith("#"+s.RoomCode))+" status="+s.Status;
 }}
