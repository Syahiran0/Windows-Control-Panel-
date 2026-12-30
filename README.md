<img src="assets/logo.png" width="96" alt="Kommand logo: three glowing sliders on black">

# Kommand

**[Website and download](https://kommand-app.vercel.app)**

Turn an old iPhone into a control panel for a Windows PC. The PC runs a small app; the phone opens the panel in Safari and can keep it on the Home Screen. It works over a USB cable, Bluetooth or Wi-Fi.

## What the phone can do

- Open apps and websites, and press keyboard shortcuts, from buttons you choose
- Switch to, minimise and close open windows
- Control music, volume and screen brightness
- Work as a trackpad and keyboard
- Show processor, memory and battery levels
- Lock, sleep, restart or shut down the PC

## What the PC app can do

- Add, edit, recolour, reorder and remove the phone's buttons. Changes reach the phone within a few seconds.
- Set volume and brightness, control music, and lock or sleep the PC
- Choose which phones are allowed, and pause all phone control

## Interface

### On the PC

**Panel:** control the PC and arrange the phone's buttons.

<img src="docs/images/pc-panel.png" width="760" alt="PC window with volume and brightness sliders, the phone buttons, PC status and music controls">

**Edit a button:** change its name, keys, icon and colour.

<img src="docs/images/pc-edit.png" width="360" alt="Edit window for a shortcut button">

**Phones:** scan the code to add a phone, or remove one.

<img src="docs/images/pc-phones.png" width="760" alt="QR code, allowed phones and connection help">

**Settings:** choose what phones can do.

<img src="docs/images/pc-settings.png" width="760" alt="Switches for starting with Windows, input and power controls">

### On the phone

| Deck | Open apps | Mouse and keyboard |
| :---: | :---: | :---: |
| <img src="docs/images/phone-deck.png" width="230" alt="Buttons, music keys and a volume slider"> | <img src="docs/images/phone-windows.png" width="230" alt="Open windows with minimise and close buttons"> | <img src="docs/images/phone-mouse.png" width="230" alt="Trackpad, click buttons, text box and arrow keys"> |

| PC | Edit the deck | Add a shortcut |
| :---: | :---: | :---: |
| <img src="docs/images/phone-pc.png" width="230" alt="Volume and brightness sliders, status and power buttons"> | <img src="docs/images/phone-edit.png" width="230" alt="Deck in edit mode"> | <img src="docs/images/phone-add-shortcut.png" width="230" alt="Choosing keys and an icon for a shortcut"> |

**Sideways:** turn the phone and the menu moves to the left, with a tall volume slider beside the deck.

<img src="docs/images/phone-landscape.png" width="700" alt="Deck with the phone sideways: menu, volume slider and music keys on the left, buttons filling the rest">

*Screenshots use sample data from a test build. On a real PC, app buttons show each app's own icon. Brightness and battery appear only when the PC has them.*

## Connect a phone

1. Start **Kommand** on the PC. If Windows Firewall asks, choose Allow.
2. Open **Phones** and scan the QR code with the iPhone camera and open it in Safari.
3. Click **Allow** on the PC.
4. In Safari, tap Share, then **Add to Home Screen**.

USB cable and Bluetooth use the iPhone's Personal Hotspot, which needs a SIM with mobile data. The cable also needs the Apple Devices app on Windows. Without a SIM, put both devices on the same Wi-Fi.

## Build

**On Windows:** run `build.bat`. It uses the compiler included with Windows, so there is nothing to install. The app is written to `out\Kommand.exe`.

To make the installer as well, install [NSIS](https://nsis.sourceforge.io) and compile `installer\installer.nsi`.

**On Linux:** `./build.sh` builds the app and the installer. The script lists the packages it needs.

## Files

| Path | What it is |
| --- | --- |
| `src/Program.cs` | Start-up, single instance |
| `src/Ui.cs` | The PC window and tray icon |
| `src/Dialogs.cs` | The button editor and Allow prompt |
| `src/Controls.cs` | Sliders, button grid, lists and other controls |
| `src/Look.cs` | Colours, type and icons |
| `src/Server.cs` | Web server, phone pairing, settings and commands |
| `src/Pc.cs` | Everything that talks to Windows: input, windows, apps, volume, power |
| `src/Crypto.cs` | Message encryption and checking |
| `src/Qr.cs` | QR code generator |
| `src/phone.html` | The whole phone interface |
| `assets/` | Logo, icons and the scripts that draw them |
| `installer/` | Installer script |
| `website/` | The website, https://kommand-app.vercel.app |
| `docs/images/` | Screenshots for this README |

## Security

- A new phone needs the QR code and a click on Allow at the PC. Each code works once and expires after 10 minutes.
- Every phone has its own key, which can be removed in the app. Keys are stored encrypted for the Windows user.
- Commands and replies are encrypted and authenticated with HMAC-SHA256. Changed, old and repeated messages are refused.
- Only addresses on the local network are accepted, on port 8765.

**Limit:** the page itself loads over plain HTTP, so someone who can alter traffic on the network could replace it. The encryption is also a custom design that has not been independently reviewed. Use it on networks you trust, and don't expose the port to the internet.

Settings are kept in `%APPDATA%\Kommand\settings.json`.
