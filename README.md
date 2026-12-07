# AstesiaMod — 星极 (明日方舟 / Arknights Character Mod)

《明日方舟》星极（Astesia）可控角色模组，适用于《杀戮尖塔 2》（*Slay the Spire 2*）。

Playable **Astesia** (*Arknights*) character mod for *Slay the Spire 2*.

- **当前版本 / Version**: `v0.5.1`
- **适配游戏版本 / Min Game Version**: `>= 0.107.0`
- **前置依赖 / Required Dependency**: `BaseLib >= 3.4.8`
- **Steam 创意工坊 / Steam Workshop**: [AstesiaMod on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3844066758)

---

## 主要特性 / Key Features

- **双数值形态自由切换（平衡模式 / ✦ 解放真实星空）**
  在选人界面右侧星极装扮面板下方（或模组设置内）可一键切换两套数值形态，牌面数值、描述与生命值实时刷新，并支持多人联机大厅与开局自动同步：
  - **☆ 平衡模式（默认 · 进阶与联机推荐）**：初始生命 `72`，对齐《杀戮尖塔 2》进阶 10 与原版角色强度曲线；星轨默认上限 5 层（硬上限 10 层），星轨脉冲每回合限 2 次（造成层数伤害、获得半数向上取整格挡，衍生牌消耗不再触发），溢流回合末使全体敌人失去 1 倍层数生命；四象星兆常态降温并将回费与高频增益集中于 5+ 层满轨合相奖励；星蚀增伤 `+15%`（原型仪 `+25%`）；倾轨终结牌真清轨换爆发。
  - **✦ 解放真实星空（未削弱版 · 纯粹爽感体验）**：一键恢复 v0.4.8 及以前的原始数值与机制（初始生命 `80`、无限叠轨、脉冲无次数限制且等量伤 + 等量甲含衍生牌消耗触发、溢流 2 倍层数群失血、强力四象星兆、星蚀 `+25% / +35%` 与满轨留轨连击爆发）。
- **Dual Balance Modes (Toggleable on Character Select, Co-op Synced)**:
  - **☆ Balanced Mode (Default)**: 72 HP, vanilla A10 & co-op power curve, Star Orbit hard cap 10, Pulse max 2/turn (half Block rounded up), tuned Constellations, +15%/+25% Astral Fragile, true Orbit spend on finishers.
  - **✦ Unleash True Starry Sky (Pre-Nerf)**: One-click toggle restoring 80 HP, uncapped Orbit, unlimited 1:1 Pulses (including Token Exhaust), original Constellations, +25%/+35% Astral Fragile, and full-orbit retain burst.
- **完整角色内容 / Complete Character Kit**:
  - **75 张职业牌**（28 攻击 / 33 技能 / 14 能力）+ **1 张专属先古牌**（《原初星典》，适配达夫遗物「尘封魔典」）+ **5 张星辰衍生牌** + **3 张星兆抉择牌**（共 84 张独立卡图，含全画先古卡图）
  - **8 件专属遗物**（含乌比卡天球仪、真理天球仪及 6 件星象/彩蛋遗物）
  - **3 瓶专属药水**（星轨澄液、星蚀药剂、辉星合相饮）
- **4 套原生 Spine 4.2.43 动态换装 / 4 Native Spine 4.2.43 Outfits**:
  默认装扮 / 时代·寻耀 / 闪耀阶梯·殿堂上的游禽 / 时代·奇工妙想，支持选人界面实时点击预览与局内同步换装。
- **中日双语语音 / JP & CN Voice Lines**:
  日语（CV：名冢佳织 / Kaori Nazuka）与中文（CV：kiyo），支持独立音量与战斗触发频率调节。
- **2.5D 立体环绕星轨与飞星特效 / 2.5D Procedural Star Orbit & Shooting Star VFX**:
  纯矢量绘制，随星轨层数与星兆实时变色，脉冲触发时发射弧线流星打击敌人。
- **完整支持多人联机 / Full Multiplayer Co-op Support**:
  全程使用 `RunState` 确定性随机数，装扮与平衡模式双同步，多人协同稳定零不同步。

