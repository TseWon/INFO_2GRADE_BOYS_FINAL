using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace FacilityEscape
{
    // Read-only, one session per player process. No Unity calls on HTTP workers.
    public sealed class ClearMonitor : MonoBehaviour
    {
        static ClearMonitor current;

        const int Port = 8787;
        readonly string session = Guid.NewGuid().ToString("N");
        string key;
        byte[] page;
        volatile byte[] state;
        int solo, multi, active;
        TcpListener listener;
        string address;
        float checkAt;
        bool visible;
        Texture2D qr;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (current || (Application.isBatchMode && !Array.Exists(Environment.GetCommandLineArgs(), a => a == "-clear-monitor-test"))) return;
            var go = new GameObject("Clear Monitor");
            DontDestroyOnLoad(go);
            current = go.AddComponent<ClearMonitor>();
            current.page = Encoding.UTF8.GetBytes(Resources.Load<TextAsset>("ClearMonitorPage").text);
            Application.runInBackground=true;
        }
#endif
        public static void SoloClear() { if (current) current.Add(false); }
        public static void MultiClear() { if (current) current.Add(true); }

        readonly Queue<string> recent=new Queue<string>();
        void Add(bool isMulti)
        {
            if (isMulti) multi++; else solo++;
            local.lastClear=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            local.lastMulti=isMulti;
            recent.Enqueue((isMulti?"M":"S")+local.lastClear);
            if(recent.Count>50)recent.Dequeue();
            local.history=string.Join(",",recent);
            if(!isMulti)finishedSolo=HollowCreek.HollowCreekSession.Rules;
            nextReport=0;
        }

        // No invitations, names, codes, or dashboard keys are sent in discovery packets.
        [Serializable] sealed class Report
        {
            public string protocol, session, mode, stage, detail, role;
            public int sequence, solo, multi, step, steps, round, volume;
            public long lastClear;
            public string history;
            public bool lastMulti;
        }

        [Serializable] sealed class Station
        {
            public Report game;
            public string ip;
            public int age;
            [NonSerialized] public float seen;
        }

        [Serializable] sealed class Dashboard
        {
            public string session;
            public int solo, multi;
            public bool discovery;
            public List<Station> stations=new List<Station>();
        }

        const int BeaconPort=8790;
        readonly Dashboard dashboard=new Dashboard();
        readonly Report local=new Report();
        UdpClient receive, send;
        WifiNetwork network;
        MultiEscapeGame game;
        float nextReport;
        string previousStage;
        int previousStep;
        HollowCreek.HollowCreekRules finishedSolo;
        static int CountBits(int bits)
        {
            int n=0;
            while(bits>0){n+=bits&1;bits>>=1;}
            return n;
        }

        void StageInfo(int index,string title,string detail="")
        {
            local.step=index;
            local.stage=title;
            local.detail=detail;
        }

        void Sample()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            local.volume=Mathf.RoundToInt(AudioListener.volume*100);
            local.round=0; local.role="";
            if(scene.StartsWith("SoloScene",StringComparison.Ordinal)){
                local.mode="solo";local.steps=5;
                var r=HollowCreek.HollowCreekSession.Rules;
                if(finishedSolo==r){StageInfo(5,"탈출 성공");return;}
                switch(r.stage){
                    case HollowCreek.Stage.Arrival: StageInfo(1,"연구소 입구",r.profileRead?"수첩 확인 · 출입 인증":"임무 수첩 찾기");break;
                    case HollowCreek.Stage.Entrance: StageInfo(1,"정문 해제");break;
                    case HollowCreek.Stage.Lift: StageInfo(2,"승강기");break;
                    case HollowCreek.Stage.Rescue: StageInfo(2,"추락 · 구조");break;
                    case HollowCreek.Stage.Acrostic: StageInfo(2,"정비실",r.passageOpen?"통로 개방":"암호 해독");break;
                    case HollowCreek.Stage.WeakWall: StageInfo(2,"지하 감옥",r.passageOpen?"통로 개방":"탈출구 찾기");break;
                    case HollowCreek.Stage.Search: StageInfo(3,"연구소 수색","연구일지 "+CountBits(r.notes)+" / 4");break;
                    case HollowCreek.Stage.Radio: StageInfo(3,"구조 무전","연구일지 "+CountBits(r.notes)+" / 4");break;
                    case HollowCreek.Stage.Chase: StageInfo(4,"추격전");break;
                    case HollowCreek.Stage.Sealed: StageInfo(4,"전력 차단 · 환풍구 찾기");break;
                    case HollowCreek.Stage.Vent: StageInfo(5,"환풍구 추격");break;
                    case HollowCreek.Stage.Ending: StageInfo(5,"최종 탈출 중");break;
                    default: StageInfo(previousStep,"게임 오버",previousStage);return;
                }
            }else if(scene=="MultiScene1"){
                local.mode="multi";local.steps=5;
                if(!game)game=FindAnyObjectByType<MultiEscapeGame>();
                if(!game||game.Rules==null){StageInfo(0,"준비 중");return;}
                var lan=game.Lan;
                local.role=lan&&lan.IsHost?"호스트":lan&&lan.Connected?"참가자":"";
                local.round=game.RoundNumber;
                var rules=game.Rules;
                var c=game.Campaign?game.Campaign.State:null;
                if(rules.Stage==EscapeStage.Ready){
                    if(game.Result==TeamResult.Clear){StageInfo(5,"탈출 성공");return;}
                    if(game.Result==TeamResult.GameOver){StageInfo(previousStep,"게임 오버",previousStage);return;}
                    StageInfo(0,lan&&lan.Connected?"시작 대기":"접속 대기");
                }else if(rules.Stage==EscapeStage.Failed || c?.chapter==EscapeChapter.Failed){
                    StageInfo(previousStep,"탈출 실패",previousStage);return;
                }else if(rules.Stage==EscapeStage.ColorLock)StageInfo(1,"색상 잠금",rules.ColorProgress+" / "+rules.ColorCount);
                else if(rules.Stage==EscapeStage.SymbolLock)StageInfo(2,"기호 잠금");
                else if(c==null||c.chapter==EscapeChapter.Chair)StageInfo(2,"구속 해제");
                else if(c.chapter==EscapeChapter.Search)StageInfo(3,"단서 수색","단서 "+CountBits(c.evidence)+" / 3");
                else if(c.chapter==EscapeChapter.Chase)StageInfo(4,"추격전",c.gateOpen?"게이트 개방":"전원 "+CountBits(c.powerRelays)+" / 2");
                else if(c.chapter==EscapeChapter.SafeRoom)StageInfo(5,c.FinalBoard?"최종 보드":"안전실","상자 "+CountBits(c.openedCases)+" / 2");
                else StageInfo(5,"탈출 성공");
            }else{
                local.mode="menu";local.steps=0;StageInfo(0,"메뉴 대기");
                return;
            }
            previousStage=local.stage;previousStep=local.step;
        }

        void StartDiscovery()
        {
            try{
                receive=new UdpClient(AddressFamily.InterNetwork);
                receive.ExclusiveAddressUse=false;
                receive.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
                receive.Client.Bind(new IPEndPoint(IPAddress.Any,BeaconPort));
                send=new UdpClient(new IPEndPoint(network.Address,0)){EnableBroadcast=true};
                send.Ttl=1;
            }catch(SocketException){StopDiscovery();}
        }

        void StopDiscovery()
        {
            receive?.Close();receive=null;
            send?.Close();send=null;
        }

        void Record(Report report,string ip,float now)
        {
            var station=dashboard.stations.Find(x=>x.game.session==report.session);
            if(station==null){
                if(dashboard.stations.Count>=128){
                    int stale=dashboard.stations.FindIndex(x=>x.game.session!=session && now-x.seen>60);
                    if(stale<0)return;
                    dashboard.stations.RemoveAt(stale);
                }
                station=new Station();
                dashboard.stations.Add(station);
            }else if(report!=local && (station.ip!=ip || report.sequence<=station.game.sequence ||
                report.solo<station.game.solo || report.multi<station.game.multi))return;
            station.ip=ip;station.seen=now;station.game=report;
        }

        void Publish(float now)
        {
            Sample();
            local.protocol="Facility.Progress.1";local.session=session;local.sequence++;local.solo=solo;local.multi=multi;
            Record(local,network.Address.ToString(),now);
            dashboard.discovery=false;
            if(receive!=null && send!=null){
                try{
                    var data=Encoding.UTF8.GetBytes(JsonUtility.ToJson(local));
                    send.Send(data,data.Length,new IPEndPoint(network.Broadcast,BeaconPort));
                    for(int i=0;i<128 && receive.Available>0;i++){
                        IPEndPoint from=null;
                        var packet=receive.Receive(ref from);
                        if(!network.Contains(from.Address)||packet.Length>1400)continue;
                        Report peer;
                        try{peer=JsonUtility.FromJson<Report>(Encoding.UTF8.GetString(packet));}
                        catch(ArgumentException){continue;}
                        if(peer==null||peer.protocol!="Facility.Progress.1"||peer.session==session||
                           !Guid.TryParseExact(peer.session,"N",out _)||peer.sequence<=0||
                           peer.solo<0||peer.multi<0||peer.solo>100000||peer.multi>100000||
                           peer.steps<0||peer.steps>5||peer.step<0||peer.step>peer.steps||
                           (peer.mode!="solo"&&peer.mode!="multi"&&peer.mode!="menu"))continue;
                        Record(peer,from.Address.ToString(),now);
                    }
                    dashboard.discovery=true;
                }catch(SocketException){StopDiscovery();}
            }
            dashboard.session=session;
            dashboard.solo=dashboard.multi=0;
            foreach(var x in dashboard.stations){
                x.age=(int)(now-x.seen);
                dashboard.solo+=x.game.solo;
                dashboard.multi+=x.game.multi;
            }
            state=Encoding.UTF8.GetBytes(JsonUtility.ToJson(dashboard));
        }


        static string LoadKey()
        {
            string path = Path.Combine(Application.persistentDataPath, "clear-monitor.key");
            if (!File.Exists(path))
            {
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream))
                    writer.Write(Guid.NewGuid().ToString("N").Substring(0, 12));
            }
            string saved = File.ReadAllText(path).Trim();
            if (saved.Length != 12 || !Array.TrueForAll(saved.ToCharArray(), Uri.IsHexDigit))
                throw new InvalidDataException("Invalid clear-monitor.key");
            return saved;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) visible = !visible;
            float now=Time.realtimeSinceStartup;
            if(now>=checkAt){
                checkAt=now+5;
                try{
                    var wifi=WifiNetwork.Current();
                    if(wifi==null || network==null || !wifi.Address.Equals(network.Address) || !wifi.Broadcast.Equals(network.Broadcast)){
                        StopServer();
                        network=wifi;
                        dashboard.stations.Clear();
                        if(wifi==null)return;
                    }
                    if(receive==null)StartDiscovery();
                    if(listener==null){
                        if(key==null)key=LoadKey();
                        Publish(now);
                        // Another game running on the same computer may already own the default port.
                        for(int port=Port;port<Port+8;port++){
                            var server=new TcpListener(wifi.Address,port);
                            try{server.Start(12);}
                            catch(SocketException){server.Stop();continue;}
                            listener=server;
                            address="http://"+wifi.Address+":"+port+"/"+key;
                            new Thread(()=>Listen(server,wifi)){IsBackground=true,Name="Clear monitor"}.Start();
                            break;
                        }
                    }
                }catch(Exception e){StopServer();network=null;Debug.LogWarning("Clear monitor: "+e.Message);}
            }
            if(network!=null && now>=nextReport){
                nextReport=now+1;
                Publish(now);
            }
        }

        void Listen(TcpListener server, WifiNetwork wifi)
        {
            try
            {
                while (true)
                {
                    var client = server.AcceptTcpClient();
                    if (!wifi.Contains(((IPEndPoint)client.Client.RemoteEndPoint).Address) || Volatile.Read(ref active) >= 12)
                    { client.Close(); continue; }
                    Interlocked.Increment(ref active);
                    ThreadPool.QueueUserWorkItem(_ => Serve(client));
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        void Serve(TcpClient client)
        {
            try
            {
                using (client)
                {
                    client.ReceiveTimeout = client.SendTimeout = 2000;
                    var stream = client.GetStream();
                    byte[] buf = new byte[8192];
                    int n = 0;
                    var deadline = DateTime.UtcNow.AddSeconds(3);
                    string request = "";
                    while (n < buf.Length && DateTime.UtcNow < deadline)
                    {
                        int count = stream.Read(buf,n,buf.Length-n);
                        if (count == 0) return;
                        n += count;
                        request = Encoding.ASCII.GetString(buf,0,n);
                        if (request.Contains("\r\n\r\n")) break;
                    }
                    if (!request.Contains("\r\n\r\n")) return;
                    bool home = request.StartsWith("GET /" + key + " HTTP/", StringComparison.Ordinal);
                    bool json = request.StartsWith("GET /" + key + "/state HTTP/", StringComparison.Ordinal);
                    var body = home ? page : json ? state : Array.Empty<byte>();
                    var header = Encoding.ASCII.GetBytes("HTTP/1.1 " + (home || json ? "200 OK" : "404 Not Found") +
                        "\r\nContent-Type: " + (json ? "application/json" : "text/html") +
                        "; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\nConnection: close\r\nContent-Length: " + body.Length + "\r\n\r\n");
                    stream.Write(header,0,header.Length);
                    stream.Write(body,0,body.Length);
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            finally { Interlocked.Decrement(ref active); }
        }

        void StopServer()
        {
            StopDiscovery();
            listener?.Stop();
            listener = null;
            address = null;
            if (qr) Destroy(qr);
            qr = null;
        }
        void OnDestroy() { StopServer(); if (current == this) current = null; }

        void OnGUI()
        {
            if (!visible) return;
            if (address != null && !qr) qr = MonitorQr.Create(address);
            int side = qr ? qr.width * Mathf.Clamp((Mathf.Min(Screen.width - 48, Screen.height - 152)) / qr.width, 1, 12) : 0;
            float w = Mathf.Min(640, Screen.width - 20);
            float left = Mathf.Floor((Screen.width - w) / 2);
            float top = Mathf.Floor((Screen.height - side - 128) / 2f);
            GUI.depth = -1000;
            var color = GUI.color;
            GUI.color = new Color(.055f, .09f, .12f, 1);
            GUI.DrawTexture(new Rect(left, top, w, side + 128), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            GUI.Label(new Rect(left, top + 7, w, 32), "CLEAR MONITOR    /    F8", style);
            if (qr) GUI.DrawTexture(new Rect(Mathf.Floor((Screen.width - side) / 2f), top + 46, side, side), qr);
            style.fontSize = Mathf.Clamp((int)(w / 24), 11, 24);
            GUI.Label(new Rect(left, top + side + 51, w, 36), address ?? "Check Wi-Fi or TCP 8787", style);
            style.fontSize = 14;
            GUI.Label(new Rect(left, top + side + 88, w, 24), "SOLO   " + solo + "       MULTI   " + multi, style);
            GUI.color = color;
        }
    }
}