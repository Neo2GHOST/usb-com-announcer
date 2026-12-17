namespace OznameniHW;

/// <summary>Configuration dialog (built in code, no designer).</summary>
internal sealed class SettingsForm : Form
{
    readonly AppSettings original;
    readonly Speaker speaker;
    readonly List<Windows.Media.SpeechSynthesis.VoiceInformation> voices;

    readonly CheckBox chkEnabled = Check("Hlasová hlášení zapnuta");
    readonly CheckBox chkBalloon = Check("Zobrazovat text hlášení i v bublině u ikony");
    readonly CheckBox chkAutostart = Check("Spouštět automaticky po přihlášení do Windows");
    readonly CheckBox chkStartCom = Check("Po spuštění oznámit připojené porty COM");
    readonly CheckBox chkUsb = Check("Připojení a odpojení USB a dalších zařízení");
    readonly CheckBox chkOnlyCom = Check("jen zařízení, která mají port COM");
    readonly CheckBox chkBt = Check("Připojení a odpojení spárovaných Bluetooth zařízení");
    readonly CheckBox chkBtLe = Check("včetně Bluetooth LE (připojují se často i samy)");
    readonly CheckBox chkDisconnect = Check("Hlásit i odpojení");
    readonly NumericUpDown numMax = new() { Minimum = 1, Maximum = 20, Width = 60 };
    readonly NumericUpDown numPoll = new() { Minimum = 0, Maximum = 600, Width = 60 };

    readonly ComboBox cmbVoice = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
    readonly TrackBar trkRate = new() { Minimum = 5, Maximum = 30, TickFrequency = 5, Width = 300 };
    readonly TrackBar trkVolume = new() { Minimum = 0, Maximum = AppSettings.MaxVolume, TickFrequency = 10, Width = 300 };
    readonly Label lblRate = new() { AutoSize = true };
    readonly Label lblVolume = new() { AutoSize = true };
    readonly TextBox txtComFormat = new() { Width = 150 };
    readonly TextBox txtTest = new() { Width = 380, Text = "Připojeno USB-SERIAL CH340, kom 15" };

    readonly Dictionary<string, TextBox> templates = new();

    readonly TextBox txtIgnore = Multi();
    readonly TextBox txtAliases = Multi();

    public event Action<AppSettings>? Applied;

