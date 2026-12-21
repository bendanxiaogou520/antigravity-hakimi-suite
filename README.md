# Antigravity Hakimi Suite (`v1.0.0`)

**哈基米（Gemini 娘）反重力全家桶** — 双形态原生 Windows 互动桌宠 + **Hakimi Starlight** 浅/深双模式 `/theme` 主题插件 + 零 Token 实时状态气泡联动。

A lightweight, zero-dependency Windows desktop pet (**5.5-head anime** & **2.3-head chibi** instant hot-switch) paired with the **Hakimi Starlight** Light/Dark native theme plugin for **Google Antigravity App v2.42.0+**.

![Antigravity Hakimi Suite Preview](docs/preview.png)

---

## Highlights / 核心亮点

### 1. Native Dual-Skin Desktop Pet (`pet/HakimiPet.cs`)
- **Zero-bloat native Win32/WinForms overlay** (~40 KB compiled `.exe` via built-in `.NET Framework 4.x csc.exe` — no Electron, no Visual Studio required).
- **Two crisp HD skins — instant hot-switch** (double-click the tray icon or right-click menu):
  - **Tall Anime (`assets/tall/`, default `195px`)**: 5.5-head slender silhouette with 3-frame agile run + arms-crossed smirk / cheek-point / seated smile.
  - **Chibi (`assets/chibi/`, default `145px`)**: 2.3-head cute chibi catgirl with 3-frame run + wink wave / seated smile / curled nap with floating `z` bubbles.
- **Real desktop pet physics & interactions** (transparent pixels stay 100% click-through):
  - **Left-click**: Headpat with floating heart particles and tsundere speech bubbles.
  - **Drag & release**: Full-screen dragging with speed-reactive pendulum tilt, realistic gravity drop onto the active runway, and **screen-edge peeking** when dropped against monitor borders.
  - **Right-click directly on Hakimi** (or the tray icon) to open the full menu.
- **Smart Dual-Runway + Fullscreen Auto-Hide**:
  - Walks across the **Antigravity chat composer** while Antigravity is focused, then gracefully drops down to patrol above the **Windows taskbar** when you switch to other apps/desktop. Automatically hides during fullscreen games or videos.
- **Zero-Token Antigravity Status Bubbles** (`pet/pet_hook.py`):
  - Lightweight `hooks.json` bridge (`PreToolUse` / `Stop`) shows what your agent is doing in cute frosted speech bubbles with zero LLM token cost.
- **Extras**:
  - Privacy-safe **typing rhythm bounce** (tracks millisecond timestamps only — **never** reads or logs key codes/content).
  - Optional **30-min tsundere break/water reminder** bubbles.
  - Optional **Click-through focus mode** to prevent accidental drags while working.
  - Built-in **autostart**, live **scale (±15%)**, **X/Y nudge**, and hot-pluggable custom **`drag.png` / `pet.png`** drop-in support.

### 2. Hakimi Starlight Dual-Mode Theme (`theme/`)
- Clean **Light** (`#F7F6FC` lavender-cloud watercolor border) & **Dark** (`#0F111E` midnight nebula border) presets under the shared name **`Hakimi Starlight`**.
- High-contrast center reading area with eye-friendly Gemini indigo/violet Prism syntax highlighting — zero clutter behind your prose or code blocks.

---

## Quick Install (Windows 10 / 11) / 一键安装

### Option A — Download Release ZIP (Recommended / 推荐零编程直装)
1. Download `antigravity-hakimi-suite-v1.0.0-win-x64.zip` from **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** and extract it anywhere.
2. Right-click **`install.ps1`** → **Run with PowerShell** (or run in PowerShell):
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. In Antigravity, open **Settings → Appearance → Preset** and select **`Hakimi Starlight`**.
4. Hakimi launches automatically (and adds a `HakimiPet` shortcut on your Desktop). Double-click the tray icon anytime to switch between **Tall Anime** and **Chibi**!

### Option B — Clone from Source
```powershell
git clone https://github.com/bendanxiaogou520/antigravity-hakimi-suite.git
cd antigravity-hakimi-suite
powershell -ExecutionPolicy Bypass -File .\install.ps1
```
*(If no prebuilt `.exe` is present, `install.ps1` automatically compiles `HakimiPet.cs` using Windows' built-in `csc.exe`.)*

---

## Uninstall / 一键卸载

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```
Stops `HakimiPet`, removes the autostart registry key, cleanly removes only `hakimi-pet-bridge` from `hooks.json` (preserving all your other hooks), and deletes installed files & Desktop shortcut.

---

## Roadmap & Custom Sprites
- Drop optional transparent PNGs named `drag.png` (dangling while lifted) and `pet.png` (shy headpat) into `%LOCALAPPDATA%\HakimiPet\assets\tall\` or `assets\chibi\` and restart — HakimiPet detects and uses them automatically!
- `v1.1.0` planned: dedicated `drag.png` and `pet.png` frames for both skins.

## Companion Project
Looking for anti-amnesia memory guard, notification sounds, auto conversation title, and silent Git backup hooks for Antigravity? Check out **[antigravity-kit](https://github.com/bendanxiaogou520/antigravity-kit)**.

## License
MIT License — see [LICENSE](LICENSE).
