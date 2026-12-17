using Windows.Media.SpeechSynthesis;

namespace OznameniHW;

/// <summary>Configuration dialog (built in code, no designer). Texts follow the current language.</summary>
internal sealed class SettingsForm : Form
{
    readonly AppSettings original;
    readonly Speaker speaker;
    readonly List<VoiceInformation> allVoices;
    List<VoiceInformation> listedVoices = new();
    string formLanguage;   // language selected in the combo box

    readonly ComboBox cmbLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    readonly CheckBox chkEnabled = Check(L.T("Menu.Enabled"));
    readonly CheckBox chkBalloon = Check(L.T("S.Balloon"));
    readonly CheckBox chkAutostart = Check(L.T("S.Autostart"));
    readonly CheckBox chkStartCom = Check(L.T("S.StartCom"));
    readonly CheckBox chkUsb = Check(L.T("S.Usb"));
    readonly CheckBox chkOnlyCom = Check(L.T("S.OnlyCom"));
    readonly CheckBox chkBt = Check(L.T("S.Bt"));
    readonly CheckBox chkBtLe = Check(L.T("S.BtLe"));
    readonly CheckBox chkDisconnect = Check(L.T("S.Disconnect"));
    readonly NumericUpDown numMax = new() { Minimum = 1, Maximum = 20, Width = 60 };
    readonly NumericUpDown numPoll = new() { Minimum = 0, Maximum = 600, Width = 60 };

    readonly ComboBox cmbVoice = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
    readonly TrackBar trkRate = new() { Minimum = 5, Maximum = 30, TickFrequency = 5, Width = 300 };
    readonly TrackBar trkVolume = new() { Minimum = 0, Maximum = AppSettings.MaxVolume, TickFrequency = 10, Width = 300 };
    readonly Label lblRate = new() { AutoSize = true };
    readonly Label lblVolume = new() { AutoSize = true };
    readonly TextBox txtComFormat = new() { Width = 150 };
    readonly TextBox txtTest = new() { Width = 380 };

    readonly Dictionary<string, TextBox> templates = new();

    readonly TextBox txtIgnore = Multi();
    readonly TextBox txtAliases = Multi();

    public event Action<AppSettings>? Applied;

    public SettingsForm(AppSettings current, Speaker speaker)
    {
        original = current;
        this.speaker = speaker;
        allVoices = Speaker.Voices().ToList();
        formLanguage = current.Lang;

        Text = L.T("S.Title", L.T("AppTitle"));
        Font = SystemFonts.MessageBoxFont;
        AutoScaleDimensions = new SizeF(7F, 15F); // Segoe UI 9 pt at 96 DPI
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(760, 600);
        MinimumSize = new Size(640, 520);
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
        var cancel = new Button { Text = L.T("S.Cancel"), AutoSize = true, MinimumSize = new Size(90, 0), DialogResult = DialogResult.Cancel };
        var apply = new Button { Text = L.T("S.Apply"), AutoSize = true, MinimumSize = new Size(90, 0) };
        var defaults = new Button { Text = L.T("S.Defaults"), AutoSize = true };
        ok.Click += (_, _) => { if (Apply()) Close(); };
        apply.Click += (_, _) => Apply();
        cancel.Click += (_, _) => Close();
        defaults.Click += (_, _) =>
        {
            var d = new AppSettings { Language = formLanguage };
            LoadTextsAndFilters(d);
        };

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
        cmbLanguage.SelectedIndexChanged += (_, _) => LanguageChanged();
    }

    // ---------- pages ----------

