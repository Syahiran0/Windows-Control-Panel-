using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PanelApp
{
    static class Look
    {
        public static readonly Color Body = Hex(0xE4E0D5), Well = Hex(0xD3CEC0), Cap = Hex(0xFAF8F1), Edge = Hex(0xA8A291), Ink = Hex(0x23262A), Soft = Hex(0x5C5A50), Hot = Hex(0xC43F16), HotEdge = Hex(0x8A2A0C), Ok = Hex(0x2C7A4B), RailSoft = Hex(0xB9B5A8);
        static Color Hex(int v) { return Color.FromArgb(255, v >> 16 & 255, v >> 8 & 255, v & 255); }
        public static float Scale = 1;
        public static int S(int v) { return (int)Math.Round(v * Scale); }
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public static Font F(float size, bool bold = false, string family = "Segoe UI")
        {
            var k = family + size + bold; Font f; if (fonts.TryGetValue(k, out f)) return f;
            return fonts[k] = new Font(family, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
        }
        public static GraphicsPath Round(RectangleF r, float d)
        {
            var p = new GraphicsPath(); d *= 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Fill(Graphics g, Color c, RectangleF r, float rad) { using (var b = new SolidBrush(c)) using (var p = Round(r, rad)) g.FillPath(b, p); }
    }

    /// A keyboard-style key, the same look as the buttons on the phone.
    class KeyButton : Button
    {
        public bool Hot; bool down;
        public KeyButton(string text) { Text = text; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Font = Look.F(10, true); Cursor = Cursors.Hand; }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Look.S(4), o = down ? Look.S(3) : 0;
            Look.Fill(g, Hot ? Look.HotEdge : Look.Edge, new RectangleF(1, d, Width - 2, Height - d - 1), Look.S(7));
            var r = new Rectangle(1, 1 + o, Width - 2, Height - d - 2);
            Look.Fill(g, Hot ? Look.Hot : Look.Cap, r, Look.S(7));
            if (Focused && ShowFocusCues) using (var p = new Pen(Hot ? Color.White : Look.Hot, 2)) using (var q = Look.Round(RectangleF.Inflate(r, -4, -4), Look.S(4))) g.DrawPath(p, q);
            TextRenderer.DrawText(g, Text, Font, r, Hot ? Color.White : Look.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    class NavButton : RadioButton
    {
        readonly string glyph;
        public NavButton(string text, string glyph) { Text = text; this.glyph = glyph; Appearance = Appearance.Button; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Font = Look.F(11, true); Cursor = Cursors.Hand; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Look.Ink); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Checked) Look.Fill(g, Color.FromArgb(255, 62, 66, 72), new RectangleF(0, 0, Width - 1, Height - 1), Look.S(8));
            if (Focused && ShowFocusCues) using (var p = new Pen(Look.RailSoft)) using (var q = Look.Round(new RectangleF(2, 2, Width - 5, Height - 5), Look.S(6))) g.DrawPath(p, q);
            var c = Checked ? Color.White : Look.RailSoft;
            TextRenderer.DrawText(g, glyph, Look.F(13, false, "Segoe MDL2 Assets"), new Rectangle(Look.S(12), 0, Look.S(26), Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Look.S(46), 0, Width - Look.S(46), Height), c, TextFormatFlags.VerticalCenter);
        }
    }

    class Toggle : CheckBox
    {
        readonly string detail;
        public Toggle(string text, string detail, bool on) { Text = text; this.detail = detail; Checked = on; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; AccessibleDescription = detail; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; int w = Look.S(46), h = Look.S(26), x = Width - w - Look.S(4), y = (Height - h) / 2;
            TextRenderer.DrawText(g, Text, Look.F(11, true), new Rectangle(0, Look.S(8), x - 10, Look.S(24)), Look.Ink, TextFormatFlags.Left);
            TextRenderer.DrawText(g, detail, Look.F(9.5f), new Rectangle(0, Look.S(32), x - 10, Look.S(22)), Look.Soft, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            Look.Fill(g, Checked ? Look.Ok : Look.Edge, new RectangleF(x, y, w, h), h / 2f - .5f);
            int k = h - Look.S(6); using (var b = new SolidBrush(Look.Cap)) g.FillEllipse(b, Checked ? x + w - k - Look.S(3) : x + Look.S(3), y + Look.S(3), k, k);
            if (Focused && ShowFocusCues) using (var p = new Pen(Look.Hot, 2)) using (var q = Look.Round(new RectangleF(x - 3, y - 3, w + 6, h + 6), h / 2f + 2)) g.DrawPath(p, q);
            using (var p = new Pen(Look.Well)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    class QrView : Control
    {
        bool[,] code; string text;
        public QrView() { DoubleBuffered = true; AccessibleName = "QR code to scan with your phone"; }
        public void Display(string t) { if (t == text) return; text = t; code = t == null ? null : Qr.Encode(t); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            Look.Fill(g, Look.Edge, new RectangleF(0, Look.S(8), Width - 1, Height - Look.S(8) - 1), Look.S(12));
            Look.Fill(g, Color.White, new RectangleF(0, 0, Width - 1, Height - Look.S(7)), Look.S(12));
            if (code == null) { TextRenderer.DrawText(g, "No network yet.\nConnect the phone with a cable,\nBluetooth or Wi-Fi.", Look.F(10.5f), new Rectangle(0, 0, Width, Height), Look.Soft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
            g.SmoothingMode = SmoothingMode.None; int n = code.GetLength(0), m = Math.Min(Width, Height - Look.S(7)) / (n + 8), x0 = (Width - m * n) / 2, y0 = (Height - Look.S(7) - m * n) / 2;
            for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) if (code[x, y]) g.FillRectangle(Brushes.Black, x0 + x * m, y0 + y * m, m, m);
        }
    }

    class Net { public string Label, Ip; public int Rank; }

    class MainForm : Form
    {
        readonly Panel content = new Panel(); readonly Panel[] pages = new Panel[3]; readonly NavButton[] nav = new NavButton[3];
        readonly QrView qr = new QrView(); readonly Panel picks = new Panel(); readonly Panel phones = new Panel();
        readonly Label status = new Label(); readonly KeyButton pause = new KeyButton("Pause control");
        readonly NotifyIcon tray = new NotifyIcon(); readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 3000 };
        string chosen, picksKey, phonesKey; bool quitting; readonly bool startHidden; bool hinted;
        static int S(int v) { return Look.S(v); }

        public MainForm(bool hidden)
        {
            startHidden = hidden; Text = "PC Control Panel"; AutoScaleMode = AutoScaleMode.None; BackColor = Look.Body; ForeColor = Look.Ink; Font = Look.F(10.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(900), S(600));
            using (var s = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico")) Icon = new Icon(s);
            var rail = new Panel { BackColor = Look.Ink, Bounds = new Rectangle(0, 0, S(212), S(600)) }; Controls.Add(rail);
            content.Bounds = new Rectangle(S(212), 0, S(688), S(600)); Controls.Add(content);
            rail.Controls.Add(new Label { Text = "PC Control\nPanel", ForeColor = Color.White, Font = Look.F(16, true), Bounds = new Rectangle(S(20), S(26), S(180), S(70)) });
            string[] names = { "Connect", "Phones", "Settings" }, glyphs = { "\uED14", "\uE8EA", "\uE713" };
            for (int i = 0; i < 3; i++)
            {
                int n = i; pages[i] = new Panel { Dock = DockStyle.Fill, Visible = false }; content.Controls.Add(pages[i]);
                nav[i] = new NavButton(names[i], glyphs[i]) { Bounds = new Rectangle(S(12), S(116 + i * 50), S(188), S(44)) };
                nav[i].CheckedChanged += (a, b) => { pages[n].Visible = nav[n].Checked; Refresh2(); }; rail.Controls.Add(nav[i]);
            }
            status.ForeColor = Look.RailSoft; status.Font = Look.F(9.5f); status.Bounds = new Rectangle(S(20), S(476), S(180), S(46)); rail.Controls.Add(status);
            pause.Bounds = new Rectangle(S(16), S(534), S(180), S(46)); pause.Click += (a, b) => Pause(!Store.Paused); rail.Controls.Add(pause);
            BuildConnect(); BuildPhones(); BuildSettings(); nav[0].Checked = true;

            tray.Icon = new Icon(Icon, SystemInformation.SmallIconSize); tray.Text = "PC Control Panel"; tray.DoubleClick += (a, b) => Open();
            var menu = new ContextMenuStrip(); menu.Items.Add("Open", null, (a, b) => Open()); var pi = menu.Items.Add("Pause control", null, (a, b) => Pause(!Store.Paused));
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Quit", null, (a, b) => Quit());
            menu.Opening += (a, b) => pi.Text = Store.Paused ? "Resume control" : "Pause control"; tray.ContextMenuStrip = menu; tray.Visible = true;
            timer.Tick += (a, b) => Refresh2(); timer.Start(); Server.Changed += () => Ui(Refresh2); Server.AskToAllow = Ask;
        }

        void Ui(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { } }
        protected override void SetVisibleCore(bool v) { if (startHidden && !IsHandleCreated) { CreateHandle(); v = false; } base.SetVisibleCore(v); }
        public void Open() { Show(); WindowState = FormWindowState.Normal; TopMost = true; TopMost = false; Activate(); Refresh2(); }
        public void Quit() { quitting = true; tray.Visible = false; Store.Save(); Application.Exit(); }
        void Pause(bool on) { Store.Paused = on; Refresh2(); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; Hide();
                if (!hinted) { hinted = true; tray.ShowBalloonTip(4000, "Still running", "Your phone can keep controlling this PC. Right-click the icon here to quit.", ToolTipIcon.None); }
            }
            else tray.Visible = false;
            base.OnFormClosing(e);
        }

        static Label Head(Panel p, string t) { var l = new Label { Text = t, Font = Look.F(20, true), Bounds = new Rectangle(S(36), S(26), S(620), S(44)) }; p.Controls.Add(l); return l; }
        static Label Para(Panel p, string t, int x, int y, int w, int h) { var l = new Label { Text = t, Bounds = new Rectangle(S(x), S(y), S(w), S(h)), ForeColor = Look.Ink }; p.Controls.Add(l); return l; }

        void BuildConnect()
        {
            var p = pages[0]; Head(p, "Connect your phone");
            qr.Bounds = new Rectangle(S(36), S(88), S(280), S(287)); p.Controls.Add(qr);
            picks.Bounds = new Rectangle(S(36), S(394), S(280), S(190)); p.Controls.Add(picks);
            Para(p, "1.  Scan the code with the iPhone camera and open it in Safari.", 350, 88, 310, 46);
            Para(p, "2.  Click Allow here on the PC.", 350, 140, 310, 26);
            Para(p, "3.  In Safari, tap Share, then Add to Home Screen.", 350, 172, 310, 46);
            var steps = new[] {
                "USB cable: turn on Personal Hotspot on the iPhone, plug it in and tap Trust. Windows needs the Apple Devices app.",
                "Bluetooth: turn on Personal Hotspot and pair the iPhone. In Devices and Printers, right-click it, then Connect using, Access point.",
                "Wi-Fi: put the PC and phone on the same Wi-Fi. Use this if the iPhone has no SIM." };
            int[] y = { 236, 304, 390 }, h = { 66, 84, 48 };
            for (int i = 0; i < 3; i++) Para(p, steps[i], 350, y[i], 310, h[i]).ForeColor = Look.Soft;
            Para(p, "Page won't open on the phone? Windows Firewall may be blocking this app.", 350, 456, 310, 46).ForeColor = Look.Soft;
            var fw = new KeyButton("Open Firewall settings") { Bounds = new Rectangle(S(350), S(510), S(210), S(44)) };
            fw.Click += (a, b) => { try { Process.Start("firewall.cpl"); } catch { } }; p.Controls.Add(fw);
        }

        void BuildPhones()
        {
            Head(pages[1], "Allowed phones"); Para(pages[1], "Only these phones can control this PC. Remove one and it stops working straight away.", 36, 76, 620, 28).ForeColor = Look.Soft;
            phones.Bounds = new Rectangle(S(36), S(120), S(630), S(460)); phones.AutoScroll = true; pages[1].Controls.Add(phones);
        }

        void BuildSettings()
        {
            var p = pages[2]; Head(p, "Settings");
            var items = new[] {
                new Toggle("Start with Windows", "The panel is ready whenever the PC is on.", AutoStart),
                new Toggle("Mouse, keyboard and shortcuts", "Phones can move the mouse, type and press shortcut keys.", Store.AllowInput),
                new Toggle("Power controls", "Phones can sleep, restart and shut down this PC. Locking always works.", Store.AllowPower) };
            items[0].CheckedChanged += (a, b) => AutoStart = items[0].Checked;
            items[1].CheckedChanged += (a, b) => { Store.AllowInput = items[1].Checked; Store.Save(); };
            items[2].CheckedChanged += (a, b) => { Store.AllowPower = items[2].Checked; Store.Save(); };
            for (int i = 0; i < 3; i++) { items[i].Bounds = new Rectangle(S(36), S(84 + i * 68), S(616), S(64)); p.Controls.Add(items[i]); }
            var r = new KeyButton("Refresh app list") { Bounds = new Rectangle(S(36), S(312), S(180), S(44)) }; r.Click += (a, b) => Pc.RefreshApps(); p.Controls.Add(r);
            Para(p, "Use this after installing a new app, so the phone can find it.", 232, 322, 420, 28).ForeColor = Look.Soft;
            Para(p, "Version " + Application.ProductVersion, 36, 552, 300, 26).ForeColor = Look.Soft;
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static bool AutoStart
        {
            get { try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("PC Control Panel") != null; } catch { return false; } }
            set { try { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("PC Control Panel", "\"" + Application.ExecutablePath + "\" --hidden"); else k.DeleteValue("PC Control Panel", false); } catch { } }
        }

        static List<Net> Networks()
        {
            var list = new List<Net>();
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                try
                {
                    var d = (n.Description + " " + n.Name).ToLowerInvariant();
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var ip = n.GetIPProperties().UnicastAddresses.Select(a => a.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.ToString().StartsWith("169.254."));
                    if (ip == null) continue; var s = ip.ToString();
                    if (d.Contains("apple")) list.Add(new Net { Label = "USB cable", Ip = s, Rank = 0 });
                    else if (d.Contains("bluetooth")) list.Add(new Net { Label = "Bluetooth", Ip = s, Rank = 1 });
                    else if (s.StartsWith("192.168.137.")) list.Add(new Net { Label = "This PC's hotspot", Ip = s, Rank = 3 });
                    else if (new[] { "vethernet", "hyper-v", "vmware", "virtualbox", "vpn", "wsl", "tap-", "tailscale", "wireguard", "npcap" }.Any(d.Contains)) continue;
                    else if (s.StartsWith("172.20.10.")) list.Add(new Net { Label = "iPhone hotspot", Ip = s, Rank = 2 });
                    else list.Add(new Net { Label = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Same Wi-Fi" : "Same network", Ip = s, Rank = 4 });
                }
                catch { }
            return list.OrderBy(x => x.Rank).Take(3).ToList();
        }

        void Refresh2()
        {
            List<Device> devs; lock (Store.Lock) devs = Store.Devices.ToList();
            int live = devs.Count(d => DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15));
            status.Text = Store.Paused ? "Paused. Phones can't\ncontrol this PC." : live == 0 ? "Ready. No phone\nconnected." : live == 1 ? "1 phone connected" : live + " phones connected";
            pause.Text = Store.Paused ? "Resume control" : "Pause control"; pause.Hot = Store.Paused; pause.Invalidate();
            if (!Visible) return;
            if (pages[0].Visible)
            {
                var nets = Networks(); var cur = nets.FirstOrDefault(n => n.Ip == chosen) ?? nets.FirstOrDefault();
                qr.Display(cur == null ? null : "http://" + cur.Ip + ":" + Server.Port + "/#n=" + Crypto.B64(Server.CurrentPairing().Secret));
                var key = string.Join(",", nets.Select(n => n.Label + n.Ip)) + "|" + (cur == null ? "" : cur.Ip);
                if (key != picksKey)
                {
                    picksKey = key; Clear(picks); int y = 0;
                    foreach (var n in nets)
                    {
                        var net = n; var b = new RadioButton { Text = n.Label + "   " + n.Ip, Checked = n == cur, Bounds = new Rectangle(S(4), S(y), S(272), S(34)), Font = Look.F(10.5f, n == cur), Cursor = Cursors.Hand };
                        b.Click += (a, c) => { chosen = net.Ip; Refresh2(); }; picks.Controls.Add(b); y += 36;
                    }
                }
            }
            if (pages[1].Visible)
            {
                var key = string.Join("|", devs.Select(d => d.Id + (DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15)))); if (key == phonesKey) return;
                phonesKey = key; Clear(phones); int y = 0;
                if (devs.Count == 0) phones.Controls.Add(new Label { Text = "No phones yet. Open Connect and scan the code.", Bounds = new Rectangle(0, S(8), S(600), S(30)) });
                foreach (var d in devs)
                {
                    var dev = d; bool on = DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15); var row = new Panel { Bounds = new Rectangle(0, S(y), S(606), S(68)) };
                    row.Controls.Add(new Label { Text = d.Name, Font = Look.F(12, true), Bounds = new Rectangle(0, S(8), S(400), S(26)) });
                    row.Controls.Add(new Label { Text = (on ? "Connected now" : "Not connected") + ".  Added " + d.Added.ToLocalTime().ToString("d MMMM yyyy, HH:mm"), ForeColor = on ? Look.Ok : Look.Soft, Bounds = new Rectangle(0, S(35), S(440), S(24)) });
                    var b = new KeyButton("Remove") { Bounds = new Rectangle(S(490), S(12), S(112), S(42)) };
                    b.Click += (a, c) => { lock (Store.Lock) Store.Devices.Remove(dev); Store.Save(); phonesKey = null; Refresh2(); };
                    row.Controls.Add(b); phones.Controls.Add(row); y += 74;
                }
            }
        }

        static void Clear(Control c) { var old = c.Controls.Cast<Control>().ToArray(); c.Controls.Clear(); foreach (var o in old) o.Dispose(); }

        bool Ask(string name, string ip)
        {
            bool yes = false; var done = new ManualResetEvent(false);
            Ui(() => { try { using (var f = new AskForm(name, ip, Icon)) yes = f.ShowDialog() == DialogResult.Yes; } finally { done.Set(); } });
            return done.WaitOne(130000) && yes;
        }
    }

    class AskForm : Form
    {
        public AskForm(string name, string ip, Icon icon)
        {
            Func<int, int> S = Look.S; Text = "PC Control Panel"; Icon = icon; AutoScaleMode = AutoScaleMode.None; BackColor = Look.Body; ForeColor = Look.Ink; Font = Look.F(10.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; TopMost = true; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(440), S(222));
            Controls.Add(new Label { Text = "Allow this " + name + "?", Font = Look.F(16, true), Bounds = new Rectangle(S(26), S(22), S(390), S(38)) });
            Controls.Add(new Label { Text = "It will be able to open apps, type and use the mouse on this PC. Only allow it if you just scanned the code.\nAddress: " + ip, Bounds = new Rectangle(S(26), S(66), S(390), S(76)) });
            var no = new KeyButton("Block") { DialogResult = DialogResult.No, Bounds = new Rectangle(S(26), S(156), S(186), S(48)) }; var yes = new KeyButton("Allow") { Hot = true, DialogResult = DialogResult.Yes, Bounds = new Rectangle(S(226), S(156), S(188), S(48)) };
            Controls.Add(no); Controls.Add(yes); CancelButton = no; ActiveControl = no;
            var t = new System.Windows.Forms.Timer { Interval = 120000 }; t.Tick += (a, b) => { DialogResult = DialogResult.No; }; t.Start(); Disposed += (a, b) => t.Dispose();
        }
    }
}
