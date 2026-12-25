<div align="center">
  <img src="./docs/logo.png" alt="antigravity-hakimi-suite logo" width="108" height="108" />
  <h1>antigravity-hakimi-suite</h1>
  <p><b>哈基米（Gemini 娘）双版本桌面陪伴套件（Pro 动画物理版 + Lite 78 KB 极轻版）&amp; Hakimi Starlight 星海主题</b></p>
  <p>16 套 2D 扁平赛璐璐透明视频动画 · 全屏重力弹跳/双击弹弓/多开互撞 · 8 张专属表情包 · Apple iOS 极简卡片 · 100% 本地离线零 Token</p>

  <p>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/bendanxiaogou520/antigravity-hakimi-suite/ci.yml?style=flat-square&logo=githubactions&logoColor=white&label=CI" alt="CI Status" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest"><img src="https://img.shields.io/github/v/release/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&color=8B5CF6&label=Release" alt="Latest Release" /></a>
    <a href="https://github.com/bendanxiaogou520/antigravity-hakimi-suite/stargazers"><img src="https://img.shields.io/github/stars/bendanxiaogou520/antigravity-hakimi-suite?style=flat-square&logo=github" alt="GitHub Stars" /></a>
    <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-007AFF?style=flat-square" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Runtime-Offline%20Zero%20Token-34C759?style=flat-square" alt="Offline Zero Token" />
  </p>

  <p>简体中文 | <a href="./README.en.md">English</a></p>
</div>

<p align="center">
  <img src="./docs/preview.png" alt="Hakimi Starlight 主题与哈基米桌宠预览" width="100%" />
</p>

---

## v4.0 双版本并存：Pro 动画物理版 vs Lite 超轻静态版

| 特性对比 | **Pro 动画物理完整版（v4.0 新增）** | **Lite 极轻静态版（经典保留）** |
| :--- | :--- | :--- |
| **表现形态** | **16 套 2D 扁平赛璐璐透明 `.webm` 动画**（无油腻塑料 AI 味、零绿边） | **4 套画风 × 双形态共 64 张高清透明 PNG**（原版/真像素/赛璐璐/彩铅） |
| **物理与手感** | **全屏四壁+顶边重力弹跳、双击拉弹弓、多开弹性互撞、撞墙眩晕、落地 Q 弹压扁** | 脚底锚定呼吸、拖拽抛掷与任务栏/输入框双跑道自动切换 |
| **专属玩法** | **三段式零跳帧哄睡（入睡 → 熟睡循环 → 揉眼醒来 + 梦话）** + **8 张专属表情包气泡** | 10 级亲密度养成 + 贴边探头 + 纯内存轻音效 |
| **经典互动** | 逗猫棒、喂小鱼干、Windows 听歌节拍律动（5 KB 原生峰值采集、零录音） | 逗猫星光棒、喂小鱼干、抛星光球、Windows 听歌节拍律动 |
| **控制界面** | **Apple iOS 浅色极简控制卡片**（支持手动切换浅/深色、实时调重力与弹性） | 原生自绘 Apple iOS 浅色悬浮控制卡片 |
| **工作状态联动** | 升级版 `pet_hook.py`（直接报出正在读/改的具体文件名与命令名，零 Token） | 同步兼容升级版 `pet_hook.py` |
| **扩展能力** | 兼容 `dsh-pet` 规范的 `pet/` 外部角色包 + 附赠 **DIY 透明动画脚本链** | 热插拔自定义 PNG 动作帧 |
| **资源占用** | 独立绿色包免装即跑（约 150～250 MB 内存，硬件加速播放透明视频） | 极致轻量单文件 **~78 KB** 原生 `.exe`，几乎零内存占用 |

## 架构总览

