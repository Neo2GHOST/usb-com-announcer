using System.Text.Encodings.Web;
using System.Text.Json;

namespace OznameniHW;

/// <summary>User configuration, stored as JSON in %APPDATA%\OznameniHW\settings.json.</summary>
public sealed class AppSettings
{
    // General
    public bool Enabled { get; set; } = true;
    public bool ShowBalloon { get; set; } = true;
    public bool SkipInstallPrompt { get; set; } = false;
    public bool AnnounceComPortsOnStart { get; set; } = false;

    // What to announce
    public bool AnnounceUsb { get; set; } = true;
    public bool OnlyComDevices { get; set; } = false;
    public bool AnnounceBluetooth { get; set; } = true;
    public bool AnnounceBluetoothLe { get; set; } = false;
    public bool AnnounceDisconnect { get; set; } = true;
    public int MaxAnnouncementsPerEvent { get; set; } = 3;
    public int PollIntervalSeconds { get; set; } = 10;

    // Voice
    public string VoiceId { get; set; } = "";
    public double Rate { get; set; } = 1.2;
    /// <summary>0–200 %. Above 100 % the samples are amplified in software (may clip).</summary>
    public int Volume { get; set; } = 100;
    public const int MaxVolume = 200;

    // Texts. {name} = device name, {com} = COM port(s).
    public string SpokenComFormat { get; set; } = "kom {n}";
    public string UsbConnect { get; set; } = "Připojeno {name}";
    public string UsbConnectCom { get; set; } = "Připojeno {name}, {com}";
    public string UsbDisconnect { get; set; } = "Odpojeno {name}";
    public string UsbDisconnectCom { get; set; } = "Odpojeno {name}, {com}";
    public string BtConnect { get; set; } = "Připojeno BT {name}";
    public string BtConnectCom { get; set; } = "Připojeno BT {name}, {com}";
    public string BtDisconnect { get; set; } = "Odpojeno BT {name}";
    public string BtDisconnectCom { get; set; } = "Odpojeno BT {name}, {com}";

    /// <summary>One pattern per entry. "^TEXT" = instance ID starts with TEXT, otherwise
    /// a case-insensitive substring of the instance ID or the device name.</summary>
    public List<string> IgnorePatterns { get; set; } = DefaultIgnorePatterns();

    /// <summary>Entries "pattern = spoken name" (pattern as substring of instance ID or name).</summary>
    public List<string> Aliases { get; set; } = new();

    public static List<string> DefaultIgnorePatterns() => new()
    {
        @"^SWD\", @"^SW\", @"^ROOT\", @"^HTREE\", @"^UMB\", @"^{",
        @"^STORAGE\VOLUME", @"^VOLUMESNAPSHOT\",
        @"^BTHENUM\", @"^BTHLE", @"^BTH\",
    };

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OznameniHW");

    public static string FilePath => Path.Combine(Folder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Načtení nastavení", ex);
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(tmp, FilePath, overwrite: true);
    }

    public AppSettings Clone() =>
        JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(this, JsonOptions), JsonOptions)!;
}

/// <summary>Short diagnostic trace in %APPDATA%\OznameniHW\trace.log (rotated at 512 kB).</summary>
internal static class TraceLog
{
    static readonly object Gate = new();

    public static void Write(string text)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppSettings.Folder);
                var path = Path.Combine(AppSettings.Folder, "trace.log");
                if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024)
                    File.Move(path, path + ".old", overwrite: true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{Environment.CurrentManagedThreadId}] {text}\r\n");
            }
        }
        catch
        {
        }
    }
}

internal static class ErrorLog
{
    static readonly object Gate = new();

    public static void Write(string context, Exception ex)
    {
        TraceLog.Write($"CHYBA [{context}] {ex.GetType().Name}: {ex.Message}");
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppSettings.Folder);
                var path = Path.Combine(AppSettings.Folder, "error.log");
                if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024)
                    File.Delete(path);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{context}] {ex}\r\n");
            }
        }
        catch
        {
            // Logging must never take the application down.
        }
    }
}
