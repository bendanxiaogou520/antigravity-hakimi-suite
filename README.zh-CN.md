<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>哈基米双形态原生 Windows 互动桌宠 &amp; Hakimi Starlight 双模式主题套件</b></p>
  <p>5.5 头身少女 / 2.3 头身 Q 版秒切 · 摸头拎起重力物理 · 智能双栖全屏避让 · 零 Token 状态气泡</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Dependencies-Zero-34C759?style=flat-square" alt="Zero Dependencies" />
  </p>

  <p><a href="./README.md">English</a> | 简体中文</p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight 主题与双形态桌宠预览" width="100%" />
</p>

---

## 为什么做 `antigravity-hakimi-suite`？

| 体验对比 | 普通 `/theme` 背景静态贴图 | 装上 `antigravity-hakimi-suite` |
| :--- | :--- | :--- |
| **显示层级** | 压在聊天文字背后，窗口拉高会变形挡字 | 原生置顶透明浮层（编译成品仅 `~40 KB`），透明空白处 100% 鼠标穿透 |
| **双形态切换** | 只能看固定一种画风 | **5.5 头身少女立绘** &amp; **2.3 头身 Q 版萌妹** 双击托盘图标零重启秒切 |
| **物理互动** | 没有任何互动 | 摸头飘爱心、拎起全屏拖拽钟摆晃动、松手重力掉落、贴边半身探头偷看 |
| **AI 状态联动** | 不知道 AI 在干嘛 | 零 Token `hooks.json` 桥接，在读文件/改代码/完工时弹出傲娇毛玻璃气泡 |
| **阅读护眼** | 花哨居中背景影响看代码 | **Hakimi Starlight** 浅色水彩云雾 / 深色午夜星河边缘装饰，中央清爽高对比 |

## 工作流程

```mermaid
flowchart LR
  A["Antigravity 在前台"] --> B["踩在输入框上沿巡逻<br/>(少女版 / Q版)"]
  C["切到桌面 / 浏览器"] --> D["重力落到任务栏溜达<br/>(全屏游戏视频自动隐藏)"]
  E["PreToolUse / Stop 钩子"] --> F["pet_hook.py (零 Token)<br/>state.json"] --> G["傲娇小恶魔状态气泡"]
  H["点击 / 拖拽 / 打字"] --> I["摸头爱心 · 重力落地<br/>贴边探头 · 节奏小蹦"]
```

## 一键安装（Windows 10 / 11）

### 方式一：下载成品包直装（推荐）
1. 前往 **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** 下载 `antigravity-hakimi-suite-v1.1.0-win-x64.zip` 并解压。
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
- **右键直接点哈基米（或托盘图标）**：切换活动模式（智能双栖 / 全桌面任务栏 / 仅 Antigravity）、放大缩小（`±15%`）、上下左右微调位置、开关「专注穿透防误触 / 打字节奏互动 / 定时关心气泡 / 开机自启」、暂停或退出。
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
- **`v1.1.0` 更新了什么？** 双形态已正式内置专属 **`drag.png`**（被拎起鼓嘴悬空晃荡）和 **`pet.png`**（摸头害羞闭眼享受）高清动作帧！

## 姊妹项目推荐

- **[antigravity-kit](https://github.com/bendanxiaogou520/antigravity-kit)** — 防失忆记忆守卫、压缩后上下文自动补回钩子、提问/完成提示音、UTF-8 中文标题助手与静默 Git 备份。

## 参与贡献与许可证

欢迎提 Issue 或 PR，参见 [CONTRIBUTING.md](./CONTRIBUTING.md)。基于 [MIT License](./LICENSE) 开源。
