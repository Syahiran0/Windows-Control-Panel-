using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace PanelApp
{
    class Card : Panel
    {
        public Card(int x, int y, int w, int h) { Bounds = new Rectangle(Look.S(x), Look.S(y), Look.S(w), Look.S(h)); BackColor = Look.Card; DoubleBuffered = true; }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent.BackColor); Look.Smooth(e.Graphics); Look.Fill(e.Graphics, Look.Card, new RectangleF(0, 0, Width, Height), Look.S(22)); }
    }

    /// Shared drawing set-up, hover and pressed state.
    class Key : Button
    {
        public string Glyph; public bool Main, Danger, Stacked, Active; public Color Rest = Look.Up; protected bool over, down;
        public Key(string text, string glyph = null) { Text = text; Glyph = glyph; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Font = Look.Bold(10); Cursor = Cursors.Hand; }
        public Key At(int x, int y, int w, int h) { Bounds = new Rectangle(Look.S(x), Look.S(y), Look.S(w), Look.S(h)); return this; }
        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); bool white = Main || Active; float rad = Look.S(Stacked ? 18 : 15);
            var back = white ? (over ? Look.Hex(0xD9DBE0) : Look.Ink) : down ? Look.Hex(0x40444C) : over ? Look.Over : Rest; var ink = white ? Color.Black : Danger ? Look.Hot : Look.Ink;
            Look.Fill(g, back, new RectangleF(0, 0, Width, Height), rad);
            if (Focused && ShowFocusCues) Look.Ring(g, Look.Focus, new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), rad - 1, 2);
            int i = Look.S(Stacked ? 24 : 20);
            if (Glyph != null && Text == "") Look.Icon(g, Glyph, ink, new RectangleF((Width - i) / 2, (Height - i) / 2, i, i));
            else if (Glyph != null && Stacked) { Look.Icon(g, Glyph, ink, new RectangleF((Width - i) / 2, Height / 2 - i + Look.S(1), i, i)); Look.Write(g, Text, Look.F(9), ink, new Rectangle(0, Height / 2 + Look.S(3), Width, Look.S(22)), Look.Mid); }
            else if (Glyph != null)
            {
                int w = TextRenderer.MeasureText(g, Text, Font).Width, x = Math.Max(Look.S(8), (Width - w - i - Look.S(4)) / 2);
                Look.Icon(g, Glyph, ink, new RectangleF(x, (Height - i) / 2, i, i)); Look.Write(g, Text, Font, ink, new Rectangle(x + i + Look.S(4), 0, Width - x - i - Look.S(4), Height), Look.LeftMid);
            }
            else Look.Write(g, Text, Font, ink, new Rectangle(0, 0, Width, Height), Look.Mid);
        }
    }

    class NavButton : RadioButton
    {
        readonly string glyph; bool over;
        public NavButton(string text, string glyph) { Text = text; this.glyph = glyph; Appearance = Appearance.Button; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Look.Black); Look.Smooth(g); var c = Checked ? Look.Ink : over ? Look.Hex(0xC4C7CE) : Look.Soft; int i = Look.S(24);
            if (Checked) Look.Fill(g, Look.Card, new RectangleF(0, 0, Width, Height), Look.S(18));
            if (Focused && ShowFocusCues) Look.Ring(g, Look.Focus, new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), Look.S(17), 2);
            Look.Icon(g, glyph, c, new RectangleF((Width - i) / 2, Look.S(11), i, i)); Look.Write(g, Text, Look.F(8.5f), c, new Rectangle(0, Look.S(37), Width, Look.S(20)), Look.Mid);
        }
    }

    class Toggle : CheckBox
    {
        readonly string detail;
        public Toggle(string text, string detail, bool on) { Text = text; this.detail = detail; Checked = on; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; AccessibleDescription = detail; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); int w = Look.S(50), h = Look.S(30), x = Width - w - Look.S(4), y = (Height - h) / 2, k = h - Look.S(8);
            Look.Write(g, Text, Look.Bold(11), Look.Ink, new Rectangle(0, Height / 2 - Look.S(25), x - 10, Look.S(25)), Look.LeftMid);
            Look.Write(g, detail, Look.F(9.5f), Look.Soft, new Rectangle(0, Height / 2 + Look.S(1), x - 10, Look.S(22)), Look.LeftMid);
            Look.Fill(g, Checked ? Look.Ink : Look.Over, new RectangleF(x, y, w, h), h / 2f);
            using (var b = new SolidBrush(Checked ? Color.Black : Look.Soft)) g.FillEllipse(b, Checked ? x + w - k - Look.S(4) : x + Look.S(4), y + Look.S(4), k, k);
            if (Focused && ShowFocusCues) Look.Ring(g, Look.Focus, new RectangleF(x - 3, y - 3, w + 6, h + 6), h / 2f + 3, 2);
        }
    }

    /// The tall slider. Drag it, scroll over it, or use the arrow keys.
    class Fader : Control
    {
        public int Min; public event Action<int> Moved; int val; DateTime held; bool drag;
        public Fader(string name) { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; AccessibleName = name; AccessibleRole = AccessibleRole.Slider; }
        public int Value { get { return val; } }
        public void Display(int v) { if (drag || DateTime.UtcNow - held < TimeSpan.FromSeconds(1.5) || v == val) return; val = v; Invalidate(); }
        void Put(int v) { v = Math.Max(Min, Math.Min(100, v)); held = DateTime.UtcNow; if (v == val) return; val = v; Invalidate(); if (Moved != null) Moved(v); }
        int At(int y) { return (int)Math.Round((Height - y) * 100.0 / Height); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) { drag = true; Put(At(e.Y)); } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) Put(At(e.Y)); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; base.OnMouseUp(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { Put(val + Math.Sign(e.Delta) * 4); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) { Put(val + (e.KeyCode == Keys.Up ? 4 : -4)); e.Handled = true; } base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); var all = new RectangleF(0, 0, Width, Height); float rad = Look.S(20), h = Height * val / 100f, top = Height - h;
            Look.Fill(g, Look.Up, all, rad);
            if (h > 1)
            {
                using (var clip = Look.Round(all, rad)) using (var b = Look.Gradient(all)) using (var f = Look.Round(new RectangleF(0, top, Width, h + rad * 2), Look.S(8)))
                { var old = g.Clip; g.SetClip(clip); g.FillPath(b, f); g.Clip = old; }
                using (var p = Look.Round(all, rad)) using (var n = new Pen(Parent.BackColor, 1)) g.DrawPath(n, p); // softens the clipped edge
                if (h > Look.S(22)) Look.Fill(g, Color.FromArgb(120, 0, 0, 0), new RectangleF(Width / 2f - Look.S(12), top + Look.S(9), Look.S(24), Look.S(3)), Look.S(2));
            }
            if (Focused && ShowFocusCues) Look.Ring(g, Look.Focus, new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), rad - 1, 2);
        }
    }

    class StatusView : Control
    {
        int cpu, ram, bat = -1; bool charging;
        public StatusView() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        public void Display(int c, int r, int b, bool ch) { if (c == cpu && r == ram && b == bat && ch == charging) return; cpu = c; ram = r; bat = b; charging = ch; AccessibleName = "Processor " + c + "%, memory " + r + "%"; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); int n = bat < 0 ? 2 : 3, h = Height / n;
            Row(g, 0, h, "Processor", cpu); Row(g, h, h, "Memory", ram); if (n == 3) Row(g, 2 * h, h, charging ? "Charging" : "Battery", bat);
        }
        void Row(Graphics g, int y, int h, string name, int v)
        {
            int t = Look.S(3), b = y + h - Look.S(13);
            Look.Write(g, v + "%", Look.Light(bat < 0 ? 26 : 19), Look.Ink, new Rectangle(-Look.S(3), y, Width / 2 + Look.S(20), h - Look.S(18)), Look.LeftMid);
            Look.Write(g, name, Look.F(9.5f), Look.Soft, new Rectangle(Width / 2, y, Width / 2, h - Look.S(18)), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            Look.Fill(g, Look.Over, new RectangleF(0, b, Width, t), t / 2f); if (v > 0) Look.Fill(g, Look.Ink, new RectangleF(0, b, Math.Max(t, Width * Math.Min(100, v) / 100f), t), t / 2f);
        }
    }

    /// Base for lists and grids that scroll without the standard scroll bar.
    abstract class Scroller : Control
    {
        protected int off; protected abstract int Full { get; }
        protected Scroller() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); TabStop = true; }
        protected void ScrollTo(int v) { v = Math.Max(0, Math.Min(Math.Max(0, Full - Height), v)); if (v != off) { off = v; Invalidate(); } }
        protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(off - e.Delta * Look.S(60) / 120); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || k == Keys.Enter || base.IsInputKey(k); }
        protected void Bar(Graphics g) { if (Full <= Height) return; float h = Math.Max(Look.S(30), Height * (float)Height / Full), y = off * (Height - h) / (Full - Height); Look.Fill(g, Look.Hex(0x4A4D55), new RectangleF(Width - Look.S(4), y, Look.S(4), h), Look.S(2)); }
    }

    /// The phone's buttons. Click one to change it, drag it to move it.
    class DeckGrid : Scroller
    {
        public event Action<Tile> Picked; public event Action<Tile, int> Dropped;
        List<Tile> tiles = new List<Tile>(); public int Cols = 4; int focus, over = -1, from = -1, to = -1; Point start, now; bool moving;
        int Gap { get { return Look.S(10); } } int W { get { return (Width - Look.S(10) - Gap * (Cols - 1)) / Cols; } } int H { get { return Look.S(98); } }
        protected override int Full { get { return (tiles.Count + Cols - 1) / Cols * (H + Gap) - Gap; } }
        public void Display(List<Tile> t) { if (from >= 0) return; tiles = t; focus = Math.Min(focus, Math.Max(0, t.Count - 1)); ScrollTo(off); Invalidate(); }
        Rectangle Cell(int i) { return new Rectangle(i % Cols * (W + Gap), i / Cols * (H + Gap) - off, W, H); }
        int Hit(Point p) { for (int i = 0; i < tiles.Count; i++) if (Cell(i).Contains(p)) return i; return -1; }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) { from = Hit(e.Location); start = now = e.Location; if (from >= 0) focus = from; } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            now = e.Location; int o = Hit(now); Cursor = o >= 0 ? Cursors.Hand : Cursors.Default;
            if (from >= 0 && !moving && Math.Abs(now.X - start.X) + Math.Abs(now.Y - start.Y) > Look.S(8)) moving = true;
            if (moving) { if (o >= 0) to = o; if (now.Y < Look.S(20)) ScrollTo(off - Look.S(12)); else if (now.Y > Height - Look.S(20)) ScrollTo(off + Look.S(12)); }
            if (moving || o != over) { over = o; Invalidate(); } base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { over = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int f = from, t = to; bool m = moving; from = to = -1; moving = false; Invalidate(); base.OnMouseUp(e); if (f < 0 || f >= tiles.Count) return;
            if (!m) { if (Hit(e.Location) == f && Picked != null) Picked(tiles[f]); } else if (t >= 0 && t != f && Dropped != null) { focus = t; Dropped(tiles[f], t - f); }
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture && moving) { from = to = -1; moving = false; Invalidate(); } base.OnMouseCaptureChanged(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int d = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : e.KeyCode == Keys.Up ? -Cols : e.KeyCode == Keys.Down ? Cols : 0;
            if (tiles.Count == 0) return;
            if (d != 0 && focus + d >= 0 && focus + d < tiles.Count) { int old = focus; focus += d; if (e.Control && Dropped != null) Dropped(tiles[old], d); var c = Cell(focus); if (c.Top < 0) ScrollTo(off + c.Top); if (c.Bottom > Height) ScrollTo(off + c.Bottom - Height); Invalidate(); }
            else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && Picked != null) Picked(tiles[focus]); base.OnKeyDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g);
            if (tiles.Count == 0) { Look.Write(g, "No buttons yet. Choose Add to make the first one.", Look.F(10), Look.Soft, new Rectangle(0, 0, Width, Height), Look.Mid); return; }
            for (int i = 0; i < tiles.Count; i++)
            {
                var r = Cell(i); if (r.Bottom < 0 || r.Top > Height) continue;
                if (moving && i == from) { using (var p = new Pen(Look.Hex(0x4A4D55), Look.S(1.5)) { DashStyle = DashStyle.Dash }) using (var q = Look.Round(RectangleF.Inflate(r, -2, -2), Look.S(18))) g.DrawPath(p, q); }
                else Draw(g, tiles[i], r, i == over && !moving);
                if (moving && i == to && to != from) Look.Ring(g, Look.Ink, RectangleF.Inflate(r, -1.5f, -1.5f), Look.S(18), Look.S(2)); else if (Focused && ShowFocusCues && i == focus) Look.Ring(g, Look.Focus, RectangleF.Inflate(r, -1.5f, -1.5f), Look.S(18), 2);
            }
            Bar(g);
            if (moving && from < tiles.Count) { var c = Cell(from); Draw(g, tiles[from], new Rectangle(c.X + now.X - start.X, c.Y + now.Y - start.Y, W, H), true); }
        }
        void Draw(Graphics g, Tile t, Rectangle r, bool hover)
        {
            bool plain = Look.TileColor(t.color) == Look.Up; var ink = t.color == "light" ? Color.Black : Look.Ink; int i = Look.S(36), y = r.Y + Look.S(13);
            Look.Fill(g, plain && hover ? Look.Over : Look.TileColor(t.color), r, Look.S(18)); if (hover && !plain) Look.Ring(g, Color.FromArgb(120, 255, 255, 255), RectangleF.Inflate(r, -1, -1), Look.S(17), 1.5f);
            var img = t.type == "app" ? Look.AppIcon(t.value, this) : null;
            if (img != null) g.DrawImage(img, r.X + (r.Width - i) / 2, y, i, i);
            else if (t.type == "app") Look.Write(g, t.name.Substring(0, 1).ToUpper(), Look.Light(19), ink, new Rectangle(r.X, y, r.Width, i), Look.Mid & ~TextFormatFlags.EndEllipsis);
            else { int s = Look.S(28); Look.Icon(g, Look.TileIcon(t), ink, new RectangleF(r.X + (r.Width - s) / 2, y + (i - s) / 2, s, s)); }
            Look.Write(g, t.name, Look.F(9), ink, new Rectangle(r.X + Look.S(3), r.Y + Look.S(55), r.Width - Look.S(6), Look.S(38)), TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }
    }

    class AppList : Scroller
    {
        public event Action Chosen, Clicked; List<AppInfo> all = new List<AppInfo>(), shown = new List<AppInfo>(); int sel = -1, over = -1;
        static int H { get { return Look.S(46); } }
        protected override int Full { get { return shown.Count * H; } }
        public AppInfo Selected { get { return sel >= 0 && sel < shown.Count ? shown[sel] : null; } }
        public void Display(List<AppInfo> a, string find) { all = a; shown = all.Where(x => x.Name.IndexOf(find ?? "", StringComparison.CurrentCultureIgnoreCase) >= 0).ToList(); sel = shown.Count > 0 && !string.IsNullOrEmpty(find) ? 0 : -1; off = 0; Invalidate(); if (Chosen != null) Chosen(); }
        void Take(int i) { if (i < 0 || i >= shown.Count) return; sel = i; if (i * H < off) ScrollTo(i * H); if ((i + 1) * H > off + Height) ScrollTo((i + 1) * H - Height); Invalidate(); if (Chosen != null) Chosen(); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); Take((e.Y + off) / H); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Clicked != null && Selected != null) Clicked(); }
        protected override void OnMouseMove(MouseEventArgs e) { int o = (e.Y + off) / H; if (o != over) { over = o; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { over = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Down) Take(sel + 1); if (e.KeyCode == Keys.Up) Take(sel - 1); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); if (shown.Count == 0) { Look.Write(g, all.Count == 0 ? "Loading your apps" : "No matching apps.", Look.F(10), Look.Soft, new Rectangle(0, 0, Width, Height), Look.Mid); return; }
            for (int i = off / H; i < shown.Count && i * H - off < Height; i++)
            {
                var r = new Rectangle(0, i * H - off, Width - Look.S(10), H - Look.S(2)); var c = i == sel ? Color.Black : Look.Ink;
                if (i == sel || i == over) Look.Fill(g, i == sel ? Look.Ink : Look.Up, r, Look.S(13));
                bool app = shown[i].Id != null; var img = app ? Look.AppIcon(shown[i].Id, this) : null; var q = new RectangleF(Look.S(10), r.Y + Look.S(8), Look.S(28), Look.S(28)); if (img != null) g.DrawImage(img, q); else if (app) Look.Icon(g, "window", c, RectangleF.Inflate(q, -Look.S(3), -Look.S(3)));
                Look.Write(g, shown[i].Name, Look.F(10.5f), c, new Rectangle(Look.S(app ? 50 : 14), r.Y, r.Width - Look.S(app ? 56 : 20), r.Height), Look.LeftMid);
            }
            Bar(g);
        }
    }

    /// Pick one of a few drawings: used for icons and colours.
    class Choice : Control
    {
        readonly string[] items; readonly int cols; readonly bool colors; int sel = -1, over = -1;
        public string Selected { get { return sel < 0 ? "" : items[sel]; } }
        public Choice(string[] items, int cols, bool colors, string current) { this.items = items; this.cols = cols; this.colors = colors; sel = Array.IndexOf(items, current); SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; AccessibleName = colors ? "Colour" : "Icon"; }
        Rectangle Cell(int i) { int w = Width / cols, h = Height / ((items.Length + cols - 1) / cols); return new Rectangle(i % cols * w, i / cols * h, w, h); }
        int Hit(Point p) { for (int i = 0; i < items.Length; i++) if (Cell(i).Contains(p)) return i; return -1; }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); int h = Hit(e.Location); if (h >= 0) sel = h; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != over) { over = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { over = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { int n = sel + (e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : e.KeyCode == Keys.Up ? -cols : e.KeyCode == Keys.Down ? cols : 0); if (n >= 0 && n < items.Length) { sel = n; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g);
            for (int i = 0; i < items.Length; i++)
            {
                var r = Cell(i);
                if (colors) { var q = RectangleF.Inflate(r, -Look.S(6), -Look.S(6)); Look.Fill(g, Look.TileColor(items[i]), q, Look.S(12)); if (i == sel) Look.Ring(g, Look.Ink, RectangleF.Inflate(r, -Look.S(2), -Look.S(2)), Look.S(15), 2); }
                else { var q = RectangleF.Inflate(r, -Look.S(2), -Look.S(2)); if (i == sel || i == over) Look.Fill(g, i == sel ? Look.Ink : Look.Up, q, Look.S(12)); int s = Look.S(22); Look.Icon(g, items[i], i == sel ? Color.Black : Look.Soft, new RectangleF(r.X + (r.Width - s) / 2, r.Y + (r.Height - s) / 2, s, s)); }
            }
            if (Focused && ShowFocusCues) Look.Ring(g, Look.Focus, new RectangleF(1, 1, Width - 2, Height - 2), Look.S(12), 1.5f);
        }
    }

    class Field : Panel
    {
        public readonly TextBox Box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Look.Card, ForeColor = Look.Ink }; readonly Label hint;
        public Field(string text, int x, int y, int w)
        {
            Bounds = new Rectangle(Look.S(x), Look.S(y), Look.S(w), Look.S(48)); BackColor = Look.Card; DoubleBuffered = true; Cursor = Cursors.IBeam;
            hint = new Label { Text = text, Font = Look.F(11), ForeColor = Look.Soft, BackColor = Look.Card, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Bounds = new Rectangle(Look.S(18), Look.S(8), Look.S(w - 36), Look.S(32)) }; Controls.Add(hint);
            Box.Font = Look.F(11.5f); Box.AccessibleName = text; Controls.Add(Box); Box.SetBounds(Look.S(16), (Height - Box.PreferredHeight) / 2, Width - Look.S(32), Box.PreferredHeight);
            hint.Click += (a, b) => Box.Focus(); Click += (a, b) => Box.Focus(); Box.TextChanged += (a, b) => hint.Visible = Box.TextLength == 0; Box.GotFocus += (a, b) => Invalidate(); Box.LostFocus += (a, b) => Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent.BackColor); Look.Smooth(g); Look.Fill(g, Look.Card, new RectangleF(0, 0, Width, Height), Look.S(15)); Look.Ring(g, Box.Focused ? Look.Focus : Look.Line, new RectangleF(1, 1, Width - 2, Height - 2), Look.S(14), 1.5f);
        }
    }
}
