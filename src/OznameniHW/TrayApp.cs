namespace OznameniHW;

/// <summary>Application context: tray icon, device monitors and announcements.</summary>
internal sealed class TrayApp : ApplicationContext
{
    static string AppTitle => L.T("AppTitle");
    const int DebounceMs = 700;
    const int HistoryLimit = 500;

    /// <summary>Hidden control created on the UI thread; all cross-thread work is marshalled through it.
    /// (SynchronizationContext.Current is not reliable after modal dialogs shown before Application.Run.)</summary>
    readonly Control invoker;
    readonly NotifyIcon tray;
    readonly Icon iconActive = Icons.Create(true);
    readonly Icon iconMuted = Icons.Create(false);
    ToolStripMenuItem miEnabled = null!;
    ToolStripMenuItem miPorts = null!;
    readonly DeviceChangeWindow deviceWindow;
    readonly System.Windows.Forms.Timer debounceTimer;
    readonly System.Windows.Forms.Timer pollTimer;
    readonly DeviceMonitor monitor;
    readonly BluetoothMonitor bluetooth = new();
    readonly Speaker speaker;
    readonly Announcer announcer;
    readonly List<string> history = new();

    readonly EventWaitHandle exitEvent;
    readonly RegisteredWaitHandle exitWait;
    AppSettings settings;
    int scanning;         // 1 while a rescan runs
    bool rescanPending;    // another change arrived during a rescan
    SettingsForm? settingsForm;
    HistoryForm? historyForm;

    public event Action? HistoryChanged;

    public TrayApp()
    {
        invoker = new Control();
        invoker.CreateControl();
        _ = invoker.Handle;
        settings = AppSettings.Load();
        L.Set(settings.Lang);
        announcer = new Announcer(settings);
        speaker = new Speaker(VoiceConfig.From(settings));
        monitor = new DeviceMonitor();

        tray = new NotifyIcon { ContextMenuStrip = BuildMenu(), Visible = true };
        tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowSettings(); };

        deviceWindow = new DeviceChangeWindow();
        deviceWindow.DeviceChanged += msg =>
        {
            TraceLog.Write($"WM_DEVICECHANGE 0x{msg:X4}");
            debounceTimer!.Stop();
            debounceTimer.Start();
        };

        debounceTimer = new System.Windows.Forms.Timer { Interval = DebounceMs };
        debounceTimer.Tick += (_, _) => { debounceTimer.Stop(); RequestRescan(); };

        // Safety net in case a change notification is missed.
        pollTimer = new System.Windows.Forms.Timer();
        pollTimer.Tick += (_, _) => RequestRescan();

        bluetooth.Changed += OnBluetoothChanged;

