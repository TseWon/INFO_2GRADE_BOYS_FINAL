using UnityEngine;
using HollowCreek;
public class VerifyBoothMix{public static string Main(){var v=AudioListener.volume;string result="";try{foreach(var s in new[]{"Menu","SoloScene1","SoloScene5","MultiScene1"}){FestivalMenu.SetMaster(FestivalMenu.Master,s);result+=s+"="+AudioListener.volume+" ";}return result;}finally{AudioListener.volume=v;}}}
