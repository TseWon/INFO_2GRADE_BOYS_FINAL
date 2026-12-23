using UnityEditor;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.UIElements;using System.Linq;using System.IO;using System.Reflection;using HollowCreek;using System.Collections;using O=UnityEngine.Object;
public class BoothSoloCheck{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static string file="artifacts/solo-check.log";
 static void Log(string s)=>File.AppendAllText(file,Time.realtimeSinceStartup.ToString("F2")+" "+SceneManager.GetActiveScene().name+" "+s+"\n");
 static T Find<T>() where T:O=>O.FindAnyObjectByType<T>();
 static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,F).Invoke(o,args);
 static object Field(object o,string name)=>o.GetType().GetField(name,F).GetValue(o);
 static HollowCreekCampaign C=>Find<HollowCreekCampaign>();
 static VisualElement Root=>C.hud.GetComponent<UIDocument>().rootVisualElement;
 static void Click(Button b)=>Call(b.clickable,"SimulateSingleClick",null,0);
 static void Answer(string code){Root.Query<TextField>().First().value=code;Click(Root.Query<Button>().ToList().First(b=>b.text=="입력 확인"));}
 static void Use(Interaction i){var a=O.FindObjectsByType<HollowCreekTarget>(FindObjectsSortMode.None).First(t=>t.interaction==i&&t.Available);Log("use "+i);a.Use();}
 public static string Main(){
 if(!Application.isPlaying)return "not playing";
 var task=Run();int frame=-1;float next=0;
 void Tick(){
 if(!Application.isPlaying||File.Exists("artifacts/stopSoloCheck")){EditorApplication.update-=Tick;return;}
 if(frame==Time.frameCount||Time.realtimeSinceStartup<next)return;
 frame=Time.frameCount;
 try{if(task.MoveNext()){next=Time.realtimeSinceStartup+(task.Current is float n?n:0);return;}}
 catch(System.Exception e){Log("FAIL "+e);}
 EditorApplication.update-=Tick;
 }
 EditorApplication.update+=Tick;return "attached";
 }
 static IEnumerator Run(){
 Application.runInBackground=true;
 if(Find<FestivalMenu>()){Log("choose solo");Call(Find<FestivalMenu>(),"Choose",0);}
 while(!C||C.sceneNumber!=1)yield return null;
 yield return .5f;
 while(C.Busy)yield return null;
 Use(Interaction.Profile);C.hud.Close();Use(Interaction.Entrance);yield return .3f;
 while(C.Busy)yield return null;
 if(!C.hud.IsOpen)Use(Interaction.Entrance);
 Answer("1953");Use(Interaction.Entrance);
 while(!Find<SoloScene2Flow>())yield return null;
 yield return .5f;
 var flow=Find<SoloScene2Flow>();
 var player=flow.GetComponent<SnowFirstPerson>();
 player.Teleport(new Vector3(0,.1f,-18),Quaternion.Euler(0,180,0));
 Log("board");flow.StartCoroutine((IEnumerator)Call(flow,"BoardElevator"));
 while(!(bool)Field(flow,"opened"))yield return null;
 player.Teleport(new Vector3(0,.1f,-22),Quaternion.identity);yield return .3f;
 flow.StartCoroutine((IEnumerator)Call(flow,"Depart",2));
 while(!C||C.sceneNumber!=2)yield return null;
 Log("lift");yield return .5f;
 while(C.Busy||C.Rules.stage!=Stage.WeakWall)yield return null;
 Use(Interaction.WeakWall);while(C.Busy)yield return null;
 Use(Interaction.NextArea);
 while(!C||C.sceneNumber!=3)yield return null;
 yield return .5f;
 for(int i=0;i<4;i++){Use(Interaction.Note1+i);C.hud.Close();yield return .15f;}
 Use(Interaction.Sliding);yield return .5f;
 var puzzle=(SlidingPuzzle)Field(C,"sliding");
 var buttons=Root.Query<Button>().ToList().Where(b=>b.parent.ClassListContains("tile-board-row")).ToArray();
 Log("tiles "+buttons.Length);
 while(!SlidingPuzzle.IsSolved(puzzle.Tiles)){Click(buttons[puzzle.Hint()]);yield return .35f;}
 while(C.hud.IsOpen)yield return null;
 Use(Interaction.Radio);Answer("1224");Log("radio "+C.Rules.stage);
 while(C.Rules.stage!=Stage.Chase)yield return null;
 Log("chase");
 float bite=0;while(C&&C.Rules.stage!=Stage.Dead){bite=Mathf.Max(bite,C.DuctBite);yield return null;}
 Log("dead bite="+bite+" hud="+C.hud.IsOpen+" maw="+(Field(C,"DuctMaw")!=null));
 while(!Find<FestivalMenu>())yield return null;
 Log("PASS menu "+HollowCreekSession.Rules.stage+" notes="+HollowCreekSession.Rules.notes);
 }
}
