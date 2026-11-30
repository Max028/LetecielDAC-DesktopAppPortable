# Leteciel Desk

A portable Windows app to control **LETECIEL** USB DACs: volume, balance, gain, digital filter, LED and presets.
Free and open source (MIT), independent and unofficial.

![Leteciel Desk](docs/screenshot.png)

## Supported devices

| Model | USB ID | Status |
| :--- | :--- | :--- |
| Magivant | `2FC6:F13B` | Tested on real hardware |
| Magic Flute | `2FC6:F13A` | Same command set; not yet tested on a real unit |

The model is recognised from the USB product name, with the product ID as a fallback.
Other LETECIEL product IDs are ignored on purpose until their protocol is confirmed.

## Features

- **Volume** in 61 steps (mute to 0 dBFS), with ±0.5 dB fine adjustment and an estimated output voltage.
- **Volume limit**: a software cap re-checked every second, so the DAC never stays above it.
- **Gain** low (1 Vrms) / high (2 Vrms), **balance** in 0.5 dB steps, **LED** on, off, or off and saved in the DAC.
- **Digital filters** of the CS43198: Fast/Slow, Low latency/Phase-compensated, and NOS.
- **Live status**: sample rate (PCM/DSD), firmware version, amplifier class.
- **Presets**: save, apply (muted while switching, then read back to confirm), set one to apply at startup,
  import and export as JSON. Files are compatible with
  [Magivant-Dac-App](https://github.com/RapliVx/Magivant-Dac-App).
- **Notification area**: the icon shows the current volume, opens the window and applies presets from its menu.
  From the ⚙ settings menu you can keep the app running there when the window is closed, start it with Windows
  (it starts in the notification area) and turn on **Ctrl+Alt+↑/↓** to change the DAC volume by 1 dB from any app.
  All three are off by default.
- **Languages**: English, French, German, Italian, Portuguese (Brazil), Spanish, Simplified Chinese, Japanese.
  Follows Windows by default; change it from the globe button in the title bar,
  or start with `--lang=en|fr|de|it|pt|es|zh|ja`.
- **Portable**: a single `.exe`, no installer, no admin rights.

## Download and run

1. Download `LetecielDesk.exe` from the [Releases](../../releases) page.
2. Plug in the DAC and run the exe. Windows SmartScreen may warn because the exe is not code-signed:
   choose *More info → Run anyway*, or build it yourself from source.

Requirements: Windows 10 or 11, 64-bit. Tested with the official LETECIEL USB Audio driver installed.
The app talks to the DAC through its standard HID interface and does not install or change any driver.

### With Scoop

This repository is also a [Scoop](https://scoop.sh) bucket:

```powershell
scoop bucket add leteciel https://github.com/Max028/LetecielDAC-DesktopAppPortable
scoop install leteciel-desk
```

It adds a *Leteciel Desk* Start menu shortcut, `scoop update leteciel-desk` gets new releases,
and settings and presets are kept across updates.

## Privacy

- No network access, no telemetry, no accounts, no update checks.
- *Start with Windows* adds a single per-user entry under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`; turning the option off removes it.
- Settings and presets are stored only on your PC, in a `LetecielData` folder next to the exe
  (or in `%LOCALAPPDATA%\LetecielDesk` if that folder is not writable). Delete it to reset the app.
- The app only reads and writes the DAC's vendor HID interface; it does not touch audio streams.

## Safety

- Start with a low volume, especially with **high gain** and sensitive IEMs. Use the volume limit.
- *LED off – saved to the DAC* writes to the DAC's internal memory.
- Commands found in the official app but hidden from its interface are deliberately not exposed.
- Use at your own risk: see the warranty disclaimer in the [license](LICENSE).

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download) on Windows.

```bash
git clone https://github.com/Max028/LetecielDAC-DesktopAppPortable.git leteciel-desk
cd leteciel-desk
dotnet publish LetecielDesk -c Release -o dist
```

The result is a self-contained single file, `dist/LetecielDesk.exe`.

Release builds are made by [GitHub Actions](.github/workflows/build.yml), not on a personal PC:
pushing a tag such as `v1.2.0` builds the exe from that tag's source, sets its version from the tag
and publishes a Release with the exe and its SHA-256. Tags with a suffix (`v1.3.0-beta.1`) become pre-releases.
Every push to `main` is also built, and the exe is kept as a downloadable artifact of the run.

Translations live in `LetecielDesk/L.cs`: each text lists all eight languages side by side.
Only Italian and English have been reviewed by a native speaker so far; corrections to the others are welcome.

## Work on it yourself

Anyone can take a copy of this project and test or change it on their own PC, with an AI assistant or by hand.

**With [Claude Code](https://claude.com/claude-code)** (or any other coding assistant): clone the repo and start it in the folder.

```bash
git clone https://github.com/Max028/LetecielDAC-DesktopAppPortable.git leteciel-desk
cd leteciel-desk
claude
```

Then ask in plain words, for example *"build the app and run it"* or *"explain how a preset is applied to the DAC"*.
In the browser you can also fork the repo and open your fork at [claude.ai/code](https://claude.ai/code):
reading and editing work there, but building and running a WPF app needs Windows, so test your changes locally.

**By hand**: open the folder in Visual Studio 2022, Rider or VS Code with the C# Dev Kit, then

```bash
dotnet run --project LetecielDesk
```

The app has no demo mode: anything that talks to the DAC has to be tested with a real one plugged in.

To share a change, push it to your fork and open a pull request.

## Contributing

Help is welcome, especially in two areas. Each has its own form under [New issue](../../issues/new/choose):

- **Magic Flute owners**: nobody has tested the app on a real Magic Flute yet. A short *Magic Flute test report* helps a lot.
- **Native speakers**: only Italian and English have been reviewed. Use *Translation fix*, or open a pull request on `LetecielDesk/L.cs`.

For anything else, open a *Bug report* or a pull request.

## How it works

The DAC (Comtrue CT7601 + Cirrus Logic CS43198) exposes a HID interface next to the audio one.
Commands are 7-byte reports `C1 A7 cmd v1 v2 v3 checksum`; replies are read back as `A1 A7 cmd d0 d1 d2 d3`.
Main reads: `A0` firmware, `A1` sample rate, `A2` volume and balance, `A3` filter/gain/LED, `A4` amplifier class.
See `LetecielDesk/Dac/DacProtocol.cs` and `HidDacTransport.cs`.

## Other apps in the series

Portable, unofficial Windows apps for other USB DACs, built on the same structure:

- [Tanchjim Desk](https://github.com/Max028/TanchjimDAC-DesktopAppPortable): TANCHJIM LUNA AT, LUNA and SPACE
  (volume, gain, filters, DAC mode, DRE, balance).
- [Hakugei Desk](https://github.com/Max028/HakugeiDAC-DesktopAppPortable): HAKUGEI ALC5686 ANC-DAC adapter
  (5-band parametric EQ stored in the DAC).

## Credits

- [Magivant-Dac-App](https://github.com/RapliVx/Magivant-Dac-App) by **RapliVx** was the starting point:
  it documented the DAC commands and the preset format. Leteciel Desk is a separate implementation
  written from scratch in C#/WPF; the protocol was also verified against the official LETECIEL app and driver.
- Design inspired by the official [LETECIEL website](https://www.leteciel.com/en/); the device artwork,
  logo and icon belong to LETECIEL (see [NOTICE.md](NOTICE.md)).
- Designed and written with [Claude Code](https://claude.com/claude-code) (Anthropic's Claude Opus 5.5),
  directed and tested on real hardware by **Max028**.

## License

Source code: [MIT](LICENSE), © 2026 Max028 and contributors. Artwork in `LetecielDesk/Assets` is excluded, see [NOTICE.md](NOTICE.md).

Not affiliated with or endorsed by LETECIEL. All trademarks belong to their respective owners.
