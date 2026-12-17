using System.Globalization;

namespace OznameniHW;

/// <summary>
/// User interface and announcement texts in Czech, English, German and Simplified Chinese.
/// Every entry holds the texts in the order of <see cref="Codes"/>.
/// </summary>
public static class L
{
    public static readonly string[] Codes = { "cs", "en", "de", "zh" };
    static readonly string[] NativeNames = { "Čeština", "English", "Deutsch", "中文（简体）" };

    static int index = 1;

    public static string Current => Codes[index];

    public static bool IsValid(string? code) => code != null && Array.IndexOf(Codes, code) >= 0;

    public static void Set(string code)
    {
        var i = Array.IndexOf(Codes, code);
        index = i >= 0 ? i : 1;
    }

    /// <summary>Language of the Windows user interface if supported, otherwise English.</summary>
    public static string Detect()
    {
        var two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return IsValid(two) ? two : "en";
    }

    public static string NativeName(string code)
    {
        var i = Array.IndexOf(Codes, code);
        return i >= 0 ? NativeNames[i] : code;
    }

    /// <summary>Text for the current language.</summary>
    public static string T(string key) => Get(key, index);

    public static string T(string key, params object[] args) => string.Format(Get(key, index), args);

    /// <summary>Default announcement template (key = AppSettings property name) for a language.</summary>
    public static string Default(string key, string code)
    {
        var i = Array.IndexOf(Codes, code);
        return Get("Def." + key, i >= 0 ? i : 1);
    }

    /// <summary>True when the text equals the default template of any language.</summary>
    public static bool IsAnyDefault(string key, string text) =>
        Table.TryGetValue("Def." + key, out var all) && all.Contains(text);

    static string Get(string key, int i) =>
        Table.TryGetValue(key, out var v) ? v[i] : key;

