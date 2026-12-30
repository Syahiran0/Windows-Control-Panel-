using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace PanelApp
{
    /// An error whose text is shown on the phone.
    class Problem : Exception { public Problem(string m) : base(m) { } }

    class AppInfo { public string Name, Id; }
    class WinInfo { public long Id; public string Title, App; public bool Front; }

    /// Everything that touches Windows itself.
    static class Pc
    {
        public static readonly bool Real = Environment.OSVersion.Platform == PlatformID.Win32NT;
        public static readonly List<string> Log = new List<string>(); // used only when testing off Windows
        static void Demo(string s) { lock (Log) Log.Add(s); }

        // ------------------------------------------------------------ input
        [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy, data; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] struct U { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public U u; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] items, int size);

        static readonly Dictionary<string, ushort> VK = Keys();
        static readonly HashSet<ushort> Extended = new HashSet<ushort> { 0x2E, 0x2D, 0x24, 0x23, 0x21, 0x22, 0x25, 0x26, 0x27, 0x28, 0x5B, 0x2C, 0xB3, 0xB0, 0xB1 };

        static Dictionary<string, ushort> Keys()
        {
            var d = new Dictionary<string, ushort> {
                {"ctrl",0x11},{"shift",0x10},{"alt",0x12},{"win",0x5B},{"enter",0x0D},{"tab",9},{"esc",0x1B},{"space",0x20},{"backspace",8},
                {"delete",0x2E},{"insert",0x2D},{"home",0x24},{"end",0x23},{"pageup",0x21},{"pagedown",0x22},{"left",0x25},{"up",0x26},{"right",0x27},
                {"down",0x28},{"printscreen",0x2C},{"playpause",0xB3},{"next",0xB0},{"prev",0xB1},{",",0xBC},{".",0xBE},{"-",0xBD},{"=",0xBB},{"/",0xBF},{"`",0xC0}};
            foreach (var c in "abcdefghijklmnopqrstuvwxyz0123456789") d[c.ToString()] = char.ToUpperInvariant(c);
            for (int n = 1; n <= 12; n++) d["f" + n] = (ushort)(0x6F + n);
            return d;
        }

        static void Send(List<INPUT> list)
        {
            if (list.Count == 0) return;
            if (!Real) { foreach (var i in list) Demo(i.type == 0 ? "mouse " + i.u.mi.flags + " " + i.u.mi.dx + " " + i.u.mi.dy + " " + i.u.mi.data : "key " + i.u.ki.vk + " " + i.u.ki.scan + " " + i.u.ki.flags); return; }
            var arr = list.ToArray();
            if (SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(INPUT))) != arr.Length)
                throw new Problem("Windows blocked that. The app in front may be running as administrator.");
        }

        static INPUT Key(ushort vk, bool up)
        {
            var i = new INPUT { type = 1 };
            i.u.ki = new KEYBDINPUT { vk = vk, flags = (up ? 2u : 0) | (Extended.Contains(vk) ? 1u : 0) };
            return i;
        }

        static INPUT Mouse(uint flags, int dx, int dy, int data)
        {
            var i = new INPUT { type = 0 };
            i.u.mi = new MOUSEINPUT { dx = dx, dy = dy, data = data, flags = flags };
            return i;
        }

        public static string CleanCombo(string text)
        {
            var names = (text ?? "").Split('+').Select(p => p.Trim().ToLowerInvariant()).ToArray();
            if (names.Length > 5 || names.Any(n => !VK.ContainsKey(n))) throw new Problem("I don't know that key combination.");
            return string.Join("+", names);
        }

        public static void Press(string combo)
        {
            var codes = CleanCombo(combo).Split('+').Select(n => VK[n]).ToArray();
            Send(codes.Select(c => Key(c, false)).Concat(codes.Reverse().Select(c => Key(c, true))).ToList());
        }

        public static void Type(string text)
        {
            var list = new List<INPUT>();
            foreach (var ch in (text ?? "").Replace("\r\n", "\n").Take(5000))
            {
                if (ch == '\n' || ch == '\t') { ushort vk = (ushort)(ch == '\n' ? 0x0D : 9); list.Add(Key(vk, false)); list.Add(Key(vk, true)); }
                else foreach (var up in new uint[] { 0, 2 }) { var i = new INPUT { type = 1 }; i.u.ki = new KEYBDINPUT { scan = ch, flags = 4 | up }; list.Add(i); }
                if (list.Count >= 200) { Send(list); list.Clear(); }
            }
            Send(list);
        }

        public static void Pointer(IEnumerable<Dictionary<string, object>> events)
        {
            var o = new List<INPUT>();
            foreach (var e in events.Take(200))
            {
                string t = Json.Str(e, "t"), b = Json.Str(e, "b");
                if (t == "move") o.Add(Mouse(1, Json.Int(e, "x", 3000), Json.Int(e, "y", 3000), 0));
                else if (t == "scroll") o.Add(Mouse(0x800, 0, 0, Json.Int(e, "y", 3000)));
                else if ((t == "down" || t == "up" || t == "click") && (b == "left" || b == "right"))
                {
                    if (t != "up") o.Add(Mouse(b == "left" ? 2u : 8u, 0, 0, 0));
                    if (t != "down") o.Add(Mouse(b == "left" ? 4u : 16u, 0, 0, 0));
                }
            }
            Send(o);
        }

        // ------------------------------------------------------------ open windows
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool LockWorkStation();
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, uint f, StringBuilder s, ref uint n);

        static readonly ConcurrentDictionary<string, string> ExePaths = new ConcurrentDictionary<string, string>();

        static string ProcessPath(IntPtr hwnd)
        {
            uint pid; GetWindowThreadProcessId(hwnd, out pid);
            var h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return "";
            try { var s = new StringBuilder(1024); uint n = 1024; return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : ""; }
            finally { CloseHandle(h); }
        }

        public static List<WinInfo> Windows()
        {
            if (!Real) return new List<WinInfo> {
                new WinInfo { Id = 11, Title = "Lecture notes.docx - Word", App = "WINWORD", Front = true },
                new WinInfo { Id = 12, Title = "main.py - robot - Visual Studio Code", App = "Code" },
                new WinInfo { Id = 13, Title = "YouTube - Google Chrome", App = "chrome" } };
            var found = new List<WinInfo>(); var front = GetForegroundWindow();
            EnumWindows((h, l) =>
            {
                if (!IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero || (GetWindowLongW(h, -20) & 0x80) != 0) return true;
                int cloaked; DwmGetWindowAttribute(h, 14, out cloaked, 4);
                var s = new StringBuilder(400); GetWindowTextW(h, s, 400);
                var title = s.ToString();
                if (cloaked != 0 || title == "" || title == "Program Manager") return true;
                var path = ProcessPath(h); var name = path == "" ? "" : Path.GetFileNameWithoutExtension(path);
                if (name != "") ExePaths[name] = path;
                found.Add(new WinInfo { Id = h.ToInt64(), Title = title, App = name, Front = h == front });
                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static void WindowAction(long id, string action)
        {
            if (!Windows().Any(w => w.Id == id)) throw new Problem("That window has already closed.");
            if (!Real) { Demo("window " + id + " " + action); return; }
            var h = new IntPtr(id);
            if (action == "close") { PostMessageW(h, 0x10, IntPtr.Zero, IntPtr.Zero); return; } // the app can still ask to save
            if (action == "minimize") { ShowWindow(h, 6); return; }
            if (IsIconic(h)) ShowWindow(h, 9);
            if (!SetForegroundWindow(h)) { Press("alt"); SetForegroundWindow(h); } // Windows only lets the last-used program switch windows
        }

        // ------------------------------------------------------------ installed apps and icons
        public static volatile List<AppInfo> Apps = new List<AppInfo>();
        public static readonly ManualResetEvent AppsReady = new ManualResetEvent(false);
        static readonly BlockingCollection<Action> Shell = new BlockingCollection<Action>();
        static readonly ConcurrentDictionary<string, string> Icons = new ConcurrentDictionary<string, string>();

        public static void Start()
        {
            var t = new Thread(() => { foreach (var a in Shell.GetConsumingEnumerable()) try { a(); } catch { } }) { IsBackground = true };
            if (Real) t.SetApartmentState(ApartmentState.STA); // the Windows shell needs this
            t.Start();
            Shell.Add(() => { try { Apps = FindApps(); } finally { AppsReady.Set(); } });
            new Thread(Watch) { IsBackground = true }.Start();
        }

        public static void RefreshApps() { Shell.Add(() => { var a = FindApps(); if (a.Count > 0) Apps = a; }); }

        static object Get(object o, string name, params object[] args)
        {
            return o.GetType().InvokeMember(name, args.Length == 0 ? BindingFlags.GetProperty | BindingFlags.InvokeMethod : BindingFlags.InvokeMethod, null, o, args);
        }

        static List<AppInfo> FindApps()
        {
            var list = new List<AppInfo>();
            if (!Real)
                foreach (var n in "Calculator,Discord,File Explorer,Google Chrome,Notepad,Spotify,Visual Studio Code".Split(',')) list.Add(new AppInfo { Name = n, Id = "demo." + n });
            else
            {
                try
                {
                    var shell = Activator.CreateInstance(System.Type.GetTypeFromProgID("Shell.Application"));
                    var items = Get(Get(shell, "NameSpace", "shell:AppsFolder"), "Items");
                    foreach (var item in (System.Collections.IEnumerable)items)
                        list.Add(new AppInfo { Name = (string)Get(item, "Name"), Id = (string)Get(item, "Path") });
                }
                catch { list.Clear(); }
                if (list.Count == 0) list = AppsFromPowerShell();
            }
            return list.Where(a => !string.IsNullOrEmpty(a.Name) && !string.IsNullOrEmpty(a.Id)).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static List<AppInfo> AppsFromPowerShell()
        {
            var list = new List<AppInfo>();
            try
            {
                var psi = new ProcessStartInfo("powershell", "-NoProfile -Command \"[Console]::OutputEncoding=[Text.Encoding]::UTF8; Get-StartApps | ForEach-Object { $_.Name + [char]9 + $_.AppID }\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
                using (var p = Process.Start(psi))
                {
                    string line;
                    while ((line = p.StandardOutput.ReadLine()) != null) { var f = line.Trim('\uFEFF').Split('\t'); if (f.Length == 2) list.Add(new AppInfo { Name = f[0], Id = f[1] }); }
                }
            }
            catch { }
            return list;
        }

        public static void Launch(string appId) { Start("explorer.exe", "shell:AppsFolder\\" + appId); }
        public static void OpenWeb(string url) { Start(url, null); }

        static void Start(string file, string args)
        {
            if (!Real) { Demo("start " + file + " " + args); return; }
            using (Process.Start(args == null ? new ProcessStartInfo(file) { UseShellExecute = true } : new ProcessStartInfo(file, args) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Normal })) { }
        }

        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr bitmap); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        /// A PNG in base64, or "" when there is none. Only known apps and open programs can be asked for.
        public static string Icon(string reference)
        {
            string cached; if (Icons.TryGetValue(reference ?? "", out cached)) return cached;
            string path = null;
            if ((reference ?? "").StartsWith("app:")) { var id = reference.Substring(4); if (Apps.Any(a => a.Id == id)) path = "shell:AppsFolder\\" + id; }
            else if ((reference ?? "").StartsWith("exe:")) ExePaths.TryGetValue(reference.Substring(4), out path);
            if (path == null) return "";
            if (!Real) return Icons[reference] = DemoIcon(reference);
            string result = null; var done = new ManualResetEvent(false);
            Shell.Add(() => { try { result = ShellIcon(path); } finally { done.Set(); } });
            if (!done.WaitOne(5000)) return "";
            return Icons[reference] = result ?? "";
        }

        static string ShellIcon(string path)
        {
            var iid = typeof(IShellItemImageFactory).GUID; IShellItemImageFactory item; IntPtr hbm;
            SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out item);
            if (item.GetImage(new SIZE { cx = 96, cy = 96 }, 4, out hbm) != 0) return "";
            try
            {
                using (var raw = Image.FromHbitmap(hbm))
                {
                    if (Image.GetPixelFormatSize(raw.PixelFormat) < 32) return Png(raw);
                    var data = raw.LockBits(new Rectangle(0, 0, raw.Width, raw.Height), ImageLockMode.ReadOnly, raw.PixelFormat);
                    try
                    {
                        bool alpha = false;
                        for (int y = 0; y < data.Height && !alpha; y++) for (int x = 0; x < data.Width && !alpha; x++) alpha = Marshal.ReadByte(data.Scan0, y * data.Stride + x * 4 + 3) != 0;
                        using (var view = new Bitmap(data.Width, data.Height, data.Stride, alpha ? PixelFormat.Format32bppPArgb : PixelFormat.Format32bppRgb, data.Scan0)) return Png(view);
                    }
                    finally { raw.UnlockBits(data); }
                }
            }
            finally { DeleteObject(hbm); }
        }

        static string Png(Image src)
        {
            using (var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            using (var ms = new MemoryStream())
            {
                using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height);
                b.Save(ms, ImageFormat.Png);
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        static string DemoIcon(string s)
        {
            using (var b = new Bitmap(96, 96, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) using (var br = new SolidBrush(Color.FromArgb(255, 60 + s.Length * 47 % 160, 60 + s.Length * 91 % 160, 60 + s.Length * 29 % 160))) g.FillEllipse(br, 6, 6, 84, 84);
                return Png(b);
            }
        }

        // ------------------------------------------------------------ volume
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
            [PreserveSig] int GetChannelCount(out uint n); [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid ctx);
            [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid ctx); [PreserveSig] int GetMasterVolumeLevel(out float db);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float v); [PreserveSig] int SetChannelVolumeLevel(uint c, float db, ref Guid ctx);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float v, ref Guid ctx); [PreserveSig] int GetChannelVolumeLevel(uint c, out float db);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
        }

        static int demoVolume = 42; static bool demoMute;

        static T Audio<T>(Func<IAudioEndpointVolume, T> use)
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDevice dev; object o;
            if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0) throw new Problem("No speakers or headphones found on the PC.");
            var iid = typeof(IAudioEndpointVolume).GUID;
            if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) throw new Problem("Windows didn't let me change the volume.");
            return use((IAudioEndpointVolume)o);
        }

        /// Volume 0 to 100, or -1 when there is no sound device.
        public static int Volume(out bool muted)
        {
            muted = demoMute; if (!Real) return demoVolume;
            try
            {
                bool m = false;
                int v = Audio(a => { float f; a.GetMasterVolumeLevelScalar(out f); a.GetMute(out m); return (int)Math.Round(f * 100); });
                muted = m; return v;
            }
            catch { muted = false; return -1; }
        }

        public static void SetVolume(int v)
        {
            v = Math.Max(0, Math.Min(100, v)); if (!Real) { demoVolume = v; return; }
            var g = Guid.Empty; Audio(a => a.SetMasterVolumeLevelScalar(v / 100f, ref g));
        }

        public static void SetMute(bool on) { if (!Real) { demoMute = on; return; } var g = Guid.Empty; Audio(a => a.SetMute(on, ref g)); }

        // ------------------------------------------------------------ status: processor, memory, battery, brightness
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [StructLayout(LayoutKind.Sequential)] struct MEMORYSTATUSEX { public uint len, load; public ulong a, b, c, d, e, f, g; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
        public static volatile int Cpu, Ram, Brightness = -1;

        static void Watch()
        {
            if (!Real) { Cpu = 23; Ram = 61; Brightness = 70; return; }
            long i0, k0, u0; GetSystemTimes(out i0, out k0, out u0);
            for (int n = 0; ; n++)
            {
                if (n % 5 == 0) try { Brightness = ReadBrightness(); } catch { Brightness = -1; }
                Thread.Sleep(2000);
                long i, k, u; GetSystemTimes(out i, out k, out u);
                long total = k - k0 + u - u0; if (total > 0) Cpu = (int)Math.Max(0, 100 - (i - i0) * 100 / total);
                i0 = i; k0 = k; u0 = u;
                var m = new MEMORYSTATUSEX(); m.len = (uint)Marshal.SizeOf(m); if (GlobalMemoryStatusEx(ref m)) Ram = (int)m.load;
            }
        }

        static int ReadBrightness()
        {
            using (var s = new System.Management.ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                foreach (System.Management.ManagementObject o in s.Get()) return Convert.ToInt32(o["CurrentBrightness"]);
            return -1;
        }

        public static void SetBrightness(int v)
        {
            v = Math.Max(5, Math.Min(100, v)); if (!Real) { Brightness = v; return; }
            try
            {
                using (var s = new System.Management.ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
                    foreach (System.Management.ManagementObject o in s.Get()) { o.InvokeMethod("WmiSetBrightness", new object[] { 1u, (byte)v }); Brightness = v; return; }
            }
            catch { }
            throw new Problem("This screen's brightness can't be changed from here.");
        }

        public static int Battery(out bool charging)
        {
            charging = true; if (!Real) return 84;
            var p = SystemInformation.PowerStatus; charging = p.PowerLineStatus == PowerLineStatus.Online;
            return (p.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 || p.BatteryLifePercent > 1 ? -1 : (int)Math.Round(p.BatteryLifePercent * 100);
        }

        public static void Power(string action)
        {
            if (!new[] { "lock", "sleep", "shutdown", "restart", "cancel" }.Contains(action)) throw new Problem("Unknown action.");
            if (!Real) { Demo("power " + action); return; }
            if (action == "lock") { LockWorkStation(); return; }
            if (action == "sleep") { new Thread(() => { Thread.Sleep(1000); Application.SetSuspendState(PowerState.Suspend, false, false); }) { IsBackground = true }.Start(); return; }
            using (Process.Start(new ProcessStartInfo("shutdown", action == "shutdown" ? "/s /t 20" : action == "restart" ? "/r /t 20" : "/a") { UseShellExecute = false, CreateNoWindow = true })) { }
        }
    }
}
