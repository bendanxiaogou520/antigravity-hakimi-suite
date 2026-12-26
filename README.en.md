<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>Dual-Protagonist Desktop Pet Suite — Hakimi &amp; Dafeiyu (Pro v4.1 Animated Physics + Lite 78 KB Native) &amp; Hakimi Starlight Theme</b></p>
  <p>Built-in Dual Characters (Hakimi + Dafeiyu) · Uninterrupted Bouncy Physics + 3 Presets · Full-Screen Toys 2.0 + iOS HUD Capsule · Soft Web Audio SFX · 100% Offline Zero-Token</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Runtime-Offline%20Zero%20Token-34C759?style=flat-square" alt="Offline Zero Token" />
  </p>

  <p><a href="./README.md">简体中文</a> | English</p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight Theme and Desktop Pet Preview" width="100%" />
</p>

---

## What's New in v4.1.0 (HakimiPet Pro)

- **Built-in Dual Characters — Hakimi + Dafeiyu (`dsh`)**: Alongside Hakimi's 16 clean 2D flat-cel transparent VP9 `.webm` animations and 8 custom stickers, v4.1 bundles the complete **Dafeiyu (`dsh`)** character pack from **[PC2005-cloud/dsh-pet](https://github.com/PC2005-cloud/dsh-pet)** (MIT License — 115 transparent `.webm` animations + 27 meme stickers). Summon both companions in one click for elastic dual-pet collisions and dried-fish races!
- **Uninterrupted Bouncy Physics + 3 One-Click Presets**: Reworked multi-substep wall/ceiling/floor rebound so high-speed throws bounce seamlessly without mid-air stalls. Switch live between **`Classic`**, **`Pinball`**, and **`Space`** physics presets, with an optional post-rest dizzy animation toggle.
- **Full-Screen Interactive Toys 2.0 + Global `Esc` &amp; Apple iOS HUD Capsule**:
  - **Cat Wand (`W`)**: Full-screen X/Y pointer tracking with lively pounce reactions;
  - **Dried Fish (`F`)**: Both **handheld instant-eat** right near the pet and **tossed dried fish** that triggers multi-pet races;
  - **Bouncy Toy Ball (`B`)**: Full-screen ricochet rally with pet-to-pet volleys;
  - **Global `Esc` &amp; Top-Right Apple iOS HUD Capsule**: Dismiss or switch active toys instantly from any focused window.
- **Pure Web Audio Gentle Interactive SFX + Windows High-DPI Stability Fix**: Zero external sound files — soft synthesized audio feedback with a gentle gain cap and bounce throttling (toggleable in settings), plus rock-solid window positioning across Windows 125%/150%/200% DPI scaling.

## Dual Editions in v4.1: Pro Animated Physics vs Lite 78 KB Native

| Feature | **Pro v4.1 Animated Physics Edition (Recommended)** | **Lite Ultra-Light Edition (Classic)** |
| :--- | :--- | :--- |
| **Built-in Characters** | **Dual Protagonists**: Hakimi (16 flat-cel `.webm` + 8 memes) + **Dafeiyu `dsh`** (115 `.webm` + 27 memes) | **4 art styles × 2 proportions (64 HD transparent PNGs)**: Original, Pixel, Cel, Sketch |
| **Physics Engine** | **Uninterrupted 4-wall &amp; ceiling bounce, 3 presets (`Classic / Pinball / Space`), double-click slingshot, elastic dual-pet collision, squash-and-stretch &amp; optional post-rest dizzy** | Feet-anchored breathing, drag throw, composer/taskbar dual runway |
| **Interactive Toys** | **Full-Screen Toys 2.0**: X/Y cat wand + pounce, handheld &amp; tossed dried fish (instant eat + multi-pet race), bouncy toy ball rally, global `Esc` + iOS HUD capsule + 5 KB zero-mic beat rhythm | Starlight wand, fish toss, star ball, Windows speaker beat rhythm |
| **Audio &amp; Display** | **Pure Web Audio gentle SFX (toggleable)** + **Windows High-DPI stability fix** + seamless 3-stage sleep relay | 10-level affinity progression + edge peeking + in-memory gentle sound FX |
| **Control Panel** | **Apple iOS Light minimalist control card** (one-click dual-pet summon, manual Light/Dark toggle, live preset &amp; physics sliders) | Native custom-painted Apple iOS Light floating control card |
| **Antigravity Bridge** | Upgraded `pet_hook.py` displaying exact active file names &amp; commands (zero token) | Fully compatible with upgraded `pet_hook.py` |
| **Extensibility** | `pet/` external Pet Pack loader (compatible with `dsh-pet` packs) + **DIY chroma-key pipeline** | Drop-in custom sprite overrides |
| **Footprint** | Portable standalone Windows folder (~150–250 MB RAM, hardware-accelerated video) | Single **~78 KB** native C# `.exe`, negligible RAM |

