using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PanelApp
{
    class Net { public string Label, Ip; public int Rank; }

    class MainForm : Form
    {
        readonly Panel[] pages = new Panel[3]; readonly NavButton[] nav = new NavButton[3]; readonly QrView qr = new QrView(); readonly Panel picks = new Panel(), phones = new Panel();
        readonly Label status = new Label(), title = new Label(), volText = new Label(), brightText = new Label(); readonly Key pause = new Key("Pause control", "pause"), mute = new Key("", "sound");
        readonly Fader volume = new Fader("Volume"), bright = new Fader("Screen brightness") { Min = 5 }; readonly StatusView meters = new StatusView(); readonly DeckGrid deck = new DeckGrid(); Card brightCard, deckCard; Key add;
        readonly NotifyIcon tray = new NotifyIcon(); readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };
        string chosen, picksKey, phonesKey; bool quitting, muted, hinted; readonly bool startHidden; int ticks, wantBright = -1; bool settingBright; List<Net> nets = new List<Net>();
        static int S(int v) { return Look.S(v); }

        public MainForm(bool hidden)
        {
            MoveAutoStart(); startHidden = hidden; Text = "Kommand"; AutoScaleMode = AutoScaleMode.None; BackColor = Look.Black; ForeColor = Look.Ink; Font = Look.F(10.5f); DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(1080), S(664)); Icon = new Icon(Look.Resource("app.ico"));
            var logo = new Icon(Look.Resource("app.ico"), 64, 64).ToBitmap(); Controls.Add(new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(S(24), S(24), S(44), S(44)), AccessibleName = "Kommand" });
            string[] names = { "Panel", "Phones", "Settings" }, glyphs = { "grid", "phone", "settings" };
            for (int i = 0; i < 3; i++)
            {
                int n = i; pages[i] = new Panel { Visible = false, Bounds = new Rectangle(S(92), S(92), S(988), S(572)) }; Controls.Add(pages[i]);
                nav[i] = new NavButton(names[i], glyphs[i]) { Bounds = new Rectangle(S(12), S(100 + i * 74), S(68), S(66)) }; nav[i].CheckedChanged += (a, b) => { pages[n].Visible = nav[n].Checked; Refresh2(); }; Controls.Add(nav[i]);
            }
            title.Text = Environment.MachineName; title.Font = Look.Bold(20); title.UseMnemonic = false; title.Bounds = new Rectangle(S(104), S(18), S(560), S(38)); Controls.Add(title);
            status.Font = Look.F(10); status.ForeColor = Look.Soft; status.Bounds = new Rectangle(S(107), S(56), S(560), S(24)); Controls.Add(status);
            pause.Rest = Look.Card; pause.At(876, 24, 180, 46); pause.Click += (a, b) => Pause(!Store.Paused); Controls.Add(pause);
            BuildPanel(); BuildPhones(); BuildSettings(); nav[0].Checked = true;

            tray.Icon = new Icon(Icon, SystemInformation.SmallIconSize); tray.Text = "Kommand"; tray.DoubleClick += (a, b) => Open();
            var menu = new ContextMenuStrip(); menu.Items.Add("Open", null, (a, b) => Open()); var pi = menu.Items.Add("Pause control", null, (a, b) => Pause(!Store.Paused));
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Quit", null, (a, b) => Quit());
            menu.Opening += (a, b) => pi.Text = Store.Paused ? "Resume control" : "Pause control"; tray.ContextMenuStrip = menu; tray.Visible = true;
            timer.Tick += (a, b) => { ticks++; Refresh2(); }; timer.Start(); Server.Changed += () => Ui(Refresh2); Server.AskToAllow = Ask;
        }

        void Ui(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Look.DarkTitle(this); }
        protected override void OnShown(EventArgs e) { base.OnShown(e); Refresh2(); }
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

        static Label Say(Control p, string t, Font f, Color c, int x, int y, int w, int h) { var l = new Label { Text = t, Font = f, ForeColor = c, BackColor = p.BackColor, UseMnemonic = false, Bounds = new Rectangle(S(x), S(y), S(w), S(h)) }; p.Controls.Add(l); return l; }
        static void Safe(Action a) { try { a(); } catch (Exception) { } } // a missing sound device or screen must not close the app

        Card FaderCard(Panel p, int x, string name, Label value, Fader f)
        {
            var c = new Card(x, 0, 124, 548); p.Controls.Add(c); Say(c, name, Look.F(10), Look.Soft, 18, 18, 100, 22);
            value.Font = Look.Light(26); value.ForeColor = Look.Ink; value.BackColor = Look.Card; value.Bounds = new Rectangle(S(12), S(40), S(108), S(48)); c.Controls.Add(value);
            f.Bounds = new Rectangle(S(16), S(98), S(92), S(370)); c.Controls.Add(f); return c;
        }

        void BuildPanel()
        {
            var p = pages[0]; var v = FaderCard(p, 12, "Volume", volText, volume); volume.Moved += n => { volText.Text = n.ToString(); Safe(() => Pc.SetVolume(n)); };
            mute.At(16, 482, 92, 48); mute.AccessibleName = "Mute"; mute.Click += (a, b) => { muted = !muted; Safe(() => Pc.SetMute(muted)); Refresh2(); }; v.Controls.Add(mute);
            brightCard = FaderCard(p, 148, "Brightness", brightText, bright); bright.Height = S(432); bright.Moved += SetBright;

            deckCard = new Card(284, 0, 448, 548); p.Controls.Add(deckCard); Say(deckCard, "Phone buttons", Look.Bold(12), Look.Ink, 18, 15, 250, 26); Say(deckCard, "Click to change, drag to move", Look.F(9.5f), Look.Soft, 18, 41, 280, 22);
            add = new Key("Add", "plus"); add.Click += (a, b) => Edit(null); deckCard.Controls.Add(add); deckCard.Controls.Add(deck);
            deck.Picked += Edit; deck.Dropped += (t, by) => { try { Server.Do("edit", new Dictionary<string, object> { { "id", t.id }, { "move", by } }); } catch (Problem) { } Refresh2(); };

            var s = new Card(744, 0, 220, 212); p.Controls.Add(s); meters.Bounds = new Rectangle(S(18), S(12), S(184), S(190)); s.Controls.Add(meters);
            var m = new Card(744, 224, 220, 156); p.Controls.Add(m); Say(m, "Music", Look.F(10), Look.Soft, 18, 16, 180, 22); string[] mk = { "prev", "playpause", "next" }, mg = { "prev", "play", "next" }, ml = { "Previous track", "Play or pause", "Next track" };
            for (int i = 0; i < 3; i++) { var k = mk[i]; var b = new Key("", mg[i]) { AccessibleName = ml[i], Stacked = true }.At(14 + i * 66, 50, 60, 88); b.Click += (x, y) => Safe(() => Pc.Press(k)); m.Controls.Add(b); }
            var w = new Card(744, 392, 220, 156); p.Controls.Add(w); Say(w, "This PC", Look.F(10), Look.Soft, 18, 16, 180, 22);
            var l = new Key("Lock", "lock") { Stacked = true }.At(14, 50, 93, 88); l.Click += (a, b) => Safe(() => Pc.Power("lock")); w.Controls.Add(l); var z = new Key("Sleep", "moon") { Stacked = true }.At(113, 50, 93, 88); z.Click += (a, b) => Safe(() => Pc.Power("sleep")); w.Controls.Add(z);
            Arrange(false);
        }

        void Arrange(bool hasBright)
        {
            int x = hasBright ? 284 : 148, w = 732 - x; if (brightCard.Visible == hasBright && deckCard.Left == S(x) && deck.Width > S(100)) return;
            brightCard.Visible = hasBright; deckCard.SetBounds(S(x), 0, S(w), S(548)); add.At(w - 112, 16, 96, 42); deck.SetBounds(S(16), S(76), S(w - 24), S(456)); deck.Cols = hasBright ? 4 : 5; deckCard.Invalidate(true);
        }

        void SetBright(int n)
        {
            brightText.Text = n.ToString(); wantBright = n; if (settingBright) return; settingBright = true;
            ThreadPool.QueueUserWorkItem(o => { int done = -1; while (done != wantBright) { done = wantBright; Safe(() => Pc.SetBrightness(done)); } settingBright = false; });
        }

        void Edit(Tile t) { using (var f = new TileForm(t)) f.ShowDialog(this); Refresh2(); }

        void BuildPhones()
        {
            var p = pages[1]; var c = new Card(12, 0, 336, 548); p.Controls.Add(c); Say(c, "Scan to connect", Look.Bold(12), Look.Ink, 24, 20, 280, 26);
            qr.Bounds = new Rectangle(S(24), S(60), S(288), S(288)); c.Controls.Add(qr); picks.BackColor = Look.Card; picks.Bounds = new Rectangle(S(20), S(366), S(296), S(164)); c.Controls.Add(picks);
            var a = new Card(360, 0, 604, 232); p.Controls.Add(a); Say(a, "Allowed phones", Look.Bold(12), Look.Ink, 24, 20, 300, 26); phones.BackColor = Look.Card; phones.Bounds = new Rectangle(S(24), S(54), S(562), S(166)); phones.AutoScroll = true; a.Controls.Add(phones);
            var h = new Card(360, 244, 604, 304); p.Controls.Add(h); Say(h, "Scan the code with the iPhone camera, open it in Safari, then click Allow here. To keep it, tap Share, then Add to Home Screen.", Look.F(10.5f), Look.Ink, 24, 18, 556, 46);
            string[] n = { "USB cable", "Bluetooth", "Wi-Fi" }, d = { "Turn on Personal Hotspot on the iPhone, plug it in and tap Trust. Windows needs the Apple Devices app.", "Turn on Personal Hotspot and pair the iPhone. In Devices and Printers, right-click it, then Connect using, Access point.", "Put the PC and the phone on the same Wi-Fi. Use this if the iPhone has no SIM." };
            for (int i = 0; i < 3; i++) { Say(h, n[i], Look.Bold(10), Look.Ink, 24, 78 + i * 52, 110, 24); Say(h, d[i], Look.F(10), Look.Soft, 140, 78 + i * 52, 440, 46); }
            Say(h, "Page won't open? Check Windows Firewall.", Look.F(10), Look.Soft, 24, 252, 380, 24); var fw = new Key("Firewall settings").At(424, 242, 160, 44); fw.Click += (x, y) => Safe(() => Process.Start("firewall.cpl").Dispose()); h.Controls.Add(fw);
        }

        void BuildSettings()
        {
            var c = new Card(12, 0, 952, 366); pages[2].Controls.Add(c);
            var items = new[] {
                new Toggle("Start with Windows", "The panel is ready whenever the PC is on.", AutoStart),
                new Toggle("Mouse, keyboard and shortcuts", "Phones can move the mouse, type and press shortcut keys.", Store.AllowInput),
                new Toggle("Power controls", "Phones can sleep, restart and shut down this PC. Locking always works.", Store.AllowPower) };
            items[0].CheckedChanged += (a, b) => AutoStart = items[0].Checked;
            items[1].CheckedChanged += (a, b) => { Store.AllowInput = items[1].Checked; Store.Save(); };
            items[2].CheckedChanged += (a, b) => { Store.AllowPower = items[2].Checked; Store.Save(); };
            for (int i = 0; i < 3; i++) { items[i].Bounds = new Rectangle(S(28), S(16 + i * 82), S(896), S(78)); c.Controls.Add(items[i]); }
            Say(c, "App list", Look.Bold(11), Look.Ink, 28, 280, 300, 25); Say(c, "Refresh it after installing an app, so you can add it as a button.", Look.F(9.5f), Look.Soft, 28, 306, 600, 24);
            var r = new Key("Refresh", "restart").At(792, 282, 132, 48); r.Click += (a, b) => Pc.RefreshApps(); c.Controls.Add(r);
            Say(pages[2], "Kommand " + Application.ProductVersion, Look.F(9.5f), Look.Soft, 40, 384, 400, 24);
        }

        static void MoveAutoStart()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null && k.GetValue("PC Control Panel") != null) { k.DeleteValue("PC Control Panel", false); AutoStart = true; } } catch { }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static bool AutoStart
        {
            get { try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Kommand") != null; } catch { return false; } }
            set { try { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("Kommand", "\"" + Application.ExecutablePath + "\" --hidden"); else k.DeleteValue("Kommand", false); } catch { } }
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
            List<Device> devs; lock (Store.Lock) devs = Store.Devices.ToList(); int live = devs.Count(d => DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15));
            status.Text = Store.Paused ? "Paused. Phones can't control this PC." : live == 0 ? "Ready. No phone connected." : live == 1 ? "1 phone connected" : live + " phones connected"; status.ForeColor = Store.Paused ? Look.Hot : live > 0 ? Look.Ok : Look.Soft;
            if (pause.Active != Store.Paused || pause.Text == "") { pause.Active = Store.Paused; pause.Text = Store.Paused ? "Resume control" : "Pause control"; pause.Glyph = Store.Paused ? "play" : "pause"; pause.Invalidate(); }
            if (!Visible) return;
            if (pages[0].Visible)
            {
                bool m, ch; int v = Pc.Volume(out m), b = Pc.Brightness, bat = Pc.Battery(out ch); volume.Enabled = mute.Enabled = v >= 0; volume.Display(Math.Max(0, v)); volText.Text = v < 0 ? "None" : volume.Value.ToString();
                if (m != muted || mute.Tag == null) { muted = m; mute.Tag = 1; mute.Glyph = m ? "mute" : "sound"; mute.Active = m; mute.AccessibleName = m ? "Turn sound on" : "Mute"; } mute.Glyph = muted ? "mute" : "sound"; mute.Active = muted; mute.Invalidate();
                Arrange(b >= 0); if (b >= 0) { bright.Display(b); brightText.Text = bright.Value.ToString(); }
                meters.Display(Pc.Cpu, Pc.Ram, bat, ch); lock (Store.Lock) deck.Display((Store.Tiles ?? new List<Tile>()).ToList());
            }
            if (pages[1].Visible) RefreshPhones(devs);
        }

        void RefreshPhones(List<Device> devs)
        {
            if (nets.Count == 0 || ticks % 3 == 0) nets = Networks(); var cur = nets.FirstOrDefault(n => n.Ip == chosen) ?? nets.FirstOrDefault();
            qr.Display(cur == null ? null : "http://" + cur.Ip + ":" + Server.Port + "/#n=" + Crypto.B64(Server.CurrentPairing().Secret));
            var key = string.Join(",", nets.Select(n => n.Label + n.Ip)) + "|" + (cur == null ? "" : cur.Ip);
            if (key != picksKey)
            {
                picksKey = key; Clear(picks); int y = 0;
                foreach (var n in nets) { var net = n; var b = new Key(n.Label + "   " + n.Ip) { Active = n == cur, Font = Look.F(10) }.At(4, y, 288, 44); b.Click += (a, c) => { chosen = net.Ip; Refresh2(); }; picks.Controls.Add(b); y += 52; }
            }
            key = string.Join("|", devs.Select(d => d.Id + (DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15)))); if (key == phonesKey) return;
            phonesKey = key; Clear(phones); int at = 0; if (devs.Count == 0) Say(phones, "No phones yet. Scan the code to add one.", Look.F(10.5f), Look.Soft, 0, 8, 500, 28);
            foreach (var d in devs)
            {
                var dev = d; bool on = DateTime.UtcNow - d.Seen < TimeSpan.FromSeconds(15); Say(phones, d.Name, Look.Bold(12), Look.Ink, 0, at + 4, 380, 26);
                Say(phones, (on ? "Connected now" : "Not connected") + ".  Added " + d.Added.ToLocalTime().ToString("d MMMM yyyy, HH:mm"), Look.F(9.5f), on ? Look.Ok : Look.Soft, 0, at + 31, 400, 22);
                var b = new Key("Remove") { Danger = true }.At(424, at + 6, 112, 44); b.Click += (a, c) => { lock (Store.Lock) Store.Devices.Remove(dev); Store.Save(); phonesKey = null; Refresh2(); }; phones.Controls.Add(b); at += 62;
            }
        }

        static void Clear(Control c) { var old = c.Controls.Cast<Control>().ToArray(); c.Controls.Clear(); foreach (var o in old) o.Dispose(); }

        bool Ask(string name, string ip)
        {
            bool yes = false; var done = new ManualResetEvent(false);
            Ui(() => { try { using (var f = new AskForm(name, ip)) yes = f.ShowDialog() == DialogResult.Yes; } finally { done.Set(); } });
            return done.WaitOne(130000) && yes;
        }
    }

    class QrView : Control
    {
        bool[,] code; string text;
        public QrView() { DoubleBuffered = true; AccessibleName = "QR code to scan with your phone"; }
        public void Display(string t) { if (t == text) return; text = t; code = t == null ? null : Qr.Encode(t); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); var all = new Rectangle(0, 0, Width, Height); Look.Fill(g, code == null ? Look.Up : Color.White, all, Look.S(20));
            if (code == null) { TextRenderer.DrawText(g, "No network yet.\nConnect the phone with a cable,\nBluetooth or Wi-Fi.", Look.F(10.5f), all, Look.Soft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.None; int n = code.GetLength(0), m = Width / (n + 7), x0 = (Width - m * n) / 2;
            for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) if (code[x, y]) g.FillRectangle(Brushes.Black, x0 + x * m, x0 + y * m, m, m);
        }
    }
}
