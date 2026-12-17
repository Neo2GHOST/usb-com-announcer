# USB-COM Announcer (Oznámení HW-USB-COM)

**English:** a Windows 10/11 tray application that announces by voice when a device is
connected or disconnected, including the COM port number for USB-serial adapters and
Bluetooth serial links ("Connected USB-SERIAL CH340, COM 15"). User interface and
announcements in Czech, English, German and Chinese; voices are taken from Windows.
Per-user installation without administrator rights. Download the zip from
[Releases](../../releases) and see the **[user guide](docs/GUIDE.md)**.

---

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
OznameniHW.exe --wav f.wav [--vol=N] text   uloží syntetizovanou řeč do souboru
OznameniHW.exe --make-icon app.ico      vygeneruje ikonu aplikace
```

## Licence

MIT, viz [LICENSE](LICENSE).
