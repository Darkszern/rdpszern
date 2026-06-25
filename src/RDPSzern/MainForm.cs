namespace RDPSzern;

internal sealed class MainForm : Form
{
    private readonly GlobalHook _hook = new();
    private readonly AutoClicker _clicker = new();
    private readonly MacroEngine _macro;

    // Hotkeys (virtual key codes)
    private int _clickerHotkey = (int)Keys.F6;
    private int _macroPlayHotkey = (int)Keys.F7;

    // RDP tab
    private Label _rdpStatus = null!;

    // Autoclicker tab
    private NumericUpDown _cps = null!;
    private ComboBox _button = null!;
    private Label _clickerState = null!;

    // Macro tab
    private Label _macroState = null!;
    private CheckBox _macroLoop = null!;
    private CheckBox _macroMouseMoves = null!;

    private NotifyIcon _tray = null!;

    public MainForm()
    {
        _macro = new MacroEngine(_hook);

        Text = "RDPSzern – RDP Keep-Alive & Macros";
        Width = 540;
        Height = 480;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildRdpTab());
        tabs.TabPages.Add(BuildClickerTab());
        tabs.TabPages.Add(BuildMacroTab());
        Controls.Add(tabs);

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "RDPSzern",
            Visible = true,
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Anzeigen", null, (_, _) => { Show(); WindowState = FormWindowState.Normal; });
        menu.Items.Add("Beenden", null, (_, _) => { _tray.Visible = false; Application.Exit(); });
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; };

        _clicker.StateChanged += running => BeginInvoke(() =>
            _clickerState.Text = running ? "Status: LÄUFT" : "Status: gestoppt");
        _macro.Changed += () => BeginInvoke(UpdateMacroState);

        _hook.KeyDown += OnGlobalKeyDown;
        Load += (_, _) => _hook.Install();
        FormClosing += (_, _) => { _hook.Dispose(); _tray.Visible = false; };
    }

    // ---- RDP tab ------------------------------------------------------------

    private TabPage BuildRdpTab()
    {
        var page = new TabPage("RDP");

        var info = new Label
        {
            Text =
                "Schließe deine RDP-Session, ohne dass Roblox stoppt.\n\n" +
                "Beim Trennen wird die RDP-Session auf die Konsole umgeleitet (tscon).\n" +
                "Die Session bleibt aktiv & entsperrt – Roblox, Autoclicker und Macros\n" +
                "laufen weiter, auch wenn du das RDP-Fenster schließt.",
            Location = new Point(15, 15),
            Size = new Size(490, 100),
        };

        _rdpStatus = new Label { Location = new Point(15, 120), Size = new Size(490, 60) };
        UpdateRdpStatus();

        var btnDisconnect = new Button
        {
            Text = "RDP trennen – Roblox weiterlaufen lassen",
            Location = new Point(15, 190),
            Size = new Size(490, 50),
            BackColor = Color.FromArgb(40, 120, 60),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
        };
        btnDisconnect.Click += (_, _) =>
        {
            if (!RdpKeepAlive.IsRemoteSession)
            {
                MessageBox.Show(this,
                    "Du bist aktuell nicht über RDP verbunden.\n" +
                    "Diese Funktion funktioniert nur innerhalb einer RDP-Session.",
                    "Hinweis", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var r = MessageBox.Show(this,
                "Die RDP-Verbindung wird jetzt getrennt.\n" +
                "Roblox & deine Macros laufen weiter.\n\nFortfahren?",
                "RDP trennen", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;

            try
            {
                string msg = RdpKeepAlive.KeepAliveAndDisconnect();
                // RDP usually drops before this shows, that is expected.
                _rdpStatus.Text = msg;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Fehler: " + ex.Message, "Fehler",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        var btnCleanup = new Button
        {
            Text = "Aufräumen (Scheduled Task entfernen)",
            Location = new Point(15, 250),
            Size = new Size(490, 35),
        };
        btnCleanup.Click += (_, _) =>
        {
            RdpKeepAlive.Cleanup();
            MessageBox.Show(this, "Geplante Aufgabe entfernt.", "OK");
        };

        page.Controls.AddRange(new Control[] { info, _rdpStatus, btnDisconnect, btnCleanup });
        return page;
    }

    private void UpdateRdpStatus()
    {
        _rdpStatus.Text =
            $"Aktuelle Session-ID: {RdpKeepAlive.CurrentSessionId}\n" +
            $"Konsolen-Session-ID: {RdpKeepAlive.ConsoleSessionId}\n" +
            $"Über RDP verbunden: {(RdpKeepAlive.IsRemoteSession ? "Ja" : "Nein")}";
    }

    // ---- Autoclicker tab ----------------------------------------------------

    private TabPage BuildClickerTab()
    {
        var page = new TabPage("Autoclicker");

        var lblCps = new Label { Text = "Klicks pro Sekunde:", Location = new Point(15, 20), AutoSize = true };
        _cps = new NumericUpDown
        {
            Location = new Point(160, 18),
            Minimum = 1,
            Maximum = 1000,
            Value = 10,
            Width = 80,
        };
        _cps.ValueChanged += (_, _) => _clicker.ClicksPerSecond = (int)_cps.Value;

        var lblBtn = new Label { Text = "Maustaste:", Location = new Point(15, 55), AutoSize = true };
        _button = new ComboBox
        {
            Location = new Point(160, 52),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 120,
        };
        _button.Items.AddRange(new object[] { "Links", "Rechts" });
        _button.SelectedIndex = 0;
        _button.SelectedIndexChanged += (_, _) =>
            _clicker.Button = _button.SelectedIndex == 0 ? ClickButton.Left : ClickButton.Right;

        var lblHotkey = new Label
        {
            Text = $"Hotkey zum Starten/Stoppen: {(Keys)_clickerHotkey}",
            Location = new Point(15, 95),
            AutoSize = true,
        };

        _clickerState = new Label { Text = "Status: gestoppt", Location = new Point(15, 125), AutoSize = true };

        var toggle = new Button
        {
            Text = "Start / Stop",
            Location = new Point(15, 155),
            Size = new Size(265, 40),
        };
        toggle.Click += (_, _) => _clicker.Toggle();

        page.Controls.AddRange(new Control[]
        { lblCps, _cps, lblBtn, _button, lblHotkey, _clickerState, toggle });
        return page;
    }

    // ---- Macro tab ----------------------------------------------------------

    private TabPage BuildMacroTab()
    {
        var page = new TabPage("Macros");

        var btnRecord = new Button { Text = "Aufnahme starten", Location = new Point(15, 20), Size = new Size(150, 35) };
        var btnStopRecord = new Button { Text = "Aufnahme stoppen", Location = new Point(175, 20), Size = new Size(150, 35) };
        var btnPlay = new Button { Text = $"Abspielen ({(Keys)_macroPlayHotkey})", Location = new Point(15, 65), Size = new Size(150, 35) };
        var btnStopPlay = new Button { Text = "Abspielen stoppen", Location = new Point(175, 65), Size = new Size(150, 35) };

        _macroLoop = new CheckBox { Text = "In Schleife abspielen", Location = new Point(15, 110), Checked = true, AutoSize = true };
        _macroMouseMoves = new CheckBox { Text = "Mausbewegungen aufnehmen", Location = new Point(15, 135), AutoSize = true };

        var btnSave = new Button { Text = "Speichern…", Location = new Point(15, 165), Size = new Size(150, 30) };
        var btnLoad = new Button { Text = "Laden…", Location = new Point(175, 165), Size = new Size(150, 30) };
        var btnClear = new Button { Text = "Leeren", Location = new Point(335, 165), Size = new Size(100, 30) };

        _macroState = new Label { Location = new Point(15, 210), AutoSize = true };

        btnRecord.Click += (_, _) => { _macro.RecordMouseMoves = _macroMouseMoves.Checked; _macro.StartRecording(); };
        btnStopRecord.Click += (_, _) => _macro.StopRecording();
        btnPlay.Click += (_, _) => { _macro.Loop = _macroLoop.Checked; _macro.StartPlayback(); };
        btnStopPlay.Click += (_, _) => _macro.StopPlayback();
        _macroLoop.CheckedChanged += (_, _) => _macro.Loop = _macroLoop.Checked;

        btnSave.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog { Filter = "Macro (*.json)|*.json", FileName = "macro.json" };
            if (sfd.ShowDialog(this) == DialogResult.OK) _macro.Save(sfd.FileName);
        };
        btnLoad.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "Macro (*.json)|*.json" };
            if (ofd.ShowDialog(this) == DialogResult.OK) _macro.Load(ofd.FileName);
        };
        btnClear.Click += (_, _) => _macro.Clear();

        page.Controls.AddRange(new Control[]
        {
            btnRecord, btnStopRecord, btnPlay, btnStopPlay,
            _macroLoop, _macroMouseMoves, btnSave, btnLoad, btnClear, _macroState
        });
        UpdateMacroState();
        return page;
    }

    private void UpdateMacroState()
    {
        string s = _macro.IsRecording ? "AUFNAHME…" : _macro.IsPlaying ? "ABSPIELEN…" : "bereit";
        _macroState.Text = $"Status: {s}   |   Events: {_macro.EventCount}";
    }

    // ---- Global hotkeys -----------------------------------------------------

    private bool OnGlobalKeyDown(int vk)
    {
        if (vk == _clickerHotkey)
        {
            _clicker.Toggle();
            return false;
        }
        if (vk == _macroPlayHotkey)
        {
            if (_macro.IsPlaying) _macro.StopPlayback();
            else { _macro.Loop = _macroLoop.Checked; _macro.StartPlayback(); }
            return false;
        }
        return false;
    }
}
