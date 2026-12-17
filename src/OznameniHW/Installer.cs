using System.Diagnostics;
using Microsoft.Win32;

namespace OznameniHW;

/// <summary>
/// Per-user installation without administrator rights:
/// %LOCALAPPDATA%\Programs\OznameniHW, Start menu shortcut, start with Windows and an entry
/// in "Apps &amp; features" (HKCU ...\Uninstall\OznameniHW).
/// </summary>
internal static class Installer
{
    public const string AppTitle = "Oznámení HW-USB-COM";
    public const string MutexName = @"Local\OznameniHW-USB-COM";
    public const string ExitEventName = @"Local\OznameniHW-USB-COM-Exit";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\OznameniHW";
    const string ExeName = "OznameniHW.exe";

    public static string InstallDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "OznameniHW");

    public static string InstalledExe => Path.Combine(InstallDir, ExeName);

    static string ShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppTitle + ".lnk");

    static string Version =>
        typeof(Installer).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    public static bool IsInstalled => File.Exists(InstalledExe);

    public static bool IsRunningFromInstallDir =>
        string.Equals(Path.GetFullPath(Environment.ProcessPath!), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);

    /// <summary>Asks the running instance (if any) to exit and waits until it has.</summary>
    public static bool StopRunningInstance(TimeSpan timeout)
    {
        if (!Mutex.TryOpenExisting(MutexName, out var existing))
            return true;
        existing.Dispose();
        if (EventWaitHandle.TryOpenExisting(ExitEventName, out var ev))
        {
            using (ev) ev.Set();
        }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            Thread.Sleep(200);
            if (!Mutex.TryOpenExisting(MutexName, out var m))
                return true;
            m.Dispose();
        }
        return false;
    }

    /// <summary>Installs (or updates) the running executable. Returns true on success.</summary>
    public static bool Install(bool silent)
    {
        try
        {
            if (!StopRunningInstance(TimeSpan.FromSeconds(10)))
                throw new InvalidOperationException("Běžící aplikaci se nepodařilo ukončit. Ukončete ji z menu ikony a zkuste to znovu.");

            Directory.CreateDirectory(InstallDir);
            if (!IsRunningFromInstallDir)
                CopyWithRetry(Environment.ProcessPath!, InstalledExe);

            CreateShortcut(ShortcutPath, InstalledExe, "Hlasové oznamování připojených zařízení a portů COM");
            Autostart.Set(true, InstalledExe);

            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", AppTitle);
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "Oznámení HW-USB-COM");
                key.SetValue("DisplayIcon", InstalledExe);
                key.SetValue("InstallLocation", InstallDir);
                key.SetValue("UninstallString", $"\"{InstalledExe}\" --uninstall");
                key.SetValue("QuietUninstallString", $"\"{InstalledExe}\" --uninstall --silent");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            }

            TraceLog.Write($"Instalováno do {InstallDir}");
            if (!silent)
                MessageBox.Show(
                    $"Aplikace je nainstalována do\n{InstallDir}\n\n" +
                    "• spouští se automaticky po přihlášení do Windows,\n" +
                    "• zástupce je v nabídce Start,\n" +
                    "• odinstalace: Nastavení Windows → Aplikace.\n\nAplikace se nyní spustí.",
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

            Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = true, WorkingDirectory = InstallDir });
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Instalace", ex);
            if (!silent)
                MessageBox.Show("Instalace se nezdařila:\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public static bool Uninstall(bool silent)
    {
        try
        {
            if (!silent && MessageBox.Show($"Odinstalovat aplikaci {AppTitle}?", AppTitle,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            StopRunningInstance(TimeSpan.FromSeconds(10));
            Autostart.Set(false, InstalledExe);
            if (File.Exists(ShortcutPath))
                File.Delete(ShortcutPath);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);

            bool removeSettings = !silent && Directory.Exists(AppSettings.Folder) && MessageBox.Show(
                "Smazat i nastavení a záznamy (%APPDATA%\\OznameniHW)?", AppTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

            // The running executable cannot delete itself: a detached cmd removes the folder
            // after this process has exited.
            var targets = new List<string>();
            if (Directory.Exists(InstallDir)) targets.Add(InstallDir);
            if (removeSettings) targets.Add(AppSettings.Folder);
            if (targets.Count > 0)
            {
                var rd = string.Join(" & ", targets.Select(t => $"rmdir /s /q \"{t}\""));
                Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 3 127.0.0.1 >nul & {rd}")
                {
                    CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath(),
                });
            }

            if (!silent)
                MessageBox.Show("Aplikace byla odinstalována.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Odinstalace", ex);
            if (!silent)
                MessageBox.Show("Odinstalace se nezdařila:\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    /// <summary>
    /// Offered when the program is started from somewhere else than the install folder
    /// (e.g. from the downloaded package). Returns true if the caller should exit.
    /// </summary>
    public static bool OfferInstall()
    {
        if (IsRunningFromInstallDir)
            return false;
        var settings = AppSettings.Load();
        if (settings.SkipInstallPrompt)
            return false;

        var text = IsInstalled
            ? $"Aplikace už je nainstalována v\n{InstallDir}\n\nAktualizovat ji touto verzí ({Version})?\n\n" +
              "Ano = aktualizovat a spustit\nNe = jen spustit tuto kopii bez instalace"
            : "Nainstalovat aplikaci do počítače (jen pro tohoto uživatele, bez práv správce)?\n\n" +
              "Ano = nainstalovat, spouštět po přihlášení a spustit\nNe = jen spustit bez instalace (přenosně)";
        var answer = MessageBox.Show(text, AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
        {
            Install(silent: false);
            return true;
        }
        return answer == DialogResult.Cancel;
    }

    static void CopyWithRetry(string source, string target)
    {
        for (int i = 0; ; i++)
        {
            try
            {
                File.Copy(source, target, overwrite: true);
                return;
            }
            catch (IOException) when (i < 20)
            {
                Thread.Sleep(250); // the old instance may still be releasing the file
            }
        }
    }

    static void CreateShortcut(string path, string target, string description)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell")
                   ?? throw new InvalidOperationException("WScript.Shell není k dispozici.");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic lnk = shell.CreateShortcut(path);
            lnk.TargetPath = target;
            lnk.WorkingDirectory = Path.GetDirectoryName(target);
            lnk.Description = description;
            lnk.IconLocation = target + ",0";
            lnk.Save();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }
}
