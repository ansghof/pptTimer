// PptTimer 1.3.1 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe LICENSE)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

// Steuerfenster: frei verschiebbar, steuert das Overlay auf dem gewaehlten Bildschirm.
class MainForm : Form
{
    const int HK_START = 1, HK_RESET = 2, HK_OVERLAY = 3, HK_PLUS = 4, HK_MINUS = 5;

    TimeCard card;
    Seg segMode, segKind, segScreen;
    Stepper stMin, stSec, stH, stM, stS, stWarn, stCrit, stWarnPct, stCritPct;
    Seg segUnit;
    Panel pnlDur, pnlClock, pnlWarn;
    PosPicker posPicker;
    Slider slSize, slOpa;
    Switch swOverlay, swTop, swHot, swAuto, swFollow;
    bool hotkeysOn;
    Btn btnCompact;
    bool compact, wantCompact;
    int fullTop, fullClientH;
    const int SC_COMPACT = 0x1010;
    bool pptActive;
    string followDevice;       // Bildschirm der laufenden Praesentation (null = keiner)
    string preferredScreen;    // vom Nutzer gewaehlter Bildschirm (bleibt gemerkt, auch wenn er kurz fehlt)
    Timer pptTimer = new Timer();
    Timer fixTimer = new Timer();
    ToolTip tips = new ToolTip();
    Btn btnStart, btnStop, btnReset, btnRefresh;
    Label lblHint, lblSizeVal, lblOpaVal, lblFoot;
    const string FootText = "Globale Tastenkürzel (Strg+Alt+…):  S Start/Stop  ·  R Reset  ·  O Ein/Aus  ·  Bild↑ / Bild↓ = ±1 Minute";
    Timer tick = new Timer();
    WallWatch sw = new WallWatch();
    Overlay ov = new Overlay();
    List<Screen> screens = new List<Screen>();
    bool hasRun;
    DateTime startWall;
    int topCounter;
    bool loading = true;
    static readonly string SettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PptTimer", "settings.txt");

    bool IsCountdown { get { return segMode.Selected == 0; } }
    bool IsDur { get { return segKind.Selected == 0; } }
    TimeSpan ClockSpan() { return new TimeSpan(stH.Value, stM.Value, stS.Value); }

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "PowerPoint-Timer " + Application.ProductVersion;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = T.Bg;
        ForeColor = T.Text;
        Font = T.Ui;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        const int X = 20, W = 420;
        int y = 16;

        card = new TimeCard { Left = X, Top = y, Width = W, Height = 120 };
        Controls.Add(card);
        y += 134;

        // Start / Stop / Reset
        btnStart = new Btn { Text = "Start", Icon = 1, Primary = true, Left = X, Top = y, Width = 172, Height = 44 };
        btnStop = new Btn { Text = "Stop", Icon = 2, Left = X + 180, Top = y, Width = 112, Height = 44 };
        btnReset = new Btn { Text = "Reset", Icon = 3, Left = X + 300, Top = y, Width = 120, Height = 44 };
        btnStart.Click += delegate { StartTimer(); };
        btnStop.Click += delegate { StopTimer(); };
        btnReset.Click += delegate { ResetTimer(); };
        Controls.Add(btnStart); Controls.Add(btnStop); Controls.Add(btnReset);
        y += 44 + 18;

        // Modus
        Section("MODUS", X, y); y += 20;
        segMode = new Seg { Left = X, Top = y, Width = W, Height = 36 };
        segMode.SetItems(new string[] { "Countdown", "Timer" }, 0);
        Controls.Add(segMode);
        y += 36 + 14;

        // Zeit
        Section("ZEIT", X, y); y += 20;
        segKind = new Seg { Left = X, Top = y, Width = W, Height = 36 };
        segKind.SetItems(new string[] { "Dauer", "Zielzeit (Uhrzeit)" }, 0);
        Controls.Add(segKind);
        y += 36 + 10;

