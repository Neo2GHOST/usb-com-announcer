# Oznámení HW-USB-COM

Aplikace pro Windows 10/11, která běží v oznamovací oblasti (system tray) a hlasem krátce
oznamuje připojení a odpojení zařízení. U zařízení s portem COM (USB-sériové převodníky,
CDC zařízení, Bluetooth SPP) řekne i číslo portu, např. *„Připojeno USB-SERIAL CH340, kom 15“*.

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

## Sestavení

Vyžaduje .NET SDK 8+ (runtime *Windows Desktop 8* na cílovém počítači).

```
dotnet publish src\OznameniHW\OznameniHW.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Výsledek: `publish\OznameniHW.exe`.

## Diagnostika

```
OznameniHW.exe --dump vystup.txt          seznam portů COM, hlasů a simulace hlášení
OznameniHW.exe --wav test.wav Dobrý den    uloží syntetizovanou řeč do souboru
```
