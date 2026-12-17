using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace OznameniHW;

/// <summary>Hidden top-level window that receives WM_DEVICECHANGE for all device interfaces.</summary>
internal sealed class DeviceChangeWindow : NativeWindow, IDisposable
{
    const int WM_DEVICECHANGE = 0x0219;
    const int DBT_DEVTYP_DEVICEINTERFACE = 5;
    const int DEVICE_NOTIFY_WINDOW_HANDLE = 0;
    const int DEVICE_NOTIFY_ALL_INTERFACE_CLASSES = 4;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEV_BROADCAST_DEVICEINTERFACE
    {
        public int dbcc_size;
        public int dbcc_devicetype;
        public int dbcc_reserved;
        public Guid dbcc_classguid;
        public short dbcc_name;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr RegisterDeviceNotificationW(IntPtr recipient, ref DEV_BROADCAST_DEVICEINTERFACE filter, int flags);

    [DllImport("user32.dll")]
    static extern bool UnregisterDeviceNotification(IntPtr handle);

    IntPtr notification;

    public event Action<int>? DeviceChanged;

    public DeviceChangeWindow()
    {
        CreateHandle(new CreateParams { Caption = "OznameniHW.DeviceChange" });
        var filter = new DEV_BROADCAST_DEVICEINTERFACE
        {
            dbcc_size = Marshal.SizeOf<DEV_BROADCAST_DEVICEINTERFACE>(),
            dbcc_devicetype = DBT_DEVTYP_DEVICEINTERFACE,
        };
        notification = RegisterDeviceNotificationW(Handle, ref filter,
            DEVICE_NOTIFY_WINDOW_HANDLE | DEVICE_NOTIFY_ALL_INTERFACE_CLASSES);
        TraceLog.Write($"Okno 0x{Handle:X}, RegisterDeviceNotification {(notification == IntPtr.Zero ? "SELHALO " + Marshal.GetLastWin32Error() : "OK")}");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DEVICECHANGE)
        {
            try { DeviceChanged?.Invoke((int)m.WParam); }
            catch (Exception ex) { ErrorLog.Write("WM_DEVICECHANGE", ex); }
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (notification != IntPtr.Zero)
        {
            UnregisterDeviceNotification(notification);
            notification = IntPtr.Zero;
        }
        DestroyHandle();
    }
}

/// <summary>Start with Windows through HKCU\...\Run (per user, no admin rights needed).</summary>
internal static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "OznameniHW";

    static string Command(string exe) => $"\"{exe}\"";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string s
               && s.Equals(Command(Environment.ProcessPath!), StringComparison.OrdinalIgnoreCase);
    }

    public static void Set(bool enabled) => Set(enabled, Environment.ProcessPath!);

    public static void Set(bool enabled, string exe)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(ValueName, Command(exe));
        else if (key.GetValue(ValueName) != null)
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}

/// <summary>Tray icons drawn at run time (speaker with waves; muted = grey with a red cross).</summary>
internal static class Icons
{
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    public static Icon Create(bool active)
    {
        using var bmp = Draw(32, active);
        var handle = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(handle);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    /// <summary>Writes a multi-size .ico (PNG frames 16–256 px) for the executable.</summary>
    public static void SaveIco(string path)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        var frames = sizes.Select(s =>
        {
            using var bmp = Draw(s, true);
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }).ToList();

        using var fs = File.Create(path);
        using var w = new BinaryWriter(fs);
        w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
        int offset = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++)
        {
            w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            w.Write((byte)0); w.Write((byte)0);
            w.Write((short)1); w.Write((short)32);
            w.Write(frames[i].Length);
            w.Write(offset);
            offset += frames[i].Length;
        }
        foreach (var f in frames)
            w.Write(f);
    }

    static Bitmap Draw(int size, bool active)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            g.ScaleTransform(size / 32f, size / 32f);
            var color = active ? Color.FromArgb(0, 120, 212) : Color.FromArgb(128, 128, 128);
            using var brush = new SolidBrush(color);
            using var pen = new Pen(color, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

            g.FillPolygon(brush, new PointF[]
            {
                new(2, 11), new(9, 11), new(17, 4), new(17, 28), new(9, 21), new(2, 21),
            });
            if (active)
            {
                g.DrawArc(pen, 13, 10, 10, 12, -55, 110);
                g.DrawArc(pen, 13, 5, 17, 22, -55, 110);
            }
            else
            {
                using var red = new Pen(Color.FromArgb(220, 40, 40), 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(red, 20, 10, 30, 22);
                g.DrawLine(red, 30, 10, 20, 22);
            }
        }
        return bmp;
    }
}