        pnlDur = new Panel { Left = X, Top = y, Width = W, Height = 36, BackColor = T.Bg };
        stMin = new Stepper(0, 999, 10, "0") { Left = 0, Top = 0, Width = 112, Height = 36 };
        stSec = new Stepper(0, 59, 0, "00") { Left = 176, Top = 0, Width = 112, Height = 36 };
        pnlDur.Controls.Add(stMin); pnlDur.Controls.Add(stSec);
        Lbl(pnlDur, "Min", 120, 9); Lbl(pnlDur, "Sek", 296, 9);
        Controls.Add(pnlDur);

        pnlClock = new Panel { Left = X, Top = y, Width = W, Height = 36, BackColor = T.Bg };
        int nowH = (DateTime.Now.Hour + 1) % 24;
        stH = new Stepper(0, 23, nowH, "00") { Left = 0, Top = 0, Width = 108, Height = 36 };
        stM = new Stepper(0, 59, 0, "00") { Left = 124, Top = 0, Width = 108, Height = 36 };
        stS = new Stepper(0, 59, 0, "00") { Left = 248, Top = 0, Width = 108, Height = 36 };
        pnlClock.Controls.Add(stH); pnlClock.Controls.Add(stM); pnlClock.Controls.Add(stS);
        Lbl(pnlClock, ":", 111, 8); Lbl(pnlClock, ":", 235, 8); Lbl(pnlClock, "Uhr", 364, 9);
        Controls.Add(pnlClock);
        y += 36 + 6;

        lblHint = new Label { Left = X, Top = y, Width = W, Height = 18, ForeColor = T.Muted, BackColor = T.Bg, Font = T.Small };
        Controls.Add(lblHint);
        y += 18 + 18;

        // Anzeige
        Section("ANZEIGE", X, y); y += 20;
        segScreen = new Seg { Left = X, Top = y, Width = 350, Height = 46 };
        btnRefresh = new Btn { Icon = 3, Left = X + 358, Top = y, Width = 62, Height = 46 };
        btnRefresh.Click += delegate { FillScreens(); };
        Controls.Add(segScreen); Controls.Add(btnRefresh);
        y += 46 + 14;

        posPicker = new PosPicker { Left = X, Top = y, Width = 150, Height = 100 };
        Controls.Add(posPicker);
        int rx = X + 172, rw = W - 172;
        Lbl(this, "Schriftgröße", rx, y);
        lblSizeVal = new Label { Left = rx + rw - 80, Top = y, Width = 80, Height = 20, TextAlign = ContentAlignment.TopRight, ForeColor = T.Text, BackColor = T.Bg };
        slSize = new Slider { Left = rx, Top = y + 22, Width = rw, Height = 24, Minimum = 20, Maximum = 200, Value = 56 };
        Lbl(this, "Deckkraft", rx, y + 52);
        lblOpaVal = new Label { Left = rx + rw - 80, Top = y + 52, Width = 80, Height = 20, TextAlign = ContentAlignment.TopRight, ForeColor = T.Text, BackColor = T.Bg };
        slOpa = new Slider { Left = rx, Top = y + 74, Width = rw, Height = 24, Minimum = 20, Maximum = 100, Value = 100 };
        Controls.Add(lblSizeVal); Controls.Add(slSize); Controls.Add(lblOpaVal); Controls.Add(slOpa);
        y += 100 + 16;

        // Warnfarben (nur Countdown)
        pnlWarn = new Panel { Left = X, Top = y, Width = W, Height = 36, BackColor = T.Bg };
        Lbl(pnlWarn, "Gelb ab", 0, 9);
        Lbl(pnlWarn, "Rot ab", 152, 9);
        // je ein Wertepaar fuer Minuten und Prozent, damit beim Umschalten nichts verloren geht
        stWarn = new Stepper(0, 999, 5, "0") { Left = 54, Top = 0, Width = 92, Height = 36 };
        stCrit = new Stepper(0, 999, 1, "0") { Left = 198, Top = 0, Width = 92, Height = 36 };
        stWarnPct = new Stepper(0, 100, 20, "0") { Left = 54, Top = 0, Width = 92, Height = 36 };
        stCritPct = new Stepper(0, 100, 5, "0") { Left = 198, Top = 0, Width = 92, Height = 36 };
        segUnit = new Seg { Left = 300, Top = 0, Width = 120, Height = 36 };
        segUnit.SetItems(new string[] { "Min", "%" }, 0);
        pnlWarn.Controls.Add(stWarn); pnlWarn.Controls.Add(stCrit);
        pnlWarn.Controls.Add(stWarnPct); pnlWarn.Controls.Add(stCritPct);
        pnlWarn.Controls.Add(segUnit);
        Controls.Add(pnlWarn);
        y += 36 + 12;