        // The installer / uninstaller asks a running instance to exit through this event.
        exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.ExitEventName);
        exitWait = ThreadPool.RegisterWaitForSingleObject(exitEvent, (_, _) =>
        {
            TraceLog.Write("Požadavek na ukončení (instalace)");
            Ui(ExitThread);
        }, null, Timeout.Infinite, executeOnlyOnce: true);

        ApplySettings(settings, save: false);
        AddHistory(L.T("Started", monitor.Current.Count, PortsSummary()));
        TraceLog.Write($"Připraveno: {monitor.Current.Count} zařízení, porty {PortsSummary()}");
        tray.ShowBalloonTip(3000, AppTitle, L.T("Balloon.Running", PortsSummary()), ToolTipIcon.Info);
        if (settings.AnnounceComPortsOnStart)
            AnnounceComList();

        // Once per language: offer to install a voice when none matches the language.
        if (settings.VoicePromptedFor != settings.Lang)
            Ui(() => CheckVoice(markPrompted: true));
    }

    ContextMenuStrip BuildMenu()
    {
        miEnabled = new ToolStripMenuItem(L.T("Menu.Enabled"), null, (_, _) => ToggleEnabled());
        miPorts = new ToolStripMenuItem(L.T("Menu.Ports"));
        miPorts.DropDownItems.Add(L.T("Menu.Loading"));
        miPorts.DropDownOpening += (_, _) => FillPortsMenu();

        var menu = new ContextMenuStrip();
        var header = new ToolStripMenuItem(AppTitle) { Enabled = false };
        header.Font = new Font(header.Font, FontStyle.Bold);
        menu.Items.Add(header);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(miEnabled);
        menu.Items.Add(miPorts);
        menu.Items.Add(L.T("Menu.AnnouncePorts"), null, (_, _) => AnnounceComList());
        menu.Items.Add(L.T("Menu.History"), null, (_, _) => ShowHistory());
        menu.Items.Add(L.T("Menu.Settings"), null, (_, _) => ShowSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Menu.Exit"), null, (_, _) => ExitThread());
        return menu;
    }

    /// <summary>Asks to install a voice when no voice of the selected language is installed.</summary>
    void CheckVoice(bool markPrompted)
    {
        var lang = settings.Lang;
        if (markPrompted)
        {
            var s = settings.Clone();
            s.VoicePromptedFor = lang;
            settings = s;
            announcer.Settings = s;
            try { s.Save(); } catch (Exception ex) { ErrorLog.Write("Uložení nastavení", ex); }
        }
        if (Speaker.HasVoiceFor(lang))
            return;
        var fallback = Speaker.ResolveVoice("", lang)?.DisplayName ?? L.T("NoVoiceAtAll");
        TraceLog.Write($"Chybí hlas pro jazyk {lang}, náhradní {fallback}");
        if (MessageBox.Show(L.T("VoiceMissing", L.NativeName(lang), fallback), AppTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            OpenSpeechSettings();
    }

    public static void OpenSpeechSettings()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:speech") { UseShellExecute = true }); }
        catch (Exception ex) { ErrorLog.Write("ms-settings:speech", ex); }
    }

    // ---------- settings ----------

    void ApplySettings(AppSettings s, bool save)
    {
        bool languageChanged = settings.Lang != s.Lang;
        settings = s;
        L.Set(s.Lang);
        announcer.Settings = s;
        speaker.Configure(VoiceConfig.From(s));
        if (languageChanged)
        {
            var old = tray.ContextMenuStrip;
            tray.ContextMenuStrip = BuildMenu();
            old?.Dispose();
        }
        if (save)
        {
            try { s.Save(); }
            catch (Exception ex) { ErrorLog.Write("Uložení nastavení", ex); MessageBox.Show(L.T("SaveFailed") + ex.Message, AppTitle); }
        }

        if (s.AnnounceBluetooth) bluetooth.Start(); else bluetooth.Stop();

        pollTimer.Stop();
        if (s.PollIntervalSeconds > 0)
        {
            pollTimer.Interval = Math.Clamp(s.PollIntervalSeconds, 1, 3600) * 1000;
            pollTimer.Start();
        }

        miEnabled.Checked = s.Enabled;
        tray.Icon = s.Enabled ? iconActive : iconMuted;
        UpdateTooltip();
    }

    void ToggleEnabled()
    {
        var s = settings.Clone();
        s.Enabled = !s.Enabled;
        ApplySettings(s, save: true);
    }

    void ShowSettings()
    {
        if (settingsForm != null)
        {
            settingsForm.Activate();
            return;
        }
        settingsForm = new SettingsForm(settings, speaker);
        settingsForm.Applied += newSettings =>
        {
            var oldLang = settings.Lang;
            ApplySettings(newSettings, save: true);
            if (oldLang != newSettings.Lang)
            {
                // Rebuild the dialogs in the new language and check that a voice exists.
                Ui(() =>
                {
                    bool reopen = settingsForm is { IsDisposed: false, Visible: true };
                    settingsForm?.Close();
                    historyForm?.Close();
                    if (reopen)
                        ShowSettings();
                    CheckVoice(markPrompted: true);
                });
            }
        };
        settingsForm.FormClosed += (_, _) => settingsForm = null;
        settingsForm.Show();
        settingsForm.Activate();
    }

    void ShowHistory()
    {
        if (historyForm != null)
        {
            historyForm.Activate();
            return;
        }
        historyForm = new HistoryForm(this);
        historyForm.FormClosed += (_, _) => historyForm = null;
        historyForm.Show();
        historyForm.Activate();
    }

    /// <summary>Runs the action on the UI thread (asynchronously, also when called from it).</summary>
    void Ui(Action action)
    {
        if (invoker.IsDisposed)
            return;
        try
        {
            invoker.BeginInvoke(() =>
            {
                try { action(); }
                catch (Exception ex) { ErrorLog.Write("UI akce", ex); }
            });
        }
        catch (InvalidOperationException)
        {
            // handle destroyed during shutdown
        }
    }

    // ---------- device changes ----------

    void RequestRescan()
    {
        if (Interlocked.Exchange(ref scanning, 1) == 1)
        {
            rescanPending = true;
            return;
        }
        Task.Run(() =>
        {
            PnpChanges? changes = null;
            try
            {
                changes = monitor.Rescan(announcer.IsKept);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Prohledání zařízení", ex);
            }
            Ui(() =>
            {
                Interlocked.Exchange(ref scanning, 0);
                if (changes is { IsEmpty: false })
                {
                    TraceLog.Write($"Změna: přidáno {changes.Added.Count} skupin ({string.Join("; ", changes.Added.Select(g => g.Root.InstanceId))}), "
                                 + $"odebráno {changes.Removed.Count} ({string.Join("; ", changes.Removed.Select(g => g.Root.InstanceId))})");
                    foreach (var a in announcer.BuildPnp(changes))
                        Announce(a);
                    UpdateTooltip();
                }
                if (rescanPending)
                {
                    rescanPending = false;
                    RequestRescan();
                }
            });
        });
    }

    void OnBluetoothChanged(BluetoothChange change)
    {
        // Called on a thread-pool thread.
        var mac = BluetoothMonitor.NormalizeAddress(change.Address);
        var ports = mac.Length == 12
            ? monitor.Current.Values
                .Where(d => d.ComPort != null && d.InstanceId.Contains(mac, StringComparison.OrdinalIgnoreCase))
                .OrderBy(d => d.ComNumber)
                .Select(d => d.ComPort!)
                .ToList()
            : new List<string>();
        var name = announcer.AliasForName(change.Name, mac) ?? change.Name;
        var a = announcer.BuildBluetooth(name, change.Connected, change.IsLe, ports);
        if (a != null)
            Ui(() => Announce(a));
    }

    void AnnounceComList() => Announce(announcer.BuildComList(monitor.Current), force: true);

    void Announce(Announcement a, bool force = false)
    {
        TraceLog.Write($"Hlášení: {a.Display} (zapnuto={settings.Enabled})");
        AddHistory(a.Display);
        if (settings.Enabled || force)
            speaker.Enqueue(a.Spoken);
        if (settings.ShowBalloon)
            tray.ShowBalloonTip(3000, AppTitle, a.Display, ToolTipIcon.Info);
    }

    // ---------- history, menu, tooltip ----------

    public IReadOnlyList<string> History
    {
        get { lock (history) return history.ToList(); }
    }

    public void ClearHistory()
    {
        lock (history) history.Clear();
        HistoryChanged?.Invoke();
    }

    void AddHistory(string text)
    {
        lock (history)
        {
            history.Add($"{DateTime.Now:HH:mm:ss}  {text}");
            if (history.Count > HistoryLimit)
                history.RemoveRange(0, history.Count - HistoryLimit);
        }
        HistoryChanged?.Invoke();
    }

    string PortsSummary()
    {
        var ports = monitor.Current.Values.Where(d => d.ComPort != null)
            .OrderBy(d => d.ComNumber).Select(d => d.ComPort!).ToList();
        return ports.Count == 0 ? L.T("Ports.None") : string.Join(", ", ports);
    }

    void UpdateTooltip()
    {
        var text = $"{AppTitle}{(settings.Enabled ? "" : L.T("Muted"))}\nCOM: {PortsSummary()}";
        tray.Text = text.Length > 127 ? text[..124] + "…" : text;
    }

    void FillPortsMenu()
    {
        miPorts.DropDownItems.Clear();
        var ports = monitor.Current.Values.Where(d => d.ComPort != null).OrderBy(d => d.ComNumber).ToList();
        if (ports.Count == 0)
        {
            miPorts.DropDownItems.Add(new ToolStripMenuItem(L.T("Menu.NoPort")) { Enabled = false });
            return;
        }
        foreach (var p in ports)
        {
            var label = $"{p.ComPort} – {DeviceEnumerator.StripComSuffix(p.Name)}";
            var item = new ToolStripMenuItem(label) { ToolTipText = p.InstanceId };
            var spoken = $"{announcer.SpokenCom(p.ComPort!)}, {DeviceEnumerator.StripComSuffix(p.Name)}";
            item.Click += (_, _) => speaker.Enqueue(spoken);
            miPorts.DropDownItems.Add(item);
        }
    }

    protected override void ExitThreadCore()
    {
        TraceLog.Write("Ukončení aplikace (ExitThreadCore)");
        exitWait.Unregister(null);
        exitEvent.Dispose();
        tray.Visible = false;
        debounceTimer.Stop();
        pollTimer.Stop();
        bluetooth.Dispose();
        deviceWindow.Dispose();
        speaker.Dispose();
        settingsForm?.Close();
        historyForm?.Close();
        tray.Dispose();
        invoker.Dispose();
        base.ExitThreadCore();
    }
}
