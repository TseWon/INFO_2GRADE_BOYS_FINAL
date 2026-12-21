using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System;
using System.Threading;
using System.IO;
using FacilityEscape;
namespace UnityEngine { public static class Debug { public static void LogWarning(string s){Console.WriteLine(s);} } }
class Test {
 static void Wait(InternetRoom room){
 for(int i=0;i<180 && room.Code==null && room.Error==null;i++)Thread.Sleep(100);
 if(room.Code==null)throw new Exception(room.Error??"timeout");
 }
 static void Main(){
 string dir=Path.GetFullPath("Assets/StreamingAssets/BoothRelay");
 var info=new ProcessStartInfo(Path.Combine(dir,"node.exe"),"booth.cjs"){WorkingDirectory=dir,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true};
 string key=Guid.NewGuid().ToString("N");info.EnvironmentVariables["BOOTH_KEY"]=key;
 using(var p=Process.Start(info)){
 try{
 var line=p.StandardOutput.ReadLineAsync().Result;
 Console.WriteLine(line);var parts=line.Split(' ');
 using(var host=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var guest=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var a=new InternetRoom(true,(ushort)((IPEndPoint)host.Client.LocalEndPoint).Port,null,new Uri("ws://127.0.0.1:"+parts[1]+"/play"),key)){
 Wait(a);
 var client=new ProcessStartInfo("curl.exe","-fsS https://facility-booth-9354.vercel.app/api/room?code="+a.Code){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true};string url=Process.Start(client).StandardOutput.ReadToEnd().Trim();Console.WriteLine("lookup "+url.Length);
 using(var b=new InternetRoom(false,0,a.Code,new Uri(url.Replace("https:","wss:")+"/play"))){
 Wait(b);
 if(a.Code!=b.Code)throw new Exception("room mismatch");
 host.Client.ReceiveTimeout=guest.Client.ReceiveTimeout=6500;
 var peer=new IPEndPoint(IPAddress.Any,0);
 guest.Send(new byte[]{12},1,new IPEndPoint(IPAddress.Loopback,b.Port));
 if(host.Receive(ref peer)[0]!=12)throw new Exception();
 host.Send(new byte[]{34},1,peer);
 if(guest.Receive(ref peer)[0]!=34)throw new Exception();
 Console.WriteLine("PASS C# UDP round trip");
 }}}
 catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);Environment.ExitCode=1;}finally{p.StandardInput.Close();Console.WriteLine("Stopped: "+p.WaitForExit(12000));}
 }
 }
}
