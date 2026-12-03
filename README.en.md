<div align="center">

<img src="docs/logo.png" width="96" alt="NumberPad Settings">

# NumberPad Settings

[日本語](README.md) | **English**

**Turn the Microsoft Number Pad into a macro pad**

Assign app launches and keyboard shortcuts to any key. Hold 0 for a second layer, and give each app its own bindings.<br>
No driver, no extra runtime.

[![License](https://img.shields.io/github/license/zyagasan/numpad-settings)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white)](#requirements)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?logo=dotnet&logoColor=white)](#building)
[![C#](https://img.shields.io/badge/C%23-5-239120?logo=csharp&logoColor=white)](#building)
[![Dependencies](https://img.shields.io/badge/dependencies-none-brightgreen)](#building)
[![Last commit](https://img.shields.io/github/last-commit/zyagasan/numpad-settings)](https://github.com/zyagasan/numpad-settings/commits/main)
[![Release](https://img.shields.io/github/v/release/zyagasan/numpad-settings)](https://github.com/zyagasan/numpad-settings/releases/latest)

<img src="docs/demo.gif" width="820" alt="Startup animation and the binding editor">

<sub>The demo is played back with <code>--demo</code> (<a href="docs/demo.mp4">MP4</a>)</sub>

</div>

---

> [!NOTE]
> The app's user interface is in Japanese. The configuration file and everything below work the same in any Windows language.

## Contents

- [Features](#features)
- [Screenshots](#screenshots)
- [Requirements](#requirements)
- [Installation](#installation)
- [Usage](#usage)
- [Configuration](#configuration)
- [How it works](#how-it-works)
- [Building](#building)
- [Known limitations](#known-limitations)
- [License](#license)

## Features

| Feature | Description |
|---|---|
| **Key bindings** | Bind any key to open an app, file, folder or URL, or to send a key combination |
| **Hold-0 layer** | Hold 0 and press another key for a second set of bindings. Tapping 0 on its own still types 0 |
| **Per-app bindings** | Bindings switch with the foreground app. Keys without an app-specific binding fall back to the defaults |
| **Cheat sheet** | Hold 0 to show a list of the 0 + key bindings in the bottom-right corner of the screen |
| **Battery and connection** | The tray icon shows the battery level as a ring, with a notification at 20% or below |
| **Other keyboards untouched** | Only input from the pad is remapped. The number pad and Backspace on your main keyboard keep working as usual |
| **Start at sign-in** | Runs in the tray after you sign in to Windows (toggle it from the tray menu) |

## Screenshots

<table>
  <tr>
    <td width="50%"><img src="docs/screen-main.png" alt="Binding editor"></td>
    <td width="50%"><img src="docs/screen-chord.png" alt="Hold-0 layer"></td>
  </tr>
  <tr>
    <td><b>Binding editor</b><br>Click a key in the diagram to edit it. Keys you press on the pad light up in the diagram.</td>
    <td><b>Hold-0 layer</b><br>0 + 3 bound to Win+Shift+S (screen snip).</td>
  </tr>
  <tr>
    <td><img src="docs/screen-app.png" alt="Per-app bindings"></td>
    <td><img src="docs/screen-device.png" alt="Device details"></td>
  </tr>
  <tr>
    <td><b>Per-app bindings</b><br>0 + 4 sends Ctrl+Z only while Premiere Pro is in front. Dashed keys use the default bindings.</td>
    <td><b>Device details</b><br>Opened from the battery icon in the left bar. Shows connection, battery level, Bluetooth address and more (unique IDs are blurred in this image).</td>
  </tr>
</table>

<p align="center"><img src="docs/tray.png" width="312" alt="Tray icons"><br><sub>Tray icon at 100%, 55%, 15% and disconnected, on a dark (top) and light (bottom) taskbar</sub></p>

## Requirements

- Windows 10 / 11
- Microsoft Number Pad (Bluetooth, `VID 045E` / `PID 0836`)
- .NET Framework 4.x (included with Windows)

## Installation

### Prebuilt exe

1. Download `numpad-settings-<version>.zip` from [Releases](https://github.com/zyagasan/numpad-settings/releases/latest).
2. Extract it to any folder and run `numpad.exe`. Settings are saved to `config.ini` in that folder.

> [!NOTE]
> The exe is not code-signed, so Windows SmartScreen may warn you the first time. Click **More info** → **Run anyway**, or build it yourself from source as shown below.

### From source

```powershell
git clone https://github.com/zyagasan/numpad-settings.git
cd numpad-settings
.\build.ps1
.\numpad.exe
```

Either way, `config.ini` is created from [`config.example.ini`](config.example.ini) on first launch.

> [!TIP]
> To start the app when you sign in, right-click the tray icon and check **Windows 起動時に開始** (Start with Windows).

## Usage

1. Double-click the tray icon to open the settings window.
2. Click the key you want to bind in the diagram. For 0 + key bindings, switch to **0 を押しながら** (hold 0) at the top.
3. Choose an **動作** (action): none, open an app/URL, or send keys. Then fill in the target and a display name.
4. Click **保存** (save) in the left bar. Changes apply immediately.

### Command-line options

| Option | Effect |
|---|---|
| (none) | Start and open the settings window. If already running, bring the existing window to the front |
| `--tray` | Start in the tray without opening the settings window |
| `--log` | Write key handling details to `numpad.log` (for troubleshooting) |
| `--test` | Run the logic tests and write the results to `test-result.txt` |
| `--demo` | Play a scripted demo in the settings window (recorded by [`record-demo.ps1`](record-demo.ps1)) |

## Configuration

You can edit bindings in the settings window or write `config.ini` directly.

```ini
[default]
calc = run notepad.exe | Notepad
0+1  = run explorer.exe | Explorer
0+2  = run https://github.com | GitHub
0+3  = keys win+shift+s | Screen snip

# Per-app overrides go under [executable name]
[Adobe Premiere Pro.exe]
0+4  = keys ctrl+z | Undo
```

| Item | Syntax |
|---|---|
| Key | `calc` `bs` `/` `*` `-` `+` `enter` `.` `0`–`9`. Prefix with `0+` for the hold-0 layer |
| `run` | Opens an app, file, folder or URL. Quote paths that contain spaces (`"…"`) and put arguments after them |
| `keys` | Join `ctrl` `shift` `alt` `win` and a key name with `+`. Key names follow .NET's [`Keys`](https://learn.microsoft.com/dotnet/api/system.windows.forms.keys) enum (`F5`, `VolumeUp`, `MediaPlayPause`, …) |
| `\| name` | Display name shown in the cheat sheet and the settings window (optional) |

Lines with mistakes are skipped and reported in a tray notification.

## How it works

```mermaid
flowchart LR
    pad["Number Pad"] -- "regular key events" --> hook["Low-level hook<br/>WH_KEYBOARD_LL"]
    pad -- "vendor collection<br/>04 key down/up" --> raw["Raw Input<br/>0xFF00 / 0xFF37"]
    kbd["Other keyboards"] --> hook
    hook -- "bound keys only<br/>held up to 60 ms" --> engine{"Engine<br/>match"}
    raw --> engine
    engine -- "from the pad" --> action["Run binding<br/>launch / send keys"]
    engine -- "otherwise" --> replay["Replay in<br/>original order"]
```

Windows has no API that tells you which keyboard a key came from and also lets you block that key. So the app combines two inputs:

- **Raw Input** receives a vendor-defined HID report that only this pad sends (`04 <key> <1|0>`). This tells the app which device a key press came from.
- **Low-level keyboard hook** does the blocking and replaying. Keys that have a binding are held briefly. If Raw Input confirms the same key within 60 ms, the press came from the pad and the binding runs. Otherwise the held keys are replayed in their original order.

The hold-0 layer is time-based. Holding 0 for 150 ms or more before pressing another key makes it a **0 + key** chord. Anything faster is treated as normal typing. Holding 0 for 600 ms shows the cheat sheet. All of this logic lives in [`Engine.cs`](Engine.cs), which has no Windows API dependencies, and `--test` checks it against 15 scenarios.

Battery level and connection state come from the device properties (`DEVPKEY`) that Windows keeps for the pad.

> [!NOTE]
> **Privacy:** The app installs a keyboard hook, but it never stores or sends your keystrokes and makes no network connections. Only with `--log` does it write the pad's key names and the bindings it ran to a local `numpad.log`.

## Building

The app builds with the C# compiler that ships with Windows (`csc.exe`, C# 5). You don't need Visual Studio or the .NET SDK.

```powershell
.\build.ps1    # generate icon -> compile -> run tests
```

### Project layout

```
.
├── App.cs              Raw Input, hook, tray, battery, running bindings
├── Engine.cs           Key matching logic (no Windows API) and config file parsing
├── Settings.cs         Settings window, startup animation, dialogs
├── Test.cs             Engine tests (numpad.exe --test)
├── build.ps1           Build and test
├── make-icon.ps1       Generates app.ico
├── probe.ps1           Diagnostic script that logs the pad's HID reports
├── record-demo.ps1     Records the demo video (requires ffmpeg)
├── config.example.ini  Sample configuration
└── docs/               Images, demo, design notes
```

## Known limitations

- The `/` and `*` keys have not been verified on the device. Their codes are inferred from the other keys. If they don't work, start the app with `--log` and report the `unknown pad code` lines in an issue.
- The file picker and notifications are standard Windows components and don't follow the app's design.
- Only the Microsoft Number Pad is supported.

## License

[MIT](LICENSE)

<sub>This is a personal project and is not affiliated with Microsoft. Microsoft and Microsoft Number Pad are trademarks of Microsoft Corporation.</sub>
