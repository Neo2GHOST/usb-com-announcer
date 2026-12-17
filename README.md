

https://github.com/user-attachments/assets/202b99d4-e2cb-48cb-b805-61748fc1cda1



https://github.com/user-attachments/assets/6ffa6f72-e470-4b2b-83d5-bda6de333bcd

# USB-COM Announcer (English, Czech, German, Chinese)

**Do you work with lots of Arduino, ESP32, USB-COM, FTDI, CH340, CP210x and other boards and
never know which COM port the thing you have just plugged in got?** You no longer need to open
Device Manager and hunt for ports. This app simply **tells you the COM port number out loud**
the moment you connect a device, and again when you unplug it.

> 🔊 *"Connected FTDI, COM 31"* … *"Disconnected USB-SERIAL CH340, COM 15"*

It sits quietly in the Windows notification area, starts with Windows and needs no
administrator rights. It also announces other USB devices and paired Bluetooth devices
(including the COM port of Bluetooth serial modules such as HC-05), so you always know what
has just appeared or disappeared, without taking your eyes off the board you are working on.

![Plugging an FTDI adapter in and out: "Connected COM28 FTDI"](docs/media/COM28_FTDI_connect_disconnect.gif)

▶️ **Video demo:** <https://www.youtube.com/watch?v=3izqz2ZVkx0> (Ctrl+click to open in a new tab)

