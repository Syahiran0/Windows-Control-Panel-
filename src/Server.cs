using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace PanelApp
{
    static class Json
    {
        public static string Write(object o) { return new JavaScriptSerializer { MaxJsonLength = 8000000 }.Serialize(o); }
        public static Dictionary<string, object> Read(string s) { return new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(s) as Dictionary<string, object>; }
        public static string Str(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v as string : null; }
        public static int Int(Dictionary<string, object> d, string k, int limit) { return (int)Math.Max(-limit, Math.Min(limit, Num(d, k))); }
        public static double Num(Dictionary<string, object> d, string k)
        {
            object v; if (!d.TryGetValue(k, out v) || v == null) return 0;
            if (v is int || v is long || v is double || v is decimal) return Convert.ToDouble(v);
            throw new Problem("That request didn't make sense.");
        }
        public static bool Bool(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is bool && (bool)v; }
        public static IEnumerable<Dictionary<string, object>> List(Dictionary<string, object> d, string k)
        {
            object v; return d.TryGetValue(k, out v) && v is object[] ? ((object[])v).OfType<Dictionary<string, object>>() : new Dictionary<string, object>[0];
        }
    }

    class Tile { public string id, name, type, value, icon, color; }
    class Device { public string Id, Name; public byte[] Key; public DateTime Added, Seen; }

    /// Settings, buttons and allowed phones. Phone keys are encrypted for this Windows user.
    static class Store
    {
        public static readonly object Lock = new object();
        public static List<Tile> Tiles; public static List<Device> Devices = new List<Device>();
        public static bool AllowInput = true, AllowPower = true, Paused;
        public static bool FirstRun;
        static string dir;

        public static void Load(string folder)
        {
            dir = folder; Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "settings.json");
            if (!File.Exists(file)) { FirstRun = true; return; }
            try
            {
                var d = Json.Read(File.ReadAllText(file));
                AllowInput = Json.Bool(d, "allowInput"); AllowPower = Json.Bool(d, "allowPower");
                Tiles = Json.List(d, "tiles").Select(ToTile).ToList();
                foreach (var x in Json.List(d, "devices"))
                    try
                    {
                        Devices.Add(new Device
                        {
                            Id = Json.Str(x, "id"), Name = Json.Str(x, "name"), Added = DateTime.Parse(Json.Str(x, "added"), System.Globalization.CultureInfo.InvariantCulture),
                            Key = ProtectedData.Unprotect(Convert.FromBase64String(Json.Str(x, "key")), null, DataProtectionScope.CurrentUser)
                        });
                    }
                    catch { } // an unreadable phone simply has to scan again
            }
            catch { FirstRun = true; Tiles = null; Devices.Clear(); AllowInput = AllowPower = true; try { File.Copy(file, file + ".broken", true); } catch { } }
        }

        static Tile ToTile(Dictionary<string, object> t)
        {
            return new Tile { id = Json.Str(t, "id") ?? NewId(), name = Json.Str(t, "name") ?? "", type = Json.Str(t, "type"), value = Json.Str(t, "value"), icon = Json.Str(t, "icon"), color = Json.Str(t, "color") };
        }

        public static string NewId() { return Crypto.B64(Crypto.Random(6)); }

        public static void Save()
        {
            lock (Lock)
            {
                if (Tiles == null) return;
                var text = Json.Write(new
                {
                    allowInput = AllowInput, allowPower = AllowPower, tiles = Tiles,
                    devices = Devices.Select(x => new { id = x.Id, name = x.Name, added = x.Added.ToString("o"), key = Convert.ToBase64String(ProtectedData.Protect(x.Key, null, DataProtectionScope.CurrentUser)) })
                });
                string file = Path.Combine(dir, "settings.json"), tmp = file + ".tmp";
                File.WriteAllText(tmp, text);
                if (File.Exists(file)) File.Replace(tmp, file, null); else File.Move(tmp, file);
            }
        }

        /// First start: bring over the buttons from the earlier version if it is on this PC, or make a sensible set.
        public static void MakeFirstTiles()
        {
            lock (Lock)
            {
                if (Tiles != null) return;
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach (var place in new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Path.Combine(home, "Desktop"), Path.Combine(home, "Downloads") })
                    foreach (var sub in new[] { "PC Control Panel", "PC Control Panel/PC Control Panel" })
                        try
                        {
                            var old = Path.Combine(place, sub, "config.json");
                            if (Tiles != null || !File.Exists(old)) continue;
                            var got = new List<Tile>();
                            foreach (var t in Json.List(Json.Read(File.ReadAllText(old)), "tiles").Take(60)) try { got.Add(Clean(Json.Str(t, "type"), Json.Str(t, "value"), Json.Str(t, "name"))); } catch (Problem) { }
                            if (got.Count > 0) Tiles = got;
                        }
                        catch { }
                if (Tiles == null)
                {
                    Tiles = new List<Tile>();
                    foreach (var n in new[] { "Google Chrome", "Visual Studio Code", "Spotify", "File Explorer", "WhatsApp", "Discord", "Android Studio", "Notepad", "Calculator" })
                    { var a = Pc.Apps.FirstOrDefault(x => x.Name == n); if (a != null && Tiles.Count < 6) Tiles.Add(Clean("app", a.Id, n)); }
                    foreach (var k in new[] { "Copy|ctrl+c", "Paste|ctrl+v", "Undo|ctrl+z", "Snip screen|win+shift+s", "Last window|alt+tab", "Desktop|win+d" })
                    { var f = k.Split('|'); Tiles.Add(Clean("keys", f[1], f[0])); }
                }
                Save();
            }
        }

        public static Tile Clean(string type, string value, string name)
        {
            value = (value ?? "").Trim(); name = (name ?? "").Trim(); if (name.Length > 40) name = name.Substring(0, 40);
            if (type == "app")
            {
                var a = Pc.Apps.FirstOrDefault(x => x.Id == value); if (a == null) throw new Problem("That app isn't on this PC any more.");
                if (name == "") name = a.Name;
            }
            else if (type == "web")
            {
                if (!value.Contains("://")) value = "https://" + value;
                Uri u; if (value.Length > 1000 || !Uri.TryCreate(value, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) throw new Problem("That web address doesn't look right.");
                value = u.AbsoluteUri; if (name == "") { name = u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host; if (u.HostNameType == UriHostNameType.Dns) name = name.Split('.')[0]; name = char.ToUpper(name[0]) + name.Substring(1); if (name.Length > 40) name = name.Substring(0, 40); }
            }
            else if (type == "keys") { value = Pc.CleanCombo(value); if (name == "") name = value; }
            else throw new Problem("Unknown kind of button.");
            return new Tile { id = NewId(), name = name, type = type, value = value };
        }
    }

    /// One QR code. It works once, for ten minutes, and only after someone at the PC allows the phone.
    class Pairing
    {
        public byte[] Secret = Crypto.Random(16); public DateTime Born = DateTime.UtcNow;
        public string Client; public int Status; public Device Result; // status: 0 waiting, 1 allowed, 2 refused
        public bool Expired { get { return DateTime.UtcNow - Born > TimeSpan.FromMinutes(10); } }
    }

    static class Server
    {
        public const int Port = 8765;
        public static Func<string, string, bool> AskToAllow; // name, address; blocks until answered
        public static event Action Changed;
        static TcpListener listener; static int connections;
        static readonly List<Pairing> pairings = new List<Pairing>();
        static readonly ConcurrentDictionary<string, long> seen = new ConcurrentDictionary<string, long>();
        /// Changes whenever the app or the phone page does, so an open phone page knows to reload.
        public static readonly string Build = MakeBuild();
        static readonly byte[] Page = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Resource("phone.html")).Replace("__BUILD__", Build)), Icon = Resource("icon.png");
        static readonly Random jitter = new Random();

        static string MakeBuild()
        {
            using (var h = SHA256.Create()) return System.Windows.Forms.Application.ProductVersion + "-" + BitConverter.ToString(h.ComputeHash(Resource("phone.html")), 0, 4).Replace("-", "").ToLowerInvariant();
        }

        static byte[] Resource(string name)
        {
            using (var s = typeof(Server).Assembly.GetManifestResourceStream(name)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        public static void Listen()
        {
            var l = new TcpListener(IPAddress.Any, Port); if (Pc.Real) l.ExclusiveAddressUse = true;
            l.Start(50); listener = l;
            new Thread(() => { while (true) { TcpClient c; try { c = l.AcceptTcpClient(); } catch { if (listener != l) return; Thread.Sleep(100); continue; } Accept(c); } }) { IsBackground = true }.Start();
        }

        static void Notify() { var c = Changed; if (c != null) c(); }

        /// The QR code to show now.
        public static Pairing CurrentPairing()
        {
            lock (pairings)
            {
                pairings.RemoveAll(p => p.Expired);
                var cur = pairings.FirstOrDefault(p => p.Client == null && DateTime.UtcNow - p.Born < TimeSpan.FromMinutes(9));
                if (cur == null) pairings.Add(cur = new Pairing());
                return cur;
            }
        }

        static bool IsLocal(IPAddress a)
        {
            var b = a.GetAddressBytes();
            return b.Length == 4 && (b[0] == 127 || b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254);
        }

        static void Accept(TcpClient c)
        {
            var ip = ((IPEndPoint)c.Client.RemoteEndPoint).Address;
            if (!IsLocal(ip) || Interlocked.Increment(ref connections) > 48) { if (IsLocal(ip)) Interlocked.Decrement(ref connections); c.Close(); return; }
            new Thread(() =>
            {
                try { using (c) { c.NoDelay = true; c.ReceiveTimeout = 30000; c.SendTimeout = 10000; Serve(c.GetStream(), ip.ToString()); } }
                catch { }
                finally { Interlocked.Decrement(ref connections); }
            }) { IsBackground = true }.Start();
        }

        static void Serve(Stream raw, string ip)
        {
            var s = new BufferedStream(raw, 8192);
            while (true)
            {
                var line = ReadLine(s); if (string.IsNullOrEmpty(line)) return;
                var parts = line.Split(' '); if (parts.Length != 3) return;
                int length = 0; bool close = parts[2] == "HTTP/1.0";
                for (int n = 0; ; n++)
                {
                    var h = ReadLine(s); if (h == null || n > 60) return; if (h == "") break;
                    int i = h.IndexOf(':'); if (i < 0) return;
                    var k = h.Substring(0, i).Trim().ToLowerInvariant(); var v = h.Substring(i + 1).Trim();
                    if (k == "content-length" && (!int.TryParse(v, out length) || length < 0 || length > 65536)) return;
                    if (k == "transfer-encoding") return;
                    if (k == "connection" && v.ToLowerInvariant() == "close") close = true;
                }
                var body = new byte[length];
                for (int at = 0; at < length;) { int got = s.Read(body, at, length - at); if (got <= 0) return; at += got; }
                var path = parts[1].Split('?')[0];
                if (parts[0] == "GET" && path == "/icon.png") Reply(raw, "200 OK", "image/png", Icon);
                else if (parts[0] == "GET" && (path == "/" || path.StartsWith("/p/"))) Reply(raw, "200 OK", "text/html; charset=utf-8", Page);
                else if (parts[0] == "POST" && path == "/api") Api(raw, Encoding.ASCII.GetString(body), ip);
                else Reply(raw, "404 Not Found", "text/plain", Encoding.ASCII.GetBytes("Not found."));
                if (close) return;
            }
        }

        static string ReadLine(Stream s)
        {
            var sb = new StringBuilder();
            while (true)
            {
                int c = s.ReadByte(); if (c < 0) return null; if (c == '\n') return sb.ToString().TrimEnd('\r');
                if (sb.Length > 4096) return null; sb.Append((char)c);
            }
        }

        static void Reply(Stream s, string status, string type, byte[] body)
        {
            var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length +
                "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY" +
                "\r\nContent-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src 'self' data:; connect-src 'self'; base-uri 'none'; form-action 'none'\r\n\r\n");
            var all = new byte[head.Length + body.Length];
            Buffer.BlockCopy(head, 0, all, 0, head.Length); Buffer.BlockCopy(body, 0, all, head.Length, body.Length);
            s.Write(all, 0, all.Length); s.Flush();
        }

        static void Api(Stream raw, string text, string ip)
        {
            Action refuse = () => { Thread.Sleep(300); Reply(raw, "403 Forbidden", "text/plain", new byte[0]); };
            int dot = text.IndexOf('.'); byte[] blob;
            if (dot < 1) { refuse(); return; }
            var id = text.Substring(0, dot);
            try { blob = Crypto.UnB64(text.Substring(dot + 1)); } catch (FormatException) { refuse(); return; }
            byte[] key = null, nonce = null, plain = null; Device dev = null; Pairing pair = null;
            if (id == "pair")
            {
                Pairing[] open; lock (pairings) open = pairings.Where(p => !p.Expired).ToArray();
                foreach (var p in open) { plain = Crypto.Open(p.Secret, blob, out nonce); if (plain != null) { pair = p; key = p.Secret; break; } }
            }
            else
            {
                lock (Store.Lock) dev = Store.Devices.FirstOrDefault(d => d.Id == id);
                if (dev != null) { key = dev.Key; plain = Crypto.Open(key, blob, out nonce); }
            }
            if (plain == null) { refuse(); return; }
            object result;
            try
            {
                var data = Json.Read(Encoding.UTF8.GetString(plain)); if (data == null) throw new Problem("That request didn't make sense.");
                long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds, ts = (long)Json.Num(data, "ts");
                // A copied message can't be sent again: it is refused when old, and refused when seen before.
                if (Math.Abs(now - ts) > 30000) result = new { stale = true, now };
                else if (!seen.TryAdd(Convert.ToBase64String(nonce), now)) { refuse(); return; }
                else
                {
                    if (seen.Count > 500) foreach (var k in seen) if (now - k.Value > 90000) { long _; seen.TryRemove(k.Key, out _); }
                    if (pair != null) result = Pair(pair, data, ip);
                    else
                    {
                        bool fresh = DateTime.UtcNow - dev.Seen > TimeSpan.FromSeconds(15); dev.Seen = DateTime.UtcNow; if (fresh) Notify();
                        result = Store.Paused ? new { paused = true } : Do(Json.Str(data, "op"), data);
                    }
                }
            }
            catch (Problem e) { result = new { error = e.Message }; }
            catch (Exception e) { result = new { error = e is ArgumentException || e is InvalidOperationException && !Pc.Real ? "That request didn't make sense." : "Windows couldn't do that: " + e.Message }; }
            var sealedReply = Crypto.B64(Crypto.Seal(key, nonce, Encoding.UTF8.GetBytes(Json.Write(result))));
            Reply(raw, "200 OK", "text/plain", Encoding.ASCII.GetBytes(sealedReply));
        }

        static object Pair(Pairing p, Dictionary<string, object> data, string ip)
        {
            var client = Json.Str(data, "client") ?? ""; var name = Json.Str(data, "name");
            if (name != "iPad" && name != "Android phone" && name != "iPhone") name = "Phone";
            lock (p)
            {
                if (p.Client == null)
                {
                    p.Client = client;
                    new Thread(() =>
                    {
                        bool yes = AskToAllow(name, ip);
                        lock (p)
                        {
                            if (yes)
                            {
                                p.Result = new Device { Id = Store.NewId(), Name = name, Key = Crypto.Random(32), Added = DateTime.UtcNow };
                                lock (Store.Lock) { Store.Devices.Add(p.Result); Store.Save(); }
                            }
                            p.Born = DateTime.UtcNow - TimeSpan.FromMinutes(8); // a short time left to collect the answer
                            p.Status = yes ? 1 : 2;
                        }
                        Notify();
                    }) { IsBackground = true }.Start();
                    Notify();
                }
                if (p.Client != client || p.Status == 2) return new { denied = true };
                if (p.Status == 0) return new { wait = true };
                return new { id = p.Result.Id, key = Crypto.B64(p.Result.Key) };
            }
        }

        static object Tiles() { Notify(); return new { tiles = Store.Tiles }; }

        /// Runs one command. The phone and the PC window both use this, so they always agree.
        public static object Do(string op, Dictionary<string, object> d)
        {
            if (Store.Tiles == null) Pc.AppsReady.WaitOne(8000);
            var id = Json.Str(d, "id");
            switch (op)
            {
                case "state":
                    bool muted, charging; int vol = Pc.Volume(out muted), bat = Pc.Battery(out charging);
                    return new { pc = Environment.MachineName, build = Build, tiles = Store.Tiles ?? new List<Tile>(), vol, muted, bright = Pc.Brightness, cpu = Pc.Cpu, ram = Pc.Ram, bat, charging };
                case "apps": Pc.AppsReady.WaitOne(8000); return new { apps = Pc.Apps.Select(a => new { name = a.Name, id = a.Id }) };
                case "icon": return new { png = Pc.Icon(Json.Str(d, "ref")) };
                case "windows": return new { windows = Pc.Windows().Select(w => new { id = w.Id.ToString(), title = w.Title, app = w.App, front = w.Front }) };
                case "window": long h; long.TryParse(id, out h); Pc.WindowAction(h, Json.Str(d, "action")); break;
                case "tile":
                    Tile t; lock (Store.Lock) t = Store.Tiles.FirstOrDefault(x => x.id == id);
                    if (t == null) throw new Problem("That button was removed.");
                    if (t.type == "app") Pc.Launch(t.value); else if (t.type == "web") Pc.OpenWeb(t.value); else { NeedInput(); Pc.Press(t.value); }
                    break;
                case "add":
                    lock (Store.Lock)
                    {
                        if (Store.Tiles.Count >= 60) throw new Problem("The deck is full. Remove a button first.");
                        Store.Tiles.Add(Look(Store.Clean(Json.Str(d, "type"), Json.Str(d, "value"), Json.Str(d, "name")), d)); Store.Save(); return Tiles();
                    }
                case "edit":
                    lock (Store.Lock)
                    {
                        int i = Store.Tiles.FindIndex(x => x.id == id); if (i < 0) throw new Problem("That button was removed.");
                        var x2 = Store.Tiles[i]; var name = (Json.Str(d, "name") ?? "").Trim(); if (name != "") x2.name = name.Length > 40 ? name.Substring(0, 40) : name;
                        var value = Json.Str(d, "value");
                        if (!string.IsNullOrWhiteSpace(value) && x2.type != "app") x2.value = Store.Clean(x2.type, value, x2.name).value;
                        Look(x2, d); int to = Math.Max(0, Math.Min(Store.Tiles.Count - 1, i + Json.Int(d, "move", 60)));
                        Store.Tiles.RemoveAt(i); Store.Tiles.Insert(to, x2); Store.Save(); return Tiles();
                    }
                case "remove": lock (Store.Lock) { Store.Tiles.RemoveAll(x => x.id == id); Store.Save(); return Tiles(); }
                case "press": var keys = Json.Str(d, "keys"); if (keys != "playpause" && keys != "next" && keys != "prev") NeedInput(); Pc.Press(keys); break;
                case "type": NeedInput(); Pc.Type(Json.Str(d, "text")); break;
                case "pointer": NeedInput(); Pc.Pointer(Json.List(d, "events")); break;
                case "volume": if (d.ContainsKey("mute")) Pc.SetMute(Json.Bool(d, "mute")); else Pc.SetVolume(Json.Int(d, "level", 100)); break;
                case "brightness": Pc.SetBrightness(Json.Int(d, "level", 100)); break;
                case "power":
                    if (!Store.AllowPower && Json.Str(d, "action") != "lock") throw new Problem("Power controls are turned off in the PC app.");
                    Pc.Power(Json.Str(d, "action")); break;
                default: throw new Problem("Unknown request.");
            }
            return new { ok = true };
        }

        static void NeedInput() { if (!Store.AllowInput) throw new Problem("Mouse and keyboard are turned off in the PC app."); }

        static Tile Look(Tile t, Dictionary<string, object> d)
        {
            string icon = Json.Str(d, "icon"), color = Json.Str(d, "color");
            if (icon != null && icon.Length <= 12 && icon.All(char.IsLetter)) t.icon = icon;
            if (color != null && color.Length <= 8 && color.All(char.IsLetter)) t.color = color;
            return t;
        }
    }
}
