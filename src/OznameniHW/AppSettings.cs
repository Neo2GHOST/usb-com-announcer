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

    /// <summary>"cs", "en", "de", "zh"; empty = not chosen yet (the Windows language is used).</summary>
    public string Language { get; set; } = "";
    /// <summary>Language for which the "voice missing" question was already asked at startup.</summary>
    public string VoicePromptedFor { get; set; } = "";

    // Texts. {name} = device name, {com} = COM port(s), {n} = port number.
    // null = default text of the selected language (see L.Default).
    public string? SpokenComFormat { get; set; }
    public string? UsbConnect { get; set; }
    public string? UsbConnectCom { get; set; }
    public string? UsbDisconnect { get; set; }
    public string? UsbDisconnectCom { get; set; }
    public string? BtConnect { get; set; }
    public string? BtConnectCom { get; set; }
    public string? BtDisconnect { get; set; }
    public string? BtDisconnectCom { get; set; }

    public static readonly string[] TemplateKeys =
    {
        nameof(UsbConnect), nameof(UsbConnectCom), nameof(UsbDisconnect), nameof(UsbDisconnectCom),
        nameof(BtConnect), nameof(BtConnectCom), nameof(BtDisconnect), nameof(BtDisconnectCom),
    };

    /// <summary>The language in effect.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Lang => L.IsValid(Language) ? Language : L.Detect();

    /// <summary>The user's text for a template key, or the default of the current language.</summary>
    public string Text(string key) =>
        GetRaw(key) is { Length: > 0 } v ? v : L.Default(key, Lang);

    public string? GetRaw(string key) => (string?)typeof(AppSettings).GetProperty(key)!.GetValue(this);

    /// <summary>Stores a template; a language default is stored as null so it follows language changes.</summary>
    public void SetText(string key, string? value)
    {
        value = value?.Trim();
        if (string.IsNullOrEmpty(value) || L.IsAnyDefault(key, value))
            value = null;
        typeof(AppSettings).GetProperty(key)!.SetValue(this, value);
    }

    /// <summary>Turns stored texts equal to some language default into null (older settings files).</summary>
    public void Normalize()
    {
        foreach (var key in TemplateKeys.Append(nameof(SpokenComFormat)))
            SetText(key, GetRaw(key));
        if (!L.IsValid(Language))
            Language = "";
    }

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
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
                s.Normalize();
                return s;
            }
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
