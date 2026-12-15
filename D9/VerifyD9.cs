using HollowCreek;
using UnityEngine;
using UnityEditor;
using System.Linq;
public class VerifyD9{
public static string Run(){
var r=new HollowCreekRules();
bool ok=!r.UnlockEntrance("1953")&&r.ReadProfile()&&r.UnlockEntrance("1953");
r.stage=Stage.Lift;ok &= r.StartLift()&&r.ResolveRescue(false)&&r.route==Route.Prison&&r.OpenPassage("PUSH");
r.stage=Stage.Search;ok &=r.SolveSliding(new[]{1,2,3,4,5,6,7,8,0})&&!r.TuneRadio("1224");r.ReadNote(3);ok &= !r.TuneRadio("1111")&&r.TuneRadio("1224");
r.stage=Stage.Chase;ok &= r.Seal()&&r.EnterVent()&&r.Escape();
return "rules "+ok+" playing "+Application.isPlaying+" indices "+string.Join(",",Enumerable.Range(1,5).Select(i=>SoloSceneRoutes.BuildIndex("SoloScene"+i)))+" controller "+string.Join(",",AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/ProjectNullMonster/ProjectNullMonster.controller").animationClips.Select(c=>c.name));
}}