        swOverlay = new Switch { Label = "Timer einblenden", Checked = true, Left = X, Top = y, Width = 200, Height = 26 };
        swTop = new Switch { Label = "Fenster immer oben", Left = X + 215, Top = y, Width = 205, Height = 26 };
        Controls.Add(swOverlay); Controls.Add(swTop);
        y += 26 + 8;
        swAuto = new Switch { Label = "Mit PowerPoint starten", Checked = true, Left = X, Top = y, Width = 205, Height = 26 };
        swFollow = new Switch { Label = "Präsentationsmonitor", Checked = true, Left = X + 215, Top = y, Width = 205, Height = 26 };
        Controls.Add(swAuto); Controls.Add(swFollow);
        y += 26 + 8;
        swHot = new Switch { Label = "Globale Hotkeys", Checked = true, Left = X, Top = y, Width = 205, Height = 26 };
        Controls.Add(swHot);
        tips.SetToolTip(swAuto, "Startet den Timer, sobald eine PowerPoint-Bildschirmpräsentation beginnt. Beim Beenden der Präsentation läuft er weiter.");
        tips.SetToolTip(swFollow, "Zeigt den Timer automatisch auf dem Bildschirm, auf dem die Präsentation läuft (folgt auch bei Monitorwechsel).");
        tips.SetToolTip(swHot, "Strg+Alt+S/R/O/Bild↑/Bild↓ auch außerhalb dieses Fensters.");
        y += 26 + 14;

        lblFoot = new Label { Left = X, Top = y, Width = W, Height = 34, ForeColor = Color.FromArgb(110, 118, 134), BackColor = T.Bg, Font = T.Small };
        lblFoot.Text = FootText;
        Controls.Add(lblFoot);
        y += 34 + 8;

        btnCompact = new Btn { Text = "Kompaktansicht", Icon = 4, Left = X, Top = y, Width = W, Height = 32 };
        btnCompact.Click += delegate { SetCompact(!compact); };
        Controls.Add(btnCompact);
        card.MouseDown += delegate(object s, MouseEventArgs me) { if (me.Clicks == 2) SetCompact(!compact); };
        y += 32 + 16;

        ClientSize = new Size(460, y);

        FillScreens();
        LoadSettings();
        loading = false;
        TopMost = swTop.Checked;
        UpdateVisibility();

        EventHandler overlayChanged = delegate { ApplyOverlay(); };
        EventHandler timeChanged = delegate { if (!loading) Tick(); };
        segScreen.SelectedChanged += delegate
        {
            if (loading) return;
            int si = segScreen.Selected;
            if (si >= 0 && si < screens.Count) preferredScreen = screens[si].DeviceName;
            ApplyOverlay();
        };
        posPicker.SelectedChanged += overlayChanged;
        swFollow.CheckedChanged += delegate { PptPoll(); PlaceOverlay(); };
        swAuto.CheckedChanged += delegate { pptActive = false; PptPoll(); };
        slSize.ValueChanged += overlayChanged; slOpa.ValueChanged += overlayChanged;
        swOverlay.CheckedChanged += overlayChanged;
        stMin.ValueChanged += timeChanged; stSec.ValueChanged += timeChanged;
        stH.ValueChanged += timeChanged; stM.ValueChanged += timeChanged; stS.ValueChanged += timeChanged;
        stWarn.ValueChanged += timeChanged; stCrit.ValueChanged += timeChanged;
        stWarnPct.ValueChanged += timeChanged; stCritPct.ValueChanged += timeChanged;
        segUnit.SelectedChanged += delegate { if (!loading) { UpdateVisibility(); Tick(); } };
        segMode.SelectedChanged += delegate { if (!loading) { UpdateVisibility(); ResetTimer(); } };
        segKind.SelectedChanged += delegate { if (!loading) { UpdateVisibility(); ResetTimer(); } };
        swTop.CheckedChanged += delegate { TopMost = swTop.Checked; };
        swHot.CheckedChanged += delegate { if (IsHandleCreated) SetHotkeys(swHot.Checked); };

        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        SystemEvents.PowerModeChanged += OnPowerChanged;
        SystemEvents.SessionSwitch += OnSessionChanged;

