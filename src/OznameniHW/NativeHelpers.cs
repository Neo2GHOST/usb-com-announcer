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

    static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string s
               && s.Equals(Command, StringComparison.OrdinalIgnoreCase);
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(ValueName, Command);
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
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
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
}