    public SettingsForm(AppSettings current, Speaker speaker)
    {
        original = current;
        this.speaker = speaker;
        voices = Speaker.Voices().ToList();

        Text = "Oznámení HW-USB-COM – nastavení";
        Font = SystemFonts.MessageBoxFont;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(640, 540);
        MinimumSize = new Size(560, 480);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        Icon = Icons.Create(true);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(GeneralPage());
        tabs.TabPages.Add(VoicePage());
        tabs.TabPages.Add(TextsPage());
        tabs.TabPages.Add(FiltersPage());

        var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(90, 0) };
        var cancel = new Button { Text = "Storno", AutoSize = true, MinimumSize = new Size(90, 0), DialogResult = DialogResult.Cancel };
        var apply = new Button { Text = "Použít", AutoSize = true, MinimumSize = new Size(90, 0) };
        var defaults = new Button { Text = "Výchozí texty a filtry", AutoSize = true };
        ok.Click += (_, _) => { if (Apply()) Close(); };
        apply.Click += (_, _) => Apply();
        cancel.Click += (_, _) => Close();
        defaults.Click += (_, _) => LoadTextsAndFilters(new AppSettings());

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true, Padding = new Padding(6),
        };
        buttons.Controls.AddRange(new Control[] { cancel, apply, ok, defaults });

        Controls.Add(tabs);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;

        LoadFrom(current);
    }

    // ---------- pages ----------

    TabPage GeneralPage()
    {
        var p = Page("Obecné");
        var grid = Grid();
        grid.Controls.Add(chkEnabled);
        grid.Controls.Add(chkAutostart);
        grid.Controls.Add(chkStartCom);
        grid.Controls.Add(chkBalloon);
        grid.Controls.Add(Heading("Co hlásit"));
        grid.Controls.Add(chkUsb);
        grid.Controls.Add(Indent(chkOnlyCom));
        grid.Controls.Add(chkBt);
        grid.Controls.Add(Indent(chkBtLe));
        grid.Controls.Add(chkDisconnect);
        grid.Controls.Add(Row("Nejvýše hlášení najednou:", numMax));
        grid.Controls.Add(Row("Kontrolovat zařízení navíc každých (s, 0 = vypnuto):", numPoll));
        chkUsb.CheckedChanged += (_, _) => chkOnlyCom.Enabled = chkUsb.Checked;
        chkBt.CheckedChanged += (_, _) => chkBtLe.Enabled = chkBt.Checked;
        p.Controls.Add(grid);
        return p;
    }

    TabPage VoicePage()
    {
        var p = Page("Hlas");
        var grid = Grid();

        foreach (var v in voices)
            cmbVoice.Items.Add($"{v.DisplayName} ({v.Language})");
        if (voices.Count == 0)
            cmbVoice.Items.Add("(žádný hlas není k dispozici)");

        trkRate.ValueChanged += (_, _) => lblRate.Text = $"{trkRate.Value / 10.0:0.0}×";
        trkVolume.ValueChanged += (_, _) => lblVolume.Text = VolumeText(trkVolume.Value);

        var test = new Button { Text = "Přehrát", AutoSize = true };
        test.Click += (_, _) => speaker.Enqueue(txtTest.Text, CurrentVoice());

        grid.Controls.Add(Row("Hlas:", cmbVoice));
        grid.Controls.Add(Row("Rychlost:", trkRate, lblRate));
        grid.Controls.Add(Row("Hlasitost:", trkVolume, lblVolume));
        grid.Controls.Add(Hint("Nad 100 % se zvuk zesiluje programově; při vysokých hodnotách může být zkreslený."));
        grid.Controls.Add(Row("Výslovnost portu ({n} = číslo):", txtComFormat));
        grid.Controls.Add(Hint("Např. „kom {n}“ nebo „port {n}“. Na obrazovce se port vždy zobrazí jako COM15."));
        grid.Controls.Add(Heading("Zkouška hlasu"));
        grid.Controls.Add(Row("", txtTest, test));
        grid.Controls.Add(Hint("Další hlasy (čeština, angličtina…) lze doinstalovat ve Windows: Nastavení → Čas a jazyk → Řeč."));
        p.Controls.Add(grid);
        return p;
    }

    TabPage TextsPage()
    {
        var p = Page("Texty hlášení");
        var grid = Grid();
        grid.Controls.Add(Hint("{name} = název zařízení, {com} = port(y) COM. Text může být i bez názvu, např. „Připojen {com}“."));
        void Add(string key, string label)
        {
            var tb = new TextBox { Width = 330 };
            templates[key] = tb;
            grid.Controls.Add(Row(label, tb));
        }
        Add(nameof(AppSettings.UsbConnect), "Připojení zařízení:");
        Add(nameof(AppSettings.UsbConnectCom), "Připojení zařízení s COM:");
        Add(nameof(AppSettings.UsbDisconnect), "Odpojení zařízení:");
        Add(nameof(AppSettings.UsbDisconnectCom), "Odpojení zařízení s COM:");
        Add(nameof(AppSettings.BtConnect), "Připojení Bluetooth:");
        Add(nameof(AppSettings.BtConnectCom), "Připojení Bluetooth s COM:");
        Add(nameof(AppSettings.BtDisconnect), "Odpojení Bluetooth:");
        Add(nameof(AppSettings.BtDisconnectCom), "Odpojení Bluetooth s COM:");
        p.Controls.Add(grid);
        return p;
    }

    TabPage FiltersPage()
    {
        var p = Page("Filtry a názvy");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.Controls.Add(Hint("Ignorovaná zařízení, jedno na řádek. „^TEXT“ = ID instance začíná TEXT, jinak část ID nebo názvu. "
                                 + "ID zařízení najdete ve Správci zařízení → Vlastnosti → Podrobnosti → Cesta k instanci zařízení."));
        layout.Controls.Add(txtIgnore);
        layout.Controls.Add(Hint("Vlastní názvy pro hlášení, „vzor = název“, např. „VID_1A86&PID_7523 = programátor“ nebo „HC-05 = robot“."));
        layout.Controls.Add(txtAliases);
        p.Controls.Add(layout);
        return p;
    }

    // ---------- data ----------

    void LoadFrom(AppSettings s)
    {
        chkEnabled.Checked = s.Enabled;
        chkBalloon.Checked = s.ShowBalloon;
        chkAutostart.Checked = SafeAutostart();
        chkStartCom.Checked = s.AnnounceComPortsOnStart;
        chkUsb.Checked = s.AnnounceUsb;
        chkOnlyCom.Checked = s.OnlyComDevices;
        chkOnlyCom.Enabled = s.AnnounceUsb;
        chkBt.Checked = s.AnnounceBluetooth;
        chkBtLe.Checked = s.AnnounceBluetoothLe;
        chkBtLe.Enabled = s.AnnounceBluetooth;
        chkDisconnect.Checked = s.AnnounceDisconnect;
        numMax.Value = Math.Clamp(s.MaxAnnouncementsPerEvent, 1, 20);
        numPoll.Value = Math.Clamp(s.PollIntervalSeconds, 0, 600);

        var voice = Speaker.ResolveVoice(s.VoiceId);
        var idx = voice == null ? -1 : voices.FindIndex(v => v.Id == voice.Id);
        cmbVoice.SelectedIndex = idx >= 0 ? idx : (cmbVoice.Items.Count > 0 ? 0 : -1);
        trkRate.Value = Math.Clamp((int)Math.Round(s.Rate * 10), trkRate.Minimum, trkRate.Maximum);
        trkVolume.Value = Math.Clamp(s.Volume, 0, AppSettings.MaxVolume);
        lblRate.Text = $"{trkRate.Value / 10.0:0.0}×";
        lblVolume.Text = VolumeText(trkVolume.Value);

        LoadTextsAndFilters(s);
    }

    static string VolumeText(int v) => v > 100 ? $"{v} % (zesíleno)" : $"{v} %";

    void LoadTextsAndFilters(AppSettings s)
    {
        txtComFormat.Text = s.SpokenComFormat;
        foreach (var (key, tb) in templates)
            tb.Text = (string)typeof(AppSettings).GetProperty(key)!.GetValue(s)!;
        txtIgnore.Text = string.Join(Environment.NewLine, s.IgnorePatterns);
        txtAliases.Text = string.Join(Environment.NewLine, s.Aliases);
    }

    VoiceConfig CurrentVoice() => new(SelectedVoiceId(), trkRate.Value / 10.0, trkVolume.Value);

    string SelectedVoiceId() =>
        cmbVoice.SelectedIndex >= 0 && cmbVoice.SelectedIndex < voices.Count ? voices[cmbVoice.SelectedIndex].Id : "";

    bool Apply()
    {
        var s = original.Clone();
        s.Enabled = chkEnabled.Checked;
        s.ShowBalloon = chkBalloon.Checked;
        s.AnnounceComPortsOnStart = chkStartCom.Checked;
        s.AnnounceUsb = chkUsb.Checked;
        s.OnlyComDevices = chkOnlyCom.Checked;
        s.AnnounceBluetooth = chkBt.Checked;
        s.AnnounceBluetoothLe = chkBtLe.Checked;
        s.AnnounceDisconnect = chkDisconnect.Checked;
        s.MaxAnnouncementsPerEvent = (int)numMax.Value;
        s.PollIntervalSeconds = (int)numPoll.Value;
        s.VoiceId = SelectedVoiceId();
        s.Rate = trkRate.Value / 10.0;
        s.Volume = trkVolume.Value;
        s.SpokenComFormat = string.IsNullOrWhiteSpace(txtComFormat.Text) ? "kom {n}" : txtComFormat.Text.Trim();
        foreach (var (key, tb) in templates)
            typeof(AppSettings).GetProperty(key)!.SetValue(s, tb.Text.Trim());
        s.IgnorePatterns = Lines(txtIgnore.Text);
        s.Aliases = Lines(txtAliases.Text);

        try
        {
            if (chkAutostart.Checked != SafeAutostart())
                Autostart.Set(chkAutostart.Checked);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Automatické spuštění se nepodařilo nastavit:\n" + ex.Message, Text);
            return false;
        }

        Applied?.Invoke(s);
        return true;
    }

    static bool SafeAutostart()
    {
        try { return Autostart.IsEnabled(); } catch { return false; }
    }

    static List<string> Lines(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

    // ---------- layout helpers ----------

    static TabPage Page(string title) => new(title) { Padding = new Padding(10), UseVisualStyleBackColor = true };

    static FlowLayoutPanel Grid() => new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
    };

    static CheckBox Check(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 4, 3, 4) };

    static Control Indent(Control c)
    {
        c.Margin = new Padding(24, 0, 3, 4);
        return c;
    }

    static Label Heading(string text) => new()
    {
        Text = text, AutoSize = true, Margin = new Padding(0, 14, 0, 4),
        Font = new Font(SystemFonts.MessageBoxFont!, FontStyle.Bold),
    };

    static Label Hint(string text) => new()
    {
        Text = text, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText,
        Margin = new Padding(3, 4, 3, 8),
    };

    static TextBox Multi() => new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        Font = new Font(FontFamily.GenericMonospace, 9f), AcceptsReturn = true,
    };

    static FlowLayoutPanel Row(string label, params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
        if (label.Length > 0)
            row.Controls.Add(new Label { Text = label, AutoSize = true, MinimumSize = new Size(200, 0), Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) });
        foreach (var c in controls)
            row.Controls.Add(c);
        return row;
    }
}

