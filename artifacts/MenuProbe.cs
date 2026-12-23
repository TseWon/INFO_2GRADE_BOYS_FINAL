using UnityEngine; using UnityEngine.UIElements; using UnityEditor;using HollowCreek;
public class MenuProbe {public static string Main(){
var hud=Object.FindAnyObjectByType<HollowCreekHud>(); if(!Application.isPlaying||!hud||!hud.IsOpen)return "not in loss";
var b=hud.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().FindLast(x=>x.text=="메인 메뉴");
if(b==null||!b.enabledInHierarchy)return "not enabled";
EditorApplication.isPaused=false;
using(var evt=NavigationSubmitEvent.GetPooled()){evt.target=b;b.SendEvent(evt);}
return "submitted";}}