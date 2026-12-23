using UnityEngine;using UnityEditor;using FacilityEscape;
public class MultiProof{public static string Main(){
var g=Object.FindAnyObjectByType<MultiEscapeGame>();
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
if(!Application.isPlaying||scene!="MultiScene1"||!g)return "not ready "+scene;
var before=g.RoundNumber;var lan=g.Lan;try{g.Lan=null;g.StartRound();}finally{g.Lan=lan;}
return "round="+before+" -> "+g.RoundNumber+" scene="+scene+" solo="+(bool)Object.FindAnyObjectByType<HollowCreek.HollowCreekCampaign>();}}