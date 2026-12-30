using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PanelApp
{
    class Dialog : Form
    {
        protected static int S(int v) { return Look.S(v); }
        protected Dialog(int w, int h)
        {
            Text = "PC Control Panel"; AutoScaleMode = AutoScaleMode.None; BackColor = Look.Black; ForeColor = Look.Ink; Font = Look.F(10.5f); Icon = new Icon(Look.Resource("app.ico"));
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; ClientSize = new Size(S(w), S(h));
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Look.DarkTitle(this); }
        protected Label Say(string t, Font f, Color c, int x, int y, int w, int h) { var l = new Label { Text = t, Font = f, ForeColor = c, Bounds = new Rectangle(S(x), S(y), S(w), S(h)), UseMnemonic = false }; Controls.Add(l); return l; }
    }

    class AskForm : Dialog
    {
        public AskForm(string name, string ip) : base(440, 230)
        {
            TopMost = true; ShowInTaskbar = true; StartPosition = FormStartPosition.CenterScreen;
            Say("Allow this " + name + "?", Look.Bold(17), Look.Ink, 28, 24, 390, 40);
            Say("It will be able to open apps, type and use the mouse on this PC. Only allow it if you just scanned the code.\nAddress: " + ip, Look.F(10.5f), Look.Soft, 28, 70, 390, 76);
            var no = new Key("Block") { DialogResult = DialogResult.No, Rest = Look.Card }.At(28, 162, 186, 48); var yes = new Key("Allow") { Main = true, DialogResult = DialogResult.Yes }.At(226, 162, 186, 48);
            Controls.Add(no); Controls.Add(yes); CancelButton = no; ActiveControl = no;
            var t = new Timer { Interval = 120000 }; t.Tick += (a, b) => { DialogResult = DialogResult.No; }; t.Start(); Disposed += (a, b) => t.Dispose();
        }
    }

    /// Adds a phone button, or changes one.
    class TileForm : Dialog
    {
        readonly Tile tile; readonly List<Control> body = new List<Control>(); readonly Label error; readonly Key save; string type;
        Field name, address, find; AppList apps; Choice icon, color; Key key; Key[] mods; string chosen;
        static readonly string[] Names = ("a b c d e f g h i j k l m n o p q r s t u v w x y z 0 1 2 3 4 5 6 7 8 9 f1 f2 f3 f4 f5 f6 f7 f8 f9 f10 f11 f12 enter tab esc space backspace delete insert home end pageup pagedown left up right down printscreen playpause next prev , . - = / `").Split(' ');

        public TileForm(Tile t) : base(520, 672)
        {
            tile = t; StartPosition = FormStartPosition.CenterParent; Say(t == null ? "Add a button" : "Edit button", Look.Bold(17), Look.Ink, 28, 22, 440, 40);
            if (t == null)
            {
                string[] ids = { "app", "web", "keys" }, labels = { "App", "Website", "Shortcut" }; var seg = new Key[3];
                for (int i = 0; i < 3; i++) { int n = i; seg[i] = new Key(labels[i]) { Rest = Look.Card, Active = i == 0 }.At(28 + i * 157, 74, 150, 46); seg[i].Click += (a, b) => { foreach (var s in seg) { s.Active = s == seg[n]; s.Invalidate(); } Build(ids[n]); }; Controls.Add(seg[i]); }
            }
            error = Say("", Look.F(10), Look.Hot, 28, 572, 464, 24);
            save = new Key(t == null ? "Add button" : "Save") { Main = true }.At(342, 604, 150, 48); save.Click += (a, b) => Save(); Controls.Add(save);
            var no = new Key("Cancel") { Rest = Look.Card, DialogResult = DialogResult.Cancel }.At(214, 604, 118, 48); Controls.Add(no); CancelButton = no; AcceptButton = save;
            if (t != null) { var del = new Key("Remove") { Rest = Look.Card, Danger = true }.At(28, 604, 118, 48); del.Click += (a, b) => Run("remove", new Dictionary<string, object> { { "id", tile.id } }); Controls.Add(del); }
            Build(t == null ? "app" : t.type);
        }

        T Put<T>(T c) where T : Control { body.Add(c); Controls.Add(c); return c; }
        void Caption(string t, int y) { body.Add(Say(t, Look.F(10), Look.Soft, 28, y, 460, 24)); }

        void Build(string kind)
        {
            type = kind; foreach (var c in body) { Controls.Remove(c); c.Dispose(); } body.Clear(); name = address = find = null; apps = null; icon = null; key = null; error.Text = ""; int y = tile == null ? 136 : 78;
            if (kind == "app" && tile == null)
            {
                find = Put(new Field("Search your apps", 28, y, 464)); apps = Put(new AppList { Bounds = new Rectangle(S(28), S(y + 58), S(464), S(280)) }); apps.Display(Pc.Apps, "");
                find.Box.TextChanged += (a, b) => apps.Display(Pc.Apps, find.Box.Text.Trim()); y += 350;
            }
            else
            {
                name = Put(new Field(kind == "web" ? "Button name (optional)" : "Button name, like Save", 28, y, 464)); if (tile != null) name.Box.Text = tile.name; y += 60;
                if (kind == "web") { address = Put(new Field("Address, like youtube.com", 28, y, 464)); if (tile != null) address.Box.Text = tile.value; y += 62; }
                if (kind == "keys")
                {
                    var had = tile == null ? new string[0] : tile.value.Split('+'); string[] m = { "ctrl", "shift", "alt", "win" }; mods = new Key[4]; Caption("Keys to press", y); y += 28;
                    for (int i = 0; i < 4; i++) { var k = new Key(char.ToUpper(m[i][0]) + m[i].Substring(1)) { Rest = Look.Card, Active = had.Contains(m[i]) && had.Length > 1, Tag = m[i] }.At(28 + i * 84, y, 78, 46); k.Click += (a, b) => { k.Active = !k.Active; k.Invalidate(); }; mods[i] = Put(k); }
                    chosen = Names.Contains(had.LastOrDefault()) ? had.Last() : "a"; key = Put(new Key(Nice(chosen), "down") { Rest = Look.Card }.At(364, y, 128, 46)); key.AccessibleName = "Key"; key.Click += (a, b) => PickKey(); y += 60;
                }
                if (kind != "app") { Caption("Icon", y); icon = Put(new Choice(Look.Pickable, 8, false, tile == null ? (kind == "web" ? "globe" : "") : Look.TileIcon(tile)) { Bounds = new Rectangle(S(24), S(y + 26), S(472), S(132)) }); y += 168; }
            }
            Caption("Colour", y); color = Put(new Choice(Look.Colors, 5, true, tile == null || string.IsNullOrEmpty(tile.color) ? "plain" : tile.color) { Bounds = new Rectangle(S(22), S(y + 24), S(476), S(52)) });
            ActiveControl = find != null ? find.Box : name.Box;
        }

        static string Nice(string k) { return char.ToUpper(k[0]) + k.Substring(1); }

        void PickKey()
        {
            var list = new AppList { Size = new Size(S(150), S(240)), BackColor = Look.Up }; var frame = new Panel { BackColor = Look.Card, Size = new Size(S(162), S(252)) }; list.Location = new Point(S(8), S(6)); frame.Controls.Add(list);
            list.Display(Names.Select(n => new AppInfo { Name = Nice(n) }).ToList(), ""); var drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Look.Card, DropShadowEnabled = true }; drop.Items.Add(new ToolStripControlHost(frame) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = frame.Size });
            Action take = () => { chosen = Names.First(n => Nice(n) == list.Selected.Name); key.Text = Nice(chosen); key.Invalidate(); };
            list.Clicked += () => { take(); drop.Close(); }; list.KeyDown += (a, e) => { if (e.KeyCode == Keys.Enter && list.Selected != null) { take(); drop.Close(); } }; drop.Show(key, new Point(key.Width - frame.Width, key.Height + S(4))); list.Focus();
        }

        void Save()
        {
            var d = new Dictionary<string, object> { { "type", type }, { "color", color.Selected }, { "name", name == null ? "" : name.Box.Text.Trim() } };
            if (icon != null) d["icon"] = icon.Selected;
            if (type == "web") { if (address.Box.Text.Trim() == "") { error.Text = "Enter a web address."; return; } d["value"] = address.Box.Text.Trim(); }
            if (type == "keys")
            {
                var parts = mods.Where(m => m.Active).Select(m => (string)m.Tag).Concat(new[] { chosen }).ToArray(); d["value"] = string.Join("+", parts);
                if ((string)d["name"] == "") d["name"] = string.Join("+", parts.Select(Nice));
            }
            if (type == "app" && tile == null) { if (apps.Selected == null) { error.Text = "Choose an app from the list."; return; } d["value"] = apps.Selected.Id; }
            if (tile != null) d["id"] = tile.id;
            Run(tile == null ? "add" : "edit", d);
        }

        void Run(string op, Dictionary<string, object> d) { try { Server.Do(op, d); DialogResult = DialogResult.OK; } catch (Problem e) { error.Text = e.Message; } catch (System.IO.IOException) { error.Text = "Windows couldn't save the change. Try again."; } }
    }
}