    TabPage GeneralPage()
    {
        var p = Page(L.T("S.TabGeneral"));
        var grid = Grid();
        foreach (var code in L.Codes)
            cmbLanguage.Items.Add(L.NativeName(code));
        grid.Controls.Add(Row(L.T("S.Language"), cmbLanguage));
        grid.Controls.Add(chkEnabled);
        grid.Controls.Add(chkAutostart);
        grid.Controls.Add(chkStartCom);
        grid.Controls.Add(chkBalloon);
        grid.Controls.Add(Heading(L.T("S.WhatHeading")));
        grid.Controls.Add(chkUsb);
        grid.Controls.Add(Indent(chkOnlyCom));
        grid.Controls.Add(chkBt);
        grid.Controls.Add(Indent(chkBtLe));
        grid.Controls.Add(chkDisconnect);
        grid.Controls.Add(Row(L.T("S.Max"), numMax));
        grid.Controls.Add(Row(L.T("S.Poll"), numPoll));
        chkUsb.CheckedChanged += (_, _) => chkOnlyCom.Enabled = chkUsb.Checked;
        chkBt.CheckedChanged += (_, _) => chkBtLe.Enabled = chkBt.Checked;
        p.Controls.Add(grid);
        return p;
    }

    TabPage VoicePage()
    {
        var p = Page(L.T("S.TabVoice"));
        var grid = Grid();

        trkRate.ValueChanged += (_, _) => lblRate.Text = $"{trkRate.Value / 10.0:0.0}×";
        trkVolume.ValueChanged += (_, _) => lblVolume.Text = VolumeText(trkVolume.Value);

        var test = new Button { Text = L.T("S.Play"), AutoSize = true };
        test.Click += (_, _) => speaker.Enqueue(txtTest.Text, CurrentVoice());
        var speechSettings = new Button { Text = L.T("S.SpeechSettings"), AutoSize = true };
        speechSettings.Click += (_, _) => TrayApp.OpenSpeechSettings();

        grid.Controls.Add(Row(L.T("S.Voice"), cmbVoice));
        grid.Controls.Add(Row(L.T("S.Rate"), trkRate, lblRate));
        grid.Controls.Add(Row(L.T("S.Volume"), trkVolume, lblVolume));
        grid.Controls.Add(Hint(L.T("S.VolumeHint")));
        grid.Controls.Add(Row(L.T("S.ComFormat"), txtComFormat));
        grid.Controls.Add(Hint(L.T("S.ComFormatHint")));
        grid.Controls.Add(Heading(L.T("S.TestHeading")));
        grid.Controls.Add(Row("", txtTest, test));
        grid.Controls.Add(Hint(L.T("S.VoicesHint")));
        grid.Controls.Add(speechSettings);
        p.Controls.Add(grid);
        return p;
    }

    TabPage TextsPage()
    {
        var p = Page(L.T("S.TabTexts"));
        var grid = Grid();
        grid.Controls.Add(Hint(L.T("S.TextsHint")));
        foreach (var key in AppSettings.TemplateKeys)
        {
            var tb = new TextBox { Width = 330 };
            templates[key] = tb;
            grid.Controls.Add(Row(L.T("S.T." + key), tb));
        }
        p.Controls.Add(grid);
        return p;
    }

    TabPage FiltersPage()
    {
        var p = Page(L.T("S.TabFilters"));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.Controls.Add(Hint(L.T("S.IgnoreHint")));
        layout.Controls.Add(txtIgnore);
        layout.Controls.Add(Hint(L.T("S.AliasHint")));
        layout.Controls.Add(txtAliases);
        p.Controls.Add(layout);
        return p;
    }

    // ---------- data ----------

    void LoadFrom(AppSettings s)
    {
        cmbLanguage.SelectedIndex = Math.Max(0, Array.IndexOf(L.Codes, s.Lang));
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

        FillVoices(s.Lang, s.VoiceId);
        trkRate.Value = Math.Clamp((int)Math.Round(s.Rate * 10), trkRate.Minimum, trkRate.Maximum);
        trkVolume.Value = Math.Clamp(s.Volume, 0, AppSettings.MaxVolume);
        lblRate.Text = $"{trkRate.Value / 10.0:0.0}×";
        lblVolume.Text = VolumeText(trkVolume.Value);

        LoadTextsAndFilters(s);
    }