        fixTimer.Interval = 900;
        fixTimer.Tick += delegate { fixTimer.Stop(); Heal(); };
        pptTimer.Interval = 500;
        pptTimer.Tick += delegate { PptPoll(); };
        pptTimer.Start();

        tick.Interval = 100;
        tick.Tick += delegate { Tick(); };
        tick.Start();

        AutoRunIfClock();
        UpdateButtons();
        ResumeLayout(false);
        ApplyOverlay();
    }

    // ---------- UI-Helfer ----------
    void Section(string t, int x, int y)
    {
        Controls.Add(new Label { Text = t, Left = x, Top = y, AutoSize = true, ForeColor = T.Muted, BackColor = T.Bg, Font = T.SmallB });
    }

    void Lbl(Control parent, string t, int x, int y)
    {
        parent.Controls.Add(new Label { Text = t, Left = x, Top = y, AutoSize = true, ForeColor = T.Muted, BackColor = T.Bg });
    }

    void UpdateVisibility()
    {
        pnlDur.Visible = IsDur;
        pnlClock.Visible = !IsDur;
        pnlWarn.Visible = IsCountdown;
        bool pct = segUnit.Selected == 1;
        stWarn.Visible = stCrit.Visible = !pct;
        stWarnPct.Visible = stCritPct.Visible = pct;
        if (IsDur)
            lblHint.Text = IsCountdown
                ? "Zählt rückwärts bis 0, danach als  −mm:ss  in Rot weiter."
                : "Zählt aufwärts; ab dem Ziel als  +mm:ss  in Rot weiter.";
        else
            lblHint.Text = IsCountdown
                ? "Läuft automatisch bis zur Uhrzeit, danach als  −mm:ss  weiter."
                : "Läuft automatisch aufwärts; ab der Zielzeit als  +mm:ss  weiter.";
    }

    // ---------- Bildschirme ----------
    void FillScreens()
    {
        string keep = preferredScreen;

        bool wasLoading = loading;
        loading = true;
        screens.Clear();
        Screen[] all = Screen.AllScreens;
        string[] names = new string[all.Length];
        for (int i = 0; i < all.Length; i++)
        {
            screens.Add(all[i]);
            names[i] = "Bildschirm " + (i + 1) + "\n" + all[i].Bounds.Width + "×" + all[i].Bounds.Height + (all[i].Primary ? " · Haupt" : "");
        }
        int sel = -1;
        for (int i = 0; i < all.Length; i++) if (all[i].DeviceName == keep) sel = i;
        if (sel < 0)
        {
            sel = 0;
            for (int i = 0; i < all.Length; i++) if (!all[i].Primary) { sel = i; break; }
        }
        segScreen.SetItems(names, sel);
        loading = wasLoading;
        if (!loading) ApplyOverlay();
    }

    // ---------- Robustheit: Monitorwechsel, Standby, Sperren ----------
    void OnDisplaysChanged(object s, EventArgs e) { ScheduleHeal(); }

    void OnPowerChanged(object s, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) ScheduleHeal();
    }

    void OnSessionChanged(object s, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect ||
            e.Reason == SessionSwitchReason.RemoteConnect || e.Reason == SessionSwitchReason.SessionLogon)
            ScheduleHeal();
    }

    // Die Events kommen aus einem Hintergrund-Thread und oft, bevor Windows die Monitore fertig umgestellt hat.
    void ScheduleHeal()
    {
        if (!IsHandleCreated) return;
        BeginInvoke(new MethodInvoker(delegate { fixTimer.Stop(); fixTimer.Start(); }));
    }

    void Heal()
    {
        try
        {
            if (hotkeysOn) { SetHotkeys(false); SetHotkeys(swHot.Checked); }
            FillScreens();
            if (swOverlay.Checked) { ov.Hide(); ov.Show(); }
            PlaceOverlay();
            ov.KeepOnTop();
            Tick();
        }
        catch { }
    }

    // ---------- PowerPoint-Erkennung ----------
    void PptPoll()
    {
        if (loading) return;
        Rectangle b;
        bool active = PptWatch.Find(out b);
        if (active != pptActive)
        {
            pptActive = active;
            // Nur starten bzw. fortsetzen; beim Beenden der Praesentation laeuft der Timer weiter.
            if (swAuto.Checked && active) StartTimer();
        }
        string dev = null;
        if (active && swFollow.Checked) dev = Screen.FromRectangle(b).DeviceName;
        if (dev != followDevice) { followDevice = dev; PlaceOverlay(); }
    }

    // ---------- Overlay ----------
    void ApplyOverlay()
    {
        if (loading) return;
        lblSizeVal.Text = slSize.Value + " pt";
        lblOpaVal.Text = slOpa.Value + " %";
        ov.FontPt = slSize.Value;
        ov.Alpha = slOpa.Value / 100.0;
        PlaceOverlay();
        if (swOverlay.Checked) { if (!ov.Visible) ov.Show(); } else ov.Hide();
        Tick();
    }

    void PlaceOverlay()
    {
        int i = segScreen.Selected;
        Screen s = (i >= 0 && i < screens.Count) ? screens[i] : Screen.PrimaryScreen;
        if (followDevice != null)
            foreach (Screen sc in Screen.AllScreens) if (sc.DeviceName == followDevice) s = sc;
        ov.Place(s, Math.Max(0, posPicker.Selected));
    }

    // Kompaktansicht: nur Zeitanzeige + Start/Stop/Reset
    void SetCompact(bool on)
    {
        if (on == compact) return;
        if (on)
        {
            fullTop = btnCompact.Top;
            fullClientH = ClientSize.Height;
            int gap = btnStart.Top - card.Bottom;
            int newTop = btnStart.Bottom + gap;
            int bottomPad = fullClientH - btnCompact.Bottom;
            foreach (Control c in Controls)
                c.Visible = (c == card || c == btnStart || c == btnStop || c == btnReset || c == btnCompact);
            btnCompact.Top = newTop;
            btnCompact.Text = "Erweitern";
            btnCompact.Icon = 5;
            ClientSize = new Size(ClientSize.Width, newTop + btnCompact.Height + bottomPad);
        }
        else
        {
            foreach (Control c in Controls) c.Visible = true;
            UpdateVisibility();
            btnCompact.Top = fullTop;
            btnCompact.Text = "Kompaktansicht";
            btnCompact.Icon = 4;
            ClientSize = new Size(ClientSize.Width, fullClientH);
            KeepOnScreen();
        }
        btnCompact.Invalidate();
        compact = on;
    }

    // Nach dem Aufklappen das Fenster in den sichtbaren Bereich schieben (z. B. wenn es unten rechts geparkt war)
    void KeepOnScreen()
    {
        Rectangle wa = Screen.FromControl(this).WorkingArea;
        Rectangle b = Bounds;
        int x = b.X, y = b.Y;
        if (b.Bottom > wa.Bottom) y = wa.Bottom - b.Height;
        if (b.Right > wa.Right) x = wa.Right - b.Width;
        if (y < wa.Top) y = wa.Top;
        if (x < wa.Left) x = wa.Left;
        if (x != b.X || y != b.Y) Location = new Point(x, y);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.M)) { SetCompact(!compact); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (wantCompact) SetCompact(true);
        bool t = TopMost;
        TopMost = true;
        TopMost = t;
        Activate();
    }

    // ---------- Hotkeys ----------
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Dwm.Dark(Handle, T.Bg, T.Text);
        // Eintrag im Systemmenue (Rechtsklick auf die Titelleiste / Alt+Leertaste)
        IntPtr sm = Native.GetSystemMenu(Handle, false);
        Native.AppendMenu(sm, 0x800, 0, null);                                  // Trennlinie
        Native.AppendMenu(sm, 0, SC_COMPACT, "Kompaktansicht umschalten\tStrg+M");
        SetHotkeys(swHot == null || swHot.Checked);
    }

    void SetHotkeys(bool on)
    {
        if (on == hotkeysOn) return;
        if (on)
        {
            uint mod = 0x0002 | 0x0001; // CTRL | ALT
            List<string> taken = new List<string>();
            // Kein + / - : Strg+Alt ist fuer Windows dasselbe wie AltGr, und AltGr++ ist auf deutschen Tastaturen "~".
            Register(HK_START, mod | 0x4000, Keys.S, "S", taken);
            Register(HK_RESET, mod | 0x4000, Keys.R, "R", taken);
            Register(HK_OVERLAY, mod | 0x4000, Keys.O, "O", taken);
            Register(HK_PLUS, mod, Keys.PageUp, "Bild↑", taken);
            Register(HK_MINUS, mod, Keys.PageDown, "Bild↓", taken);
            if (lblFoot != null)
            {
                lblFoot.Text = taken.Count == 0 ? FootText
                    : "Von einem anderen Programm belegt: Strg+Alt+" + string.Join(", ", taken.ToArray());
                lblFoot.ForeColor = taken.Count == 0 ? Color.FromArgb(110, 118, 134) : T.Amber;
            }
        }
        else
            for (int i = 1; i <= 5; i++) Native.UnregisterHotKey(Handle, i);
        hotkeysOn = on;
    }

    void Register(int id, uint mod, Keys key, string name, List<string> taken)
    {
        if (!Native.RegisterHotKey(Handle, id, mod, (uint)key)) taken.Add(name);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0112 && (m.WParam.ToInt32() & 0xFFF0) == SC_COMPACT) { SetCompact(!compact); return; }
        if (m.Msg == 0x0312)
        {
            switch (m.WParam.ToInt32())
            {
                case HK_START: if (sw.IsRunning) StopTimer(); else StartTimer(); break;
                case HK_RESET: ResetTimer(); break;
                case HK_OVERLAY: swOverlay.Checked = !swOverlay.Checked; break;
                case HK_PLUS: Adjust(1); break;
                case HK_MINUS: Adjust(-1); break;
            }
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        for (int i = 1; i <= 5; i++) Native.UnregisterHotKey(Handle, i);
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        SystemEvents.PowerModeChanged -= OnPowerChanged;
        SystemEvents.SessionSwitch -= OnSessionChanged;
        SaveSettings();
        ov.Close();
        base.OnFormClosing(e);
    }

    void Adjust(int minutes)
    {
        loading = true;
        if (IsDur)
        {
            long s = Math.Max(0, (long)stMin.Value * 60 + stSec.Value + minutes * 60);
            stMin.Value = (int)Math.Min(999, s / 60);
            stSec.Value = (int)(s % 60);
        }
        else
        {
            double tot = ((ClockSpan().TotalMinutes + minutes) % 1440 + 1440) % 1440;
            stH.Value = (int)(tot / 60);
            stM.Value = (int)(tot % 60);
        }
        loading = false;
        Tick();
    }

    // ---------- Timer-Logik ----------
    void StartTimer()
    {
        if (sw.IsRunning) return;
        if (!IsDur) { startWall = DateTime.Now; sw.Restart(); }
        else { if (!hasRun) startWall = DateTime.Now; sw.Start(); }
        hasRun = true;
        UpdateButtons();
        Tick();
    }

    void StopTimer()
    {
        if (!sw.IsRunning || !IsDur) return;   // bei Zielzeit laeuft der Timer immer
        sw.Stop();
        UpdateButtons();
        Tick();
    }

    void ResetTimer()
    {
        sw.Reset();
        hasRun = false;
        AutoRunIfClock();
        UpdateButtons();
        Tick();
    }

    // Bei Zielzeit (Uhrzeit) startet der Timer automatisch und laeuft immer; Start/Stop sind dann ohne Funktion.
    void AutoRunIfClock()
    {
        if (IsDur) return;
        startWall = DateTime.Now;
        sw.Restart();
        hasRun = true;
    }

    void UpdateButtons()
    {
        btnStart.Enabled = IsDur && !sw.IsRunning;
        btnStop.Enabled = IsDur && sw.IsRunning;
        btnStart.Text = (hasRun && !sw.IsRunning && IsDur) ? "Weiter" : "Start";
    }

    // Laenge vom Start bis zum Ziel in ms
    long Goal()
    {
        if (IsDur) return ((long)stMin.Value * 60 + stSec.Value) * 1000;
        DateTime s = hasRun ? startWall : DateTime.Now;
        DateTime t = s.Date + ClockSpan();
        if (t < s.AddHours(-12)) t = t.AddDays(1);
        return (long)(t - s).TotalMilliseconds;
    }

    static string Fmt(long ms, bool ceil)
    {
        long s = ceil ? (ms + 999) / 1000 : ms / 1000;
        if (s >= 3600) return string.Format("{0}:{1:00}:{2:00}", s / 3600, (s / 60) % 60, s % 60);
        return string.Format("{0:00}:{1:00}", s / 60, s % 60);
    }

    // Ab welcher Restzeit (ms) wird gelb bzw. rot? Prozent beziehen sich auf die gesamte Laufzeit g.
    void Thresholds(long g, out long warnMs, out long critMs)
    {
        if (segUnit.Selected == 1)
        {
            long total = Math.Max(0, g);
            warnMs = total * stWarnPct.Value / 100;
            critMs = total * stCritPct.Value / 100;
        }
        else
        {
            warnMs = (long)stWarn.Value * 60000;
            critMs = (long)stCrit.Value * 60000;
        }
    }

    void Tick()
    {
        if (loading) return;
        long el = sw.ElapsedMilliseconds;
        long g = Goal();
        string text, status;
        Color col = Color.White, stCol = T.Muted;
        float progress = -1;
        bool over = false;

        if (IsCountdown)
        {
            long rem = g - el;
            if (rem >= 0)
            {
                text = Fmt(rem, true);
                long warnMs, critMs;
                Thresholds(g, out warnMs, out critMs);
                if (critMs > 0 && rem <= critMs) col = T.Red;
                else if (warnMs > 0 && rem <= warnMs) col = T.Amber;
            }
            else
            {
                text = "-" + Fmt(-rem, false);
                col = (el / 500) % 2 == 0 ? T.Red : Color.FromArgb(160, 40, 40);
                over = true;
            }
            if (g > 0) progress = rem <= 0 ? 0 : rem / (float)g;
        }
        else
        {
            bool hasTarget = !IsDur || g > 0;
            if (hasRun && hasTarget && el > g) { text = "+" + Fmt(el - g, false); col = T.Red; over = true; }
            else text = Fmt(el, false);
            if (hasTarget && g > 0) progress = Math.Min(1f, el / (float)g);
        }

        if (over) { status = IsCountdown ? "ZEIT ABGELAUFEN" : "ÜBER DEM ZIEL"; stCol = T.Red; }
        else if (sw.IsRunning) { status = "LÄUFT"; stCol = T.Green; }
        else if (hasRun) { status = "GESTOPPT"; stCol = T.Amber; }
        else { status = "BEREIT"; stCol = T.Muted; }

        card.Time = text;
        card.Col = col == Color.White ? T.Text : col;
        card.Status = status;
        card.StatusCol = stCol;
        card.Progress = progress;
        card.Paused = !sw.IsRunning;
        ov.Paused = !sw.IsRunning;
        card.Goal = (pptActive ? "Präsentation aktiv  ·  " : "") +
            (IsDur ? (g > 0 ? "Ziel " + Fmt(g, true) : "") : "Ziel " + ClockSpan().ToString());
        card.Invalidate();

        ov.Display = text;
        ov.Fg = col;
        if (ov.NeedsRelayout()) PlaceOverlay();
        if (ov.Visible)
        {
            ov.Render();
            if (++topCounter % 3 == 0) ov.KeepOnTop();
        }
    }

    // ---------- Einstellungen ----------
    void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsFile)) return;
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(SettingsFile))
            {
                int p = line.IndexOf('=');
                if (p > 0) d[line.Substring(0, p)] = line.Substring(p + 1);
            }
            stMin.Value = (int)Num(d, "min", 0, 999, stMin.Value);
            stSec.Value = (int)Num(d, "sec", 0, 59, stSec.Value);
            stWarn.Value = (int)Num(d, "warn", 0, 999, stWarn.Value);
            stCrit.Value = (int)Num(d, "crit", 0, 999, stCrit.Value);
            stWarnPct.Value = (int)Num(d, "warnpct", 0, 100, stWarnPct.Value);
            stCritPct.Value = (int)Num(d, "critpct", 0, 100, stCritPct.Value);
            if (d.ContainsKey("unit") && d["unit"] == "pct") segUnit.Selected = 1;
            slSize.Value = (int)Num(d, "size", slSize.Minimum, slSize.Maximum, slSize.Value);
            slOpa.Value = (int)Num(d, "opacity", slOpa.Minimum, slOpa.Maximum, slOpa.Value);
            posPicker.Selected = (int)Num(d, "pos", 0, 5, posPicker.Selected);
            if (d.ContainsKey("overlay")) swOverlay.Checked = d["overlay"] != "off";
            if (d.ContainsKey("top")) swTop.Checked = d["top"] == "on";
            if (d.ContainsKey("hotkeys")) swHot.Checked = d["hotkeys"] != "off";
            if (d.ContainsKey("auto")) swAuto.Checked = d["auto"] != "off";
            wantCompact = d.ContainsKey("compact") && d["compact"] == "on";
            if (d.ContainsKey("follow")) swFollow.Checked = d["follow"] != "off";
            if (d.ContainsKey("mode") && d["mode"] == "timer") segMode.Selected = 1;
            if (d.ContainsKey("kind") && d["kind"] == "clock") segKind.Selected = 1;
            DateTime c;
            if (d.ContainsKey("clock") && DateTime.TryParseExact(d["clock"], "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out c))
            { stH.Value = c.Hour; stM.Value = c.Minute; stS.Value = c.Second; }
            if (d.ContainsKey("screen"))
            {
                if (d["screen"].Length > 0) preferredScreen = d["screen"];
                for (int i = 0; i < screens.Count; i++)
                    if (screens[i].DeviceName == preferredScreen) segScreen.Selected = i;
            }
        }
        catch { }
    }

    static decimal Num(Dictionary<string, string> d, string key, decimal lo, decimal hi, decimal def)
    {
        decimal v;
        if (d.ContainsKey(key) && decimal.TryParse(d[key], NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
            return Math.Max(lo, Math.Min(hi, v));
        return def;
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
            int si = segScreen.Selected;
            File.WriteAllLines(SettingsFile, new string[] {
                "min=" + stMin.Value, "sec=" + stSec.Value, "warn=" + stWarn.Value, "crit=" + stCrit.Value,
                "warnpct=" + stWarnPct.Value, "critpct=" + stCritPct.Value, "unit=" + (segUnit.Selected == 1 ? "pct" : "min"),
                "size=" + slSize.Value, "opacity=" + slOpa.Value, "pos=" + posPicker.Selected,
                "screen=" + (preferredScreen ?? ((si >= 0 && si < screens.Count) ? screens[si].DeviceName : "")),
                "overlay=" + (swOverlay.Checked ? "on" : "off"),
                "top=" + (swTop.Checked ? "on" : "off"),
                "hotkeys=" + (swHot.Checked ? "on" : "off"),
                "auto=" + (swAuto.Checked ? "on" : "off"),
                "compact=" + (compact ? "on" : "off"),
                "follow=" + (swFollow.Checked ? "on" : "off"),
                "mode=" + (IsCountdown ? "countdown" : "timer"),
                "kind=" + (IsDur ? "dur" : "clock"),
                "clock=" + ClockSpan().ToString()
            });
        }
        catch { }
    }
}