/// <summary>Event history window.</summary>
internal sealed class HistoryForm : Form
{
    readonly TrayApp app;
    readonly TextBox box = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false,
        Dock = DockStyle.Fill, Font = new Font(FontFamily.GenericMonospace, 9f),
    };

    public HistoryForm(TrayApp app)
    {
        this.app = app;
        Text = "Oznámení HW-USB-COM – historie";
        Font = SystemFonts.MessageBoxFont;
        ClientSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icons.Create(true);

        var copy = new Button { Text = "Kopírovat", AutoSize = true };
        var clear = new Button { Text = "Vymazat", AutoSize = true };
        var close = new Button { Text = "Zavřít", AutoSize = true, DialogResult = DialogResult.Cancel };
        copy.Click += (_, _) => { if (box.TextLength > 0) Clipboard.SetText(box.Text); };
        clear.Click += (_, _) => app.ClearHistory();
        close.Click += (_, _) => Close();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { close, clear, copy });
        Controls.Add(box);
        Controls.Add(buttons);
        CancelButton = close;

        app.HistoryChanged += Refill;
        FormClosed += (_, _) => app.HistoryChanged -= Refill;
        Refill();
    }

    void Refill()
    {
        box.Text = string.Join(Environment.NewLine, app.History);
        box.SelectionStart = box.TextLength;
        box.ScrollToCaret();
    }
}
