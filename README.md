<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>哈基米（Gemini 娘）原生 Windows 互动桌宠 &amp; Hakimi Starlight 动态星空主题套件 · 4 套画风 × 双形态（共 64 张高清帧）</b></p>
  <p>苹果 iOS 浅色悬浮控制卡片 · 100% 原创零卡顿静态手绘壁纸 · 逗猫棒/投喂/听歌律动 · 亲密度养成 · 零依赖秒启</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Dependencies-Zero-34C759?style=flat-square" alt="Zero Dependencies" />
  </p>

  <p>简体中文 | <a href="./README.en.md">English</a></p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight 主题与双形态桌宠预览" width="100%" />
</p>

---

<p align="center">
  <img src="./docs/styles_compare.png" alt="四套画风同屏对比：原版 / 32-bit 真像素 / 手绘赛璐璐 / 彩铅手账" width="100%" />
</p>

## 为什么做 `antigravity-hakimi-suite`？

| 体验对比 | 普通 `/theme` 背景静态贴图 | 装上 `antigravity-hakimi-suite` |
| :--- | :--- | :--- |
| **显示层级** | 压在聊天文字背后，窗口拉高会变形挡字 | 原生置顶透明浮层（编译成品仅 `~45 KB`），透明空白处 100% 鼠标穿透 |
| **双形态切换** | 只能看固定一种画风 | **5.5 头身少女立绘** &amp; **2.3 头身 Q 版萌妹** 双击托盘图标零重启秒切 |
| **灵动物理** | 纸片匀速滑行无生气 | 脚底锚定柔和呼吸、起步加速与刹车缓动、转向停顿、柔边中性灰接触影与克制淡星光 |
| **互动细节** | 没有任何互动 | 摸头/悬停轻晃摸头（连摸害羞微躲）、拖拽钟摆（猛晃晕圈）、松手重力掉落、贴边探头 |
| **控制面板** | 老旧系统右键灰白菜单，调参层层嵌套 | **苹果 iOS 浅色悬浮控制卡片**：Win11 原生圆角、`#F2F2F7` 分组白卡、4 套画风真缩略图、实时滑块与 iOS 拨动开关 |
| **克制陪伴** | 刷屏 AI 傲娇套话 | 零 Token `hooks.json` 实时阶段气泡（看文件/改代码/跑命令/搞定 ✓）+ 防刷屏节流 + 深夜作息 |
| **阅读护眼** | 花哨 CDP 注入挡字或改坏输入框 | **Hakimi Starlight** 100% 原创 1080p 清新日系手绘静态 WebP（~155 KB），120Hz 零卡顿不挡字 |

## 工作流程

```mermaid
flowchart LR
  A["Antigravity 在前台"] --> B["踩在输入框上沿巡逻<br/>(少女版 / Q版)"]
  C["切到桌面 / 浏览器"] --> D["重力落到任务栏溜达<br/>(全屏游戏视频自动隐藏)"]
  E["PreToolUse / Stop 钩子"] --> F["pet_hook.py (零 Token)<br/>state.json (防刷屏节流)"] --> G["浅色毛玻璃小漫画气泡"]
  H["点击 / 拖拽 / 打字"] --> I["摸头爱心 · 重力落地<br/>贴边探头 · 节奏小蹦"]
```

## 一键安装（Windows 10 / 11）

### 方式一：下载成品包直装（推荐）
1. 前往 **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** 下载 `antigravity-hakimi-suite-v3.1.0-win-x64.zip` 并解压。
2. 在解压目录运行：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. 打开 Antigravity → **Settings → Appearance → Preset**，选择 **`Hakimi Starlight`** 即可生效！

### 方式二：从源码克隆安装
```powershell
git clone https://github.com/bendanxiaogou520/antigravity-hakimi-suite.git
cd antigravity-hakimi-suite
powershell -ExecutionPolicy Bypass -File .\install.ps1
```
*(无需安装 Visual Studio，若无预编译 `.exe`，安装脚本会自动调用 Windows 自带 `.NET Framework 4.x csc.exe` 编译。)*

<details>
<summary><b>交互说明、自定义动作图与一键卸载</b></summary>

- **双击托盘小图标**：在 **5.5 头身少女立绘版**（`195px`）与 **2.3 头身 Q 版萌妹版**（`145px`）之间秒切。
- **单击/右键托盘图标或右键哈基米本体**：就近弹出 **Apple iOS 浅色悬浮控制卡片**——一键切换形态与 4 套画风真缩略图、丝滑拖动缩放/左右/上下滑块、切活动范围与 5 项 iOS 开关，点外部或按 `Esc` 自动收起；双击托盘图标依然秒切少女/Q 版。
- **热插拔专属动作帧**：把透明 PNG 命名为 `drag.png`（被拎起）和 `pet.png`（摸头害羞）放进 `%LOCALAPPDATA%\HakimiPet\assets\tall\` 或 `assets\chibi\`，重启即自动识别启用！
- **彻底卸载**：
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
  ```
  自动停止桌宠、清除开机自启项、仅移除 `hooks.json` 中的 `hakimi-pet-bridge`（完整保留其他钩子）并清理桌面快捷方式。

</details>

## 常见问题

- **打字节奏互动会记录键盘内容吗？** 绝对不会。低级键盘钩子仅记录毫秒时间戳用于计算 1 秒内的敲击频率，绝不读取或保存任何按键内容。
- **玩全屏游戏或看视频时会挡画面吗？** 不会，检测到全屏窗口自动隐藏；平时也可以在右键菜单开启「专注穿透模式（防误触）」。
- **`v3.0.0` 更新了什么？**
  1. **彻底重构控制面板**：废除老式 Windows 灰白右键菜单，自绘零依赖 **Apple iOS 浅色悬浮控制卡片**（Win11 原生圆角、4 套画风真实透明缩略图点选、缩放/左右/上下 3 条实时滑块、3 档活动范围分段条、5 枚 iOS 拨动开关）。
  2. **原生动态星海壁纸（零注入）**：`Hakimi Starlight` 主题升级为官方原生支持的循环动态 WebP（深色星海原貌 + 浅色柔光雾面护眼配色，均严格控制在 4 MB 以内），保留干净原生输入框不花哨。
  3. **实时活体工作气泡**：升级 `pet_hook.py` 分阶段感知阅读、搜索、改码、执行与完工状态，短词克制同步不刷屏。

## 致谢与许可证

- 「星海回眸」动态背景原素材源自开源 MIT 项目 [hillarybeasley8876-dot/antigravity-hakimi-theme](https://github.com/hillarybeasley8876-dot/antigravity-hakimi-theme)，经轻量化转码与浅色柔光护眼调色适配为 Antigravity 官方原生主题包，特此致谢。
- 欢迎提 Issue 或 PR，参见 [CONTRIBUTING.md](./CONTRIBUTING.md)。本项目基于 [MIT License](./LICENSE) 开源。
