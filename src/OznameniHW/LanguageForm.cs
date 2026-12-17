namespace OznameniHW;

/// <summary>Language selection shown at the first start and at the beginning of an installation.</summary>
internal sealed class LanguageForm : Form
{
    readonly ListBox list = new()
    {
        Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font(SystemFonts.MessageBoxFont!.FontFamily, 12f),
    };

    public string Selected => L.Codes[Math.Max(0, list.SelectedIndex)];

    LanguageForm(string current)
    {
        Text = "Jazyk · Language · Sprache · 语言";
        Font = SystemFonts.MessageBoxFont;
        AutoScaleDimensions = new SizeF(7F, 15F); // Segoe UI 9 pt at 96 DPI
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(360, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        TopMost = true;
        Icon = Icons.Create(true);

        var label = new Label
        {
            Text = "Vyberte jazyk / Choose a language /\nSprache wählen / 选择语言:",
            Dock = DockStyle.Top, AutoSize = false, Height = 44, Padding = new Padding(4, 6, 4, 0),
        };
        foreach (var code in L.Codes)
            list.Items.Add(L.NativeName(code));
        list.SelectedIndex = Math.Max(0, Array.IndexOf(L.Codes, current));
        list.DoubleClick += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(90, 0) };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
        buttons.Controls.Add(ok);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 0) };
        body.Controls.Add(list);
        Controls.Add(body);
        Controls.Add(buttons);
        Controls.Add(label);
        AcceptButton = ok;
    }

    /// <summary>
    /// Shows the dialog with the current language preselected, stores the choice and switches
    /// the user interface to it. Closing the dialog keeps the preselected language.
    /// </summary>
    public static string ChooseAndSave()
    {
        var s = AppSettings.Load();
        using var form = new LanguageForm(s.Lang);
        form.ShowDialog();
        var code = form.Selected;
        if (s.Language != code)
        {
            if (s.Lang != code)
                s.VoiceId = ""; // the voice follows the new language
            s.Language = code;
            try { s.Save(); }
            catch (Exception ex) { ErrorLog.Write("Uložení jazyka", ex); }
        }
        L.Set(code);
        return code;
    }
}
