using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PanelApp
{
    /// Colours, type, icons and drawing helpers shared by every control.
    static class Look
    {
        public static readonly Color Black = Color.Black, Card = Hex(0x17181B), Up = Hex(0x26282D), Over = Hex(0x34373E), Line = Hex(0x2A2C31), Ink = Hex(0xF3F4F6), Soft = Hex(0x969AA3), Ok = Hex(0x5FE0A2), Hot = Hex(0xFF7D86), Focus = Hex(0x8FA6FF);
        static readonly Color[] Glow = { Hex(0x5476FF), Hex(0xFF7092), Hex(0xFFBE5C), Hex(0xD6FAE8) };
        public static Color Hex(int v) { return Color.FromArgb(255, v >> 16 & 255, v >> 8 & 255, v & 255); }
        public static float Scale = 1;
        public static int S(double v) { return (int)Math.Round(v * Scale); }

        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        static readonly string Text = Pick("Segoe UI Variable Text", "Segoe UI"), Strong = Pick("Segoe UI Variable Text Semibold", "Segoe UI Semibold"), Thin = Pick("Segoe UI Variable Display Light", "Segoe UI Light");
        static string Pick(params string[] names)
        {
            foreach (var n in names) try { using (var f = new FontFamily(n)) if (f.Name == n) return n; } catch (ArgumentException) { }
            return "Segoe UI";
        }
        public static Font F(float size) { return Get(Text, size); }
        public static Font Bold(float size) { return Get(Strong, size); }
        public static Font Light(float size) { return Get(Thin, size); }
        static Font Get(string family, float size) { Font f; var k = family + size; if (!fonts.TryGetValue(k, out f)) fonts[k] = f = new Font(family, size * Scale * 4 / 3, FontStyle.Regular, GraphicsUnit.Pixel); return f; }

        public static GraphicsPath Round(RectangleF r, float d)
        {
            d = Math.Min(d * 2, Math.Min(r.Width, r.Height)); var p = new GraphicsPath(); if (d < 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Fill(Graphics g, Color c, RectangleF r, float rad) { using (var b = new SolidBrush(c)) using (var p = Round(r, rad)) g.FillPath(b, p); }
        public static void Ring(Graphics g, Color c, RectangleF r, float rad, float w) { using (var n = new Pen(c, w)) using (var p = Round(r, rad)) g.DrawPath(n, p); }
        public static LinearGradientBrush Gradient(RectangleF r)
        {
            var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.Black, Color.White, LinearGradientMode.Vertical);
            b.InterpolationColors = new ColorBlend { Colors = Glow.Reverse().ToArray(), Positions = new[] { 0f, .22f, .58f, 1f } }; return b;
        }
        public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
        public static void Write(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags flags) { TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.NoPrefix); }
        public const TextFormatFlags Mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis, LeftMid = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

        // One white sheet of icons, tinted as needed. The phone uses the same drawings.
        static readonly string[] names = new StreamReader(Resource("icons.txt")).ReadToEnd().Trim().Split(' ');
        static readonly Bitmap sheet = new Bitmap(Resource("icons.png"));
        public static Stream Resource(string n) { return typeof(Look).Assembly.GetManifestResourceStream(n); }
        static readonly Dictionary<string, Bitmap> tinted = new Dictionary<string, Bitmap>();
        public static void Icon(Graphics g, string name, Color c, RectangleF r)
        {
            int i = Array.IndexOf(names, name), n = Math.Max(1, (int)Math.Round(r.Width)); if (i < 0) i = Array.IndexOf(names, "keyboard");
            Bitmap b; var k = i + "/" + c.ToArgb() + "/" + n;
            if (!tinted.TryGetValue(k, out b)) tinted[k] = b = Tint(i, c, n);
            g.DrawImage(b, new Rectangle((int)Math.Round(r.X), (int)Math.Round(r.Y), n, n));
        }
        static Bitmap Tint(int i, Color c, int n)
        {
            var o = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            using (var one = sheet.Clone(new Rectangle(i % 10 * 96, i / 10 * 96, 96, 96), PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(o)) { Smooth(g); g.DrawImage(one, new Rectangle(0, 0, n, n)); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) o.SetPixel(x, y, Color.FromArgb(o.GetPixel(x, y).A, c));
            return o;
        }

        public static readonly string[] Pickable = "keyboard copy paste cut undo redo save search snip swap window desktop globe home folder star bolt code mic camera sound play next lock".Split(' ');
        public static readonly string[] Colors = { "plain", "orange", "green", "blue", "light" };
        public static Color TileColor(string name) { return name == "orange" ? Hex(0xBF4A2E) : name == "green" ? Hex(0x22705A) : name == "blue" ? Hex(0x3A5FD0) : name == "light" ? Ink : Up; }
        static readonly Dictionary<string, string> auto = "ctrl+c=copy,ctrl+v=paste,ctrl+x=cut,ctrl+z=undo,ctrl+y=redo,ctrl+shift+z=redo,ctrl+s=save,ctrl+f=search,win+s=search,win+shift+s=snip,alt+tab=swap,win+tab=window,win+d=desktop,win+e=folder,win+l=lock,ctrl+t=plus,alt+f4=close,ctrl+w=close,f5=restart,ctrl+r=restart,win+h=mic,left=left,right=right,up=up,down=down"
            .Split(',').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);
        public static string TileIcon(Tile t) { string i; return !string.IsNullOrEmpty(t.icon) ? t.icon : t.type == "web" ? "globe" : t.type == "keys" && auto.TryGetValue(t.value ?? "", out i) ? i : "keyboard"; }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        public static void DarkTitle(Form f)
        {
            if (!Pc.Real) return; int on = 1, black = 0;
            try { if (DwmSetWindowAttribute(f.Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref on, 4); DwmSetWindowAttribute(f.Handle, 35, ref black, 4); } catch { }
        }

        // Real app icons, fetched in the background and kept.
        static readonly Dictionary<string, Image> apps = new Dictionary<string, Image>();
        static readonly System.Collections.Concurrent.BlockingCollection<KeyValuePair<string, Control>> queue = new System.Collections.Concurrent.BlockingCollection<KeyValuePair<string, Control>>();
        static bool fetching;
        public static Image AppIcon(string id, Control asker)
        {
            Image i; if (apps.TryGetValue(id, out i)) return i;
            apps[id] = null; queue.Add(new KeyValuePair<string, Control>(id, asker));
            if (!fetching) { fetching = true; new Thread(Fetch) { IsBackground = true }.Start(); }
            return null;
        }
        static void Fetch()
        {
            foreach (var job in queue.GetConsumingEnumerable())
                try
                {
                    Pc.AppsReady.WaitOne(8000); var png = Pc.Icon("app:" + job.Key); if (png == "") continue;
                    var img = Image.FromStream(new MemoryStream(Convert.FromBase64String(png))); var id = job.Key; var c = job.Value;
                    var main = Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null; if (main == null) continue;
                    main.BeginInvoke(new Action(() => { apps[id] = img; if (!c.IsDisposed) c.Invalidate(); main.Invalidate(true); }));
                }
                catch { }
        }
    }
}
