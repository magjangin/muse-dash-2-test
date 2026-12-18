[한국어](MD2_MD1_CHARACTER_PORTING.md) · [English](MD2_MD1_CHARACTER_PORTING.en.md) · [日本語](MD2_MD1_CHARACTER_PORTING.ja.md) · [简体中文](MD2_MD1_CHARACTER_PORTING.zh-CN.md)

> 本文档为韩语原版的翻译。

# Muse Dash 一代角色 → 二代移植可行性分析及实现指南

> **撰写日期**：2026-12-07（发售前预先评估）  
> **相关文档**：[MD2_LAUNCH_CHECKLIST.zh-CN.md](MD2_LAUNCH_CHECKLIST.zh-CN.md)、[MD2_PLAYBOOK.zh-CN.md](MD2_PLAYBOOK.zh-CN.md)、[SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)  
> **2026-12-08**：下文中使用的 `CallProbe` 已从本仓库删除（提交 `8ce112a`）。观察请改用移入课题仓库的探针。

---

## 1. 结论摘要

**可行性非常高。**

- **最大依据**：AGF 2026 现场试玩确认二代**不使用 Live2D，仅使用 Spine**（[MD2_LAUNCH_CHECKLIST.zh-CN.md](MD2_LAUNCH_CHECKLIST.zh-CN.md#1-发售前现在--d-1)）。一代同样基于 Spine（`SkeletonAnimation` / `SkeletonGraphic`，`.png` + `.atlas` + `.json`），因此渲染管线处于同一技术生态中。
- **本地状态原则**：角色渲染、动画、语音、被动处理全部在单机客户端内部闭环，因此二代发售后只需通过转储和 `CallProbe` 实测名称与版本即可分阶段移植。
- **已准备好的基础**：二代仓库中已提前移植好 [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)（`skin test/character/{套装}/`、本体 `main` / 双押分身 `ghost` 职责分离、着色器被回收检测 `IsBrokenShaderName`）。

---

## 2. 分阶段移植策略（按难度与稳定性排序）

### Phase 1 — 在现有二代角色上覆写一代外观（皮肤注入）
- **难度**：低~中（第一优先目标）
- **方式**：原样移植一代模组的 `CustomSkinInjector` 模式，将二代战斗场景中生成的角色 `SkeletonDataAsset` 替换为 `skin test/character/{套装}/{套装}.png·.atlas·.json`。
- **优势**：无需改动二代角色库、选择 UI 或技能逻辑，即可直接用一代角色外观游玩。
- **注意事项**：像双押分身 (`_ghost`) 这类使用专用着色器的对象，与一代一样区分 `main` / `ghost` 缓存并复制材质。

### Phase 2 — 动画名映射 & 语音/音效移植
- **难度**：中
- **动画映射**：
  - 在二代战斗中用 `CallProbe` 观察 `AnimationState.SetAnimation`，收集二代所需的动画名称列表（`run`、`jump`、`attack_up`、`attack_down`、`hurt`、`fever`、`victory` 等）。
  - 若一代 `.json` 的动画名与二代不同，则：① 在离线 JSON 预处理阶段替换名称，或 ② 在运行时 `SetAnimation` Prefix 中通过别名表映射。
  - 二代新增动作（新机制、冲刺、特殊动作等）回退映射到一代最相近的动作（`attack` / `jump` / `press` 等）。
- **语音/SE**：在一代提取的角色语音（`.wav`/`.ogg`）中，于二代的音频播放方法 Hook 中按所选角色替换。

### Phase 3 — 注册独立角色槽位 + 复现一代技能/被动
- **难度**：高（自制曲目·标签移植完成后再评估）
- **新增角色槽位**：向二代角色库（对应一代 `DBConfigCharacter`）注入虚拟角色条目，并把大厅选择立绘、站立 Spine、名称/说明文本一并挂上（与虚拟曲目/虚拟标签注入同结构）。
- **技能与血量体系衔接**：据悉二代采用左上角 6 颗心体系，因此一代基于 HP 的角色被动（如最大生命值 200/250/300、受伤减免、回复量提升等）可与 [MD2_PLAYBOOK.zh-CN.md 第8章](MD2_PLAYBOOK.zh-CN.md#8-二代专属点子与附加功能候选) 中的**一代风格 `250` 血条还原功能**联动，或折算为 6 心规则。

---

## 3. 核心技术变量与应对方案（风险矩阵）

| 变量 | 风险内容 | 应对方案 |
|---|---|---|
| **Spine 运行时版本差异** | 一代 (Unity 2019.4 · Spine 3.8 系列) 与二代 (可能为 Spine 4.0 / 4.1 / 4.2) 的 `.json` / `.atlas` 结构可能不兼容（`curve` 数组格式、`bones`/`skins` 字段结构等） | 发售后在 `Il2Cppspine-unity.dll` 中确认 Spine 版本，若版本不同则编写离线转换脚本将一代 `.json`/`.atlas` 自动转换为二代 Spine 格式 |
| **着色器 · PMA (Premultiplied Alpha) 差异** | 若二代使用 URP 或新版 Spine 着色器，硬编码一代着色器名会出现洋红块 (`Hidden/InternalErrorShader`) 或边缘破损 | 不硬编码着色器名，而是复制二代原角色 `Material` (`new Material(origMat)`) 仅替换 `mainTexture`。PMA 与否设计为可由配置切换 |
| **缩放 · 锚点 · 轨道高度差** | 一代角色在二代画面中可能过大/过小，或脚底位置与地面错位 | 读取每个套装文件夹的修正配置（`scale`、`offsetX`、`offsetY`）并应用到 `Transform` |
| **大厅 / 结算界面预制体分离** | 战斗场景用 Spine，而大厅·结算界面可能使用静态立绘或另一套 UI Spine (`SkeletonGraphic`) | Phase 1 优先适配战斗场景，大厅·结算界面拆分为独立补丁 |
| **版权 · 禁止再分发** | 从一代游戏提取的 Spine 资源与语音属于原著作物 | **仓库与发布包中绝不包含一代资源文件。** 仅提供工具与教程，由用户从本人正版一代安装中本地提取转换后放入 `skin test/character/` |

---

## 4. 发售当日实测检查清单（5 分钟确认）

二代副本完成转储和首次运行后，先确认以下 4 项并记录在本文档中：

- [ ] **Spine 版本**：在 `Il2Cppspine-unity.dll` 转储中确认 `SkeletonJson` / `SkeletonBinary` / `SpineVersion`（如 `3.8` vs `4.1` vs `4.2`）
- [ ] **战斗角色组件**：确认角色预制体是否为 `SkeletonAnimation`，以及 `MeshRenderer` 材质着色器名与是否使用 PMA
- [ ] **动画列表**：在 `CallProbe.txt` 中登记 `AnimationState::SetAnimation`，收集游玩一首歌期间调用的全部动画片段名称
- [ ] **角色库结构**：确认角色列表、选择索引、技能定义类名（对应一代 `DBConfigCharacter`）
