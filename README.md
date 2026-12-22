<div align="center">

# Arctis OLED Display

**Give the OLED screen of an unused SteelSeries Arctis Pro Wireless base station a second life as a desk display.**

[![Latest release](https://img.shields.io/github/v/release/gorkemansiz/arctis-oled-display)](https://github.com/gorkemansiz/arctis-oled-display/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform: Windows 10 | 11](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)

<img src="docs/images/demo.gif" width="720" alt="The base station on a desk, showing the clock, a song, the volume, Claude Code gauges, a Bluetooth notice and the screensaver in turn">

<sub>3D mockup of the base station. The picture on its screen is real output from the app.</sub>

</div>

The headset is gone, but its base station still has a good 128×48 screen. Arctis OLED Display is a small Windows tray app that
puts it to work: a clock, the current song, your Claude Code limits, and a screensaver when you walk away. No headset
is needed.

## Screens

| | |
|:---:|:---:|
| <img src="docs/images/clock.png" width="400" alt="Large clock with the date below"> | <img src="docs/images/music.png" width="400" alt="Song title, artist and a small clock"> |
| **Clock**<br>The home screen | **Music**<br>Stays while something is playing |
| <img src="docs/images/claude.png" width="400" alt="Two half-circle gauges showing 42 and 68 percent"> | <img src="docs/images/claude-time-left.png" width="400" alt="The same gauges with the time left until each limit resets"> |
| **Claude Code limits**<br>5-hour and weekly usage | **Time left**<br>The captions alternate with the time until reset |
| <img src="docs/images/volume.png" width="400" alt="Speaker icon, the number 64 and a volume bar"> | <img src="docs/images/bluetooth.png" width="400" alt="Bluetooth notice with a device name"> |
| **Volume**<br>Appears when the Windows volume changes | **Bluetooth**<br>Appears when a device connects or disconnects |

<sub>These images are rendered by the app's own drawing code with sample data.</sub>

The app speaks **English and Turkish**. It follows Windows, and you can switch from the tray menu.

## Features

- **Shows what matters, when it matters.** The clock is the default. Other screens appear only when they have news.
- **Works with any player** that reports to Windows: Spotify, browsers and more. Long titles scroll.
- **Claude Code gauges** pop up when a limit reaches 50, 80 or 95 %, and when a well-used limit resets. Above 80 % the
  gauge blinks. Reading the limits is a local command that uses none of them.
- **Pixel-art screensaver** at 20 frames per second, and you can add your own GIFs.
- **Kind to the OLED.** The picture shifts by a pixel every two minutes, and the screen goes black when your monitors
  sleep.
- **Light.** About 1–2 % of one CPU core and 30 MB of memory while showing the clock.

## Requirements

- Windows 10 (version 2004 or later) or Windows 11
- A SteelSeries Arctis Pro Wireless base station, connected by USB
- [SteelSeries GG](https://steelseries.com/gg), running in the background
- Optional: [Claude Code](https://code.claude.com), signed in, for the usage gauges

Only the Arctis Pro Wireless has been tested. Other SteelSeries devices with a 128×48 screen may work, because the app
addresses the screen by its size.

## Installation

1. Download `ArctisOledDisplay.exe` from the
   [latest release](https://github.com/gorkemansiz/arctis-oled-display/releases/latest).
2. Put it in a folder where it can stay, and run it. There is nothing to install.
3. The app lives in the system tray. To start it with Windows, right-click its icon and tick **Start with Windows**.

> [!NOTE]
> The file is not code-signed, so Windows SmartScreen may warn you. Choose **More info**, then **Run anyway**, or build it
> yourself. Each release lists the SHA-256 checksum of its file.

<details>
<summary><b>Build from source</b></summary>

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/gorkemansiz/arctis-oled-display.git
cd arctis-oled-display
dotnet publish src/ArctisOledDisplay -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
.\dist\ArctisOledDisplay.exe
```
</details>

For the Claude gauges, sign in once from a terminal:

```powershell
claude auth login
```

## Usage

Press **Ctrl+Alt+Right** or **Ctrl+Alt+Left** to step through the clock, Claude, music and screensaver screens. The one
you pick stays for 30 seconds.

### Tray menu

| Item | What it does |
|---|---|
| Pause | Pause, and give the screen back to SteelSeries |
| Claude screen | Turn the Claude screen on or off |
| Music screen | Turn the music screen on or off |
| Screensaver | Turn the screensaver on or off |
| Start with Windows | Launch the app when you sign in |
| Dil / Language | Automatic, Türkçe or English; changes at once |
| Open GIF folder | Open the folder for your own GIFs |
| Exit | Close the app and give the screen back |

### Screensaver and your own GIFs

<img src="docs/images/screensaver.gif" width="544" alt="Screensaver: pixel-art eyes opening, looking around and blinking in the dark">

The screensaver plays while Windows is locked, or after 5 minutes without mouse or keyboard when no music is playing.

To add your own, choose **Open GIF folder**, drop `.gif` files into the folder and restart the app. They take turns
with the eyes, one minute each. GIFs are cropped to fill the screen and converted to black and white, so bold shapes
work best. Files over 20 MB or 4096 pixels per side are skipped.

### Settings

Settings are stored in `%APPDATA%\ArctisOledDisplay\settings.json`. The file appears after you change something in the tray menu;
restart the app after editing it by hand.

| Setting | Default | Meaning |
|---|:---:|---|
| `Language` | `"auto"` | `"en"`, `"tr"`, or `"auto"`: Turkish if the Windows display language or regional format is Turkish, otherwise English |
| `AlertSeconds` | `20` | How long the Claude screen stays when a limit is news |
| `BrowseSeconds` | `30` | How long a screen picked with the keyboard stays |
| `ScreensaverMinutes` | `5` | Idle time before the screensaver starts |
| `ShowClaude`, `ShowMusic`, `Screensaver` | `true` | Same as the switches in the tray menu |

## How it works

```text
Windows (music, volume, Bluetooth, lock) ──┐
                                           ├─► Arctis OLED Display ──► SteelSeries GG ──► Base station
Claude Code (claude -p /usage) ────────────┘                 localhost             USB
```

Arctis OLED Display draws each frame itself and sends it through [GameSense](https://github.com/SteelSeries/gamesense-sdk), the
official SteelSeries interface for games and apps. It does not modify the firmware or talk to the device directly.

## Privacy and security

- Arctis OLED Display makes no internet connections of its own. Frames go only to SteelSeries GG on your computer, and any other
  address is refused.
- Usage limits are read by running `claude -p /usage` every 5 minutes. Claude Code makes that connection; Arctis OLED Display never
  touches your credentials.
- Song titles, device names and usage figures are never written to disk.
- No administrator rights are needed.

## Troubleshooting

<details>
<summary><b>The base station still shows its own screen</b></summary>

Make sure SteelSeries GG is running. The top line of the tray menu shows whether the app is connected or waiting
for GG. It reconnects by itself.
</details>

<details>
<summary><b>The Claude screen never appears, or says "outdated"</b></summary>

*Outdated* means the figures are more than 15 minutes old, usually because the sign-in expired. Run `claude auth login` in a
terminal. If the screen never appears, check that `claude` works there at all.
</details>

<details>
<summary><b>Ctrl+Alt+arrow does nothing</b></summary>

Another program probably owns the shortcut. The tray menu says so when that is the case.
</details>

<details>
<summary><b>Can the knob control the PC volume or switch screens?</b></summary>

Not at the moment. The knob changes the headset volume inside the base station, and no signal reached the computer in our
USB recordings. If you know a way to read it, please open an issue.
</details>

## Development

```powershell
dotnet test ArctisOledDisplay.sln
dotnet run --project src/ArctisOledDisplay -- --preview preview   # save every screen as PNG
```

| Path | Contents |
|---|---|
| `src/ArctisOledDisplay/Pages` | The screens and the rules for which one is shown |
| `src/ArctisOledDisplay/Display` | Drawing, text and the GameSense connection |
| `src/ArctisOledDisplay/Data` | Music, volume, Bluetooth and Claude usage |
| `tests/ArctisOledDisplay.Tests` | Unit tests, including a stand-in for the GG server |

To add a language, copy one of the two text tables in `src/ArctisOledDisplay/Texts.cs`, translate it, and add it to `Texts.For` and to
the language menu in `TrayApp`.

To add a screen, implement `IPage` and add it to the `PageDirector` list in `TrayApp`. Leave one pixel free on every
side for the burn-in shift. To add a screensaver scene, implement `IScene` and add it to `ArtPage.BuiltIn`.

## Contributing

Issues and pull requests are welcome, especially translations and reports from other SteelSeries
devices. Please run the tests before opening a pull request.

## License

[MIT](LICENSE)

Arctis OLED Display is an independent project and is not affiliated with or endorsed by SteelSeries or Anthropic. All product names
are trademarks of their owners.
