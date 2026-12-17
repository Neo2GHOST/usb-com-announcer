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
        if (!forceRun && Installer.OfferInstall())
            return 0;

        using var mutex = new Mutex(true, Installer.MutexName, out bool first);
        if (!first)
        {
            MessageBox.Show("Aplikace Oznámení HW-USB-COM už běží (ikona v oznamovací oblasti).",
                "Oznámení HW-USB-COM", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
    /// Diagnostic commands (output goes to a file, the program has no console):
    ///   --dump file         devices, COM ports, voices and what "connect all" would announce
    ///   --wav file text     synthesize text with the configured voice into a WAV file
    /// </summary>
    static int RunCommand(string[] args)
    {
        try
        {
            bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
            switch (args[0].ToLowerInvariant())
            {
                case "--install":
                    ApplicationConfiguration.Initialize();
                    return Installer.Install(silent) ? 0 : 1;
                case "--uninstall":
                    ApplicationConfiguration.Initialize();
                    return Installer.Uninstall(silent) ? 0 : 1;
                case "--make-icon" when args.Length >= 2:
                    Icons.SaveIco(args[1]);
                    return 0;
                case "--dump" when args.Length >= 2:
                    File.WriteAllText(args[1], Dump(), new UTF8Encoding(true));
                    return 0;
                case "--wav" when args.Length >= 3:
                    // --wav file [--vol=N] text
                    var s = AppSettings.Load();
                    var vol = s.Volume;
                    var words = args.Skip(2).ToList();
                    if (words[0].StartsWith("--vol=", StringComparison.OrdinalIgnoreCase))
                    {
                        vol = int.Parse(words[0][6..]);
                        words.RemoveAt(0);
                    }
                    Speaker.SaveWav(string.Join(' ', words), new VoiceConfig(s.VoiceId, s.Rate, vol), args[1]);
                    return 0;
                case "--say" when args.Length >= 2:
                    var cfg = AppSettings.Load();
                    using (var sp = new Speaker(new VoiceConfig(cfg.VoiceId, cfg.Rate, cfg.Volume)))
                    {
                        sp.Enqueue(string.Join(' ', args.Skip(1)));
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

    static string Dump()
    {
        var sb = new StringBuilder();
        var settings = new AppSettings();
        var announcer = new Announcer(settings);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var snap = DeviceEnumerator.Snapshot();
        sb.AppendLine($"Zařízení: {snap.Count}, snímek trval {sw.ElapsedMilliseconds} ms");

        sb.AppendLine().AppendLine("== Porty COM ==");
        foreach (var d in snap.Values.Where(d => d.ComPort != null).OrderBy(d => d.ComNumber))
            sb.AppendLine($"{d.ComPort,-6} {d.Name} | bus: {d.BusReportedName} | {d.InstanceId} | parent: {d.ParentId}");

        sb.AppendLine().AppendLine("== Hlasy ==");
        foreach (var v in Speaker.Voices())
            sb.AppendLine($"{v.DisplayName} | {v.Language} | {v.Id}");
        sb.AppendLine($"Zvolený: {Speaker.ResolveVoice(settings.VoiceId)?.DisplayName}");

        sb.AppendLine().AppendLine("== Simulace: všechna přítomná zařízení připojena ==");
        var empty = new Dictionary<string, DeviceInfo>(StringComparer.OrdinalIgnoreCase);
        var all = DeviceMonitor.Diff(empty, snap, announcer.IsKept);
        foreach (var g in all.Added)
        {
            var tpl = g.ComPorts.Count > 0 ? settings.UsbConnectCom : settings.UsbConnect;
            var text = tpl.Replace("{name}", announcer.GroupName(g)).Replace("{com}", string.Join(", ", g.ComPorts));
            sb.AppendLine($"{text}    [{g.Root.InstanceId}, členů {g.Members.Count}]");
        }

        sb.AppendLine().AppendLine("== Simulace: odpojení každého zařízení s portem COM (texty k vyslovení) ==");
        foreach (var g in all.Added.Where(g => g.ComPorts.Count > 0))
        {
            var without = new Dictionary<string, DeviceInfo>(snap, StringComparer.OrdinalIgnoreCase);
            foreach (var m in g.Members.Append(g.Root))
                without.Remove(m.InstanceId);
            var changes = DeviceMonitor.Diff(snap, without, announcer.IsKept);
            foreach (var a in announcer.BuildPnp(changes))
                sb.AppendLine($"mluveno: \"{a.Spoken}\"   zobrazeno: \"{a.Display}\"");
        }

        sb.AppendLine().AppendLine(announcer.BuildComList(snap).Spoken);
        return sb.ToString();
    }
}
