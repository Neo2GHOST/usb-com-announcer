# USB-COM Announcer – user guide

The program announces by voice when you connect or disconnect a device. For devices with
a COM port (USB-serial adapters, Arduino, programmers, Bluetooth serial links) it also
says the port number. For example:

> "Connected USB-SERIAL CH340, COM 15"
> "Bluetooth disconnected HC-05, COM 18"

You no longer have to look up the port in Device Manager.

The user interface and the announcements are available in **Czech, English, German and
Chinese (Simplified)**.

## Requirements

- Windows 10 (1809 or later) or Windows 11, 64-bit.
- A Windows voice for the chosen language. The program uses the voices installed in
  Windows. If none is installed for your language, it tells you and offers to open the
  Windows speech settings (*Settings → Time & Language → Speech → Add voices*). Until
  then it speaks with an English voice. Voices are part of Windows, so the program cannot
  include them.
- No administrator rights. No .NET or other runtime needs to be installed.

## Installation

1. Extract the downloaded `OznameniHW-…-win-x64.zip` to any folder.
2. Run **`Instalovat.cmd`**, or start `OznameniHW.exe` and answer **Yes** to
   "Install the application on this computer?".
   At the beginning of the installation choose the **language**.
3. If Windows shows *Windows protected your PC*, click *More info → Run anyway*.
   The program is not digitally signed.
4. A confirmation appears and the program starts: a speaker icon appears next to the clock
   with the balloon "Running".

The installation:
- copies the program to `%LOCALAPPDATA%\Programs\OznameniHW`,
- adds a **USB-COM Announcer** shortcut to the Start menu,
- starts the program automatically when you sign in to Windows,
- adds an entry to *Settings → Apps*, from where it can be uninstalled.

You can delete the extracted folder afterwards.

**Without installing:** answer **No** and the program runs from the extracted folder
(portable). It then does not start with Windows unless you turn that on in the settings.

**Update:** install the new version the same way. A running old version closes by itself
and your settings are kept.

## The tray icon

The speaker icon is in the notification area next to the clock. If you do not see it,
click the **^** arrow. You can drag the icon next to the clock to keep it visible.

- **blue speaker**: announcements are on,
- **grey crossed-out speaker**: announcements are muted.

Hovering over the icon shows the current COM ports.

**Right-click** the icon for the menu:

| Item | What it does |
|---|---|
| Voice announcements on | turns speaking on or off |
| COM ports ▸ | list of connected ports; click one to hear it |
| Announce connected COM ports | reads all ports, e.g. "Ports: COM 3, COM 12 and COM 15" |
| Event history… | list of recent announcements with times |
| Settings… | opens the settings (also by double-clicking the icon) |
| Exit | closes the program (it starts again at the next sign-in) |

## Settings

Double-click the icon. Changes take effect after **OK** or **Apply**.

### General
- **Language**: language of the windows and of the announcements. After a change the
  announcement texts and the voice switch to the new language (texts you customised are
  kept). If no voice is installed for the language, the program offers to add one.
- **Voice announcements on**: main switch.
- **Start automatically when signing in to Windows**: on after installation.
- **Announce connected COM ports at startup**.
- **Also show the message in a balloon at the icon**.
- **What to announce**:
  - *USB and other devices*; with *only devices with a COM port* mice, keyboards, USB
    drives etc. are not announced.
  - *Paired Bluetooth devices*; *including Bluetooth LE* adds low-energy devices
    (watches, sensors), which often connect and disconnect on their own.
  - *Announce disconnections too*.
- **Maximum announcements at once**: when many devices change at once (e.g. a docking
  station), only the first few are announced, followed by "and 4 more devices".

### Voice
- **Voice, Speed**: *automatic by language* picks the first voice of the chosen language.
  *Windows speech settings…* opens the page where more voices can be added.
- **Volume**: 0–200 %. Above 100 % the program amplifies the sound itself so that the
  announcement can be heard in a noisy room; the highest values may distort slightly.
- **Port pronunciation**: how the port is spoken, `{n}` is the number (default "COM {n}").
- **Voice test**: type a text and click *Play*.

### Messages
What the program says. `{name}` is the device name, `{com}` the port.
You can shorten them, e.g. to "Connected {com}".

### Filters and names
- **Ignored devices**: one per line; a device whose name or ID contains the text is not
  announced. Lines starting with `^` are compared with the beginning of the device ID
  (Device Manager → Properties → Details → Device instance path).
- **Custom names**: `pattern = name`, the device is then announced with your name:
  ```
  VID_1A86&PID_7523 = CH340 adapter
  HC-05 = robot
  ```

**Default texts and filters** restores the texts and filters of the selected language.

Device names come from Windows and are therefore in the language of your Windows
installation; use custom names to change them.

## Uninstalling

*Windows Settings → Apps → USB-COM Announcer → Uninstall.* The program closes and is
removed. At the end it asks whether to delete the settings as well.

## Troubleshooting

| Problem | What to do |
|---|---|
| Icon not visible | click the **^** arrow next to the clock |
| No sound | check that the icon is not grey (muted), the Windows volume, and *Settings → Voice → Play* |
| Wrong language / strange pronunciation | no voice for the language: *Settings → Voice → Windows speech settings…* → Add voices, then sign out and in |
| A device I do not care about is announced | add part of its name to *Filters and names → Ignored devices* |
| A device has an unclear name | give it a *custom name* |
| "already running" | the program is running, the icon is next to the clock |

Log files are in `%APPDATA%\OznameniHW`: `trace.log` (activity) and `error.log` (errors).
The settings are in `settings.json`.
