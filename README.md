# PC Control Panel

Turn an old iPhone into a control panel for a Windows PC. The PC runs a small app; the phone opens the panel in Safari and can keep it on the Home Screen. It works over a USB cable, Bluetooth or Wi-Fi.

## What the phone can do

- Open apps and websites, and press keyboard shortcuts, from buttons you choose
- Switch to, minimise and close open windows
- Control music, volume and screen brightness
- Work as a trackpad and keyboard
- Show processor, memory and battery levels
- Lock, sleep, restart or shut down the PC

## Interface

### On the phone

| Deck | Open apps | Mouse and keyboard |
| :---: | :---: | :---: |
| <img src="docs/images/phone-deck.png" width="230" alt="Deck with app and shortcut buttons, music keys and a volume slider"> | <img src="docs/images/phone-windows.png" width="230" alt="List of open windows with minimise and close buttons"> | <img src="docs/images/phone-mouse.png" width="230" alt="Trackpad with click buttons, a text box and arrow keys"> |

| PC status and power | Edit the deck | Add a shortcut |
| :---: | :---: | :---: |
| <img src="docs/images/phone-pc.png" width="230" alt="Processor, memory and battery levels, and power buttons"> | <img src="docs/images/phone-edit.png" width="230" alt="Deck in edit mode with a pencil on each button and an Add button"> | <img src="docs/images/phone-add-shortcut.png" width="230" alt="Choosing keys and an icon for a new shortcut button"> |

The panel follows the phone's light or dark setting. These screenshots are in Dark Mode. A brightness slider also appears on the PC tab when the screen supports it.

### On the PC

**Connect:** scan the code to add a phone.

<img src="docs/images/pc-connect.png" width="700" alt="PC window showing a QR code and connection steps">

**Phones:** see which phones are allowed, and remove them.

<img src="docs/images/pc-phones.png" width="700" alt="PC window listing one allowed iPhone with a Remove button">

**Settings:** choose what phones can do.

<img src="docs/images/pc-settings.png" width="700" alt="PC window with switches for starting with Windows, input and power controls">

*The Open apps screen and the PC window show sample data.*

## Connect a phone

1. Start **PC Control Panel** on the PC. If Windows Firewall asks, choose Allow.
2. Scan the QR code with the iPhone camera and open it in Safari.
3. Click **Allow** on the PC.
4. In Safari, tap Share, then **Add to Home Screen**.

USB cable and Bluetooth use the iPhone's Personal Hotspot, which needs a SIM with mobile data. The cable also needs the Apple Devices app on Windows. Without a SIM, put both devices on the same Wi-Fi.

## Build

**On Windows:** run `build.bat`. It uses the compiler included with Windows, so there is nothing to install. The app is written to `out\PC Control Panel.exe`.

To make the installer as well, install [NSIS](https://nsis.sourceforge.io) and compile `installer\installer.nsi`.

**On Linux:** `./build.sh` builds the app and the installer. The script lists the packages it needs.

## Files

| Path | What it is |
| --- | --- |
| `src/Program.cs` | Start-up, single instance |
| `src/Ui.cs` | The PC window, tray icon and Allow prompt |
| `src/Server.cs` | Web server, phone pairing, settings and commands |
| `src/Pc.cs` | Everything that talks to Windows: input, windows, apps, volume, power |
| `src/Crypto.cs` | Message encryption and checking |
| `src/Qr.cs` | QR code generator |
| `src/phone.html` | The whole phone interface |
| `assets/` | App icons and the script that draws them |
| `installer/` | Installer script |
| `docs/images/` | Screenshots for this README |

## Security

- A new phone needs the QR code and a click on Allow at the PC. Each code works once and expires after 10 minutes.
- Every phone has its own key, which can be removed in the app. Keys are stored encrypted for the Windows user.
- Commands and replies are encrypted and authenticated with HMAC-SHA256. Changed, old and repeated messages are refused.
- Only addresses on the local network are accepted, on port 8765.

**Limit:** the page itself loads over plain HTTP, so someone who can alter traffic on the network could replace it. The encryption is also a custom design that has not been independently reviewed. Use it on networks you trust, and don't expose the port to the internet.

Settings are kept in `%APPDATA%\PC Control Panel\settings.json`.
