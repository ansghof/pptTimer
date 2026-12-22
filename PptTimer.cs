// PptTimer 1.3.1 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe LICENSE)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text.RegularExpressions;

static class Native
{
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetSystemMenu(IntPtr h, bool revert);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool AppendMenu(IntPtr menu, uint flags, uint id, string text);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
}

static class Native2
{
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr hdcDst, ref POINT pDst, ref SIZE sz,
        IntPtr hdcSrc, ref POINT pSrc, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
}

// Rahmenloses, klick-durchlaessiges Fenster mit voll transparentem Hintergrund (Per-Pixel-Alpha).
// Nur der Text (mit Umrandung) ist sichtbar; alles andere ist durchsichtig.
class Overlay : Form
{
    public string Display = "00:00";
    public Color Fg = Color.White;
    public float FontPt = 48;
    public double Alpha = 1.0;
    public bool Paused;          // Pausesymbol links neben der Zeit, solange der Timer nicht laeuft
    int lastLen = -1;
    bool iconRight;
    int curPos = 2;
    int slotL, slotR;            // reservierter Platz fuer das Symbol (damit die Ziffern nicht springen)
    int px, py;

    public Overlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // TOOLWINDOW | NOACTIVATE | TRANSPARENT (Klicks gehen durch) | LAYERED | TOPMOST
            cp.ExStyle |= 0x80 | 0x08000000 | 0x20 | 0x80000 | 0x8;
            return cp;
        }
    }

    float EmPx { get { return FontPt * 96f / 72f; } }
    float Stroke { get { return Math.Max(2f, EmPx / 11f); } }

    GraphicsPath TextPath(string s)
    {
        GraphicsPath gp = new GraphicsPath();
        using (FontFamily ff = new FontFamily("Segoe UI"))
            gp.AddString(s, ff, (int)FontStyle.Bold, EmPx, PointF.Empty, StringFormat.GenericTypographic);
        return gp;
    }

    public void Place(Screen scr, int pos)
    {
        string sample = Display.Length > 6 ? "88:88:88" : "-88:88";
        RectangleF sb;
        using (GraphicsPath gp = TextPath(sample)) sb = gp.GetBounds();
        int pad = (int)Math.Ceiling(Stroke) + 4;
        int slot = (int)Math.Ceiling(EmPx * 0.65f);
        curPos = pos;
        bool leftPos = (pos == 0 || pos == 3);
        iconRight = leftPos;                          // links verankert: Symbol rechts, damit die Ziffern am Rand bleiben
        slotL = leftPos ? 0 : slot;
        slotR = (leftPos || pos == 1 || pos == 4) ? slot : 0;   // mittig: beidseitig gleich viel Platz, damit die Zeit zentriert bleibt
        int w = (int)Math.Ceiling(sb.Width) + 2 * pad + slotL + slotR, h = (int)Math.Ceiling(sb.Height) + 2 * pad;
        Rectangle b = scr.Bounds;
        int m = 24, x, y;
        switch (pos)
        {
            case 0: x = b.Left + m; y = b.Top + m; break;
            case 1: x = b.Left + (b.Width - w) / 2; y = b.Top + m; break;
            case 2: x = b.Right - w - m; y = b.Top + m; break;
            case 3: x = b.Left + m; y = b.Bottom - h - m; break;
            case 4: x = b.Left + (b.Width - w) / 2; y = b.Bottom - h - m; break;
            default: x = b.Right - w - m; y = b.Bottom - h - m; break;
        }
        px = x; py = y;
        SetBounds(x, y, w, h);
        lastLen = Display.Length;
        Render();
    }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        return T.Round(new RectangleF(x, y, w, h), r);
    }

    public bool NeedsRelayout() { return Display.Length != lastLen; }

    public void KeepOnTop()
    {
        // HWND_TOPMOST, NOMOVE|NOSIZE|NOACTIVATE
        Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
    }

    public void Render()
    {
        int w = Width, h = Height;
        if (w <= 0 || h <= 0) return;
        IntPtr hwnd = Handle;
        string sample = Display.Length > 6 ? "88:88:88" : "-88:88";
        RectangleF sb, tb;
        using (GraphicsPath sp = TextPath(sample)) sb = sp.GetBounds();
        using (Bitmap bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            using (GraphicsPath gp = TextPath(Display))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Ausrichten an den Ziffernplaetzen (alle Ziffern als 8), nicht an der sichtbaren Tinte -
                // sonst springt die Zeit, weil z. B. eine 1 schmaler ist als eine 5
                using (GraphicsPath rp = TextPath(Regex.Replace(Display, "[0-9]", "8"))) tb = rp.GetBounds();
                int pad = (int)Math.Ceiling(Stroke) + 4;
                float tx;
                using (Matrix mt = new Matrix())
                {
                    // Ziffern am Bildschirmrand verankern: links buendig links, rechts buendig rechts, sonst zentriert
                    if (curPos == 0 || curPos == 3) tx = (pad + slotL) - tb.X;
                    else if (curPos == 2 || curPos == 5) tx = (w - pad - slotR) - (tb.X + tb.Width);
                    else tx = slotL + (w - slotL - slotR) / 2f - (tb.X + tb.Width / 2f);
                    mt.Translate(tx, pad - sb.Y);
                    gp.Transform(mt);
                }
                RectangleF tt = tb; tt.Offset(tx, 0);
                using (Pen pen = new Pen(Color.Black, Stroke * 2f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, gp);
                }
                using (Brush br = new SolidBrush(Fg)) g.FillPath(br, gp);

                if (Paused)
                {
                    // Pausesymbol: zwei Balken, gleiche Optik wie die Ziffern (Umrandung + Fuellung)
                    float bw = EmPx * 0.12f, gap = EmPx * 0.10f, bh = sb.Height * 0.78f;
                    float iw = 2 * bw + gap;
                    float gapT = EmPx * 0.14f + Stroke;   // Abstand zur Zeit (inkl. Umrandung)
                    float ix = iconRight ? tt.Right + gapT : tt.Left - gapT - iw;
                    float iy = pad + (sb.Height - bh) / 2f;
                    using (GraphicsPath ip = new GraphicsPath())
                    {
                        ip.AddPath(RoundRect(ix, iy, bw, bh, bw * 0.3f), false);
                        ip.AddPath(RoundRect(ix + bw + gap, iy, bw, bh, bw * 0.3f), false);
                        using (Pen pen = new Pen(Color.Black, Stroke * 2f)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, ip); }
                        using (Brush br = new SolidBrush(Fg)) g.FillPath(br, ip);
                    }
                }
            }
            IntPtr screenDc = Native2.GetDC(IntPtr.Zero);
            IntPtr memDc = Native2.CreateCompatibleDC(screenDc);
            IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native2.SelectObject(memDc, hBmp);
            Native2.POINT dst = new Native2.POINT(); dst.x = px; dst.y = py;
            Native2.POINT src = new Native2.POINT();
            Native2.SIZE sz = new Native2.SIZE(); sz.cx = w; sz.cy = h;
            Native2.BLEND bl = new Native2.BLEND();
            bl.Op = 0; bl.Flags = 0; bl.Alpha = (byte)Math.Max(0, Math.Min(255, (int)(Alpha * 255))); bl.Format = 1; // AC_SRC_ALPHA
            Native2.UpdateLayeredWindow(hwnd, screenDc, ref dst, ref sz, memDc, ref src, 0, ref bl, 2); // ULW_ALPHA
            Native2.SelectObject(memDc, old);
            Native2.DeleteObject(hBmp);
            Native2.DeleteDC(memDc);
            Native2.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        Native.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
