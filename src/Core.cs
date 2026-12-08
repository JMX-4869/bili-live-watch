// BiliLiveWatch - 小工具：监视 B 站 UID 开播，自动用电脑客户端打开直播间
// 目标框架：.NET Framework 4.x + WinForms（Windows 自带，无需安装运行时）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace BiliLiveWatch
{
    // ------------------------------------------------------------ 配置

    internal class Config
    {
        public List<long> Uids = new List<long>();
        public int IntervalSeconds = 20;
        public string ClientExe = @"D:\bilibili\哔哩哔哩.exe";
        /// <summary>0 = 还没定，首次运行随机生成（不占用固定端口）。</summary>
        public int DebugPort = 0;
        public bool Toast = true;
        public bool NotifyOnly = false;
        public bool AutoStart = false;
        public bool AutoMonitor = true;   // 启动后自动开始监视（开机自启进托盘时必需）
        public bool LogToFile = false;    // 默认不落盘，保持"只有一个 exe"
        /// <summary>客户端已在运行但没开调试端口时：ask / auto / never</summary>
        public string ClientRestart = "ask";
        /// <summary>每个 UID 的备注（UID -> 备注），空备注不写。</summary>
        public Dictionary<long, string> Notes = new Dictionary<long, string>();

        public const string RegPath = @"Software\BiliLiveWatch";

        /// <summary>配置文件只用于导出/备份，正常运行不读写它。</summary>
        public static string Path
        {
            get { return System.IO.Path.Combine(AppDir, "config.ini"); }
        }

        public static string AppDir
        {
            get { return System.IO.Path.GetDirectoryName(Application.ExecutablePath); }
        }

        public static string LogPath
        {
            get
            {
                return System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "BiliLiveWatch", "watch.log");
            }
        }

        public static Config Load()
        {
            Config c = new Config();
            bool fromRegistry = false;
            try
            {
                using (Microsoft.Win32.RegistryKey k =
                       Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegPath))
                {
                    if (k != null)
                    {
                        fromRegistry = true;
                        object v = k.GetValue("uids");
                        if (v != null)
                        {
                            foreach (string part in v.ToString().Split(new char[] { ',', ' ', ';' },
                                         StringSplitOptions.RemoveEmptyEntries))
                            {
                                long t;
                                if (long.TryParse(part, out t) && t > 0 && !c.Uids.Contains(t)) c.Uids.Add(t);
                            }
                        }
                        else
                        {
                            v = k.GetValue("uid");
                            if (v != null)
                            {
                                long t = Convert.ToInt64(v, CultureInfo.InvariantCulture);
                                if (t > 0) c.Uids.Add(t);
                            }
                        }
                        v = k.GetValue("interval");
                        if (v != null) { int t = Convert.ToInt32(v, CultureInfo.InvariantCulture); if (t >= 5) c.IntervalSeconds = t; }
                        v = k.GetValue("clientExe");
                        if (v != null && v.ToString().Length > 0) c.ClientExe = v.ToString();
                        v = k.GetValue("debugPort");
                        if (v != null) { int t = Convert.ToInt32(v, CultureInfo.InvariantCulture); if (t > 0 && t < 65536) c.DebugPort = t; }
                        c.Toast = Flag(k, "toast", c.Toast);
                        c.NotifyOnly = Flag(k, "notifyOnly", c.NotifyOnly);
                        c.AutoStart = Flag(k, "autoStart", c.AutoStart);
                        c.AutoMonitor = Flag(k, "autoMonitor", c.AutoMonitor);
                        c.LogToFile = Flag(k, "logFile", c.LogToFile);
                        v = k.GetValue("clientRestart");
                        if (v != null && v.ToString().Length > 0) c.ClientRestart = v.ToString();
                        v = k.GetValue("notes");
                        if (v != null) c.ParseNotes(v.ToString());
                    }
                }
            }
            catch { }

            // 老版本留下的 config.ini：读一次并写进注册表，之后就不再依赖它
            if (!fromRegistry)
            {
                c.ImportLegacyIni();
                c.Save();
            }
            return c;
        }

        private static bool Flag(Microsoft.Win32.RegistryKey k, string name, bool def)
        {
            object v = k.GetValue(name);
            if (v == null) return def;
            string s = v.ToString().ToLowerInvariant();
            return (s == "1" || s == "true");
        }

        private void ImportLegacyIni()
        {
            try
            {
                if (!File.Exists(Path)) return;
                foreach (string raw in File.ReadAllLines(Path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    bool bit = (v == "1" || v.ToLowerInvariant() == "true");
                    switch (k)
                    {
                        case "uid": { long t; if (long.TryParse(v, out t) && t > 0 && !Uids.Contains(t)) Uids.Add(t); break; }
                        case "uids":
                            foreach (string part in v.Split(new char[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                long t2;
                                if (long.TryParse(part, out t2) && t2 > 0 && !Uids.Contains(t2)) Uids.Add(t2);
                            }
                            break;
                        case "interval": { int t; if (int.TryParse(v, out t) && t >= 5) IntervalSeconds = t; break; }
                        case "clientexe": if (v.Length > 0) ClientExe = v; break;
                        case "debugport": { int t; if (int.TryParse(v, out t) && t > 0 && t < 65536) DebugPort = t; break; }
                        case "toast": Toast = bit; break;
                        case "notifyonly": NotifyOnly = bit; break;
                        case "autostart": AutoStart = bit; break;
                        case "automonitor": AutoMonitor = bit; break;
                        case "notes": ParseNotes(v); break;
                        // logfile 不继承：新版本默认不落盘
                    }
                }
            }
            catch { }
        }

        /// <summary>备注格式：每行 "uid=备注"。</summary>
        public void ParseNotes(string raw)
        {
            Notes.Clear();
            if (string.IsNullOrEmpty(raw)) return;
            foreach (string line in raw.Split(new char[] { '\n', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                long u;
                if (!long.TryParse(line.Substring(0, eq).Trim(), out u)) continue;
                string note = line.Substring(eq + 1).Trim();
                if (note.Length > 0) Notes[u] = note;
            }
        }

        public string NotesRaw()
        {
            StringBuilder sb = new StringBuilder();
            foreach (long u in Uids)
            {
                string note;
                if (Notes.TryGetValue(u, out note) && note.Length > 0)
                    sb.Append(u.ToString(CultureInfo.InvariantCulture)).Append('=').Append(note).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public string GetNote(long uid)
        {
            string note;
            return Notes.TryGetValue(uid, out note) ? note : "";
        }

        public void SetNote(long uid, string note)
        {
            if (string.IsNullOrEmpty(note)) Notes.Remove(uid);
            else Notes[uid] = note.Trim();
        }

        public void Save()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k =
                       Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RegPath))
                {
                    if (k == null) return;
                    k.SetValue("uids", string.Join(",", Uids.ConvertAll(delegate(long u) { return u.ToString(CultureInfo.InvariantCulture); }).ToArray()),
                        Microsoft.Win32.RegistryValueKind.String);
                    k.SetValue("uid", Uids.Count > 0 ? Uids[0] : 0L, Microsoft.Win32.RegistryValueKind.QWord);
                    k.SetValue("interval", IntervalSeconds, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("clientExe", ClientExe ?? "", Microsoft.Win32.RegistryValueKind.String);
                    k.SetValue("debugPort", DebugPort, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("toast", Toast ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("notifyOnly", NotifyOnly ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("autoStart", AutoStart ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("autoMonitor", AutoMonitor ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("logFile", LogToFile ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("clientRestart", ClientRestart ?? "ask", Microsoft.Win32.RegistryValueKind.String);
                    k.SetValue("notes", NotesRaw(), Microsoft.Win32.RegistryValueKind.String);
                }
            }
            catch { }
        }

        /// <summary>把当前配置导出成 ini（备份/换机用），不参与日常读写。</summary>
        public void ExportIni(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# BiliLiveWatch 配置备份");
            sb.AppendLine("uids=" + string.Join(",", Uids.ConvertAll(delegate(long u) { return u.ToString(CultureInfo.InvariantCulture); }).ToArray()));
            sb.AppendLine("interval=" + IntervalSeconds.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("clientExe=" + ClientExe);
            sb.AppendLine("debugPort=" + DebugPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("toast=" + (Toast ? "1" : "0"));
            sb.AppendLine("notifyOnly=" + (NotifyOnly ? "1" : "0"));
            sb.AppendLine("autoStart=" + (AutoStart ? "1" : "0"));
            sb.AppendLine("autoMonitor=" + (AutoMonitor ? "1" : "0"));
            sb.AppendLine("logFile=" + (LogToFile ? "1" : "0"));
            sb.AppendLine("clientRestart=" + ClientRestart);
            sb.AppendLine("notes=" + NotesRaw().Replace("\n", "|"));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>首次运行给一个随机端口，避免所有人共用一个固定端口。</summary>
        public void EnsurePort()
        {
            if (DebugPort >= 1024) return;
            Random r = new Random(Environment.TickCount);
            DebugPort = r.Next(20000, 60001);
            Save();
        }
    }

    // ------------------------------------------------------------ 直播间信息

    internal class LiveInfo
    {
        public bool Ok;
        public long RoomId;
        public int LiveStatus;
        public string Title = "";
        public string Uname = "";
        public string Error = "";
    }

    // ------------------------------------------------------------ 工具函数

    internal static class Util
    {
        public const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36";

        public static string HttpGet(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UA;
            req.Referer = "https://live.bilibili.com/";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.KeepAlive = false;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream s = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                return sr.ReadToEnd();
        }

        // 极简 JSON 取值：够用即可（只处理本工具用到的扁平结构）
        public static string JsonRaw(string json, string key)
        {
            string pat = "\"" + key + "\"";
            int i = json.IndexOf(pat, StringComparison.Ordinal);
            if (i < 0) return null;
            i = json.IndexOf(':', i + pat.Length);
            if (i < 0) return null;
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length) return null;
            if (json[i] == '"')
            {
                StringBuilder sb = new StringBuilder();
                i++;
                while (i < json.Length)
                {
                    char c = json[i];
                    if (c == '\\' && i + 1 < json.Length)
                    {
                        char n = json[i + 1];
                        if (n == 'n') sb.Append('\n');
                        else if (n == 't') sb.Append('\t');
                        else if (n == 'r') sb.Append('\r');
                        else if (n == 'u' && i + 5 < json.Length)
                        {
                            int code;
                            if (int.TryParse(json.Substring(i + 2, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                        }
                        else sb.Append(n);
                        i += 2;
                        continue;
                    }
                    if (c == '"') break;
                    sb.Append(c);
                    i++;
                }
                return sb.ToString();
            }
            int start = i;
            while (i < json.Length && json[i] != ',' && json[i] != '}' && json[i] != ']') i++;
            return json.Substring(start, i - start).Trim();
        }

        public static long JsonLong(string json, string key, long def)
        {
            string v = JsonRaw(json, key);
            long r;
            if (v != null && long.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out r)) return r;
            return def;
        }

        public static string JsonStr(string json, string key)
        {
            string v = JsonRaw(json, key);
            return v == null ? "" : v;
        }
    }

    // ------------------------------------------------------------ 主逻辑

    internal class Monitor
    {
        private readonly Config _cfg;
        private readonly Action<string, string> _log;

        public Monitor(Config cfg, Action<string, string> log)
        {
            _cfg = cfg;
            _log = log;
        }

        // ---------- 查询开播状态 ----------

        public LiveInfo Query()
        {
            return Query(_cfg.Uids.Count > 0 ? _cfg.Uids[0] : 0);
        }

        /// <summary>把网络异常翻译成用户能看懂的话。</summary>
        private static string DescribeNetError(Exception ex)
        {
            WebException we = ex as WebException;
            if (we != null && we.Response != null)
            {
                HttpWebResponse r = we.Response as HttpWebResponse;
                if (r != null)
                {
                    int code = (int)r.StatusCode;
                    if (code == 412) return "被 B 站风控（412），等几分钟再试";
                    if (code == 429) return "请求太频繁（429），把间隔调大一点";
                    if (code == 403) return "被拒绝（403），可能触发了风控";
                    return "HTTP " + code;
                }
            }
            if (we != null && we.Status == WebExceptionStatus.Timeout) return "请求超时，检查网络";
            return ex.Message;
        }

        public LiveInfo Query(long mid)
        {
            LiveInfo info = new LiveInfo();
            string url = "https://api.live.bilibili.com/room/v1/Room/getRoomInfoOld?mid=" + mid.ToString(CultureInfo.InvariantCulture);
            string body = null;
            try { body = Util.HttpGet(url, 12000); }
            catch (Exception ex) { info.Error = DescribeNetError(ex); }

            if (body != null)
            {
                long code0 = Util.JsonLong(body, "code", -1);
                if (code0 == -412) info.Error = "被 B 站风控（412），等几分钟再试";
                else if (code0 != 0) info.Error = "接口返回异常 code=" + Util.JsonRaw(body, "code");
                else
                {
                    info.Ok = true;
                    info.RoomId = Util.JsonLong(body, "roomid", 0);
                    info.LiveStatus = (int)Util.JsonLong(body, "liveStatus", 0);
                    info.Title = Util.JsonStr(body, "title");
                    if (info.RoomId > 0) return info;
                }
            }

            // 备用接口：批量状态（带主播昵称）
            string url2 = "https://api.live.bilibili.com/room/v1/Room/get_status_info_by_uids?uids[]=" + mid.ToString(CultureInfo.InvariantCulture);
            try
            {
                string body2 = Util.HttpGet(url2, 12000);
                if (body2 != null && Util.JsonLong(body2, "code", -1) == 0)
                {
                    long roomId = Util.JsonLong(body2, "room_id", 0);
                    if (roomId > 0)
                    {
                        info.Ok = true;
                        info.RoomId = roomId;
                        info.LiveStatus = (int)Util.JsonLong(body2, "live_status", 0);
                        info.Title = Util.JsonStr(body2, "title");
                        info.Uname = Util.JsonStr(body2, "uname");
                        info.Error = "";
                        return info;
                    }
                    if (info.Ok) info.Error = "这个 UID 查不到直播间，请确认 UID 是否填错（UID 不是房间号）";
                }
            }
            catch (Exception ex2)
            {
                if (!info.Ok) info.Error = DescribeNetError(ex2);
            }
            return info;
        }

        // ---------- 客户端进程 ----------

        public static Process[] ClientProcesses(string exePath)
        {
            List<Process> list = new List<Process>();
            string name = System.IO.Path.GetFileNameWithoutExtension(exePath);
            try
            {
                foreach (Process p in Process.GetProcessesByName(name)) list.Add(p);
            }
            catch { }
            return list.ToArray();
        }

        public bool DebugPortAlive()
        {
            try
            {
                string s = Util.HttpGet("http://127.0.0.1:" + _cfg.DebugPort + "/json/version", 3000);
                return s != null && s.Contains("Browser");
            }
            catch { return false; }
        }

        // ---------- 启动客户端（走计划任务，等于在用户会话里拉起，最稳） ----------

        public bool StartClient(string arguments, int waitSeconds)
        {
            bool started = false;
            try
            {
                Type t = Type.GetTypeFromProgID("Schedule.Service");
                if (t != null)
                {
                    dynamic service = Activator.CreateInstance(t);
                    service.Connect();
                    dynamic folder = service.GetFolder("\\");
                    dynamic task = service.NewTask(0);
                    task.RegistrationInfo.Description = "BiliLiveWatch 启动客户端";
                    dynamic action = task.Actions.Create(0);   // TASK_ACTION_EXEC
                    action.Path = _cfg.ClientExe;
                    action.Arguments = arguments ?? "";
                    action.WorkingDirectory = System.IO.Path.GetDirectoryName(_cfg.ClientExe);
                    dynamic principal = task.Principal;
                    principal.LogonType = 3;                   // TASK_LOGON_INTERACTIVE_TOKEN
                    principal.RunLevel = 0;                    // 普通权限
                    dynamic settings = task.Settings;
                    settings.ExecutionTimeLimit = "PT0S";
                    settings.AllowDemandStart = true;
                    settings.DisallowStartIfOnBatteries = false;
                    settings.StopIfGoingOnBatteries = false;
                    object registered = folder.RegisterTaskDefinition("BiliLiveWatch_Open", task, 6, null, null, 3, null);
                    dynamic reg = registered;
                    reg.Run(null);
                    started = true;
                    try { folder.DeleteTask("BiliLiveWatch_Open", 0); } catch { }
                }
            }
            catch (Exception ex)
            {
                _log("计划任务启动失败：" + ex.Message + "，改用直接启动", "WARN");
            }

            if (!started)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(_cfg.ClientExe, arguments ?? "");
                    psi.WorkingDirectory = System.IO.Path.GetDirectoryName(_cfg.ClientExe);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    started = true;
                }
                catch (Exception ex2)
                {
                    _log("启动客户端失败：" + ex2.Message, "ERR");
                    return false;
                }
            }

            if (waitSeconds > 0)
            {
                DateTime deadline = DateTime.Now.AddSeconds(waitSeconds);
                while (DateTime.Now < deadline)
                {
                    if (DebugPortAlive()) return true;
                    Thread.Sleep(1500);
                }
                return false;
            }
            return started;
        }

        // ---------- 用客户端内部接口打开直播间 ----------

        private string FindMainTargetUrl()
        {
            string list = null;
            try { list = Util.HttpGet("http://127.0.0.1:" + _cfg.DebugPort + "/json/list", 4000); }
            catch { return null; }          // 端口没响应/超时：当作没找到，不要抛出去把程序带崩
            if (list == null) return null;
            string best = null;
            int idx = 0;
            while (true)
            {
                int at = list.IndexOf("\"webSocketDebuggerUrl\"", idx, StringComparison.Ordinal);
                if (at < 0) break;
                int objStart = list.LastIndexOf('{', at);
                int objEnd = list.IndexOf('}', at);
                if (objStart < 0 || objEnd < 0) break;
                string obj = list.Substring(objStart, objEnd - objStart);
                string url = Util.JsonStr(obj, "url");
                string ws = Util.JsonStr(obj, "webSocketDebuggerUrl");
                if (ws != null && ws.Length > 0)
                {
                    // 只认主窗口：index.html。player.html 和启动闪屏也有 bridge，
                    // 但发给它们等于石沉大海。
                    if (url != null && url.Contains("bilipc.bilibili.com") && url.Contains("index.html"))
                    {
                        best = ws;
                        break;
                    }
                    if (best == null) best = ws;
                }
                idx = objEnd + 1;
            }
            return best;
        }

        public string SendCdp(string wsUrl, string expression, int timeoutMs)
        {
            return SendCdp(wsUrl, expression, timeoutMs, false);
        }

        public string SendCdp(string wsUrl, string expression, int timeoutMs, bool quiet)
        {
            ClientWebSocket ws = null;
            try
            {
                ws = new ClientWebSocket();
                CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
                ws.ConnectAsync(new Uri(wsUrl), cts.Token).Wait(timeoutMs);
                string payload = "{\"id\":1,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":" +
                                 EscapeJson(expression) + ",\"returnByValue\":true}}";
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token).Wait(timeoutMs);

                byte[] buffer = new byte[65536];
                StringBuilder sb = new StringBuilder();
                while (true)
                {
                    ArraySegment<byte> seg = new ArraySegment<byte>(buffer);
                    System.Threading.Tasks.Task<WebSocketReceiveResult> task = ws.ReceiveAsync(seg, cts.Token);
                    if (!task.Wait(timeoutMs)) break;
                    WebSocketReceiveResult r = task.Result;
                    sb.Append(Encoding.UTF8.GetString(buffer, 0, r.Count));
                    if (r.EndOfMessage) break;
                }
                string text = sb.ToString();
                string val = Util.JsonRaw(text, "value");
                if (val != null) return val;
                // 有些回复把结果放在 result.result.value，取最后一个 value 即可
                int last = text.LastIndexOf("\"value\"", StringComparison.Ordinal);
                if (last >= 0) return Util.JsonRaw(text.Substring(last - 1), "value");
                return null;
            }
            catch (Exception ex)
            {
                if (!quiet) _log("与客户端通信失败：" + ex.Message, "WARN");
                return null;
            }
            finally
            {
                if (ws != null) { try { ws.Dispose(); } catch { } }
            }
        }

        private static string EscapeJson(string s)
        {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append(' ');
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        private string ClientLogPath()
        {
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                          @"bilibili\logs\main.log");
        }

        /// <summary>当前客户端日志的字节长度，作为"这次之后新写入"的基准线。</summary>
        private long LogOffset()
        {
            try
            {
                string path = ClientLogPath();
                if (!File.Exists(path)) return 0;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    return fs.Length;
            }
            catch { return 0; }
        }

        /// <summary>只认基准线之后新写入的日志 —— 否则上一次成功的记录会被当成本次成功。</summary>
        private bool WaitRoomOpened(long roomId, int timeoutSeconds, long baselineOffset)
        {
            string path = ClientLogPath();
            string marker = "Open live room, roomId: " + roomId.ToString(CultureInfo.InvariantCulture);
            DateTime deadline = DateTime.Now.AddSeconds(timeoutSeconds);
            while (DateTime.Now < deadline)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            long len = fs.Length;
                            long start = baselineOffset > 0 && len > baselineOffset ? baselineOffset : 0;
                            long take = len - start;
                            if (take > 0)
                            {
                                if (take > 256 * 1024) { start = len - 256 * 1024; take = 256 * 1024; }
                                fs.Seek(start, SeekOrigin.Begin);
                                byte[] buf = new byte[take];
                                int got = fs.Read(buf, 0, (int)take);
                                string text = Encoding.UTF8.GetString(buf, 0, got);
                                if (text.Contains(marker)) return true;
                            }
                        }
                    }
                }
                catch { }
                Thread.Sleep(1200);
            }
            return false;
        }

        public bool FocusLiveRoom()
        {
            string ws = FindMainTargetUrl();
            if (ws == null) return false;
            string r = SendCdp(ws, "window.biliBridgePc && window.biliBridgePc.callNative('window/focusLiveRoomWindow'), 'ok'", 8000);
            return r == "ok";
        }

        /// <summary>等到主窗口页面真正就绪（bridge 可用 + 文档加载完），返回该窗口的 ws 地址。</summary>
        public string WaitMainReady(int timeoutSeconds)
        {
            DateTime deadline = DateTime.Now.AddSeconds(timeoutSeconds);
            while (DateTime.Now < deadline)
            {
                string ws = FindMainTargetUrl();
                if (ws != null)
                {
                    string r = SendCdp(ws,
                        "typeof window.biliBridgePc === 'object' && !!window.biliBridgePc.callNative " +
                        "&& document.readyState === 'complete' ? 'READY' : 'NOT'", 5000, true);
                    if (r == "READY") return ws;
                }
                Thread.Sleep(700);
            }
            return null;
        }

        /// <summary>用户对"要不要重启客户端"的回答：0=重启 1=改用浏览器 2=跳过本次。</summary>
        public Func<int> AskRestart;
        public bool WantsBrowser;

        /// <summary>确保客户端在运行、开着调试端口，并且主窗口已经能接收指令。</summary>
        public bool EnsureClientReady()
        {
            WantsBrowser = false;
            if (!DebugPortAlive())
            {
                Process[] running = ClientProcesses(_cfg.ClientExe);
                if (running.Length > 0)
                {
                    string mode = (_cfg.ClientRestart ?? "ask").ToLowerInvariant();
                    bool restart = false;

                    if (mode == "auto")
                    {
                        restart = true;
                        _log("客户端在运行但没开调试端口，按设置自动重启客户端", "WARN");
                    }
                    else if (mode == "never")
                    {
                        _log("客户端在运行但没开调试端口；设置是不重启，改用浏览器打开", "WARN");
                        WantsBrowser = true;
                        return false;
                    }
                    else
                    {
                        int answer = AskRestart != null ? AskRestart() : 2;
                        if (answer == 0) { restart = true; _log("用户选择重启客户端", "INFO"); }
                        else if (answer == 1) { _log("用户选择改用浏览器", "INFO"); WantsBrowser = true; return false; }
                        else { _log("用户跳过本次打开", "WARN"); return false; }
                    }

                    if (restart)
                    {
                        foreach (Process p in running) { try { p.Kill(); } catch { } }
                        Thread.Sleep(5000);
                    }
                }

                if (!File.Exists(_cfg.ClientExe))
                {
                    _log("找不到客户端：" + _cfg.ClientExe, "ERR");
                    return false;
                }

                _log("启动客户端（带调试端口 " + _cfg.DebugPort + "）", "INFO");
                if (!StartClient("--remote-debugging-port=" + _cfg.DebugPort, 90))
                {
                    _log("客户端启动了但调试端口没起来", "WARN");
                    return false;
                }
            }

            // 端口通了不代表窗口能用：刚启动时页面还在加载，这时候发指令会被丢掉。
            if (WaitMainReady(60) == null)
            {
                _log("客户端窗口还没准备好（端口有响应，但页面未就绪）", "WARN");
                return false;
            }
            // 页面加载完到主进程挂好处理器之间还有一小段，稍等一下再发。
            Thread.Sleep(1500);
            _log("客户端已就绪", "OK");
            return true;
        }

        /// <summary>打开直播间（客户端内部接口），返回是否成功。</summary>
        public bool OpenRoom(long roomId)
        {
            try
            {
                return OpenRoomCore(roomId);
            }
            catch (Exception ex)
            {
                _log("打开直播间时出错：" + ex.Message, "ERR");
                return false;
            }
        }

        private bool OpenRoomCore(long roomId)
        {
            if (!EnsureClientReady()) return false;

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                string ws = WaitMainReady(30);
                if (ws == null) { _log("没找到客户端主窗口", "WARN"); return false; }

                string expr = "window.biliBridgePc && typeof window.biliBridgePc.callNative === 'function' " +
                              "? (window.biliBridgePc.callNative('window/openLiveRoomWindow', '" +
                              roomId.ToString(CultureInfo.InvariantCulture) + "'), 'SENT') : 'NO_BRIDGE'";
                long baseline = LogOffset();
                string res = SendCdp(ws, expr, 12000);
                if (res != "SENT")
                {
                    _log("客户端没有接受打开指令（返回：" + (res ?? "空") + "）", "WARN");
                    return false;
                }
                if (WaitRoomOpened(roomId, attempt < 3 ? 10 : 15, baseline))
                {
                    _log("直播间窗口已打开（房间 " + roomId + "）", "OK");
                    FocusLiveRoom();
                    return true;
                }
                if (attempt < 3) _log("第 " + attempt + " 次下发没被处理，重试", "INFO");
            }
            _log("已下发指令，但没看到直播间窗口创建", "WARN");
            return false;
        }
    }
}
