using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace OznameniHW;

/// <summary>One present device node.</summary>
public sealed record DeviceInfo(
    string InstanceId,
    string FriendlyName,
    string Description,
    string BusReportedName,
    string ClassName,
    string ParentId,
    string? ComPort)
{
    /// <summary>Best Windows name: friendly name, otherwise the device description.</summary>
    public string Name => FriendlyName.Length > 0 ? FriendlyName : Description;

    /// <summary>A physical USB device (not an interface of a composite device, not a root hub).</summary>
    public bool IsPhysicalUsb =>
        InstanceId.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase)
        && !InstanceId.Contains("&MI_", StringComparison.OrdinalIgnoreCase)
        && !InstanceId.StartsWith(@"USB\ROOT_HUB", StringComparison.OrdinalIgnoreCase);

    public int ComNumber => ComPort is { Length: > 3 } p && int.TryParse(p.AsSpan(3), out var n) ? n : int.MaxValue;
}

/// <summary>Takes snapshots of the present device nodes through CfgMgr32.</summary>
public static partial class DeviceEnumerator
{
    const int CR_SUCCESS = 0;
    const int CR_BUFFER_SMALL = 0x1A;
    const int CM_GETIDLIST_FILTER_PRESENT = 0x100;
    const int CM_LOCATE_DEVNODE_NORMAL = 0;
    const int KEY_READ = 0x20019;
    const int RegDisposition_OpenExisting = 1;
    const int CM_REGISTRY_HARDWARE = 0;
    const int DEVPROP_TYPE_STRING = 0x12;

    [StructLayout(LayoutKind.Sequential)]
    struct DEVPROPKEY
    {
        public Guid fmtid;
        public int pid;
        public DEVPROPKEY(string guid, int id) { fmtid = new Guid(guid); pid = id; }
    }

    static DEVPROPKEY KeyDeviceDesc = new("a45c254e-df1c-4efd-8020-67d146a850e0", 2);
    static DEVPROPKEY KeyFriendlyName = new("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
    static DEVPROPKEY KeyClass = new("a45c254e-df1c-4efd-8020-67d146a850e0", 9);
    static DEVPROPKEY KeyBusReportedDesc = new("540b947e-8b40-45bc-a8a2-6a0b894cbda2", 4);
    static DEVPROPKEY KeyParent = new("4340a6c5-93fa-4706-972c-7b648008a5a7", 8);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_List_SizeW(out int len, string? filter, int flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_ListW(string? filter, [Out] char[] buffer, int len, int flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Locate_DevNodeW(out int devInst, string id, int flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_DevNode_PropertyW(int devInst, ref DEVPROPKEY key, out int type,
        [Out] byte[]? buffer, ref int size, int flags);

    [DllImport("cfgmgr32.dll")]
    static extern int CM_Open_DevNode_Key(int devInst, int samDesired, int hardwareProfile,
        int disposition, out SafeRegistryHandle key, int flags);

    [GeneratedRegex(@"\((COM\d+)\)", RegexOptions.IgnoreCase)]
    private static partial Regex ComInNameRegex();

    [GeneratedRegex(@"^COM\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex ComPortRegex();

    /// <summary>Returns all present device nodes keyed by instance ID (case-insensitive).</summary>
    public static Dictionary<string, DeviceInfo> Snapshot()
    {
        var result = new Dictionary<string, DeviceInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in GetPresentIds())
        {
            if (CM_Locate_DevNodeW(out var devInst, id, CM_LOCATE_DEVNODE_NORMAL) != CR_SUCCESS)
                continue;

            var friendly = GetString(devInst, ref KeyFriendlyName);
            var desc = GetString(devInst, ref KeyDeviceDesc);
            var cls = GetString(devInst, ref KeyClass);
            var bus = GetString(devInst, ref KeyBusReportedDesc);
            var parent = GetString(devInst, ref KeyParent);

            string? com = null;
            var nameMatch = ComInNameRegex().Match(friendly);
            if (cls.Equals("Ports", StringComparison.OrdinalIgnoreCase) || nameMatch.Success)
            {
                com = ReadPortName(devInst);
                if (com == null && nameMatch.Success)
                    com = nameMatch.Groups[1].Value.ToUpperInvariant();
            }

            result[id] = new DeviceInfo(id, friendly, desc, bus, cls, parent, com);
        }
        return result;
    }

    static List<string> GetPresentIds()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            if (CM_Get_Device_ID_List_SizeW(out var len, null, CM_GETIDLIST_FILTER_PRESENT) != CR_SUCCESS)
                break;
            var buffer = new char[len + 1024];
            var cr = CM_Get_Device_ID_ListW(null, buffer, buffer.Length, CM_GETIDLIST_FILTER_PRESENT);
            if (cr == CR_BUFFER_SMALL)
                continue; // devices changed in between, try again
            if (cr != CR_SUCCESS)
                break;
            return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        throw new InvalidOperationException("Seznam zařízení se nepodařilo získat (CM_Get_Device_ID_List).");
    }

    static string GetString(int devInst, ref DEVPROPKEY key)
    {
        int size = 0;
        var cr = CM_Get_DevNode_PropertyW(devInst, ref key, out var type, null, ref size, 0);
        if (cr != CR_BUFFER_SMALL || size <= 0)
            return "";
        var buf = new byte[size];
        cr = CM_Get_DevNode_PropertyW(devInst, ref key, out type, buf, ref size, 0);
        if (cr != CR_SUCCESS || type != DEVPROP_TYPE_STRING)
            return "";
        return System.Text.Encoding.Unicode.GetString(buf, 0, size).TrimEnd('\0').Trim();
    }

    static string? ReadPortName(int devInst)
    {
        if (CM_Open_DevNode_Key(devInst, KEY_READ, 0, RegDisposition_OpenExisting,
                out var handle, CM_REGISTRY_HARDWARE) != CR_SUCCESS || handle.IsInvalid)
            return null;
        using var key = RegistryKey.FromHandle(handle);
        return key.GetValue("PortName") is string s && ComPortRegex().IsMatch(s.Trim())
            ? s.Trim().ToUpperInvariant()
            : null;
    }

    /// <summary>Removes "(COMx)" from a device name.</summary>
    public static string StripComSuffix(string name) => ComInNameRegex().Replace(name, "").Trim(' ', '-', ',');
}
