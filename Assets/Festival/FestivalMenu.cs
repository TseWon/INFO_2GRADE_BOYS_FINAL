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
        static int booth;
        float blockedUntil;
        [SerializeField] AudioClip backgroundSong,buttonClick;
        AudioSource effects;
        void Click(){
            if(buttonClick && effects)effects.PlayOneShot(buttonClick,.85f);
        }
        System.Collections.IEnumerator Leave(string scene){
            loading=true;
            yield return new WaitForSecondsRealtime(buttonClick?Mathf.Min(.22f,buttonClick.length):0);
            if(scene!=null)SceneManager.LoadSceneAsync(scene);
            else{
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }
        Font serif;
        Texture2D hall,shade;
        int tab,focus;
        Texture2D backdrop,solo,multi;
        readonly float[] glow=new float[4];
        float soloFade,multiFade;
        bool keyboard;
        Vector3 lastMouse;
        const float W=1751,H=898;
        static Rect Hit(int i)=>new Rect(166,436+69.3f*i,345,56);
        static float Scale=>Mathf.Min(Screen.width/W,Screen.height/H);
        int Hover(){
            if(!Application.isFocused)return -1;
            Vector3 mouse=Input.mousePosition;
            if(mouse!=lastMouse){keyboard=false;lastMouse=mouse;}
            if(keyboard)return focus;
            Vector2 point=new Vector2((mouse.x-Screen.width*.5f)/Scale+W*.5f,
                (Screen.height*.5f-mouse.y)/Scale+H*.5f);
            for(int i=0;i<4;i++)if(Hit(i).Contains(point))return i;
            return -1;
        }
        void Animate(int index,float dt){
            float step=1-Mathf.Exp(-18*dt);
            for(int i=0;i<4;i++)glow[i]=Mathf.Lerp(glow[i],i==index?1:0,step);
            soloFade=Mathf.MoveTowards(soloFade,index==0?1:0,dt*3.8f);
            multiFade=Mathf.MoveTowards(multiFade,index==1?1:0,dt*3.8f);
        }
        Material soloReveal, multiReveal;

        static void Preview(Texture2D tex, float alpha, Material reveal)
        {
            if (!tex || !reveal || alpha <= 0 || Event.current.type != EventType.Repaint) return;
            reveal.SetFloat("_Fade", Mathf.SmoothStep(0, 1, alpha));
            Graphics.DrawTexture(new Rect(0, 0, W, H), tex, reveal);
        }
        Texture2D lampMask;
        void Flicker(){
            float t=Time.unscaledTime%5;
            if(t>.34f)return;
            if(!lampMask){
                lampMask=new Texture2D(256,64,TextureFormat.RGBA32,false);
                lampMask.wrapMode=TextureWrapMode.Clamp;
                for(int y=0;y<64;y++)for(int x=0;x<256;x++){
                    float u=Mathf.Abs(x-127.5f)/128,v=Mathf.Abs(y-31.5f)/32;
                    float falloff=Mathf.Clamp01((1-u)*6)*Mathf.Clamp01((1-v)*2);
                    lampMask.SetPixel(x,y,new Color(0,0,0,falloff));
                }
                lampMask.Apply(false,true);
            }
            float dip=Mathf.Exp(-Mathf.Pow((t-.065f)/.033f,2))+.78f*Mathf.Exp(-Mathf.Pow((t-.21f)/.055f,2));
            GUI.color=new Color(1,1,1,dip*.86f);
            GUI.DrawTexture(new Rect(420,-12,580,78),lampMask);
            GUI.color=Color.white;
            Fill(new Rect(0,0,W,H),new Color(0,0,0,dip*.12f));
        }
        void TitleScreen(){
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-W*Scale)/2,
                (Screen.height-H*Scale)/2),Quaternion.identity,Vector3.one*Scale);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(0,0,W,H),backdrop);
            Preview(solo, soloFade, soloReveal);
            Preview(multi, multiFade, multiReveal);
            Flicker();
            Fill(new Rect(0,0,W,H),new Color(0,0,0,1-PlayerPrefs.GetFloat("HC.Brightness",1)));
            Fill(new Rect(166,728,805,110),new Color(0,0,0,.76f));
            Text(new Rect(185,737,770,37),"단독 잠입   혼자 단서를 찾아 탈출하세요.     멀티   두 부스에서 대화하며 탈출하세요.",19,false,true);
            Text(new Rect(185,780,770,42),Time.unscaledTime<blockedUntil ? "현재는 이용할 수 없습니다" :
                booth==1 ? "싱글게임만 하겠습니다" : booth==2 ? "멀티게임만 하겠습니다" : "운영자 설정   1  싱글 전용     2  멀티 전용",23,false,true);
            for(int i=0;i<4;i++){
                var r=Hit(i);
                float a=glow[i];
                if(a>.001f){
                    Fill(r,new Color(.66f,.035f,.018f,.29f*a));
                    Fill(new Rect(r.x,r.y,4,r.height),new Color(1,.28f,.17f,a));
                    Fill(new Rect(r.x,r.y,r.width,2),new Color(1,.39f,.26f,a));
                    Fill(new Rect(r.x,r.yMax-2,r.width,2),new Color(1,.39f,.26f,a));
                }
                if(!loading && GUI.Button(r,GUIContent.none,GUIStyle.none)){Click();Choose(i);}
            }
        }
        float volume,sensitivity,brightness,soloGain,multiGain;
        const string SoloGain="Festival.SoloGain", MultiGain="Festival.MultiGain";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterMix(){
            SceneManager.sceneLoaded-=ApplyMix;
            SceneManager.sceneLoaded+=ApplyMix;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyInitialMix(){
            SetMaster(Master,SceneManager.GetActiveScene().name);
        }
        static void ApplyMix(Scene scene,LoadSceneMode mode){
            if(mode==LoadSceneMode.Single)SetMaster(PlayerPrefs.GetFloat(Volume,.8f),scene.name);
        }
        public static float Master => PlayerPrefs.GetFloat(Volume,.8f);
        public static void SetMaster(float value,string scene){
            float gain=scene.StartsWith("SoloScene")?PlayerPrefs.GetFloat(SoloGain,.78f):
                scene=="MultiScene1"?PlayerPrefs.GetFloat(MultiGain,.88f):1;
            AudioListener.volume=Mathf.Clamp01(value*gain);
        }
        bool sync,help,full;
        readonly string[] choices={"단독 잠입","멀티플레이","설정","종료"};
        readonly string[] tabs={"오디오","비디오","조작","게임플레이"};
        static readonly Color ivory=new Color(.94f,.90f,.82f), edge=new Color(.57f,.51f,.43f,.75f);
        void Awake(){
            Time.timeScale=1;
            var music=gameObject.AddComponent<AudioSource>();
            effects=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=effects.playOnAwake=false;
            music.spatialBlend=effects.spatialBlend=0;
            music.loop=true;
            music.clip=backgroundSong;
            music.volume=.55f;
            if(backgroundSong)music.Play();
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            AudioListener.volume=PlayerPrefs.GetFloat(Volume,.8f);
            if(PlayerPrefs.HasKey("HC.Sync"))QualitySettings.vSyncCount=PlayerPrefs.GetInt("HC.Sync");
            font=Font.CreateDynamicFontFromOSFont(new[]{"Batang","Malgun Gothic","Arial"},32);
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman"},84);
            backdrop=Resources.Load<Texture2D>("D9/TitleBase");
            solo=Resources.Load<Texture2D>("D9/TitleSolo");
            multi=Resources.Load<Texture2D>("D9/TitleMultiAligned");
            var shader = Resources.Load<Shader>("D9/TitleReveal");
            if (shader && shader.isSupported)
            {
                soloReveal = new Material(shader);
                multiReveal = new Material(shader);
                multiReveal.SetFloat("_Multi", 1);
            }
            hall=Resources.Load<Texture2D>("D9/Corridor");
            shade=new Texture2D(256,1);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++)shade.SetPixel(i,0,new Color(.018f,.016f,.014f,Mathf.Lerp(.98f,0,Mathf.SmoothStep(0,1,i/255f))));
            shade.Apply();
            Read();
        }
        void Read(){
            brightness=PlayerPrefs.GetFloat("HC.Brightness",1);
            volume=Master;
            soloGain=PlayerPrefs.GetFloat(SoloGain,.78f);
            multiGain=PlayerPrefs.GetFloat(MultiGain,.88f);
            sync=QualitySettings.vSyncCount>0;
            full=Screen.fullScreen;
            help=PlayerPrefs.GetInt("HC.Help",1)!=0;
            sensitivity=PlayerPrefs.GetFloat("HC.Look",1);
        }
        void Save(){
            PlayerPrefs.SetFloat("HC.Brightness",brightness);
            PlayerPrefs.SetFloat(Volume,volume);
            PlayerPrefs.SetFloat(SoloGain,soloGain);
            PlayerPrefs.SetFloat(MultiGain,multiGain);
            PlayerPrefs.SetFloat("HC.Look",sensitivity);
            PlayerPrefs.SetInt("HC.Help",help?1:0);
            PlayerPrefs.SetInt("HC.Sync",sync?1:0);
            PlayerPrefs.Save();
            QualitySettings.vSyncCount=sync?1:0;
            AudioListener.volume=volume;
            if(Screen.fullScreen!=full)Screen.fullScreen=full;
            page=0;
        }
        void OnDestroy(){Destroy(lampMask);Destroy(soloReveal);Destroy(multiReveal);Destroy(font);Destroy(serif);Destroy(shade);}
        void Choose(int i){
            if(i>=2){Read();page=i==2?1:2;return;}
            if(booth!=0 && booth!=i+1){blockedUntil=Time.unscaledTime+2;return;}
            string scene=i==0?"SoloScene1":"MultiScene1";
            if(!Application.CanStreamedLevelBeLoaded(scene)){page=3;return;}
            StartCoroutine(Leave(scene));
        }
        void Update(){
            if(loading)return;
            if(page==0 && booth==0){
                if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1)) booth=1;
                else if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2)) booth=2;
            }
            Animate(page==0?Hover():-1,Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.Escape)){page=page==0?2:0;return;}
            if(page==0){
                if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.UpArrow))keyboard=true;
                if(!keyboard && Hover()>=0)focus=Hover();
                if(Input.GetKeyDown(KeyCode.DownArrow))focus=(focus+1)%4;
                if(Input.GetKeyDown(KeyCode.UpArrow))focus=(focus+3)%4;
                if(Input.GetKeyDown(KeyCode.Return)){Click();Choose(focus);}
            }else if(page==1 && Input.GetKeyDown(KeyCode.Return)){Click();Save();}
        }
        static void Fill(Rect r,Color c){
            GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        static void Frame(Rect r,bool hot=false){
            Fill(r,hot?new Color(.31f,.085f,.075f,.91f):new Color(.065f,.074f,.075f,.92f));
            var c=hot?new Color(.85f,.55f,.43f):edge;
            Fill(new Rect(r.x,r.y,r.width,1),c);Fill(new Rect(r.x,r.yMax-1,r.width,1),c);
            Fill(new Rect(r.x,r.y,hot?3:1,r.height),c);Fill(new Rect(r.xMax-1,r.y,1,r.height),c);
            Fill(new Rect(r.x+2,r.y+2,r.width-4,2),new Color(1,1,1,.09f));
        }
        void Text(Rect r,string s,int size,bool english=false,bool left=false){
            var st=new GUIStyle(GUIStyle.none){font=english?serif:font,fontSize=size,alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter};
            st.normal.textColor=ivory;
            GUI.Label(r,s,st);
        }
        bool Btn(Rect r,string s,bool selected=false){
            Frame(r,selected||r.Contains(Event.current.mousePosition));
            Text(r,s,21);
            if(!GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
            Click();
            return true;
        }
        void OnGUI(){
            var old=GUI.matrix;var color=GUI.color;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float x=(Screen.width/scale-1280)/2,y=(Screen.height/scale-720)/2;
            GUI.matrix=Matrix4x4.TRS(new Vector3(x*scale,y*scale),Quaternion.identity,Vector3.one*scale);
            Fill(new Rect(-x,-y,1280+2*x,720+2*y),new Color(.02f,.021f,.022f));
            if((page==0||loading) && backdrop){
                TitleScreen();
                GUI.matrix=old;GUI.color=color;
                return;
            }
            if(hall){
                GUI.DrawTextureWithTexCoords(new Rect(244,0,1036,720),hall,new Rect(.48f,.116f,.48f,.77f));
                GUI.DrawTexture(new Rect(242,0,555,720),shade);
            }
            if(page==1)Fill(new Rect(0,0,1280,720),new Color(0,0,0,1-brightness));
            for(int i=0;i<4;i++){
                int a=i%2==0?22:1258,b=i<2?22:698;
                Fill(new Rect(a==22?a:a-28,b,28,1),edge);Fill(new Rect(a,b==22?b:b-28,1,28),edge);
            }
            if(page==0){
                Text(new Rect(65,124,770,110),"SIGNAL : ZERO",78,true,true);
                Fill(new Rect(72,247,96,1),edge);Fill(new Rect(467,247,96,1),edge);
                Text(new Rect(168,222,299,48),"RESEARCH COMPLEX",22,true);
                if(loading)Text(new Rect(70,370,280,52),"진입 중…",23);
                else for(int i=0;i<4;i++){
                    var r=new Rect(72,350+56*i,275,46);
                    if(Event.current.type==EventType.MouseMove && r.Contains(Event.current.mousePosition))focus=i;
                    if(Btn(r,choices[i],i==focus))Choose(i);
                }
            }else{
                Fill(new Rect(0,0,1280,720),new Color(0,0,0,.36f));
                Frame(new Rect(275,90,730,540));
                Frame(new Rect(281,96,718,528));
                Text(new Rect(300,100,680,66),page==1?"OPTIONS":"SIGNAL : ZERO",38,true);
                if(page==1)Settings();
                else{
                    Text(new Rect(300,240,680,80),page==2?"게임을 종료하시겠습니까?":"현재 빌드에 해당 씬이 없습니다.",26);
                    if(page==2 && Btn(new Rect(430,405,190,50),"예")){
                        StartCoroutine(Leave(null));
                    }
                    if(Btn(new Rect(660,405,190,50),page==2?"아니오":"돌아가기",true))page=0;
                }
            }
            Text(new Rect(66,649,380,35),"RESEARCH COMPLEX     /     12.24",15,true,true);
            Text(new Rect(900,649,350,35),"ENTER   선택      ·      ESC   뒤로",16);
            GUI.matrix=old;GUI.color=color;
        }
        void Settings(){
            for(int i=0;i<4;i++)if(Btn(new Rect(330+i*157,180,150,42),tabs[i],tab==i))tab=i;
            string[] names={"전체 음량","수직 동기화","마우스 감도","임무 표시"};
            Text(new Rect(337,263,260,50),names[tab],22,false,true);
            if(tab==0||tab==2){
                float v=tab==0?volume:sensitivity;
                v=GUI.HorizontalSlider(new Rect(620,282,242,24),v,tab==0?0:.3f,tab==0?1:2);
                if(tab==0)volume=v;else sensitivity=v;
                Text(new Rect(876,263,80,50),Mathf.RoundToInt(v*100)+"%",21);
            }else{
                bool v=tab==1?sync:help;
                if(Btn(new Rect(745,268,200,40),v?"켜기":"끄기",v)){
                    if(tab==1)sync=!sync;else help=!help;
                }
            }
            Fill(new Rect(335,323,610,1),edge);
            if(tab==0){
                for(int i=0;i<2;i++){
                    int y=334+64*i;
                    Text(new Rect(337,y,270,50),i==0?"솔로 음량":"멀티 음량",22,false,true);
                    float gain=GUI.HorizontalSlider(new Rect(620,y+19,242,24),i==0?soloGain:multiGain,0,1);
                    if(i==0)soloGain=gain;else multiGain=gain;
                    Text(new Rect(876,y,80,50),Mathf.RoundToInt(gain*100)+"%",21);
                }
            }
            if(tab==1){
                Text(new Rect(337,338,270,50),"전체 화면",22,false,true);
                if(Btn(new Rect(745,343,200,40),full?"켜기":"끄기",full))full=!full;
            }
            if(tab==1){
                Text(new Rect(337,407,270,50),"화면 밝기",22,false,true);
                brightness=GUI.HorizontalSlider(new Rect(620,426,242,24),brightness,.35f,1);
                Text(new Rect(876,407,80,50),Mathf.RoundToInt(brightness*100)+"%",21);
            }
            if(tab==2)Text(new Rect(337,346,620,50),"WASD 이동   ·   E 조사   ·   F 장비   ·   J 기록",19,false,true);
            if(Btn(new Rect(335,555,290,46),"돌아가기"))page=0;
            if(Btn(new Rect(650,555,290,46),"저장",true))Save();
        }
    }
}
