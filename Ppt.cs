// PptTimer 1.3.0 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe LICENSE)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

// Zeitmessung auf Basis der Systemuhr: laeuft auch durch Standby/Ruhezustand korrekt weiter.
class WallWatch
{
    long acc;
    DateTime t0;
    bool run;

    public bool IsRunning { get { return run; } }

    public long ElapsedMilliseconds
    {
        get
        {
            long cur = run ? (long)(DateTime.UtcNow - t0).TotalMilliseconds : 0;
            return acc + Math.Max(0, cur);
        }
    }

    public void Start() { if (!run) { t0 = DateTime.UtcNow; run = true; } }
    public void Stop() { if (run) { acc = ElapsedMilliseconds; run = false; } }
    public void Reset() { acc = 0; run = false; }
    public void Restart() { acc = 0; t0 = DateTime.UtcNow; run = true; }
}

// Erkennt eine laufende PowerPoint-Bildschirmpraesentation (Fenster der Klasse "screenClass")
// und liefert deren Position, damit das Overlay dem richtigen Monitor folgen kann.
static class PptWatch
{
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);

    static Dictionary<uint, bool> pidCache = new Dictionary<uint, bool>();

    static bool IsPowerPoint(uint pid)
    {
        bool v;
        if (pidCache.TryGetValue(pid, out v)) return v;
        try
        {
            using (Process p = Process.GetProcessById((int)pid))
            {
                string n = p.ProcessName;
                // PowerPoint (alle Versionen) und der alte PowerPoint Viewer
                v = string.Equals(n, "POWERPNT", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "PPTVIEW", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch { v = false; }
        if (pidCache.Count > 200) pidCache.Clear();
        pidCache[pid] = v;
        return v;
    }

    // Bekannte Titelanfaenge von Praesentationsfenstern ("<Name> - <Datei> - PowerPoint"), mehrere Sprachen.
    static readonly string[] Markers = new string[] {
        "PowerPoint Slide Show", "PowerPoint-Bildschirmpr", "PowerPoint Bildschirmpr", "Diaporama PowerPoint",
        "Presentación de PowerPoint", "Presentazione di PowerPoint", "Apresentação de Slides", "PowerPoint-diavoorstelling",
        "PowerPoint-bildspel", "PowerPoint-diasshow", "PowerPoint-esitys", "Pokaz slajdów", "Показ слайдов",
        "スライド ショー", "幻灯片放映", "幻燈片放映", "슬라이드 쇼", "Slayt Gösterisi", "Prezentace aplikace PowerPoint",
        "PowerPoint-diavisning", "PowerPoint diavetítés", "Prezentare PowerPoint"
    };

    // Sprachunabhaengig: Titel hat >= 3 Teile ("... PowerPoint ... - Datei - PowerPoint"), normale Editorfenster nur 2.
    static bool LooksLikeShowTitle(string t)
    {
        if (t.Length == 0) return false;
        foreach (string m in Markers)
            if (t.StartsWith(m, StringComparison.OrdinalIgnoreCase)) return true;
        string[] parts = System.Text.RegularExpressions.Regex.Split(t, @"\s+[-–—]\s+");
        return parts.Length >= 3
            && parts[0].IndexOf("PowerPoint", StringComparison.OrdinalIgnoreCase) >= 0
            && parts[parts.Length - 1].Trim().Equals("PowerPoint", StringComparison.OrdinalIgnoreCase);
    }

    public static bool Find(out Rectangle bounds)
    {
        Rectangle full = Rectangle.Empty, byTitle = Rectangle.Empty;
        bool okFull = false, okTitle = false;
        StringBuilder cls = new StringBuilder(128);
        StringBuilder title = new StringBuilder(256);

        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (okFull || !IsWindowVisible(h)) return true;
            cls.Length = 0; GetClassName(h, cls, cls.Capacity);
            // Vollbild-Praesentation: Klasse "screenClass" (in allen Sprachen gleich)
            bool isScreen = cls.ToString() == "screenClass";
            bool isTitle = false;
            if (!isScreen)
            {
                if (okTitle) return true;
                title.Length = 0; GetWindowText(h, title, title.Capacity);
                isTitle = LooksLikeShowTitle(title.ToString());
            }
            if (!isScreen && !isTitle) return true;
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (!IsPowerPoint(pid)) return true;
            RECT r; if (!GetWindowRect(h, out r)) return true;
            Rectangle rc = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
            if (rc.Width < 100 || rc.Height < 100) return true;
            if (isScreen) { full = rc; okFull = true; }
            else { byTitle = rc; okTitle = true; }   // Fenstermodus: Klasse "PPTFrameClass"
            return true;
        }, IntPtr.Zero);

        bounds = okFull ? full : byTitle;
        return okFull || okTitle;
    }
}
