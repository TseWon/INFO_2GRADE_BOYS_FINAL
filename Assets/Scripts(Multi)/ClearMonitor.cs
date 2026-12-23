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
        readonly Queue<string> events = new Queue<string>();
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
            current.RefreshState();
        }
#endif
        public static void SoloClear() { if (current) current.Add(false); }
        public static void MultiClear() { if (current) current.Add(true); }

        void Add(bool isMulti)
        {
            if (isMulti) multi++; else solo++;
            events.Enqueue("[" + (solo+multi) + "," + (isMulti ? 1 : 0) + "," +
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "]");
            if (events.Count > 50) events.Dequeue();
            RefreshState();
        }

        void RefreshState()
        {
            state = Encoding.UTF8.GetBytes("{\"session\":\"" + session + "\",\"solo\":" + solo + ",\"multi\":" + multi +
                ",\"events\":[" + string.Join(",", events) + "]}");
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
            if (Time.realtimeSinceStartup < checkAt) return;
            checkAt = Time.realtimeSinceStartup + 5;
            try
            {
                var wifi = WifiNetwork.Current();
                if (listener != null && wifi != null && ((IPEndPoint)listener.LocalEndpoint).Address.Equals(wifi.Address)) return;
                StopServer();
                if (wifi == null) return;
                if (key == null) key = LoadKey();
                var server = new TcpListener(wifi.Address, Port);
                try { server.Start(12); }
                catch (SocketException) { server.Stop(); return; }
                listener = server;
                address = "http://" + wifi.Address + ":" + Port + "/" + key;
                new Thread(() => Listen(server, wifi)) { IsBackground = true, Name = "Clear monitor" }.Start();
            }
            catch (Exception e) { StopServer(); Debug.LogWarning("Clear monitor: " + e.Message); }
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