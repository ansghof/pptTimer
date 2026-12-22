// PptTimer 1.3.1 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe LICENSE)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// ---------- Design-System ----------
static class T
{
    public static readonly Color Bg = Color.FromArgb(18, 20, 26);
    public static readonly Color Card = Color.FromArgb(28, 31, 40);
    public static readonly Color Card2 = Color.FromArgb(38, 42, 53);
    public static readonly Color Card3 = Color.FromArgb(48, 53, 66);
    public static readonly Color Line = Color.FromArgb(58, 64, 79);
    public static readonly Color Text = Color.FromArgb(236, 239, 245);
    public static readonly Color Muted = Color.FromArgb(139, 147, 163);
    public static readonly Color Accent = Color.FromArgb(79, 140, 255);
    public static readonly Color AccentHi = Color.FromArgb(110, 164, 255);
    public static readonly Color AccentLo = Color.FromArgb(58, 112, 224);
    public static readonly Color Red = Color.FromArgb(255, 86, 86);
    public static readonly Color Amber = Color.FromArgb(255, 190, 40);
    public static readonly Color Green = Color.FromArgb(52, 211, 153);

    public static readonly Font Ui = new Font("Segoe UI", 9.5f);
    public static readonly Font UiB = new Font("Segoe UI Semibold", 9.5f);
    public static readonly Font Small = new Font("Segoe UI", 8.5f);
    public static readonly Font SmallB = new Font("Segoe UI Semibold", 8f);
    public static readonly Font Num = new Font("Segoe UI Semibold", 12f);
    public static readonly Font Big = new Font("Segoe UI Semibold", 46f);

    public static GraphicsPath Round(RectangleF r, float rad)
    {
        float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float rad, Color c)
    {
        using (GraphicsPath p = Round(r, rad)) using (Brush b = new SolidBrush(c)) g.FillPath(b, p);
    }

    public static void Text_(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h, StringAlignment v)
    {
        using (StringFormat sf = new StringFormat())
        using (Brush b = new SolidBrush(c))
        {
            sf.Alignment = h; sf.LineAlignment = v;
            sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(s, f, b, r, sf);
        }
    }
}

static class Dwm
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    public static void Dark(IntPtr h, Color caption, Color text)
    {
        try
        {
            int one = 1;
            DwmSetWindowAttribute(h, 20, ref one, 4);                                  // dunkle Titelleiste
            int c = caption.R | (caption.G << 8) | (caption.B << 16);
            DwmSetWindowAttribute(h, 35, ref c, 4);                                    // Titelleistenfarbe (Win11)
            int t = text.R | (text.G << 8) | (text.B << 16);
            DwmSetWindowAttribute(h, 36, ref t, 4);                                    // Titeltext (Win11)
        }
        catch { }
    }
}

class Surf : Control
{
    public Surf()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
        BackColor = T.Bg;
        ForeColor = T.Text;
        Font = T.Ui;
    }

    protected Graphics Prep(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        return e.Graphics;
    }
}

// ---------- Anzeige-Karte ----------
class TimeCard : Surf
{
    public string Time = "00:00";
    public Color Col = T.Text;
    public string Status = "BEREIT";
    public Color StatusCol = T.Muted;
    public string Goal = "";
    public float Progress = -1;
    public bool Paused;

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
        T.FillRound(g, r, 18, T.Card);
        using (GraphicsPath p = T.Round(r, 18)) using (Pen pen = new Pen(Color.FromArgb(46, 51, 64), 1)) g.DrawPath(pen, p);

