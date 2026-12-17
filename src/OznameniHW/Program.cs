using System.Text;

namespace OznameniHW;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        // --run: start the tray application directly, without the installation offer.
        bool forceRun = args.Length > 0 && args[0].Equals("--run", StringComparison.OrdinalIgnoreCase);
        if (args.Length > 0 && !forceRun)
            return RunCommand(args);

        ApplicationConfiguration.Initialize();

        // Test aid: a modal dialog before Application.Run, as at the first start (language choice).
        if (args.Any(a => a.Equals("--test-modal", StringComparison.OrdinalIgnoreCase)))
        {
            using var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
            var t = new System.Windows.Forms.Timer { Interval = 300 };
            t.Tick += (_, _) => { t.Stop(); f.Close(); };
            f.Shown += (_, _) => t.Start();
            f.ShowDialog();
        }

        var settings = AppSettings.Load();
        L.Set(settings.Lang);

        // First start (no language chosen yet): ask for the language before anything else.
        bool languageAsked = false;
        if (!forceRun && settings.Language.Length == 0)
        {
            LanguageForm.ChooseAndSave();
            languageAsked = true;
        }

        if (!forceRun && Installer.OfferInstall(askLanguage: !languageAsked))
            return 0;

        using var mutex = new Mutex(true, Installer.MutexName, out bool first);
        if (!first)
        {
            MessageBox.Show(L.T("AlreadyRunning", L.T("AppTitle")), L.T("AppTitle"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 1;
        }

        TraceLog.Write($"Start {Environment.ProcessPath}, PID {Environment.ProcessId}");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => TraceLog.Write("ProcessExit");
        Application.ThreadException += (_, e) => ErrorLog.Write("UI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            ErrorLog.Write("Neošetřená výjimka", e.ExceptionObject as Exception ?? new Exception("?"));
        Application.Run(new TrayApp());
        return 0;
    }

    /// <summary>
    /// Command line (diagnostic output goes to a file, the program has no console):
    ///   --install [--silent], --uninstall [--silent], --make-icon file
    ///   --dump file [--lang=xx]               devices, ports, voices, simulated announcements
    ///   --wav file [--vol=N] [--lang=xx] text synthesize text into a WAV file
    ///   --say [--lang=xx] text                speak text
    /// </summary>
    static int RunCommand(string[] args)
    {
        try
        {
            bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
            var s = AppSettings.Load();
            var rest = new List<string>();
            foreach (var a in args.Skip(1))
            {
                if (a.StartsWith("--vol=", StringComparison.OrdinalIgnoreCase)) s.Volume = int.Parse(a[6..]);
                else if (a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) { s.Language = a[7..]; s.VoiceId = ""; }
                else if (a.StartsWith("--voice=", StringComparison.OrdinalIgnoreCase))
                    s.VoiceId = Speaker.Voices().FirstOrDefault(v => v.DisplayName.Contains(a[8..], StringComparison.OrdinalIgnoreCase))?.Id ?? "";
                else if (!a.Equals("--silent", StringComparison.OrdinalIgnoreCase)) rest.Add(a);
            }
            L.Set(s.Lang);

            switch (args[0].ToLowerInvariant())
            {
                case "--install":
                    ApplicationConfiguration.Initialize();
                    if (!silent)
                        LanguageForm.ChooseAndSave();
                    return Installer.Install(silent) ? 0 : 1;
                case "--uninstall":
                    ApplicationConfiguration.Initialize();
                    return Installer.Uninstall(silent) ? 0 : 1;
                case "--make-icon" when rest.Count >= 1:
                    Icons.SaveIco(rest[0]);
                    return 0;
                case "--render" when rest.Count >= 1:
                    ApplicationConfiguration.Initialize();
                    RenderForms(rest[0], s);
                    return 0;
                case "--dump" when rest.Count >= 1:
                    File.WriteAllText(rest[0], Dump(s), new UTF8Encoding(true));
                    return 0;
                case "--wav" when rest.Count >= 2:
                    Speaker.SaveWav(string.Join(' ', rest.Skip(1)), VoiceConfig.From(s), rest[0]);
                    return 0;
                case "--say" when rest.Count >= 1:
                    using (var sp = new Speaker(VoiceConfig.From(s)))
                    {
                        sp.Enqueue(string.Join(' ', rest));
                        sp.WaitIdle(TimeSpan.FromSeconds(30));
                    }
                    return 0;
                default:
                    return 2;
            }
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Příkaz " + args[0], ex);
            return 3;
        }
    }

    /// <summary>Diagnostics: renders the dialogs of the current language into PNG files.</summary>
    static void RenderForms(string folder, AppSettings s)
    {
        Directory.CreateDirectory(folder);
        void Save(Form f, string name)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-3000, -3000);
            f.ShowInTaskbar = false;
            f.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
            bmp.Save(Path.Combine(folder, $"{name}_{s.Lang}.png"));
        }

        using var speaker = new Speaker(VoiceConfig.From(s));
        using var form = new SettingsForm(s, speaker);
        var tabs = form.Controls.OfType<TabControl>().First();
        for (int i = 0; i < tabs.TabCount; i++)
        {
            tabs.SelectedIndex = i;
            Save(form, $"settings{i}");
        }
        form.Hide();
    }

    static string Dump(AppSettings settings)
    {
        var sb = new StringBuilder();
        var announcer = new Announcer(settings);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var snap = DeviceEnumerator.Snapshot();
        sb.AppendLine($"Devices: {snap.Count}, snapshot {sw.ElapsedMilliseconds} ms, language {settings.Lang}");

        sb.AppendLine().AppendLine("== COM ports ==");
        foreach (var d in snap.Values.Where(d => d.ComPort != null).OrderBy(d => d.ComNumber))
            sb.AppendLine($"{d.ComPort,-6} {d.Name} | bus: {d.BusReportedName} | {d.InstanceId} | parent: {d.ParentId}");

        sb.AppendLine().AppendLine("== Voices ==");
        foreach (var v in Speaker.Voices())
            sb.AppendLine($"{v.DisplayName} | {v.Language} | {v.Id}");
        sb.AppendLine($"Voice for {settings.Lang}: {Speaker.ResolveVoice(settings.VoiceId, settings.Lang)?.DisplayName}" +
                      $" (language voice installed: {Speaker.HasVoiceFor(settings.Lang)})");

        sb.AppendLine().AppendLine("== Simulation: all present devices connected ==");
        var empty = new Dictionary<string, DeviceInfo>(StringComparer.OrdinalIgnoreCase);
        var all = DeviceMonitor.Diff(empty, snap, announcer.IsKept);
        foreach (var g in all.Added)
        {
            var tpl = settings.Text(g.ComPorts.Count > 0 ? nameof(AppSettings.UsbConnectCom) : nameof(AppSettings.UsbConnect));
            var text = tpl.Replace("{name}", announcer.GroupName(g)).Replace("{com}", string.Join(", ", g.ComPorts));
            sb.AppendLine($"{text}    [{g.Root.InstanceId}, members {g.Members.Count}]");
        }

        sb.AppendLine().AppendLine("== Simulation: each device with a COM port disconnected ==");
        foreach (var g in all.Added.Where(g => g.ComPorts.Count > 0))
        {
            var without = new Dictionary<string, DeviceInfo>(snap, StringComparer.OrdinalIgnoreCase);
            foreach (var m in g.Members.Append(g.Root))
                without.Remove(m.InstanceId);
            var changes = DeviceMonitor.Diff(snap, without, announcer.IsKept);
            foreach (var a in announcer.BuildPnp(changes))
                sb.AppendLine($"spoken: \"{a.Spoken}\"   shown: \"{a.Display}\"");
        }

        sb.AppendLine().AppendLine("== Bluetooth sample ==");
        var bt = announcer.BuildBluetooth("HC-05", true, false, new[] { "COM18" });
        sb.AppendLine(bt?.Spoken ?? "(off)");
        sb.AppendLine().AppendLine(announcer.BuildComList(snap).Spoken);
        return sb.ToString();
    }
}
