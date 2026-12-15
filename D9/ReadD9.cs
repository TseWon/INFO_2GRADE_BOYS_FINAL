using UnityEditor;
using UnityEditor.Build.Reporting;
using System.Linq;
public class ReadD9{
public static string Run(){
var report=BuildReport.GetLatestReport();
var messages=report.steps.SelectMany(s=>s.messages);
return report.summary.outputPath+" "+string.Join(" | ",messages.Where(m=>m.type!=UnityEngine.LogType.Warning&&m.type!=UnityEngine.LogType.Log).Take(2).Select(m=>m.content))+" warnings "+string.Join(" | ",messages.Where(m=>m.type==UnityEngine.LogType.Warning).Take(3).Select(m=>m.content));}}
