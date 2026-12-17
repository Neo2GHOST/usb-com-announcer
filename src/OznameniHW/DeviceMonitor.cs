namespace OznameniHW;

/// <summary>Devices that arrived or left together, represented by their top-most device.</summary>
public sealed record DeviceGroup(DeviceInfo Root, IReadOnlyList<DeviceInfo> Members)
{
    public IReadOnlyList<string> ComPorts =>
        Members.Where(m => m.ComPort != null)
               .OrderBy(m => m.ComNumber)
               .Select(m => m.ComPort!)
               .Distinct(StringComparer.OrdinalIgnoreCase)
               .ToList();
}

public sealed record PnpChanges(IReadOnlyList<DeviceGroup> Added, IReadOnlyList<DeviceGroup> Removed)
{
    public bool IsEmpty => Added.Count == 0 && Removed.Count == 0;
}

/// <summary>Keeps the last device snapshot and computes what changed.</summary>
public sealed class DeviceMonitor
{
    readonly object gate = new();
    volatile IReadOnlyDictionary<string, DeviceInfo> current;

    public DeviceMonitor()
    {
        current = DeviceEnumerator.Snapshot();
    }

    public IReadOnlyDictionary<string, DeviceInfo> Current => current;

    /// <summary>Takes a new snapshot and returns the grouped differences.</summary>
    public PnpChanges Rescan(Func<DeviceInfo, IReadOnlyDictionary<string, DeviceInfo>, bool> isKept)
    {
        lock (gate)
        {
            var fresh = DeviceEnumerator.Snapshot();
            var old = current;
            current = fresh;
            return Diff(old, fresh, isKept);
        }
    }

    public static PnpChanges Diff(
        IReadOnlyDictionary<string, DeviceInfo> old,
        IReadOnlyDictionary<string, DeviceInfo> fresh,
        Func<DeviceInfo, IReadOnlyDictionary<string, DeviceInfo>, bool> isKept)
    {
        var added = fresh.Values.Where(d => !old.ContainsKey(d.InstanceId)).ToList();
        var removed = old.Values.Where(d => !fresh.ContainsKey(d.InstanceId)).ToList();
        return new PnpChanges(Group(added, fresh, isKept), Group(removed, old, isKept));
    }

    /// <summary>
    /// Groups changed devices: every kept device is assigned to its top-most kept ancestor that
    /// changed in the same step. A physical USB device always starts its own group, so devices
    /// behind a newly connected hub are announced separately.
    /// </summary>
    public static List<DeviceGroup> Group(
        List<DeviceInfo> changed,
        IReadOnlyDictionary<string, DeviceInfo> snapshot,
        Func<DeviceInfo, IReadOnlyDictionary<string, DeviceInfo>, bool> isKept)
    {
        var changedById = changed.ToDictionary(d => d.InstanceId, StringComparer.OrdinalIgnoreCase);
        var groups = new Dictionary<string, (DeviceInfo Root, List<DeviceInfo> Members)>(StringComparer.OrdinalIgnoreCase);

        foreach (var d in changed)
        {
            if (!isKept(d, snapshot))
                continue;

            var root = d;
            var cur = d;
            for (int depth = 0; depth < 32 && !cur.IsPhysicalUsb; depth++)
            {
                if (!changedById.TryGetValue(cur.ParentId, out var parent))
                    break;
                cur = parent;
                if (isKept(cur, snapshot))
                    root = cur;
            }

            if (!groups.TryGetValue(root.InstanceId, out var g))
                groups[root.InstanceId] = g = (root, new List<DeviceInfo>());
            g.Members.Add(d);
        }

        return groups.Values
            .Select(g => new DeviceGroup(g.Root, g.Members))
            .OrderBy(g => g.ComPorts.Count == 0 ? 1 : 0)
            .ThenBy(g => g.Root.InstanceId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>True when the device sits below a Bluetooth enumerator (handled by the Bluetooth monitor).</summary>
    public static bool IsBluetoothDerived(DeviceInfo d, IReadOnlyDictionary<string, DeviceInfo> snapshot)
    {
        var cur = d;
        for (int depth = 0; depth < 32; depth++)
        {
            if (cur.InstanceId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase))
                return true;
            if (!snapshot.TryGetValue(cur.ParentId, out var parent))
                return cur.ParentId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase);
            cur = parent;
        }
        return false;
    }
}
