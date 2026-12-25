<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>4 art styles × 2 proportions (64 HD sprites) · Native Windows desktop pet &amp; animated Starlight theme for Antigravity</b></p>
  <p>Apple iOS Light floating control card · Original zero-lag 1080p static wallpapers · Interactive toys & music beat dance · Affinity leveling · Zero deps</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Dependencies-Zero-34C759?style=flat-square" alt="Zero Dependencies" />
  </p>

  <p><a href="./README.md">简体中文</a> | English</p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight Theme & Dual-Skin Pet Preview" width="100%" />
</p>

---

<p align="center">
  <img src="./docs/styles_compare.png" alt="4 Art Styles Comparison — Original, 32-bit Pixel, Hand-inked Cel, Colored-Pencil Sketch" width="100%" />
</p>

## Why `antigravity-hakimi-suite`?

| Experience | Static `/theme` Wallpaper | With `antigravity-hakimi-suite` |
| :--- | :--- | :--- |
| **Desktop presence** | Stuck behind chat text; stretches or crops on tall windows | True topmost `UpdateLayeredWindow` overlay (`~45 KB` native `.exe`), transparent pixels click-through |
| **Two styles anytime** | Locked to one static sprite | Instant hot-switch between **5.5-head Tall Anime** and **2.3-head Chibi** (double-click tray icon) |
| **Organic motion** | Rigid sticker sliding | Feet-anchored gentle breathing, ease-out braking, turn pauses, soft radial contact shadow & restrained sparkles |
| **Playful physics** | Zero interaction | Headpats (plus hover-pat & shy sidestep), drag with pendulum tilt & shake-dizzy halo, gravity drop, screen-edge peeking |
| **Control panel** | Dated gray WinForms context menus | **Apple iOS Light floating card**: Win11 rounded corners, 4 real skin thumbnails, live scale/offset sliders &amp; iOS switches |
| **Natural presence** | Blind or spammy AI templates | Zero-token `hooks.json` live phase bubbles (reading/editing/running/done ✓), throttled &amp; late-night rhythm |
| **Legible workspace** | Cluttered CDP injection or unreadable wallpapers | **Hakimi Starlight** 100% original 1080p Japanese hand-drawn static WebPs (~155 KB), 120Hz zero-lag, clean native composer |

## How It Works

```mermaid
flowchart LR
  A["Antigravity Focused"] --> B["Patrol Above Composer<br/>(5.5-head / 2.3-head)"]
  C["Other App / Desktop"] --> D["Drop to Taskbar Runway<br/>(Fullscreen Auto-Hide)"]
  E["PreToolUse / Stop Hook"] --> F["pet_hook.py (Zero Token)<br/>state.json (Throttled)"] --> G["Light Frosted Comic Pill"]
  H["Click / Drag / Type"] --> I["Headpat Hearts · Gravity Drop<br/>Edge Peek · Rhythm Bounce"]
```

## Quick Start (One-Command Install)

### Option A — Prebuilt Release ZIP (Recommended)
1. Download `antigravity-hakimi-suite-v3.1.0-win-x64.zip` from **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** and extract it.
2. Run PowerShell in the extracted folder:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. In Antigravity, open **Settings → Appearance → Preset** and choose **`Hakimi Starlight`**.

### Option B — Clone from Source
```powershell
git clone https://github.com/bendanxiaogou520/antigravity-hakimi-suite.git
cd antigravity-hakimi-suite
powershell -ExecutionPolicy Bypass -File .\install.ps1
```
*(No Visual Studio needed — `install.ps1` compiles `HakimiPet.cs` automatically using Windows' built-in `.NET Framework 4.x csc.exe` when no prebuilt `.exe` is present.)*

<details>
<summary><b>Controls, Custom Sprites &amp; Uninstall</b></summary>

- **Double-click tray icon**: Hot-switch between **5.5-head Tall Anime** (`195px`) and **2.3-head Chibi** (`145px`).
- **Click/right-click tray icon or right-click Hakimi**: Opens the **Apple iOS Light floating control card** with 4 real style thumbnails, live scale/X/Y sliders, patrol mode selector, and 5 iOS toggles; click outside or press `Esc` to dismiss. Double-click tray icon to quick-toggle Tall/Chibi.
- **Drop-in custom sprites**: Place optional transparent PNGs named `drag.png` (lifted) and `pet.png` (headpat) inside `%LOCALAPPDATA%\HakimiPet\assets\tall\` or `assets\chibi\` and restart — detected automatically!
- **Uninstall cleanly**:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
  ```

</details>

## Directory Structure

```text
antigravity-hakimi-suite/
├── docs/
│   ├── logo.png                 # Circular glowing avatar logo
│   └── preview.png              # Dual-mode theme + dual-skin showcase banner
├── pet/
│   ├── HakimiPet.cs             # Native C# Win32 layered pet (zero external deps)
│   ├── pet_hook.py              # Zero-token Antigravity PreToolUse/Stop bridge
│   └── assets/
│       ├── tall/                # 5.5-head anime sprites (8 HD transparent PNGs incl. drag & pet)
│       └── chibi/               # 2.3-head chibi sprites (8 HD transparent PNGs incl. drag & pet)
├── theme/
│   ├── plugin.json              # Antigravity /theme plugin manifest
│   ├── assets/                  # Light watercolor & Dark midnight nebula WebPs
│   └── themes/                  # Light & Dark color/syntax presets
├── install.ps1 / uninstall.ps1  # One-command installer & clean uninstaller
└── .github/workflows/ci.yml     # Automated Windows csc.exe compile & asset checks
```

## FAQ

- **Does typing rhythm bounce log what I type?** Never. The low-level keyboard hook records millisecond timestamps only in a 1-second sliding window to measure cadence — it never reads key codes or characters.
- **Will it block clicks or get in the way during games?** Transparent pixels are naturally click-through; fullscreen games and videos trigger automatic hiding; you can also toggle **Click-through focus mode** anytime.
- **What's new in `v3.0.0`?**
  1. **Apple iOS Light floating control card**: Replaces legacy gray `ContextMenuStrip` with a zero-dependency custom-painted iOS HIG floating panel featuring Win11 native rounded corners, 4 real transparent skin thumbnails, smooth scale/offset sliders, patrol mode pills, and 5 iOS toggle switches.
  2. **Zero-injection animated Starlight Gaze wallpapers**: Official Antigravity theme plugin upgraded with seamless animated `.webp` wallpapers (`<= 4 MiB` each) for both Dark cosmos and Light pearl-mist modes while preserving Antigravity's clean native composer.
  3. **Live phase-aware status bubbles**: Upgraded `pet_hook.py` emits concise, throttled live status cues (`reading` / `searching` / `editing` / `running` / `done ✓`).

## Companion Project

- **[antigravity-kit](https://github.com/bendanxiaogou520/antigravity-kit)** — Anti-amnesia memory guard, post-compaction context rehydration hook, audio notifications, UTF-8 title helper, and silent Git backup.

## Credits & License

- Animated *Starlight Gaze* wallpaper source adapted from the MIT-licensed project [hillarybeasley8876-dot/antigravity-hakimi-theme](https://github.com/hillarybeasley8876-dot/antigravity-hakimi-theme) into lightweight native animated WebP assets with a custom Light-mode pearl mist readability grade.
- Issues and PRs are welcome — see [CONTRIBUTING.md](./CONTRIBUTING.md). Licensed under the [MIT License](./LICENSE).