```mermaid
flowchart LR
  A["Antigravity PreToolUse / Stop"] --> B["pet_hook.py (零 Token 解析文件名/命令)"]
  B --> C["Lite 版: state.json"]
  B --> D["Pro 版: 127.0.0.1:17340/work-status"]
  E["AudioMeterHelper.exe (5 KB 零录音)"] --> F["听歌节拍摇摆 + 飘音符"]
  G["MIT 物理引擎 (弹簧/抛掷/弹弓/互撞)"] --> H["多开透明置顶窗口 (16 套 VP9-Alpha)"]
  I["DIY 绿幕动画管线 key_to_webm.py"] --> J["外部 pet/ 角色包扩展"]
```

## 快速开始（Windows 10 / 11）

### 方式一：下载 Pro 动画物理版（独立绿色包，推荐）
1. 前往 **[Releases](https://github.com/bendanxiaogou520/antigravity-hakimi-suite/releases/latest)** 下载 `HakimiPetPro-v4.0.0-win-x64.zip`。
2. 解压到任意目录，双击 **`HakimiPetPro.exe`** 即可使用（无需安装 Node.js 或任何运行库，100% 离线零 Token）。
3. **快捷玩法**：
   - 左键拖拽往屏边甩出 → 四壁+顶边弹性反弹、重砸触发眼冒金星眩晕；
   - **快速双击第二下按住往反方向拉** → 拉出弹弓瞄准线「咻」地弹飞；
   - 鼠标悬停在桌宠身上：`Z` 哄睡/叫醒、`W` 逗猫棒（右键/`Esc` 收起）、`F` 投喂小鱼干、`M` 刷表情包；
   - 单击托盘头像或右键桌宠 → 打开 **Apple iOS 控制卡片**（可多开同屏互撞、调节重力/弹性、打开 `pet/` 角色包目录）。

### 方式二：安装 Lite 78 KB 极轻版 + `Hakimi Starlight` 静态星海主题
1. 下载 `antigravity-hakimi-suite-lite-v4.0.0-win-x64.zip` 解压（或 `git clone` 本仓库）。
2. 在目录内运行一键安装脚本：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. 在 Antigravity 打开 **Settings → Appearance → Preset**，选择 **`Hakimi Starlight`** 即可启用 100% 原创 1080p 清新日系手绘静态壁纸（浅/深双模式，120Hz 零卡顿）。

## 仓库目录结构

```text
antigravity-hakimi-suite/
├── pet-pro/                       # Pro v4.0 动画物理完整版
│   ├── app/                       # 独立桌面源码、16 套透明 WebM、8 张表情包、5 KB 听歌采集器
│   ├── pipeline/key_to_webm.py    # HSV 绿幕自动抠像 + 去绿边转透明 VP9 WebM 脚本
│   ├── assets_src/                # 2D 扁平赛璐璐定妆基准图与睡姿基准图
│   └── DIY-PROMPTS.md             # 从零制作专属透明动画与外部角色包配方
├── pet/                           # Lite 极轻版（78 KB 原生 C# + 64 张四画风双形态精灵 + 升级版 pet_hook.py）
├── theme/                         # Hakimi Starlight 原创 1080p 双模式静态星海主题插件
├── docs/                          # Logo 与视觉预览图
└── .github/workflows/ci.yml       # Windows 自动编译、JS 物理压测、全量素材与隐私红线 CI
```

## 致谢与许可证

- **Pro v4.0 物理引擎与透明动画架构致谢**：拖拽跟手弹簧、甩抛初速估算、弹弓发射、四壁反弹、落地 Q 弹挤压、多宠弹性碰撞算法以及透明 WebM 管线与 Pet Pack 规范均借鉴改编自优秀开源项目 **[PC2005-cloud/dsh-pet](https://github.com/PC2005-cloud/dsh-pet)**（MIT 协议），特此致谢。
- 欢迎提 Issue 或 PR，参见 [CONTRIBUTING.md](./CONTRIBUTING.md)。本项目基于 [MIT License](./LICENSE) 开源。
