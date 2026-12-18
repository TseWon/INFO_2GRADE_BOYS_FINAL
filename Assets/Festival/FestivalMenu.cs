using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowCreek
{
    public sealed class FestivalMenu : MonoBehaviour
    {
        const string Volume="Festival.Master";
        Font font;
        int page;
        bool loading;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            SceneManager.sceneLoaded-=Enter;
            SceneManager.sceneLoaded+=Enter;
        }
        static void Enter(Scene s,LoadSceneMode mode){
            if(s.path=="Assets/Scene/Menu.unity") s.GetRootGameObjects()[0].AddComponent<FestivalMenu>();
        }
        void Awake(){
            Time.timeScale=1;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            AudioListener.volume=PlayerPrefs.GetFloat(Volume,.8f);
            font=Font.CreateDynamicFontFromOSFont("Malgun Gothic",32);
        }
        void OnDestroy(){if(font) Destroy(font);}
        void Update(){
            if(!loading && Input.GetKeyDown(KeyCode.Escape)) page=page==0?2:0;
        }
        void StartGame(string scene){
            if(loading)return;
            if(!Application.CanStreamedLevelBeLoaded(scene)){page=3;return;}
            loading=true;
            SceneManager.LoadSceneAsync(scene);
        }
        void OnGUI(){
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2),Quaternion.identity,Vector3.one*scale);
            var label=new GUIStyle(GUI.skin.label){font=font,fontSize=19,alignment=TextAnchor.MiddleLeft};
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=22};
            bool Btn(int x,int y,string title,int w=340)=>GUI.Button(new Rect(x,y,w,60),title,button);
            GUI.color=new Color(.57f,.85f,.78f);
            GUI.DrawTexture(new Rect(90,114,1100,2),Texture2D.whiteTexture);
            GUI.Label(new Rect(90,55,800,44),"U.S.    /    RESEARCH COMPLEX                         DEC   1953",label);
            label.fontSize=68;
            GUI.Label(new Rect(85,160,950,110),"HOLLOW CREEK",label);
            label.fontSize=21;
            GUI.color=Color.white;
            GUI.Label(new Rect(90,260,810,48),"PROJECT NULL     /     기밀 연구시설",label);
            if(loading) GUI.Label(new Rect(90,380,600,60),"진입 중…",label);
            else if(page==0){
                if(Btn(1020,36,"설정",170)) page=1;
                if(Btn(90,380,"01    단독 잠입")) StartGame("SoloScene1");
                if(Btn(90,454,"02    멀티플레이")) StartGame("MultiScene1");
                GUI.Label(new Rect(90,615,600,50),"ESC    게임 종료",label);
            }else if(page==2){
                GUI.Label(new Rect(90,350,600,50),"나가겠습니까?",label);
                if(Btn(90,425,"예",160)){
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
                if(Btn(270,425,"아니오",160))page=0;
            }else{
                if(page==1){
                    GUI.Label(new Rect(90,350,600,50),"전체 음량    "+Mathf.RoundToInt(AudioListener.volume*100)+"%",label);
                    var v=GUI.HorizontalSlider(new Rect(90,420,340,32),AudioListener.volume,0,1);
                    if(v!=AudioListener.volume){AudioListener.volume=v;PlayerPrefs.SetFloat(Volume,v);}
                }else GUI.Label(new Rect(90,350,820,50),"현재 빌드에 해당 씬이 없습니다.",label);
                if(Btn(90,480,"돌아가기"))page=0;
            }
            GUI.matrix=old;
        }
    }
}
