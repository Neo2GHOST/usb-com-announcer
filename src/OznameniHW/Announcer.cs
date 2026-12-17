namespace OznameniHW;

/// <summary>A message: what is spoken and what is shown in history and balloons.</summary>
public sealed record Announcement(string Spoken, string Display);

/// <summary>Turns device changes into announcements according to the settings.</summary>
public sealed class Announcer
{
    volatile AppSettings settings;

    public Announcer(AppSettings settings) => this.settings = settings;

    public AppSettings Settings
    {
        get => settings;
        set => settings = value;
    }

    // ---------- filtering ----------

    public bool IsKept(DeviceInfo d, IReadOnlyDictionary<string, DeviceInfo> snapshot)
    {
        foreach (var raw in settings.IgnorePatterns)
        {
            var p = raw.Trim();
            if (p.Length == 0 || p.StartsWith('#'))
                continue;
            if (p.StartsWith('^'))
            {
                if (d.InstanceId.StartsWith(p[1..], StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            else if (Contains(d.InstanceId, p) || Contains(d.Name, p) || Contains(d.BusReportedName, p))
            {
                return false;
            }
        }
        return !DeviceMonitor.IsBluetoothDerived(d, snapshot);
    }

    static bool Contains(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);

    // ---------- names ----------

    public string GroupName(DeviceGroup g)
    {
        var alias = FindAlias(g.Members.Prepend(g.Root));
        if (alias != null)
            return alias;

        var root = g.Root;
        string name;
        // USB-class nodes (composite device, mass storage, hub...) have generic Windows names;
        // the product string reported by the device itself is more telling.
        if (root.ClassName.Equals("USB", StringComparison.OrdinalIgnoreCase) && root.BusReportedName.Length > 0)
            name = root.BusReportedName;
        else
            name = root.Name;

        if (name.Length == 0)
            name = g.Members.Select(m => m.Name).FirstOrDefault(n => n.Length > 0) ?? L.T("UnknownDevice");
        return DeviceEnumerator.StripComSuffix(name);
    }

    string? FindAlias(IEnumerable<DeviceInfo> devices)
    {
        var list = devices.ToList();
        foreach (var line in settings.Aliases)
        {
            var eq = line.IndexOf('=');
            if (eq <= 0)
                continue;
            var pattern = line[..eq].Trim();
            var alias = line[(eq + 1)..].Trim();
            if (pattern.Length == 0 || alias.Length == 0 || pattern.StartsWith('#'))
                continue;
            if (list.Any(d => Contains(d.InstanceId, pattern) || Contains(d.Name, pattern) || Contains(d.BusReportedName, pattern)))
                return alias;
        }
        return null;
    }

    public string? AliasForName(string name, string address)
    {
        var fake = new DeviceInfo(address, name, name, "", "", "", null);
        return FindAlias(new[] { fake });
    }

    // ---------- message building ----------

    public List<Announcement> BuildPnp(PnpChanges changes)
    {
        var s = settings;
        var result = new List<Announcement>();
        if (!s.AnnounceUsb)
            return result;

        IEnumerable<DeviceGroup> Filter(IEnumerable<DeviceGroup> groups) =>
            s.OnlyComDevices ? groups.Where(g => g.ComPorts.Count > 0) : groups;

        var items = new List<Announcement>();
        if (s.AnnounceDisconnect)
            items.AddRange(Filter(changes.Removed).Select(g =>
                Make(g.ComPorts.Count > 0 ? s.Text(nameof(AppSettings.UsbDisconnectCom)) : s.Text(nameof(AppSettings.UsbDisconnect)), GroupName(g), g.ComPorts)));
        items.AddRange(Filter(changes.Added).Select(g =>
            Make(g.ComPorts.Count > 0 ? s.Text(nameof(AppSettings.UsbConnectCom)) : s.Text(nameof(AppSettings.UsbConnect)), GroupName(g), g.ComPorts)));

        var max = Math.Max(1, s.MaxAnnouncementsPerEvent);
        result.AddRange(items.Take(max));
        if (items.Count > max)
        {
            var rest = L.T("AndMore", items.Count - max);
            result.Add(new Announcement(rest, rest));
        }
        return result;
    }

    public Announcement? BuildBluetooth(string name, bool connected, bool isLe, IReadOnlyList<string> comPorts)
    {
        var s = settings;
        if (!s.AnnounceBluetooth || (isLe && !s.AnnounceBluetoothLe) || (!connected && !s.AnnounceDisconnect))
            return null;
        string template = connected
            ? (comPorts.Count > 0 ? s.Text(nameof(AppSettings.BtConnectCom)) : s.Text(nameof(AppSettings.BtConnect)))
            : (comPorts.Count > 0 ? s.Text(nameof(AppSettings.BtDisconnectCom)) : s.Text(nameof(AppSettings.BtDisconnect)));
        return Make(template, name, comPorts);
    }

    public Announcement BuildComList(IReadOnlyDictionary<string, DeviceInfo> snapshot)
    {
        var ports = snapshot.Values.Where(d => d.ComPort != null)
            .OrderBy(d => d.ComNumber).ToList();
        if (ports.Count == 0)
            return new Announcement(L.T("NoComSpoken"), L.T("NoComShown"));
        var spoken = L.T("PortsSpoken", JoinCz(ports.Select(p => SpokenCom(p.ComPort!))));
        var display = L.T("PortsShown", string.Join(", ",
            ports.Select(p => $"{p.ComPort} ({DeviceEnumerator.StripComSuffix(p.Name)})")));
        return new Announcement(spoken, display);
    }

    Announcement Make(string template, string name, IReadOnlyList<string> ports)
    {
        var spokenCom = JoinCz(ports.Select(SpokenCom));
        var shownCom = string.Join(", ", ports);
        return new Announcement(
            Fill(template, name, spokenCom),
            Fill(template, name, shownCom));
    }

    static string Fill(string template, string name, string com) =>
        template.Replace("{name}", name, StringComparison.OrdinalIgnoreCase)
                .Replace("{com}", com, StringComparison.OrdinalIgnoreCase)
                .Trim();

    public string SpokenCom(string port)
    {
        var number = port.Length > 3 ? port[3..] : port;
        var fmt = settings.Text(nameof(AppSettings.SpokenComFormat));
        return fmt.Replace("{n}", number, StringComparison.OrdinalIgnoreCase);
    }

    static string JoinCz(IEnumerable<string> parts)
    {
        var list = parts.ToList();
        return list.Count switch
        {
            0 => "",
            1 => list[0],
            _ => string.Join(", ", list.Take(list.Count - 1)) + L.T("And") + list[^1],
        };
    }
}