    /// <summary>Voice list: "automatic" first, then voices of the language, then all others.</summary>
    void FillVoices(string language, string selectedId)
    {
        var own = Speaker.VoicesFor(language);
        listedVoices = own.Concat(allVoices.Where(v => !own.Contains(v))).ToList();
        cmbVoice.Items.Clear();
        var auto = Speaker.ResolveVoice("", language);
        cmbVoice.Items.Add($"{L.T("S.VoiceAuto")}: {auto?.DisplayName ?? L.T("NoVoiceAtAll")}");
        foreach (var v in listedVoices)
            cmbVoice.Items.Add($"{v.DisplayName} ({v.Language})");
        var idx = listedVoices.FindIndex(v => v.Id == selectedId);
        cmbVoice.SelectedIndex = idx >= 0 ? idx + 1 : 0;
    }

    void LoadTextsAndFilters(AppSettings s)
    {
        txtComFormat.Text = s.Text(nameof(AppSettings.SpokenComFormat));
        foreach (var (key, tb) in templates)
            tb.Text = s.Text(key);
        txtIgnore.Text = string.Join(Environment.NewLine, s.IgnorePatterns);
        txtAliases.Text = string.Join(Environment.NewLine, s.Aliases);
        UpdateTestText();
    }

    void LanguageChanged()
    {
        var newLang = L.Codes[Math.Max(0, cmbLanguage.SelectedIndex)];
        if (newLang == formLanguage)
            return;
        var oldLang = formLanguage;
        formLanguage = newLang;

        // Texts still at the old language's default switch to the new language's default.
        void Switch(TextBox tb, string key)
        {
            if (tb.Text.Trim() == L.Default(key, oldLang) || tb.Text.Trim().Length == 0)
                tb.Text = L.Default(key, newLang);
        }
        Switch(txtComFormat, nameof(AppSettings.SpokenComFormat));
        foreach (var (key, tb) in templates)
            Switch(tb, key);

        FillVoices(newLang, "");
        UpdateTestText();
    }

    void UpdateTestText()
    {
        var number = "15";
        var com = (txtComFormat.Text.Length > 0 ? txtComFormat.Text : "COM {n}").Replace("{n}", number);
        txtTest.Text = (templates.TryGetValue(nameof(AppSettings.UsbConnectCom), out var tb) ? tb.Text : "{name}, {com}")
            .Replace("{name}", "USB-SERIAL CH340").Replace("{com}", com);
    }

    VoiceConfig CurrentVoice() => new(SelectedVoiceId(), trkRate.Value / 10.0, trkVolume.Value, formLanguage);

    string SelectedVoiceId() =>
        cmbVoice.SelectedIndex >= 1 && cmbVoice.SelectedIndex - 1 < listedVoices.Count
            ? listedVoices[cmbVoice.SelectedIndex - 1].Id
            : "";

    bool Apply()
    {
        var s = original.Clone();
        s.Language = formLanguage;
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
        s.SetText(nameof(AppSettings.SpokenComFormat), txtComFormat.Text);
        foreach (var (key, tb) in templates)
            s.SetText(key, tb.Text);
        s.IgnorePatterns = Lines(txtIgnore.Text);
        s.Aliases = Lines(txtAliases.Text);

        try
        {
            if (chkAutostart.Checked != SafeAutostart())
                Autostart.Set(chkAutostart.Checked);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.T("S.AutostartFailed") + ex.Message, Text);
            return false;
        }

        Applied?.Invoke(s);
        return true;
    }

    static string VolumeText(int v) => v > 100 ? $"{v} % {L.T("S.Amplified")}" : $"{v} %";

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
        Text = text, AutoSize = true, MaximumSize = new Size(690, 0), ForeColor = SystemColors.GrayText,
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
            row.Controls.Add(new Label { Text = label, AutoSize = true, MinimumSize = new Size(210, 0), Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) });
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
        Text = L.T("H.Title", L.T("AppTitle"));
        Font = SystemFonts.MessageBoxFont;
        AutoScaleDimensions = new SizeF(7F, 15F); // Segoe UI 9 pt at 96 DPI
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icons.Create(true);

        var copy = new Button { Text = L.T("H.Copy"), AutoSize = true };
        var clear = new Button { Text = L.T("H.Clear"), AutoSize = true };
        var close = new Button { Text = L.T("H.Close"), AutoSize = true, DialogResult = DialogResult.Cancel };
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