## Architecture Overview

```mermaid
flowchart LR
  A["Antigravity PreToolUse / Stop"] --> B["pet_hook.py (Zero-Token File & Command Parser)"]
  B --> C["Lite: state.json"]
  B --> D["Pro: 127.0.0.1:17340/work-status"]
  E["AudioMeterHelper.exe (5 KB Zero-Mic)"] --> F["Music Rhythm Groove + Floating Notes"]
  G["MIT Physics Core (3 Presets/Spring/Slingshot/Collide)"] --> H["Dual-Protagonist Transparent Windows (Hakimi + Dafeiyu)"]
  I["Full-Screen Toys 2.0 + iOS HUD Capsule + Web Audio"] --> H
  J["DIY Chroma-Key Script key_to_webm.py"] --> K["External pet/ Character Packs"]
```

## Quick Start (Windows 10 / 11)

### Option A — Pro v4.1 Animated Physics Edition (Portable, Recommended)
1. Download `HakimiPetPro-v4.1.0-win-x64.zip` from **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)**.
2. Extract anywhere and launch **`HakimiPetPro.exe`** — zero Node.js, zero installation, 100% offline.
3. **Controls**:
   - Drag &amp; flick toward any screen edge for uninterrupted multi-wall rebounds; switch between `Classic / Pinball / Space` presets in the control card;
   - **Double-click and hold on the second click** to pull back an elastic slingshot and launch;
   - Hover hotkeys: `Z` sleep/wake, `W` cat wand, `F` handheld / tossed dried fish, `B` bouncy toy ball, `M` show sticker meme; press global **`Esc`** or click the top-right **Apple iOS HUD capsule** anytime to switch or clear active toys;
   - Click tray icon or right-click pet to open the **Apple iOS Control Card** (one-click summon Hakimi + Dafeiyu dual pets, toggle soft Web Audio SFX, switch Light/Dark theme, open `pet/` packs folder).

### Option B — Lite 78 KB Native Edition + `Hakimi Starlight` Static Theme
1. Download `antigravity-hakimi-suite-lite-v4.1.0-win-x64.zip` and extract (or `git clone` this repository).
2. Run the one-command installer:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. In Antigravity, open **Settings → Appearance → Preset** and select **`Hakimi Starlight`** for 100% original 1080p hand-drawn Light/Dark wallpapers (120Hz zero-lag).

## Credits &amp; License

- **Core Attribution (MIT License)**: HakimiPet Pro's desktop pet physics engine algorithms (spring drag, release velocity estimation, slingshot launch, wall/ceiling bounce, squash-and-stretch, flight tilt, and elastic multi-pet collision), transparent WebM animation pipeline, Pet Pack conventions, and the complete built-in **Dafeiyu (`dsh`)** character pack (115 transparent `.webm` animations, 27 meme stickers, and character mappings) are adapted from and credited to **[PC2005-cloud/dsh-pet](https://github.com/PC2005-cloud/dsh-pet)** (MIT License, Copyright (c) 2026 PC2005-cloud).
- Issues and pull requests are welcome — see [CONTRIBUTING.md](./CONTRIBUTING.md). Licensed under the [MIT License](./LICENSE).
