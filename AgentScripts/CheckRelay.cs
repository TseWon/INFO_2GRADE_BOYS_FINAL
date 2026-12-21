using System;
using System.Threading.Tasks;
using System.Threading;
using System.Net.WebSockets;
using System.Text;
public class CheckRelay {
public static async Task<string> Run(){
var uri=new Uri(System.IO.File.ReadAllText(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"/FacilityTunnel.txt").Replace("https:","wss:")+"/play");
using(var a=new ClientWebSocket())using(var b=new ClientWebSocket())using(var c=new CancellationTokenSource(12000)){
var sw=System.Diagnostics.Stopwatch.StartNew();
string code="000000";
foreach(var w in new[]{a,b}){
await w.ConnectAsync(uri,c.Token);
await w.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes((w==a?"A":"B")+" new "+code+" "+Guid.NewGuid().ToString("N"))),WebSocketMessageType.Text,true,c.Token);
var buf=new byte[64];
var f=await w.ReceiveAsync(new ArraySegment<byte>(buf),c.Token);
if(f.Count!=6) return "failed "+f.CloseStatus;
code=Encoding.ASCII.GetString(buf,0,6);
}
return "pair ms "+sw.ElapsedMilliseconds;
}}}
