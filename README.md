# NOX Crosshair Pro

**NOX Crosshair Pro** is a lightweight, **zero-injection** custom crosshair overlay utility for Windows PC games (such as DayZ and tactical FPS titles), written in C# (.NET Framework 4.x / WinForms).

It renders a transparent click-through topmost window (WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST) over the screen without touching game memory, injecting DLLs, or modifying game files.

---

## Features / Recursos

- **Zero-injection overlay:** does not hook DirectX/OpenGL or read/write game process memory.
- **12 customizable presets** (plus custom PNG reticle support), live preview across 4 backgrounds (Night, Sky, Forest, Urban), center dot color, outline, neon glow, rotation, and dynamic ADS / fire expansion.
- **Profile sharing:** compact share codes (NOX-...) to export and import crosshairs.
- **Signed release update check:** optionally checks [GitHub Releases](https://github.com/Afkzinnx11/nox-crosshair-releases/releases) using an RSA-3072 signed manifest (
ox-release.txt) and SHA-256 verification.

## Download

Official compiled releases are published on the [GitHub Releases](https://github.com/Afkzinnx11/nox-crosshair-releases/releases) page.

## Build from Source

Requirements: Windows with .NET Framework 4.x (csc.exe at C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe) and PowerShell.

`powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
`

This compiles NOXCrosshairPro.exe. You can run the built-in self-test suite with:

`powershell
.\NOXCrosshairPro.exe --selftest verify
`

---

## Code Signing Policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

### Team Roles

- **Committers & Approvers:** [Afkzinnx11](https://github.com/Afkzinnx11)
- **Reviewers:** [Afkzinnx11](https://github.com/Afkzinnx11)

### Privacy Policy

- **NOX Crosshair Pro** does **not** collect, store, or transmit any personal data, telemetry, analytics, or user files.
- Crosshair profiles and settings are stored strictly locally in 
ox_pro_config.ini.
- If an update feed URL (
ox_update_url.txt) is configured, the application only performs read-only HTTPS requests to check the signed release manifest (
ox-release.txt) and verify the release binary SHA-256 hash.

---

## License

This project is licensed under the **GNU General Public License v3.0** — see the [LICENSE](LICENSE) file for details.
