<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>Dual-Edition Hakimi Desktop Pet Suite (Pro Animated Physics + Lite 78 KB Native) &amp; Hakimi Starlight Theme</b></p>
  <p>16 flat-cel transparent WebM animations · Full-screen bounce, slingshot &amp; multi-pet collision · 8 custom stickers · Apple iOS control card · 100% offline zero-token</p>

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

## Dual Editions in v4.0: Pro Animated Physics vs Lite 78 KB Native

| Feature | **Pro Animated Physics Edition (New in v4.0)** | **Lite Ultra-Light Edition (Classic)** |
| :--- | :--- | :--- |
| **Visual Assets** | **16 clean 2D flat-cel transparent VP9 `.webm` animations** (zero green fringe) | **4 art styles × 2 proportions (64 HD transparent PNGs)**: Original, Pixel, Cel, Sketch |
| **Physics Engine** | **4-wall &amp; ceiling bounce, double-click slingshot, elastic multi-pet collision, dizzy bonk, squash-and-stretch** | Feet-anchored breathing, drag throw, composer/taskbar dual runway |
| **Companion Extras** | **Seamless 3-stage sleep relay (fall asleep → loop → wake + dreams)** + **8 custom Hakimi sticker memes** | 10-level affinity progression + edge peeking + in-memory gentle sound FX |
| **Interactive Toys** | Cat wand, dried fish toss, Windows speaker beat rhythm (5 KB loopback helper, zero mic) | Starlight wand, fish toss, star ball, Windows speaker beat rhythm |
| **Control Panel** | **Apple iOS Light minimalist control card** (manual Light/Dark toggle, live gravity &amp; elasticity sliders) | Native custom-painted Apple iOS Light floating control card |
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
  G["MIT Physics Core (Spring/Throw/Slingshot/Collide)"] --> H["Multi-Instance Transparent Windows (16 VP9-Alpha Clips)"]
  I["DIY Chroma-Key Script key_to_webm.py"] --> J["External pet/ Character Packs"]
```

## Quick Start (Windows 10 / 11)

### Option A — Pro Animated Physics Edition (Portable, Recommended)
1. Download `HakimiPetPro-v4.0.0-win-x64.zip` from **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)**.
2. Extract anywhere and launch **`HakimiPetPro.exe`** — zero Node.js, zero installation, 100% offline.
3. **Controls**:
   - Drag &amp; flick toward any screen edge to bounce around with squash-and-stretch physics;
   - **Double-click and hold on the second click** to pull back an elastic slingshot and launch;
   - Hover hotkeys: `Z` sleep/wake, `W` cat wand (right-click or `Esc` to dismiss), `F` toss dried fish, `M` show sticker meme;
   - Click tray icon or right-click pet to open the **Apple iOS Control Card** (spawn multiple pets to collide, tune gravity/restitution, open `pet/` packs folder).

### Option B — Lite 78 KB Native Edition + `Hakimi Starlight` Static Theme
1. Download `antigravity-hakimi-suite-lite-v4.0.0-win-x64.zip` and extract (or `git clone` this repository).
2. Run the one-command installer:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. In Antigravity, open **Settings → Appearance → Preset** and select **`Hakimi Starlight`** for 100% original 1080p hand-drawn Light/Dark wallpapers (120Hz zero-lag).

## Credits & License

- **Pro v4.0 Physics &amp; Transparent Video Architecture**: Spring drag, release velocity estimation, slingshot launch, wall/ceiling bounce, squash-and-stretch, elastic multi-pet collision, transparent WebM pipeline concepts, and Pet Pack format are adapted from the MIT-licensed project **[PC2005-cloud/dsh-pet](https://github.com/PC2005-cloud/dsh-pet)**.
- Issues and pull requests are welcome — see [CONTRIBUTING.md](./CONTRIBUTING.md). Licensed under the [MIT License](./LICENSE).
