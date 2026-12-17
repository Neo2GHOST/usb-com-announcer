namespace OznameniHW;

/// <summary>Application context: tray icon, device monitors and announcements.</summary>
internal sealed class TrayApp : ApplicationContext
{
    const string AppTitle = "Oznámení HW-USB-COM";
    const int DebounceMs = 700;
    const int HistoryLimit = 500;

    readonly SynchronizationContext ui;
    readonly NotifyIcon tray;
    readonly Icon iconActive = Icons.Create(true);
    readonly Icon iconMuted = Icons.Create(false);
    readonly ToolStripMenuItem miEnabled;
    readonly ToolStripMenuItem miPorts;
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
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        settings = AppSettings.Load();
        announcer = new Announcer(settings);
        speaker = new Speaker(VoiceOf(settings));
        monitor = new DeviceMonitor();

        miEnabled = new ToolStripMenuItem("Hlasová hlášení zapnuta", null, (_, _) => ToggleEnabled());
        miPorts = new ToolStripMenuItem("Porty COM");
        miPorts.DropDownItems.Add("(načítám…)");
        miPorts.DropDownOpening += (_, _) => FillPortsMenu();

        var menu = new ContextMenuStrip();
        var header = new ToolStripMenuItem(AppTitle) { Enabled = false };
        header.Font = new Font(header.Font, FontStyle.Bold);
        menu.Items.Add(header);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(miEnabled);
        menu.Items.Add(miPorts);
        menu.Items.Add("Oznámit připojené porty COM", null, (_, _) => AnnounceComList());
        menu.Items.Add("Historie událostí…", null, (_, _) => ShowHistory());
        menu.Items.Add("Nastavení…", null, (_, _) => ShowSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Ukončit", null, (_, _) => ExitThread());

        tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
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
            ui.Post(_ => ExitThread(), null);
        }, null, Timeout.Infinite, executeOnlyOnce: true);

        ApplySettings(settings, save: false);
        AddHistory($"Spuštěno, nalezeno {monitor.Current.Count} zařízení, porty: {PortsSummary()}");
        TraceLog.Write($"Připraveno: {monitor.Current.Count} zařízení, porty {PortsSummary()}");
        tray.ShowBalloonTip(3000, AppTitle,
            $"Aplikace běží. Porty COM: {PortsSummary()}. Nastavení: pravé tlačítko na ikoně.", ToolTipIcon.Info);
        if (settings.AnnounceComPortsOnStart)
            AnnounceComList();
    }

    // ---------- settings ----------

    static VoiceConfig VoiceOf(AppSettings s) => new(s.VoiceId, s.Rate, s.Volume);

    void ApplySettings(AppSettings s, bool save)
    {
        settings = s;
        announcer.Settings = s;
        speaker.Configure(VoiceOf(s));
        if (save)
        {
            try { s.Save(); }
            catch (Exception ex) { ErrorLog.Write("Uložení nastavení", ex); MessageBox.Show("Nastavení se nepodařilo uložit:\n" + ex.Message, AppTitle); }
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
        settingsForm.Applied += newSettings => ApplySettings(newSettings, save: true);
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
            ui.Post(_ =>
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
            }, null);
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
            ui.Post(_ => Announce(a), null);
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
        return ports.Count == 0 ? "žádné" : string.Join(", ", ports);
    }

    void UpdateTooltip()
    {
        var text = $"{AppTitle}{(settings.Enabled ? "" : " (ztlumeno)")}\nCOM: {PortsSummary()}";
        tray.Text = text.Length > 127 ? text[..124] + "…" : text;
    }

    void FillPortsMenu()
    {
        miPorts.DropDownItems.Clear();
        var ports = monitor.Current.Values.Where(d => d.ComPort != null).OrderBy(d => d.ComNumber).ToList();
        if (ports.Count == 0)
        {
            miPorts.DropDownItems.Add(new ToolStripMenuItem("žádný port COM") { Enabled = false });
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
        base.ExitThreadCore();
    }
}
