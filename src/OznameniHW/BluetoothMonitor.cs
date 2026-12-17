using Windows.Devices.Enumeration;

namespace OznameniHW;

public sealed record BluetoothChange(string Name, string Address, bool Connected, bool IsLe);

/// <summary>
/// Watches paired Bluetooth devices (classic and LE) and reports connection changes.
/// A change is reported only after it has been stable for <see cref="SettleTime"/>,
/// so short reconnects do not produce announcements.
/// </summary>
public sealed class BluetoothMonitor : IDisposable
{
    const string ClassicProtocol = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    const string LeProtocol = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";
    const string PropConnected = "System.Devices.Aep.IsConnected";
    const string PropAddress = "System.Devices.Aep.DeviceAddress";
    const string PropProtocol = "System.Devices.Aep.ProtocolId";
    static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(1500);

    sealed class State
    {
        public required string Name;
        public required string Address;
        public required bool IsLe;
        public bool Connected;
        public bool Announced;
        public System.Threading.Timer? Timer;
    }

    readonly object gate = new();
    readonly Dictionary<string, State> devices = new();
    DeviceWatcher? watcher;
    bool enumerated;
    bool running;
    System.Threading.Timer? restartTimer;

    public event Action<BluetoothChange>? Changed;

    public void Start()
    {
        lock (gate)
        {
            if (running)
                return;
            running = true;
            CreateWatcher();
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            running = false;
            restartTimer?.Dispose();
            restartTimer = null;
            DisposeWatcher();
            foreach (var s in devices.Values)
                s.Timer?.Dispose();
            devices.Clear();
        }
    }

    void CreateWatcher()
    {
        try
        {
            var aqs = $"(System.Devices.Aep.ProtocolId:=\"{ClassicProtocol}\" OR System.Devices.Aep.ProtocolId:=\"{LeProtocol}\")"
                    + " AND System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True";
            enumerated = false;
            watcher = DeviceInformation.CreateWatcher(aqs,
                new[] { PropConnected, PropAddress, PropProtocol },
                DeviceInformationKind.AssociationEndpoint);
            watcher.Added += OnAdded;
            watcher.Updated += OnUpdated;
            watcher.Removed += OnRemoved;
            watcher.EnumerationCompleted += OnEnumerated;
            watcher.Stopped += OnStopped;
            watcher.Start();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Bluetooth watcher", ex);
            ScheduleRestart();
        }
    }

    void DisposeWatcher()
    {
        if (watcher == null)
            return;
        watcher.Added -= OnAdded;
        watcher.Updated -= OnUpdated;
        watcher.Removed -= OnRemoved;
        watcher.EnumerationCompleted -= OnEnumerated;
        watcher.Stopped -= OnStopped;
        try
        {
            if (watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted)
                watcher.Stop();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Bluetooth watcher stop", ex);
        }
        watcher = null;
    }

    void ScheduleRestart()
    {
        restartTimer?.Dispose();
        restartTimer = new System.Threading.Timer(_ =>
        {
            lock (gate)
            {
                if (!running)
                    return;
                DisposeWatcher();
                CreateWatcher();
            }
        }, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);
    }

    void OnStopped(DeviceWatcher sender, object args)
    {
        lock (gate)
        {
            if (running && sender == watcher)
                ScheduleRestart();
        }
    }

    void OnEnumerated(DeviceWatcher sender, object args)
    {
        lock (gate)
        {
            enumerated = true;
            TraceLog.Write($"Bluetooth: výčet hotov, spárovaných {devices.Count}, připojených {devices.Values.Count(d => d.Connected)}");
        }
    }

    void OnAdded(DeviceWatcher sender, DeviceInformation info)
    {
        try { AddDevice(sender, info); }
        catch (Exception ex) { ErrorLog.Write("Bluetooth Added", ex); }
    }

    void AddDevice(DeviceWatcher sender, DeviceInformation info)
    {
        lock (gate)
        {
            if (sender != watcher)
                return;
            var connected = info.Properties.TryGetValue(PropConnected, out var c) && c is true;
            var isLe = info.Properties.TryGetValue(PropProtocol, out var p) && p is Guid g
                       && g == Guid.Parse(LeProtocol);
            var address = info.Properties.TryGetValue(PropAddress, out var a) ? a as string ?? "" : "";

            if (devices.TryGetValue(info.Id, out var existing))
            {
                // Watcher restart: keep the announced state, only take the current one.
                existing.Name = info.Name;
                SetConnected(info.Id, existing, connected);
                return;
            }

            var state = new State
            {
                Name = info.Name,
                Address = address,
                IsLe = isLe,
                Connected = connected,
                // During the initial enumeration the current state is not news.
                Announced = enumerated ? false : connected,
            };
            devices[info.Id] = state;
            if (enumerated && connected)
                SetConnected(info.Id, state, true);
        }
    }

    void OnUpdated(DeviceWatcher sender, DeviceInformationUpdate update)
    {
        try
        {
            lock (gate)
            {
                if (sender != watcher || !devices.TryGetValue(update.Id, out var state))
                    return;
                if (update.Properties.TryGetValue(PropConnected, out var c) && c is bool connected)
                {
                    TraceLog.Write($"Bluetooth {state.Name}: IsConnected={connected}");
                    SetConnected(update.Id, state, connected);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Bluetooth Updated", ex);
        }
    }

    void OnRemoved(DeviceWatcher sender, DeviceInformationUpdate update)
    {
        lock (gate)
        {
            if (sender != watcher || !devices.Remove(update.Id, out var state))
                return;
            state.Timer?.Dispose();
        }
    }

    // Called under the lock.
    void SetConnected(string id, State state, bool connected)
    {
        state.Connected = connected;
        state.Timer ??= new System.Threading.Timer(_ => Settle(id));
        state.Timer.Change(SettleTime, Timeout.InfiniteTimeSpan);
    }

    void Settle(string id)
    {
        BluetoothChange? change = null;
        lock (gate)
        {
            if (!running || !devices.TryGetValue(id, out var state) || state.Connected == state.Announced)
                return;
            state.Announced = state.Connected;
            change = new BluetoothChange(state.Name, state.Address, state.Connected, state.IsLe);
        }
        try { Changed?.Invoke(change); }
        catch (Exception ex) { ErrorLog.Write("Bluetooth oznámení", ex); }
    }

    /// <summary>"98:d3:32:21:49:62" → "98D332214962" (as it appears in BTHENUM instance IDs).</summary>
    public static string NormalizeAddress(string address) =>
        new string(address.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

    public void Dispose() => Stop();
}