[![Video demo on YouTube](https://img.youtube.com/vi/3izqz2ZVkx0/hqdefault.jpg)](https://www.youtube.com/watch?v=3izqz2ZVkx0)

## Hear it

What the announcement *"Connected FTDI COM31"* sounds like with standard Windows voices
(press play):

**English – Microsoft Zira**

<!-- In the GitHub editor drag docs/media/connected_ftdi_com31_en_zira.mp4 onto the empty line below -->


**English – Microsoft David**

<!-- drag docs/media/connected_ftdi_com31_en_david.mp4 below -->


**English – Microsoft Mark**

<!-- drag docs/media/connected_ftdi_com31_en_mark.mp4 below -->


**Czech – Microsoft Jakub** (*"Připojeno FTDI, kom 31"*)

<!-- drag docs/media/connected_ftdi_com31_cs_jakub.mp4 below -->


German and Chinese use the German or Chinese voice installed in Windows in the same way.

## Features

- Spoken announcement of every connected / disconnected device, **with the COM port number**
  for USB-serial adapters (FTDI, CH340, CH9102, CP210x, PL2303, Arduino, ESP32, STM32 Virtual
  COM Port, …) and Bluetooth serial (SPP) links.
- One announcement per physical device, even when Windows creates several device nodes.
- **User interface and announcements in English, Czech, German and Chinese.** The voice is
  chosen by language from the voices installed in Windows; if one is missing, the app offers
  to open the Windows speech settings to add it.
- Tray menu with the list of current COM ports (click a port to hear it), event history,
  mute switch.
- Configurable: voice, speed, **volume up to 200 %** (audible in a noisy lab), message texts,
  "only devices with a COM port", Bluetooth / Bluetooth LE, ignored devices, custom names
  (e.g. `VID_1A86&PID_7523 = programmer`).
- Per-user installation without administrator rights, autostart, uninstall from
  *Windows Settings → Apps*. Self-contained: no .NET runtime needed.

![Settings window](docs/media/okno.png)

## Download and install

1. Download `OznameniHW-<version>-win-x64.zip` from **[Releases](../../releases/latest)**.
2. Extract it and run **`Instalovat.cmd`** (or start `OznameniHW.exe` and answer *Yes*).
3. Choose the language. The speaker icon appears next to the clock.

The exe is not code-signed, so Windows SmartScreen may ask: *More info → Run anyway*.
Requirements: Windows 10 1809+ or Windows 11, 64-bit.

📖 **[User guide (English)](docs/GUIDE.md)** · **[Návod (česky)](docs/NAVOD.md)**

## Build from source

.NET SDK 8 or newer:

```
powershell -ExecutionPolicy Bypass -File tools\build-release.ps1
```

The result is `dist\OznameniHW-<version>-win-x64.zip`. Technical notes (in Czech) follow below.

## License

MIT, see [LICENSE](LICENSE).

---

# Česky – technický popis

Aplikace pro Windows 10/11, která běží v oznamovací oblasti (system tray) a hlasem krátce
oznamuje připojení a odpojení zařízení. U zařízení s portem COM (USB-sériové převodníky,
CDC zařízení, Bluetooth SPP) řekne i číslo portu, např. *„Připojeno USB-SERIAL CH340, kom 15“*.
Rozhraní i hlášení jsou česky, anglicky, německy a čínsky. Hlas se vybírá podle jazyka
z hlasů nainstalovaných ve Windows; když chybí, aplikace nabídne jeho doinstalování.

## Proč ne služba

Služba Windows běží v session 0 bez přístupu ke zvukovému výstupu přihlášeného uživatele
a bez ikony v oznamovací oblasti. Proto jde o aplikaci, která se může sama zaregistrovat
ke spuštění po přihlášení (Nastavení → Obecné → *Spouštět automaticky po přihlášení*,
zápis do `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, bez práv správce).

## Jak to funguje

- **USB a ostatní PnP zařízení:** na zprávu `WM_DEVICECHANGE` (a pro jistotu i každých 10 s)
  se přes CfgMgr32 načte seznam přítomných zařízení a porovná s předchozím. Změněná zařízení
  se seskupí podle fyzického USB zařízení, takže jedno připojení = jedno hlášení. Název se bere
  z Windows, u obecných USB uzlů (složené zařízení, úložiště…) z popisu, který hlásí samo
  zařízení. Číslo portu z `Device Parameters\PortName`.
- **Bluetooth:** sledují se spárovaná zařízení (stav *IsConnected*). Změna se ohlásí, až je
  1,5 s stabilní. Port COM (SPP) se k zařízení dohledá podle jeho adresy MAC.
- **Řeč:** hlasy Windows OneCore (český hlas *Microsoft Jakub*). Hlášení jdou do fronty
  a nepřekrývají se.

## Ovládání

Pravé tlačítko na ikoně:
- *Hlasová hlášení zapnuta* – rychlé ztlumení (ikona zešedne),
- *Porty COM* – seznam aktuálních portů, kliknutí port přečte,
- *Oznámit připojené porty COM*, *Historie událostí…*, *Nastavení…*, *Ukončit*.

Dvojklik na ikonu otevře nastavení: hlas, rychlost, hlasitost, výslovnost portu, texty
hlášení (`{name}`, `{com}`), co hlásit (USB, jen zařízení s COM, Bluetooth, BT LE, odpojení),
ignorovaná zařízení a vlastní názvy (např. `VID_1A86&PID_7523 = programátor`).

Nastavení: `%APPDATA%\OznameniHW\settings.json`, chyby: `%APPDATA%\OznameniHW\error.log`.

Hlasitost jde nastavit až na 200 %. Nad 100 % se vzorky řeči zesilují programově
s ořezáním na plný rozsah.

**Návod pro uživatele: [docs/NAVOD.md](docs/NAVOD.md)** (instalace, ovládání, nastavení, řešení problémů).

## Instalace

Instalátor je přímo v programu, nainstaluje se jen pro aktuálního uživatele a bez práv správce:
`OznameniHW.exe --install` (nebo `Instalovat.cmd` z balíčku, případně stačí spustit exe
a potvrdit dotaz). Program se zkopíruje do `%LOCALAPPDATA%\Programs\OznameniHW`, vytvoří
zástupce v nabídce Start, nastaví spouštění po přihlášení a přidá položku do
*Nastavení → Aplikace* (odinstalace přes `--uninstall`). Běžící instance se před
aktualizací sama ukončí (pojmenovaná událost `Local\OznameniHW-USB-COM-Exit`).

## Sestavení

Vyžaduje .NET SDK 8+.

```
powershell -ExecutionPolicy Bypass -File tools\build-release.ps1
```

Výsledek: `dist\OznameniHW-<verze>-win-x64.zip` (samostatný exe, na cílovém počítači
není potřeba .NET, + `Instalovat.cmd` + `NAVOD.txt`).

## Parametry příkazové řádky

```
OznameniHW.exe                          spustí aplikaci (mimo instalační složku nabídne instalaci)
OznameniHW.exe --run                    spustí aplikaci bez nabídky instalace
OznameniHW.exe --install [--silent]     nainstaluje / aktualizuje a spustí
OznameniHW.exe --uninstall [--silent]   odinstaluje
OznameniHW.exe --dump vystup.txt        seznam portů COM, hlasů a simulace hlášení
OznameniHW.exe --say text               vysloví text
OznameniHW.exe --wav f.wav [--vol=N] [--lang=xx] [--voice=jméno] text   uloží řeč do souboru
OznameniHW.exe --make-icon app.ico      vygeneruje ikonu aplikace
```

