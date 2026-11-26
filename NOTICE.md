# Notices

## Independent project

Leteciel Desk is an independent, free and open-source project by Max028 and contributors. It is **not affiliated with,
endorsed by or supported by LETECIEL** (星见夏空) or by the authors of any other app mentioned here.
"LETECIEL", "Magivant", "Magic Flute" and the related logos and artwork are names and
trademarks of their respective owners and are used only to identify the hardware this app works with.

## Third-party artwork

The files in `LetecielDesk/Assets` come from the official LETECIEL website
([leteciel.com](https://www.leteciel.com/en/)) and remain the property of LETECIEL:

| File | Source |
| :--- | :--- |
| `shima-cover.jpg` | Magivant product page artwork (`/products/shima/`) |
| `flute-cover.jpg` | Magic Flute product page artwork (`/products/flute/`) |
| `logo-web.png` | Website logo |
| `app.ico` | Built from the website favicon |

They are included only to show which device is connected and are **not** covered by the
MIT License of this repository. If you reuse the code, do not assume you may reuse these files.
Rights holders who want them removed can open an issue and they will be taken down.

## Prior work

The DAC command set and the preset JSON format were first documented by
[Magivant-Dac-App](https://github.com/RapliVx/Magivant-Dac-App) by RapliVx (Android and Linux).
Leteciel Desk does not contain code from that project: it is a separate implementation in C#/WPF
for Windows. The protocol was also checked against the official LETECIEL Android app and the official
LETECIEL USB Audio driver package, and tested on a real Magivant.
Presets are file-compatible with Magivant-Dac-App.

## Runtime

The Windows release bundles the .NET runtime (MIT License, © .NET Foundation and Contributors),
as produced by a self-contained `dotnet publish`.