        if (Paused)
        {
            // Pausesymbol statt Punkt, solange der Timer nicht laeuft
            T.FillRound(g, new RectangleF(20, 18, 3.5f, 11), 1.2f, StatusCol);
            T.FillRound(g, new RectangleF(26, 18, 3.5f, 11), 1.2f, StatusCol);
        }
        else using (Brush b = new SolidBrush(StatusCol)) g.FillEllipse(b, 20, 20, 8, 8);
        T.Text_(g, Status, T.SmallB, StatusCol, new RectangleF(34, 14, 200, 20), StringAlignment.Near, StringAlignment.Center);
        T.Text_(g, Goal, T.Small, T.Muted, new RectangleF(Width - 220, 14, 200, 20), StringAlignment.Far, StringAlignment.Center);
        T.Text_(g, Time, T.Big, Col, new RectangleF(0, 28, Width, Height - 50), StringAlignment.Center, StringAlignment.Center);

        if (Progress >= 0)
        {
            RectangleF tr = new RectangleF(20, Height - 22, Width - 41, 4);
            T.FillRound(g, tr, 2, T.Card3);
            float w = Math.Max(4, tr.Width * Math.Min(1f, Progress));
            if (Progress > 0.001f) T.FillRound(g, new RectangleF(tr.X, tr.Y, w, tr.Height), 2, Col == T.Text ? T.Accent : Col);
        }
    }
}

// ---------- Button ----------
class Btn : Surf
{
    public bool Primary;
    public int Icon;   // 0 keins, 1 Play, 2 Stop, 3 Reset
    bool hover, down;

    public Btn() { Cursor = Cursors.Hand; }
    public override string Text { get { return base.Text; } set { base.Text = value; Invalidate(); } }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool fire = down && Enabled && ClientRectangle.Contains(e.Location);
        down = false; Invalidate();
        base.OnMouseUp(e);
        if (fire) OnClick(EventArgs.Empty);
    }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        Color fill, fg;
        if (!Enabled) { fill = T.Card; fg = Color.FromArgb(88, 96, 112); }
        else if (Primary) { fill = down ? T.AccentLo : hover ? T.AccentHi : T.Accent; fg = Color.White; }
        else { fill = down ? T.Line : hover ? T.Card3 : T.Card2; fg = T.Text; }
        T.FillRound(g, new RectangleF(0, 0, Width - 1, Height - 1), 11, fill);

        float iw = Icon > 0 ? 13 : 0;
        SizeF ts = string.IsNullOrEmpty(Text) ? SizeF.Empty : g.MeasureString(Text, T.UiB);
        float gap = (Icon > 0 && ts.Width > 0) ? 8 : 0;
        float total = iw + gap + ts.Width;
        float x = (Width - total) / 2f, cy = Height / 2f;
        using (Brush b = new SolidBrush(fg))
        using (Pen pen = new Pen(fg, 2f))
        {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
            if (Icon == 1)
                g.FillPolygon(b, new PointF[] { new PointF(x + 1, cy - 6.5f), new PointF(x + 12, cy), new PointF(x + 1, cy + 6.5f) });
            else if (Icon == 2)
                T.FillRound(g, new RectangleF(x + 1, cy - 5.5f, 11, 11), 2.5f, fg);
            else if (Icon == 3)
            {
                float r = 6f, cx = x + 6.5f;
                g.DrawArc(pen, cx - r, cy - r, 2 * r, 2 * r, 20, 290);
                double t = 310 * Math.PI / 180.0;
                PointF end = new PointF(cx + r * (float)Math.Cos(t), cy + r * (float)Math.Sin(t));
                PointF dir = new PointF(-(float)Math.Sin(t), (float)Math.Cos(t));
                PointF nor = new PointF((float)Math.Cos(t), (float)Math.Sin(t));
                g.FillPolygon(b, new PointF[] {
                    new PointF(end.X + dir.X * 5f, end.Y + dir.Y * 5f),
                    new PointF(end.X + nor.X * 4f, end.Y + nor.Y * 4f),
                    new PointF(end.X - nor.X * 4f, end.Y - nor.Y * 4f) });
            }
            if (Icon == 4 || Icon == 5)
            {
                // Pfeil nach oben (zuklappen) bzw. nach unten (aufklappen)
                float a = Icon == 4 ? 3.5f : -3.5f;
                g.DrawLines(pen, new PointF[] { new PointF(x + 1.5f, cy + a), new PointF(x + 6.5f, cy - a), new PointF(x + 11.5f, cy + a) });
            }
            if (ts.Width > 0)
                T.Text_(g, Text, T.UiB, fg, new RectangleF(x + iw + gap - 2, 0, ts.Width + 8, Height), StringAlignment.Near, StringAlignment.Center);
        }
    }
}