    static readonly Dictionary<string, string[]> Table = new()
    {
        // ---------- application ----------
        ["AppTitle"] = new[] { "Oznámení HW-USB-COM", "USB-COM Announcer", "USB-COM-Ansager", "USB-COM 播报器" },
        ["AlreadyRunning"] = new[] {
            "Aplikace {0} už běží (ikona v oznamovací oblasti).",
            "{0} is already running (icon in the notification area).",
            "{0} läuft bereits (Symbol im Infobereich).",
            "{0} 已在运行（通知区域中的图标）。" },

        // ---------- tray ----------
        ["Menu.Enabled"] = new[] { "Hlasová hlášení zapnuta", "Voice announcements on", "Sprachansagen ein", "语音播报已开启" },
        ["Menu.Ports"] = new[] { "Porty COM", "COM ports", "COM-Ports", "COM 端口" },
        ["Menu.Loading"] = new[] { "(načítám…)", "(loading…)", "(wird geladen…)", "（加载中…）" },
        ["Menu.AnnouncePorts"] = new[] { "Oznámit připojené porty COM", "Announce connected COM ports", "Verbundene COM-Ports ansagen", "播报已连接的 COM 端口" },
        ["Menu.History"] = new[] { "Historie událostí…", "Event history…", "Ereignisverlauf…", "事件历史…" },
        ["Menu.Settings"] = new[] { "Nastavení…", "Settings…", "Einstellungen…", "设置…" },
        ["Menu.Exit"] = new[] { "Ukončit", "Exit", "Beenden", "退出" },
        ["Menu.NoPort"] = new[] { "žádný port COM", "no COM port", "kein COM-Port", "无 COM 端口" },
        ["Ports.None"] = new[] { "žádné", "none", "keine", "无" },
        ["Muted"] = new[] { " (ztlumeno)", " (muted)", " (stumm)", "（已静音）" },
        ["Started"] = new[] {
            "Spuštěno, nalezeno {0} zařízení, porty: {1}",
            "Started, {0} devices found, ports: {1}",
            "Gestartet, {0} Geräte gefunden, Ports: {1}",
            "已启动，发现 {0} 个设备，端口：{1}" },
        ["Balloon.Running"] = new[] {
            "Aplikace běží. Porty COM: {0}. Nastavení: pravé tlačítko na ikoně.",
            "Running. COM ports: {0}. Right-click the icon for settings.",
            "Läuft. COM-Ports: {0}. Einstellungen: Rechtsklick auf das Symbol.",
            "正在运行。COM 端口：{0}。右键单击图标进行设置。" },
        ["SaveFailed"] = new[] {
            "Nastavení se nepodařilo uložit:\n", "Settings could not be saved:\n",
            "Einstellungen konnten nicht gespeichert werden:\n", "无法保存设置：\n" },

        // ---------- voices ----------
        ["VoiceMissing"] = new[] {
            "Pro jazyk {0} není ve Windows nainstalován žádný hlas. Hlášení zatím použijí hlas {1}.\n\n" +
            "Otevřít nastavení řeči Windows a hlas doinstalovat?\n(Přidat hlasy; po instalaci může být nutné se odhlásit a znovu přihlásit.)",
            "No voice for {0} is installed in Windows. Announcements will use the voice {1} for now.\n\n" +
            "Open the Windows speech settings to add a voice?\n(Add voices; after installing you may need to sign out and back in.)",
            "Für {0} ist in Windows keine Stimme installiert. Ansagen verwenden vorerst die Stimme {1}.\n\n" +
            "Windows-Spracheinstellungen öffnen, um eine Stimme hinzuzufügen?\n(Stimmen hinzufügen; danach ist eventuell eine Ab- und Anmeldung nötig.)",
            "Windows 中未安装 {0} 语音。播报暂时使用语音 {1}。\n\n" +
            "是否打开 Windows 语音设置以添加语音？\n（添加语音；安装后可能需要注销并重新登录。）" },
        ["NoVoiceAtAll"] = new[] { "(žádný)", "(none)", "(keine)", "（无）" },

        // ---------- announcements ----------
        ["AndMore"] = new[] { "a další {0} zařízení", "and {0} more devices", "und {0} weitere Geräte", "以及另外 {0} 个设备" },
        ["NoComSpoken"] = new[] { "Žádný port kom není připojen", "No COM port is connected", "Kein COM-Port ist verbunden", "没有连接 COM 端口" },
        ["NoComShown"] = new[] { "Žádný port COM není připojen", "No COM port is connected", "Kein COM-Port ist verbunden", "没有连接 COM 端口" },
        ["PortsSpoken"] = new[] { "Porty: {0}", "Ports: {0}", "Ports: {0}", "端口：{0}" },
        ["PortsShown"] = new[] { "Porty COM: {0}", "COM ports: {0}", "COM-Ports: {0}", "COM 端口：{0}" },
        ["And"] = new[] { " a ", " and ", " und ", " 和 " },
        ["UnknownDevice"] = new[] { "neznámé zařízení", "unknown device", "unbekanntes Gerät", "未知设备" },

        // default templates ({name}, {com}; SpokenComFormat uses {n})
        ["Def.SpokenComFormat"] = new[] { "kom {n}", "COM {n}", "COM {n}", "COM {n}" },
        ["Def.UsbConnect"] = new[] { "Připojeno {name}", "Connected {name}", "Verbunden: {name}", "已连接 {name}" },
        ["Def.UsbConnectCom"] = new[] { "Připojeno {name}, {com}", "Connected {name}, {com}", "Verbunden: {name}, {com}", "已连接 {name}，{com}" },
        ["Def.UsbDisconnect"] = new[] { "Odpojeno {name}", "Disconnected {name}", "Getrennt: {name}", "已断开 {name}" },
        ["Def.UsbDisconnectCom"] = new[] { "Odpojeno {name}, {com}", "Disconnected {name}, {com}", "Getrennt: {name}, {com}", "已断开 {name}，{com}" },
        ["Def.BtConnect"] = new[] { "Připojeno BT {name}", "Bluetooth connected {name}", "Bluetooth verbunden: {name}", "蓝牙已连接 {name}" },
        ["Def.BtConnectCom"] = new[] { "Připojeno BT {name}, {com}", "Bluetooth connected {name}, {com}", "Bluetooth verbunden: {name}, {com}", "蓝牙已连接 {name}，{com}" },
        ["Def.BtDisconnect"] = new[] { "Odpojeno BT {name}", "Bluetooth disconnected {name}", "Bluetooth getrennt: {name}", "蓝牙已断开 {name}" },
        ["Def.BtDisconnectCom"] = new[] { "Odpojeno BT {name}, {com}", "Bluetooth disconnected {name}, {com}", "Bluetooth getrennt: {name}, {com}", "蓝牙已断开 {name}，{com}" },

        // ---------- settings dialog ----------
        ["S.Title"] = new[] { "{0} – nastavení", "{0} – settings", "{0} – Einstellungen", "{0} – 设置" },
        ["S.TabGeneral"] = new[] { "Obecné", "General", "Allgemein", "常规" },
        ["S.TabVoice"] = new[] { "Hlas", "Voice", "Stimme", "语音" },
        ["S.TabTexts"] = new[] { "Texty hlášení", "Messages", "Ansagetexte", "播报文本" },
        ["S.TabFilters"] = new[] { "Filtry a názvy", "Filters and names", "Filter und Namen", "过滤和名称" },
        ["S.Cancel"] = new[] { "Storno", "Cancel", "Abbrechen", "取消" },
        ["S.Apply"] = new[] { "Použít", "Apply", "Übernehmen", "应用" },
        ["S.Defaults"] = new[] { "Výchozí texty a filtry", "Default texts and filters", "Standardtexte und -filter", "恢复默认文本和过滤" },
        ["S.Language"] = new[] { "Jazyk:", "Language:", "Sprache:", "语言：" },
        ["S.Balloon"] = new[] {
            "Zobrazovat text hlášení i v bublině u ikony", "Also show the message in a balloon at the icon",
            "Ansage auch als Sprechblase am Symbol anzeigen", "同时在图标旁以气泡显示播报文本" },
        ["S.Autostart"] = new[] {
            "Spouštět automaticky po přihlášení do Windows", "Start automatically when signing in to Windows",
            "Beim Anmelden an Windows automatisch starten", "登录 Windows 时自动启动" },
        ["S.StartCom"] = new[] {
            "Po spuštění oznámit připojené porty COM", "Announce connected COM ports at startup",
            "Beim Start verbundene COM-Ports ansagen", "启动时播报已连接的 COM 端口" },
        ["S.WhatHeading"] = new[] { "Co hlásit", "What to announce", "Was angesagt wird", "播报内容" },
        ["S.Usb"] = new[] {
            "Připojení a odpojení USB a dalších zařízení", "Connecting and disconnecting USB and other devices",
            "Anschließen und Trennen von USB- und anderen Geräten", "USB 及其他设备的连接和断开" },
        ["S.OnlyCom"] = new[] {
            "jen zařízení, která mají port COM", "only devices with a COM port", "nur Geräte mit COM-Port", "仅限带 COM 端口的设备" },
        ["S.Bt"] = new[] {
            "Připojení a odpojení spárovaných Bluetooth zařízení", "Connecting and disconnecting paired Bluetooth devices",
            "Verbinden und Trennen gekoppelter Bluetooth-Geräte", "已配对蓝牙设备的连接和断开" },
        ["S.BtLe"] = new[] {
            "včetně Bluetooth LE (připojují se často i samy)", "including Bluetooth LE (these often connect on their own)",
            "einschließlich Bluetooth LE (verbinden sich oft von selbst)", "包括低功耗蓝牙（它们经常自动连接）" },
        ["S.Disconnect"] = new[] { "Hlásit i odpojení", "Announce disconnections too", "Auch Trennen ansagen", "也播报断开" },
        ["S.Max"] = new[] { "Nejvýše hlášení najednou:", "Maximum announcements at once:", "Höchstens Ansagen auf einmal:", "一次最多播报条数：" },
        ["S.Poll"] = new[] {
            "Kontrolovat zařízení navíc každých (s, 0 = vypnuto):", "Additional device check every (s, 0 = off):",
            "Zusätzliche Geräteprüfung alle (s, 0 = aus):", "额外设备检查间隔（秒，0 = 关闭）：" },
        ["S.Voice"] = new[] { "Hlas:", "Voice:", "Stimme:", "语音：" },
        ["S.VoiceAuto"] = new[] { "(automaticky podle jazyka)", "(automatic by language)", "(automatisch nach Sprache)", "（按语言自动选择）" },
        ["S.Rate"] = new[] { "Rychlost:", "Speed:", "Geschwindigkeit:", "语速：" },
        ["S.Volume"] = new[] { "Hlasitost:", "Volume:", "Lautstärke:", "音量：" },
        ["S.Amplified"] = new[] { "(zesíleno)", "(amplified)", "(verstärkt)", "（已增强）" },
        ["S.VolumeHint"] = new[] {
            "Nad 100 % se zvuk zesiluje programově; při vysokých hodnotách může být zkreslený.",
            "Above 100 % the sound is amplified in software; high values may distort.",
            "Über 100 % wird der Ton per Software verstärkt; hohe Werte können verzerren.",
            "超过 100% 时由软件放大声音；数值过高可能失真。" },
        ["S.ComFormat"] = new[] { "Výslovnost portu ({n} = číslo):", "Port pronunciation ({n} = number):", "Aussprache des Ports ({n} = Nummer):", "端口读法（{n} = 编号）：" },
        ["S.ComFormatHint"] = new[] {
            "Např. „kom {n}“ nebo „port {n}“. Na obrazovce se port vždy zobrazí jako COM15.",
            "E.g. “COM {n}” or “port {n}”. On screen the port is always shown as COM15.",
            "Z. B. „COM {n}“ oder „Port {n}“. Auf dem Bildschirm wird der Port immer als COM15 angezeigt.",
            "例如“COM {n}”或“串口 {n}”。屏幕上端口始终显示为 COM15。" },
        ["S.TestHeading"] = new[] { "Zkouška hlasu", "Voice test", "Stimmtest", "语音测试" },
        ["S.Play"] = new[] { "Přehrát", "Play", "Abspielen", "播放" },
        ["S.VoicesHint"] = new[] {
            "Další hlasy lze doinstalovat v nastavení řeči Windows (Přidat hlasy).",
            "More voices can be added in the Windows speech settings (Add voices).",
            "Weitere Stimmen können in den Windows-Spracheinstellungen hinzugefügt werden (Stimmen hinzufügen).",
            "可以在 Windows 语音设置中添加更多语音（添加语音）。" },
        ["S.SpeechSettings"] = new[] { "Nastavení řeči Windows…", "Windows speech settings…", "Windows-Spracheinstellungen…", "Windows 语音设置…" },
        ["S.TextsHint"] = new[] {
            "{name} = název zařízení, {com} = port(y) COM. Text může být i bez názvu, např. „Připojen {com}“.",
            "{name} = device name, {com} = COM port(s). The text may omit the name, e.g. “Connected {com}”.",
            "{name} = Gerätename, {com} = COM-Port(s). Der Text kann ohne Namen sein, z. B. „Verbunden {com}“.",
            "{name} = 设备名称，{com} = COM 端口。文本可以不含名称，例如“已连接 {com}”。" },
        ["S.T.UsbConnect"] = new[] { "Připojení zařízení:", "Device connected:", "Gerät verbunden:", "设备已连接：" },
        ["S.T.UsbConnectCom"] = new[] { "Připojení zařízení s COM:", "Device with COM connected:", "Gerät mit COM verbunden:", "带 COM 的设备已连接：" },
        ["S.T.UsbDisconnect"] = new[] { "Odpojení zařízení:", "Device disconnected:", "Gerät getrennt:", "设备已断开：" },
        ["S.T.UsbDisconnectCom"] = new[] { "Odpojení zařízení s COM:", "Device with COM disconnected:", "Gerät mit COM getrennt:", "带 COM 的设备已断开：" },
        ["S.T.BtConnect"] = new[] { "Připojení Bluetooth:", "Bluetooth connected:", "Bluetooth verbunden:", "蓝牙已连接：" },
        ["S.T.BtConnectCom"] = new[] { "Připojení Bluetooth s COM:", "Bluetooth with COM connected:", "Bluetooth mit COM verbunden:", "带 COM 的蓝牙已连接：" },
        ["S.T.BtDisconnect"] = new[] { "Odpojení Bluetooth:", "Bluetooth disconnected:", "Bluetooth getrennt:", "蓝牙已断开：" },
        ["S.T.BtDisconnectCom"] = new[] { "Odpojení Bluetooth s COM:", "Bluetooth with COM disconnected:", "Bluetooth mit COM getrennt:", "带 COM 的蓝牙已断开：" },
        ["S.IgnoreHint"] = new[] {
            "Ignorovaná zařízení, jedno na řádek. „^TEXT“ = ID instance začíná TEXT, jinak část ID nebo názvu. " +
            "ID zařízení najdete ve Správci zařízení → Vlastnosti → Podrobnosti → Cesta k instanci zařízení.",
            "Ignored devices, one per line. “^TEXT” = instance ID starts with TEXT, otherwise part of the ID or name. " +
            "Find the ID in Device Manager → Properties → Details → Device instance path.",
            "Ignorierte Geräte, eines pro Zeile. „^TEXT“ = Instanz-ID beginnt mit TEXT, sonst Teil der ID oder des Namens. " +
            "Die ID finden Sie im Geräte-Manager → Eigenschaften → Details → Geräteinstanzpfad.",
            "忽略的设备，每行一个。“^TEXT”= 实例 ID 以 TEXT 开头，否则为 ID 或名称的一部分。" +
            "ID 可在设备管理器 → 属性 → 详细信息 → 设备实例路径中找到。" },
        ["S.AliasHint"] = new[] {
            "Vlastní názvy pro hlášení, „vzor = název“, např. „VID_1A86&PID_7523 = programátor“ nebo „HC-05 = robot“.",
            "Custom names for announcements, “pattern = name”, e.g. “VID_1A86&PID_7523 = programmer” or “HC-05 = robot”.",
            "Eigene Namen für Ansagen, „Muster = Name“, z. B. „VID_1A86&PID_7523 = Programmer“ oder „HC-05 = Roboter“.",
            "播报用的自定义名称，格式“模式 = 名称”，例如“VID_1A86&PID_7523 = 编程器”或“HC-05 = 机器人”。" },
        ["S.AutostartFailed"] = new[] {
            "Automatické spuštění se nepodařilo nastavit:\n", "Autostart could not be set:\n",
            "Autostart konnte nicht eingerichtet werden:\n", "无法设置自动启动：\n" },

        // ---------- history ----------
        ["H.Title"] = new[] { "{0} – historie", "{0} – history", "{0} – Verlauf", "{0} – 历史" },
        ["H.Copy"] = new[] { "Kopírovat", "Copy", "Kopieren", "复制" },
        ["H.Clear"] = new[] { "Vymazat", "Clear", "Leeren", "清除" },
        ["H.Close"] = new[] { "Zavřít", "Close", "Schließen", "关闭" },

        // ---------- installer ----------
        ["I.Done"] = new[] {
            "Aplikace je nainstalována do\n{0}\n\n• spouští se automaticky po přihlášení do Windows,\n• zástupce je v nabídce Start,\n" +
            "• odinstalace: Nastavení Windows → Aplikace.\n\nAplikace se nyní spustí.",
            "The application has been installed to\n{0}\n\n• it starts automatically when you sign in to Windows,\n• a shortcut is in the Start menu,\n" +
            "• to uninstall: Windows Settings → Apps.\n\nThe application will start now.",
            "Die Anwendung wurde installiert in\n{0}\n\n• sie startet automatisch bei der Anmeldung an Windows,\n• eine Verknüpfung befindet sich im Startmenü,\n" +
            "• Deinstallation: Windows-Einstellungen → Apps.\n\nDie Anwendung wird jetzt gestartet.",
            "应用程序已安装到\n{0}\n\n• 登录 Windows 时自动启动，\n• 开始菜单中有快捷方式，\n• 卸载：Windows 设置 → 应用。\n\n应用程序现在将启动。" },
        ["I.Failed"] = new[] { "Instalace se nezdařila:\n", "Installation failed:\n", "Installation fehlgeschlagen:\n", "安装失败：\n" },
        ["I.StopFailed"] = new[] {
            "Běžící aplikaci se nepodařilo ukončit. Ukončete ji z menu ikony a zkuste to znovu.",
            "The running application could not be closed. Exit it from the icon menu and try again.",
            "Die laufende Anwendung konnte nicht beendet werden. Beenden Sie sie über das Symbolmenü und versuchen Sie es erneut.",
            "无法关闭正在运行的应用程序。请从图标菜单退出后重试。" },
        ["I.UninstallAsk"] = new[] { "Odinstalovat aplikaci {0}?", "Uninstall {0}?", "{0} deinstallieren?", "卸载 {0}？" },
        ["I.UninstallSettings"] = new[] {
            "Smazat i nastavení a záznamy (%APPDATA%\\OznameniHW)?", "Also delete settings and logs (%APPDATA%\\OznameniHW)?",
            "Auch Einstellungen und Protokolle löschen (%APPDATA%\\OznameniHW)?", "同时删除设置和日志（%APPDATA%\\OznameniHW）？" },
        ["I.Uninstalled"] = new[] { "Aplikace byla odinstalována.", "The application has been uninstalled.", "Die Anwendung wurde deinstalliert.", "应用程序已卸载。" },
        ["I.UninstallFailed"] = new[] { "Odinstalace se nezdařila:\n", "Uninstallation failed:\n", "Deinstallation fehlgeschlagen:\n", "卸载失败：\n" },
        ["I.OfferUpdate"] = new[] {
            "Aplikace už je nainstalována v\n{0}\n\nAktualizovat ji touto verzí ({1})?\n\nAno = aktualizovat a spustit\nNe = jen spustit tuto kopii bez instalace",
            "The application is already installed in\n{0}\n\nUpdate it to this version ({1})?\n\nYes = update and start\nNo = just run this copy without installing",
            "Die Anwendung ist bereits installiert in\n{0}\n\nAuf diese Version ({1}) aktualisieren?\n\nJa = aktualisieren und starten\nNein = nur diese Kopie ohne Installation ausführen",
            "应用程序已安装在\n{0}\n\n是否更新到此版本（{1}）？\n\n是 = 更新并启动\n否 = 仅运行此副本，不安装" },
        ["I.OfferInstall"] = new[] {
            "Nainstalovat aplikaci do počítače (jen pro tohoto uživatele, bez práv správce)?\n\n" +
            "Ano = nainstalovat, spouštět po přihlášení a spustit\nNe = jen spustit bez instalace (přenosně)",
            "Install the application on this computer (for this user only, no administrator rights needed)?\n\n" +
            "Yes = install, start at sign-in and run\nNo = just run without installing (portable)",
            "Die Anwendung auf diesem Computer installieren (nur für diesen Benutzer, ohne Administratorrechte)?\n\n" +
            "Ja = installieren, bei Anmeldung starten und ausführen\nNein = nur ohne Installation ausführen (portabel)",
            "是否在此计算机上安装应用程序（仅限当前用户，无需管理员权限）？\n\n" +
            "是 = 安装、登录时启动并运行\n否 = 仅运行，不安装（便携模式）" },
        ["I.ShortcutDescription"] = new[] {
            "Hlasové oznamování připojených zařízení a portů COM", "Spoken announcements of connected devices and COM ports",
            "Sprachansagen für verbundene Geräte und COM-Ports", "语音播报已连接的设备和 COM 端口" },
    };
}
