using UnityEditor;using UnityEditor.Build.Reporting;using System.Linq;
public class SeatReport{public static string Main(){
var r=BuildReport.GetLatestReport();
return r.summary.result+" "+r.summary.totalErrors+" "+string.Join(" | ",r.steps.SelectMany(x=>x.messages).Where(x=>x.type==UnityEngine.LogType.Error || x.type==UnityEngine.LogType.Exception).Select(x=>x.content).Take(3));}}
