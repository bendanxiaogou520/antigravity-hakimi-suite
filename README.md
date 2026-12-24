<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>Dual-skin native Windows desktop pet &amp; Starlight dual-mode theme for Antigravity</b></p>
  <p>5.5-head anime &amp; 2.3-head chibi hot-switch · Physics drag/pat · Smart dual-runway · Zero-token status hook</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Dependencies-Zero-34C759?style=flat-square" alt="Zero Dependencies" />
  </p>

  <p>English | <a href="./README.zh-CN.md">简体中文</a></p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight Theme & Dual-Skin Pet Preview" width="100%" />
</p>

---

## Why `antigravity-hakimi-suite`?

| Experience | Static `/theme` Wallpaper | With `antigravity-hakimi-suite` |
| :--- | :--- | :--- |
| **Desktop presence** | Stuck behind chat text; stretches or crops on tall windows | True topmost `UpdateLayeredWindow` overlay (`~45 KB` native `.exe`), transparent pixels click-through |
| **Two styles anytime** | Locked to one static sprite | Instant hot-switch between **5.5-head Tall Anime** and **2.3-head Chibi** (double-click tray icon) |
| **Organic motion** | Rigid sticker sliding | Feet-anchored gentle breathing, ease-out braking, turn pauses, soft radial contact shadow & restrained sparkles |
| **Playful physics** | Zero interaction | Headpats (plus hover-pat & shy sidestep), drag with pendulum tilt & shake-dizzy halo, gravity drop, screen-edge peeking |
| **Natural presence** | Blind or spammy AI templates | Zero-token `hooks.json` bridge with throttled comic symbols (`?`/`!`/`…`/`♪`), light frosted pills, late-night rhythm & focus sit-along |
| **Legible workspace** | Heavy center backgrounds hurt code readability | **Hakimi Starlight** Light & Dark watercolor/nebula borders keep center prose & code crystal clear |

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
1. Download `antigravity-hakimi-suite-v2.0.0-win-x64.zip` from **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** and extract it.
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
- **Right-click Hakimi directly (or tray icon)**: Switch patrol mode (`SmartDual` / `TaskbarOnly` / `AntigravityOnly`), resize (`±15%`), nudge `X/Y`, toggle click-through focus mode, typing rhythm bounce, break reminders, autostart, or pause.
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
- **What's new in `v2.0.0`?** Major "de-AI-ified" companion overhaul keeping both original 8-frame HD skins: feet-anchored 3.5s breathing, ease-in/out acceleration & braking with brief turn pauses, soft neutral-gray radial contact shadow, restrained pale sparkles only on hops/landings, Apple-style light frosted comic bubbles (compact pill mode for symbols + pop-in easing), 70% minimal symbols / 30% relaxed natural lines with 28–45s anti-spam throttling, late-night sleepy schedule, delayed curious cursor gaze, hover-pat & rapid-pat shy sidestep, shake-to-dizzy spinning halo, and quiet seated focus companion mode while typing or while Antigravity is busy!

## Companion Project

- **[antigravity-kit](https://github.com/bendanxiaogou520/antigravity-kit)** — Anti-amnesia memory guard, post-compaction context rehydration hook, audio notifications, UTF-8 title helper, and silent Git backup.

## Contributing & License

Issues and PRs are welcome — see [CONTRIBUTING.md](./CONTRIBUTING.md). Licensed under the [MIT License](./LICENSE).