---

## 核心战斗机制 / Core Combat Mechanics

- **【攻防共振 / Resonance】**：同一回合内同时完成了「造成攻击伤害」与「获得格挡」即触发共振，驱动初始遗物获得【星轨】并联动多种牌效。
- **【星轨 / Star Orbit】三段式天体仪引擎**（默认上限 5 层）：
  - **星轨脉冲（1~5 层）**：共振或切换/刷新星兆时对随机敌人发射飞星造成伤害并获得格挡。
  - **天体合相（5 层满轨）**：四象星兆全面升级为满轨合相形态，周身展开双层反向星环。
  - **星轨溢流（5 层以上）**：突破上限后，回合末衰减 1 层并对全体敌人造成不可格挡的生命流失（平衡 1 倍 / 解放 2 倍层数）。
- **【四象星兆 / Four Constellations】**：坚牛（护盾叠甲）、游禽（过牌回费）、悍蛟（强攻挂星蚀）、辉星（三象合一），各有常态与满轨双形态。
- **【星蚀 / Astral Fragile】**：受影响敌人受到的攻击伤害提高 15%（原型仪 25%；解放模式下为 25% / 35%），并与“失去生命”直伤牌联动破甲。

---

## 安装方式 / Installation

> 前置要求：请确保同时安装并启用 **BaseLib**（`>= 3.4.8`）。

### 方式一：Steam 创意工坊（推荐）/ Option 1: Steam Workshop (Recommended)
1. 前往 [Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3844066758) 订阅 **AstesiaMod**。
2. 订阅并启用前置模组 **BaseLib**。
3. 启动《杀戮尖塔 2》即可在角色选择界面看到星极。

### 方式二：GitHub Releases 手动安装 / Option 2: Manual Install from GitHub Releases
1. 从本仓库的 **Releases** 页面下载最新的 `AstesiaMod-v0.5.1.zip`。
2. 解压压缩包，将里面的 `AstesiaMod/` 文件夹（内含 `AstesiaMod.dll`、`AstesiaMod.json`、`AstesiaMod.pck` 等）放入游戏目录的 `mods/` 文件夹中：
   `<Slay the Spire 2>/mods/AstesiaMod/`
3. 确保 `mods/` 中已安装 **BaseLib**，然后启动游戏。

---

## 从源码构建 / Building from Source

### 环境要求 / Prerequisites
- **.NET 9.0 SDK**
- **Godot 4.5.1 Mono (MegaDot)**（《杀戮尖塔 2》使用 4.5.1，使用更高版本的 Godot 导出 `.pck` 可能导致游戏无法加载）
- 已安装《杀戮尖塔 2》（*Slay the Spire 2*）及 **BaseLib** NuGet/依赖环境

### 构建步骤 / Build Steps
1. 复制 [Directory.Build.props.example](Directory.Build.props.example) 为 `Directory.Build.props`（该文件已被 `.gitignore` 忽略，不会提交本机路径）。
2. 编辑 `Directory.Build.props`，填入本机 Godot 4.5.1 控制台程序路径 `<GodotPath>`；若游戏不在默认 Steam 路径，取消注释并修改 `<Sts2Path>`。
3. 编译模组 DLL 并复制到游戏的 `mods/AstesiaMod/` 目录：
   ```bash
   dotnet build
   ```
4. 导出 Godot 资源包 `.pck` 到游戏的 `mods/AstesiaMod/` 目录：
   ```bash
   dotnet publish
   ```

---

## 版权与免责声明 / Copyright & Disclaimer

- 本仓库中的原创 C# 模组代码基于 **MIT License** 开源（详见 [LICENSE](LICENSE)）。
- 《明日方舟》（*Arknights*）、角色「星极」（Astesia）、官方 Spine 动画及语音素材版权归 **鹰角网络（Hypergryph） / Yostar** 所有。
- 卡牌立绘/卡图采用社区精选网络二创作品，仅作为非商业性同人模组展示使用。如原作者希望补充署名或申请撤下相关图片，请通过 GitHub Issue 联系，我们将第一时间处理。