// ---------- Segment-Auswahl ----------
class Seg : Surf
{
    string[] items = new string[0];
    int sel, hov = -1;
    public event EventHandler SelectedChanged;

    public Seg() { Cursor = Cursors.Hand; }

    public int Selected
    {
        get { return sel; }
        set
        {
            if (value == sel) return;
            sel = value; Invalidate();
            if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
        }
    }

    public void SetItems(string[] it, int selected)
    {
        items = it; sel = Math.Max(0, Math.Min(it.Length - 1, selected)); hov = -1; Invalidate();
    }

    RectangleF ItemRect(int i)
    {
        float w = (Width - 7f) / Math.Max(1, items.Length);
        return new RectangleF(3 + i * w, 3, w, Height - 7);
    }

    int HitTest(Point p)
    {
        for (int i = 0; i < items.Length; i++) if (ItemRect(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e) { int h = HitTest(e.Location); if (h != hov) { hov = h; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hov = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int h = HitTest(e.Location);
        if (h >= 0) Selected = h;
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        T.FillRound(g, new RectangleF(0, 0, Width - 1, Height - 1), 11, T.Card);
        for (int i = 0; i < items.Length; i++)
        {
            RectangleF r = ItemRect(i);
            bool on = i == sel;
            if (on) T.FillRound(g, r, 9, T.Accent);
            else if (i == hov) T.FillRound(g, r, 9, T.Card2);
            Color fg = on ? Color.White : (i == hov ? T.Text : T.Muted);
            string[] lines = items[i].Split('\n');
            if (lines.Length == 1)
                T.Text_(g, lines[0], T.UiB, fg, r, StringAlignment.Center, StringAlignment.Center);
            else
            {
                float h1 = r.Height * 0.55f;
                T.Text_(g, lines[0], T.UiB, fg, new RectangleF(r.X, r.Y + 1, r.Width, h1), StringAlignment.Center, StringAlignment.Far);
                T.Text_(g, lines[1], T.Small, on ? Color.FromArgb(220, 232, 255) : T.Muted,
                    new RectangleF(r.X, r.Y + h1, r.Width, r.Height - h1), StringAlignment.Center, StringAlignment.Near);
            }
        }
    }
}

// ---------- Slider ----------
class Slider : Surf
{
    int min = 0, max = 100, val;
    bool drag;
    public event EventHandler ValueChanged;

    public Slider() { Cursor = Cursors.Hand; }

    public int Minimum { get { return min; } set { min = value; Invalidate(); } }
    public int Maximum { get { return max; } set { max = value; Invalidate(); } }
    public int Value
    {
        get { return val; }
        set
        {
            int v = Math.Max(min, Math.Min(max, value));
            if (v == val) return;
            val = v; Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    void SetFromX(int x)
    {
        float f = (x - 9f) / Math.Max(1, Width - 18f);
        Value = min + (int)Math.Round(Math.Max(0, Math.Min(1, f)) * (max - min));
    }

    protected override void OnMouseDown(MouseEventArgs e) { drag = true; SetFromX(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (drag) SetFromX(e.X); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { drag = false; base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        float cy = Height / 2f;
        float x0 = 9, x1 = Width - 9;
        float f = (max > min) ? (val - min) / (float)(max - min) : 0;
        float tx = x0 + (x1 - x0) * f;
        T.FillRound(g, new RectangleF(x0, cy - 2, x1 - x0, 4), 2, T.Card3);
        T.FillRound(g, new RectangleF(x0, cy - 2, Math.Max(1, tx - x0), 4), 2, T.Accent);
        using (Brush b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, tx - 8, cy - 7, 16, 16);
        using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, tx - 8, cy - 8, 16, 16);
        using (Brush b = new SolidBrush(T.Accent)) g.FillEllipse(b, tx - 3.5f, cy - 3.5f, 7, 7);
    }
}

// ---------- Zahlen-Stepper (- Wert +) ----------
class Stepper : Surf
{
    TextBox tb = new TextBox();
    int min, max, val;
    string fmt;
    bool sync;
    int dir, zone = -1;
    Timer rep = new Timer();
    public event EventHandler ValueChanged;

    public Stepper(int min, int max, int val, string fmt)
    {
        this.min = min; this.max = max; this.val = val; this.fmt = fmt;
        tb.BorderStyle = BorderStyle.None;
        tb.TextAlign = HorizontalAlignment.Center;
        tb.BackColor = T.Card2;
        tb.ForeColor = T.Text;
        tb.Font = T.Num;
        tb.MaxLength = 3;
        tb.Text = val.ToString(fmt);
        tb.TextChanged += delegate { OnTyped(); };
        // this.val: im Konstruktor wuerde "val" sonst den Startwert-Parameter meinen
        tb.Leave += delegate { sync = true; tb.Text = this.val.ToString(this.fmt); sync = false; };
        tb.GotFocus += delegate { tb.SelectAll(); };
        tb.MouseWheel += delegate(object s, MouseEventArgs me) { Step(me.Delta > 0 ? 1 : -1); };
        tb.KeyDown += delegate(object s, KeyEventArgs ke)
        {
            if (ke.KeyCode == Keys.Up) { Step(1); ke.SuppressKeyPress = true; }
            else if (ke.KeyCode == Keys.Down) { Step(-1); ke.SuppressKeyPress = true; }
            else if (ke.KeyCode == Keys.Enter || ke.KeyCode == Keys.Escape)
            {
                ke.SuppressKeyPress = true;
                Form f = FindForm(); if (f != null) f.ActiveControl = null;
            }
        };
        tb.KeyPress += delegate(object s, KeyPressEventArgs ke) { if (!char.IsControl(ke.KeyChar) && !char.IsDigit(ke.KeyChar)) ke.Handled = true; };
        Controls.Add(tb);
        rep.Interval = 400;
        rep.Tick += delegate { rep.Interval = 70; Step(dir); };
        Size = new Size(110, 36);
    }

    public int Value
    {
        get { return val; }
        set
        {
            int v = Math.Max(min, Math.Min(max, value));
            sync = true; tb.Text = v.ToString(fmt); sync = false;
            if (v == val) return;
            val = v;
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    void Step(int d) { Value = val + d; }

    void OnTyped()
    {
        if (sync) return;
        int v;
        if (tb.Text.Length > 0 && int.TryParse(tb.Text, out v))
        {
            if (v > max) { sync = true; tb.Text = max.ToString(fmt); tb.SelectionStart = tb.Text.Length; sync = false; }
            v = Math.Max(min, Math.Min(max, v));
            if (v != val) { val = v; if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        tb.Width = Math.Max(10, Width - 64);
        tb.Left = 32;
        tb.Top = (Height - tb.Height) / 2;
    }

    int ZoneAt(Point p) { return p.X < 30 ? 0 : (p.X > Width - 31 ? 1 : -1); }

    protected override void OnMouseMove(MouseEventArgs e) { int z = ZoneAt(e.Location); if (z != zone) { zone = z; Invalidate(); } Cursor = z >= 0 ? Cursors.Hand : Cursors.Default; base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { zone = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int z = ZoneAt(e.Location);
        if (z >= 0) { dir = z == 0 ? -1 : 1; Step(dir); rep.Interval = 400; rep.Start(); }
        else tb.Focus();
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { rep.Stop(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        T.FillRound(g, new RectangleF(0, 0, Width - 1, Height - 1), 10, T.Card2);
        float cy = Height / 2f;
        using (Pen p0 = new Pen(zone == 0 ? T.Text : T.Muted, 2f))
        using (Pen p1 = new Pen(zone == 1 ? T.Text : T.Muted, 2f))
        {
            p0.StartCap = p0.EndCap = LineCap.Round; p1.StartCap = p1.EndCap = LineCap.Round;
            g.DrawLine(p0, 11, cy, 19, cy);
            g.DrawLine(p1, Width - 20, cy, Width - 12, cy);
            g.DrawLine(p1, Width - 16, cy - 4, Width - 16, cy + 4);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) rep.Dispose();
        base.Dispose(disposing);
    }
}

// ---------- Schalter ----------
class Switch : Surf
{
    bool on;
    public string Label = "";
    public event EventHandler CheckedChanged;

    public Switch() { Cursor = Cursors.Hand; }

    public bool Checked
    {
        get { return on; }
        set
        {
            if (on == value) return;
            on = value; Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e) { Checked = !on; base.OnMouseDown(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        float ty = (Height - 20) / 2f;
        T.FillRound(g, new RectangleF(0, ty, 38, 20), 10, on ? T.Accent : T.Card3);
        using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, on ? 21 : 4, ty + 3, 14, 14);
        T.Text_(g, Label, T.Ui, on ? T.Text : T.Muted, new RectangleF(48, 0, Width - 48, Height), StringAlignment.Near, StringAlignment.Center);
    }
}

// ---------- Positionswahl (Mini-Bildschirm) ----------
class PosPicker : Surf
{
    int sel = 2, hov = -1;
    public event EventHandler SelectedChanged;

    public PosPicker() { Cursor = Cursors.Hand; }

    public int Selected
    {
        get { return sel; }
        set
        {
            if (value == sel) return;
            sel = value; Invalidate();
            if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
        }
    }

    RectangleF Body { get { return new RectangleF(0, 0, Width - 1, Height - 9); } }

    int HitTest(Point p)
    {
        RectangleF b = Body;
        if (!b.Contains(p)) return -1;
        int col = Math.Min(2, (int)((p.X - b.X) * 3 / b.Width));
        int row = Math.Min(1, (int)((p.Y - b.Y) * 2 / b.Height));
        return row * 3 + col;
    }

    protected override void OnMouseMove(MouseEventArgs e) { int h = HitTest(e.Location); if (h != hov) { hov = h; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hov = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { int h = HitTest(e.Location); if (h >= 0) Selected = h; base.OnMouseDown(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Prep(e);
        g.Clear(T.Bg);
        RectangleF b = Body;
        T.FillRound(g, b, 10, T.Card);
        using (GraphicsPath p = T.Round(b, 10)) using (Pen pen = new Pen(T.Line, 1.5f)) g.DrawPath(pen, p);
        T.FillRound(g, new RectangleF(Width / 2f - 16, Height - 8, 32, 4), 2, T.Line);

        float pad = 8, zw = (b.Width - 2 * pad) / 3f, zh = (b.Height - 2 * pad) / 2f;
        for (int i = 0; i < 6; i++)
        {
            int col = i % 3, row = i / 3;
            float bw = Math.Min(34, zw - 6), bh = 16;
            float zx = b.X + pad + col * zw, zy = b.Y + pad + row * zh;
            float x = col == 0 ? zx : col == 1 ? zx + (zw - bw) / 2 : zx + zw - bw;
            float y = row == 0 ? zy : zy + zh - bh;
            RectangleF r = new RectangleF(x, y, bw, bh);
            if (i == sel)
            {
                T.FillRound(g, r, 5, T.Accent);
                T.Text_(g, "0:00", T.SmallB, Color.White, r, StringAlignment.Center, StringAlignment.Center);
            }
            else T.FillRound(g, r, 5, i == hov ? T.Card3 : T.Card2);
        }
    }
}
