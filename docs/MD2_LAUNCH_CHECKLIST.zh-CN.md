[한국어](MD2_LAUNCH_CHECKLIST.md) · [English](MD2_LAUNCH_CHECKLIST.en.md) · [日本語](MD2_LAUNCH_CHECKLIST.ja.md) · [简体中文](MD2_LAUNCH_CHECKLIST.zh-CN.md)

> 本文档为韩语原版的翻译。

# Muse Dash 2 发售准备检查清单

预计发售：**目标 2027 年夏季（G-STAR 2026 现场反馈消息，未最终确认）**。2026-05 游戏资讯账号引用 BitSummit 赞助商页面传出的 2026-12-25 传言并没有 peropero 官方公告，2026-11-15 核查时 Steam 商店（app 4839390）显示无日期的“即将推出”，GameFAQs 为 TBA。随后的 2026-11-19 G-STAR 2026 现场试玩反馈（iPad 试玩、确认有韩语语音、选曲后加载 20~30 秒等）传出明年夏季发售目标的消息，因此今年冬季发售基本视为落空。关注 Steam 愿望单通知与 peropero 官方账号（X·Bilibili），一经确认便同步修改本行以及 README 和 `AGENTS.md`。以下日程全部采用“发售当日·D+1”之类的相对基准，即使日期变动顺序也不变。

> **2026-12-08 结构变更**：本仓库不构建模组 DLL。模组由仓库 A（`H:\source\repos\muse dash 2 wrapper`，`muse dash 2 test.dll`）和 B（`H:\source\repos\muse dash 2 detour`，`muse dash 2 detour.dll`）各自构建，实机测试时 `Mods/` 里只放其中一个。下面提到 `PatchInstaller`、`PatchHealthCheck`、`CallProbe` 日志的步骤是以已删除的模组骨架（提交 `8ce112a`）为基准，只有在把那些文件移入课题仓库后才完全对应。

本文档只讨论“那天做什么、按什么顺序”。从一代**要迁移什么**（Hook 全列表、标签重定位地图）以及**为什么那样设计**在一代仓库文档中都已经写好了：

- 一代 Hook 全列表·填写二代名称的栏位：[MD2_TAG_RETARGET_MAP.md](../../muse%20dash%20test/docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md)（最下方“`🗂️ 1편 훅 전체 목록`”）
- 分析顺序·3 大核心问题·Phase 0~9：[MUSE_DASH_2_SPECULATIVE_GUIDE.md](../../muse%20dash%20test/docs/muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md)
- 基于一代踩坑的检查清单：[CHECKLIST.md](../../muse%20dash%20test/docs/guides/CHECKLIST.md)
- **如何快速决策、实现与确认**（阅读报告、决策表、CallProbe 循环、各功能确认信号）：[MD2_PLAYBOOK.zh-CN.md](MD2_PLAYBOOK.zh-CN.md)

确认到的事实填入最下方的**实测记录**表，结束后把 [AGENTS.md](../AGENTS.md) 的“未确认”栏补全。

---

## 1. 发售前（现在 ~ D-1）

- [x] **固定一代 6.7.0 签名快照** → `reference/md1-6.7.0-signatures/`（4 个程序集，2026-10-27）。
      一代仓库里的 `Decompiled/` 是旧版转储工具输出，直接比对会混入 `params Int32[]` ↔ `int[]` 等噪声。
      已用当前转储工具重新导出，作为 `compare_dumps.ps1` 的默认比对基准。
- [x] 完成探索工具移植与构建确认（SignatureDumper、`scripts/`），完成模组骨架编译确认（用一代程序集执行 `-p:SkipDeploy=true` 构建）。
- [x] **提取一代 Hook 与 API 列表** → `docs/md1-retarget/`（Hook 198 项 [静态 196 项 + 运行时动态 2 项]、游戏 API 引用 482 项、补丁类→文件 139 个，基于一代最新 v0.17.11 发布版 DLL）。
      已回溯对照一代 6.7.0，验证静态 Hook 196/196、API 482/482 全部“未变化”（2026-12-03 基于 `v0.17.11` 重新提取并完成自回归检查；含此前的 2026-10-27、11-09）。
      **如果发售前又修改了一代模组**，按操作手册第 7 章命令重新提取。
- [x] 在一代 6.7.0 上验证 CallProbe 运行（通配符·调用顺序·场景汇总）。参数值记录尚待确认。
- [x] **试玩活动观察（2026-12-05 AGF 2026 现场探访）。** 结果：**无 Live2D，仅用 Spine**，专辑封面为 **Spine + 3D 混用**（现场口述，试玩版为准）。详情见下文第 8 章 H。
      观察项与记录表：[MD2_DEMO_EVENT_CHECKLIST.zh-CN.md](MD2_DEMO_EVENT_CHECKLIST.zh-CN.md)。结果按“试玩版为准”填入下方实测记录。
- [x] **在商店页面确认 App ID (`4839390`)。** 这是发售后查找 `H:\steam\steamapps\appmanifest_4839390.acf` 的关键。
- [ ] **备份一代存档与设置。** 二代有可能读取一代存档发放联动奖励。启动二代前先把一代的拷好。
- [ ] **一代保存工作收尾核查。** 二代发售后一代服务或联动存在下架风险（全局记忆“Abandonware 保存项目”）。
      不要靠猜，用一代 `CollabEndTimeDumpPatch` 重新实测联动结束时间。
- [ ] **确认并下载 MelonLoader 最新稳定版。** 如果二代基于 Unity 6 系列，0.7.3 可能不兼容
      （前车之鉴：在 In Falsus Demo 中 0.8.0 CI 测试版未能跟上 Unity 6000.3 的 `SceneManager.get_buildIndex()` 改动）。
- [ ] 准备 DepotDownloader（用于降级或锁定特定 manifest）。
- [ ] **准备离线保存与 DRM 绕过工具。** 提前准备好 Goldberg Steam Emulator（最新 `gbe_fork` 等 `steam_api64.dll` / `steam_api.dll` 发行版）与 Steamless（SteamStub 脱壳工具，CLI 或 GUI）。
- [ ] 检查磁盘剩余空间：游戏原版 + 工作副本 + Cpp2IL ISIL 输出（一代约 380MB）+ 转储。
- [x] 已安装 .NET SDK 6 / 8 / 10（2026-10-27 确认）。

---

## 2. 发售当日 — 启动游戏前（10 分钟）

- [ ] **记录 Steam Build ID。** 将 `appmanifest_<AppID>.acf` 的 `buildid`、`InstalledDepots` 中的 depot ID 与 `manifest` 值写入下表。
      刚发售时热修复频繁，不记下这个数字之后就会搞不清“这是在哪个版本确认的事实”。
- [ ] **制作独立工作副本。** 把 Steam 安装目录完整复制到 `H:\muse dash 2 hwa`（与一代 `H:\muse dash hwa` 同理，脱离 Steam 目录因此不会收到自动更新）。
      模组和离线化改造只装进副本里。Steam 原版保持纯净用于更新比对。
- [ ] **离线独立运行与保存改造（优先级：Goldberg Emulator → Steamless → 本地 Steam API Hooking）。**
      按以下顺序核查，确保副本无需 Steam 客户端即可独立运行并永久保存。所有原文件替换前均备份为 `.bak`。
      1. **应用 Goldberg Emulator**：将副本中的 `steam_api64.dll`（或 `steam_api.dll`，通常位于根目录或 `<名称>_Data/Plugins/x86_64/`）备份为 `.bak` 后替换为 Goldberg DLL。在同位置新建 `steam_settings/` 文件夹并放入 `steam_appid.txt`（单行 App ID），必要时放置 `offline.txt`·`DLC.txt`。确认在完全关闭 Steam 客户端时能否运行。
      2. **应用 Steamless（按需）**：仅当使用 Goldberg 后可执行文件 (`.exe`) 仍受 SteamStub DRM 拦截或强行拉起 Steam 客户端时，用 Steamless 对 `.exe` 脱壳（原 `.exe` 备份为 `.bak` 后替换为 `.unpacked.exe`）。
      3. **本地 Steam API Hooking（兜底阶段）**：仅当完成上述两步后游戏内仍存在 DLC·所有权校验时，才结合第 6 章第 1 步的安全阀（存档净化·拦截联网）在模组侧补充本地 Hook（如 `SteamApps.BIsDlcInstalled`、`SteamManager.DLCVerify`，对应一代 `OfflineCustomSandbox`）。
- [ ] （可选）若连 Steam 原版也要冻结，则锁定 `.acf` 阻止自动更新。如果想第一时间收到热修补丁做比对，不封原版更好。
- [ ] **确认路径与名称。** 若实际安装目录 / exe / `_Data` 文件夹名称与预估（`Muse Dash 2`、`H:\muse dash 2 hwa`）不同，修改以下三处：
  - 两个课题仓库 csproj 的 `GamePath` 与 `UpdateAuditor/PreChecks.cs` 的 `DefaultGamePath`
  - `SignatureDumper/Program.cs` 的 `ResolveDefaultAssembliesDirectory` 候选
  - `scripts/*.ps1` 的默认路径 (`H:\muse dash 2 hwa`)

## 3. 侦察（5 分钟，仅看游戏文件）

- [ ] **判别后端。** 若副本根目录有 `GameAssembly.dll` 和 `<名称>_Data/il2cpp_data/` 则为 **Il2Cpp**；若 `<名称>_Data/Managed/Assembly-CSharp.dll` 体积很大则为 **Mono**。
      → 若为 Mono，则改用 `ilspycmd` 看完整方法体，而非第 4 章的 SignatureDumper（全局记忆工具选择标准）。
- [ ] **Unity 版本**：查看 `UnityPlayer.dll` 文件版本。
- [ ] **反作弊与服务器校验范围。** 有无 `EasyAntiCheat`/`BattlEye` 文件夹，排行榜与成绩是否受服务器校验。
      真正的分界线不是后端，而是“游戏状态是否只存在于本地”。
- [ ] **Steam DRM 与 DLC 校验结构。** 确认 `steam_api64.dll` 位置、`.exe` 是否加了 SteamStub 壳（Steamless 检测），并在第 4 章转储后确认游戏内是否存在 `SteamAPI` / `BIsDlcInstalled` / `DLCVerify` 系列校验方法，记入下方实测记录。
- [ ] **寻找存档位置**（一代为注册表 + 文件）。打任何模组**之前**先备份纯净存档。
- [ ] **专辑封面构成（核实 Spine + 3D 混用口述）。** AGF 2026 现场听说“无 Live2D，仅用 Spine，封面为 Spine 与 3D 混用”（第 8 章 H）。
      文件阶段只需确认是否**没有** `Live2DCubismCore.dll`，第 4 章转储后再查找除 `Il2Cppspine-unity` 外是否存在封面专用 3D 相关类型。
      究竟是单张封面同时使用 Spine 和 3D，还是不同封面分开，等到第 5 章骨架跑通后观察选曲界面的封面对象再下结论（看 `SkeletonGraphic`/`SkeletonAnimation` 与 `MeshRenderer`/`SkinnedMeshRenderer`/`Animator` 如何组合）。
      → 自定义封面的首要目标是**对 Spine 封面套用一代皮肤注入方式**。3D 封面之后再决定是替换贴图还是换成 2D 图片。

## 4. 安装 MelonLoader 与转储（20~30 分钟）

- [ ] 给副本安装 MelonLoader → 首次运行（Il2Cpp 生成 `Il2CppAssemblies` 需几分钟）。
- [ ] 从 `MelonLoader/Latest.log` 记录：`Game Name`、`Game Developer`、`Unity Version`、`Game Version`、`Game Type`。
      → 填写两个课题仓库 `MainMod.cs` 中的 `[assembly: MelonGame(...)]`。
- [ ] 确认 `MelonLoader/` 下运行时文件夹名（一代为 `net6`）。不同则修改 csproj 的 `TargetFramework` 与引用路径。
- [ ] 若无法启动：若是 Mono + 被裁剪的 BCL，参考全局记忆“MelonLoader × 被裁剪 Mono 游戏崩溃”（从同系列 Unity LTS 供体移植 BCL）。若是 Il2Cpp，先怀疑 MelonLoader 版本。
- [ ] 查看程序集列表：`scripts/list_il2cpp_assemblies.ps1` → 4 个名称（`Assembly-CSharp`、`-firstpass`、`Il2CppPeroTools2`、`Il2Cppspine-unity`）是否没变。
- [ ] **签名转储** (Il2Cpp)：
  ```bash
  dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0
  ```
  ```bash
  "SignatureDumper/bin/Debug/net8.0/SignatureDumper.exe" "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" "H:\source\repos\muse dash 2 test\Decompiled" "Assembly-CSharp.dll,Assembly-CSharp-firstpass.dll,Il2CppPeroTools2.dll,Il2Cppspine-unity.dll"
  ```
  若程序集名不同，把第三个参数改成实际名称。缺少目标会判失败（不会静默跳过）。
- [ ] **与一代比对**：`scripts/compare_dumps.ps1 -Detail` → `scratch/dump_diff.txt`。
      若程序集改名，加上 `-IgnoreAssembly`（同名类型分布在不同程序集时会冲突的局限）。
      如果“消失的类型”里有一代 Hook 目标，该功能优先重新分析。
- [ ] **重定位报告**（这就是首日的待办清单）：
  ```bash
  dotnet build RetargetScanner/RetargetScanner.csproj
  ```
  ```bash
  "RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
  ```
  把汇总表数字填到下方实测记录，阅读方式见[操作手册第 2 章](MD2_PLAYBOOK.zh-CN.md#2-如何阅读重定位报告)。
- [ ] 需要看方法体时用 Cpp2IL ISIL（一代方法，约 30 秒）：
  ```bash
  "H:\muse dash 2 hwa\MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\Cpp2IL.exe" --game-path "H:/muse dash 2 hwa" --output-as isil --output-to "H:/source/repos/muse dash 2 test/scratch/isil"
  ```

## 5. 骨架首次启动（10 分钟）

- [ ] 在待测课题仓库中构建（各仓库 `AGENTS.md` 第 2 章）→ 确认 `[AutoDeploy] Successfully deployed` 行。
- [ ] 确认 `ls -la "H:/muse dash 2 hwa/Mods/"` 下**只有该仓库的 DLL**（`muse dash 2 test.dll` 或 `muse dash 2 detour.dll`）且修改时间是刚刚。
- [ ] 启动游戏 → 检查日志（以下为已删除骨架示例，实际对照课题仓库 `MainMod` 输出文本）：
  - `뮤즈대시 2 모드 v<版本>이(가) 로드되었습니다.`
  - `[PatchInstaller] 패치 클래스 0개를 적용했습니다 (설정으로 비활성 1개).`（若在 `CallProbe.txt` 中写了目标则为 `1개를 적용했습니다`）
  - `[PatchHealth] 패치 대상 0개 전부 정상 해석되었습니다.`
  - 首次启动时 `[CallProbe] 설정 파일 견본을 만들었습니다` → 生成 `UserData/CallProbe.txt`
- [ ] 标题 → 选曲 → 游玩一首 → 退出全程无崩溃（模组什么都不做时的基线）。
- [ ] **做到这里后**，把实测值填入 `AGENTS.md` 第 1、2、6 项。

---

## 6. D+1 ~ : 从一代移植功能的顺序

> [!IMPORTANT]
> **PC 模组完成优先原则**：Android Frida Gadget 适配必须在 **PC 模组（基于 MelonLoader）先开发完成并彻底完成实机验证之后** 再尝试。避免开发途中因移动端移植分散注意力，全力把 PC 模组功能做好。
> 提交·推送·合并·分支清理不受本原则限制，只要用户要求就立即执行（2026-11-15 变更）。

原则：每移植一个功能就填上一代 Hook 列表中的 **MD2 名称** 栏，并在游戏里验证通过后再进入下一项。
每个功能的循环（查找 → CallProbe 观察 → 实现 → 确认）以及“算完成了”的标准见[操作手册第 4·6 章](MD2_PLAYBOOK.zh-CN.md#4-移植单个功能的循环)。每个功能上限 2 小时，超时先搁置去做下一个。

1. [ ] **安全阀优先 — 存档净化与拦截服务器发送。** 必须**在游玩任何一次自制曲目之前**完成。
       假 UID 记录写进纯净存档很难清除，成绩传上排行榜服务器还会影响其他玩家。
       一代对应：`DataManager.Save()` Prefix/Postfix、`StandardNetworkRequest.SendRequest()`、`PnlRank.*`。
       （离线保存补充）若应用 Goldberg·Steamless 后游戏内仍保留 DLC/所有权校验，则一并检查并移植一代 `OfflineCustomSandbox`（`SteamApps.BIsDlcInstalled`、`SteamManager.DLCVerify`）模式。务必在切断在线排行榜与云同步的状态下测试。
2. [ ] **寻找曲目库的主人**（一代 `GlobalDataBase.dbMusicTag.m_AllMusicInfo`，查询 `GetMusicInfoFromAll(uid)`）。
3. [ ] **谱面注入点**（一代 `DBStageInfo.SetRuntimeMusicData(List)` Postfix）与 **分难度谱面资源修正** (`StageBattleComponent.GetMusicDataFromStageInfo` Prefix)。一代 BMS 解析器、info.txt 解析器、`TextNormalizer` 等与游戏无关的纯逻辑以及 170 个逻辑测试**已于 2026-11-15 提前移植完毕**（`Bms/`、`Hwa/`、`Spine/`、`Core/` 部分、`muse dash 2 test.LogicTests/`）。这里只剩把这套逻辑接到二代 Hook 上。
4. [ ] **虚拟曲目/专辑注册 + 查询绕过**（任务 B·C，数据层 🟡）。到这里自制曲目就能跑起来了。
5. [ ] 音频 (BGM) 替换、准确率与结算界面、强制 Perfect 与自动演奏。
6. [ ] **标签 Tab 与图标 UI（任务 A·D，🔴）放在最后。** 这是二代 UI 最可能重构的地方，可能不是“换名字”而是需要“重新分析机制”。

## 7. 每次移植都要重看的 IL2CPP 陷阱（一代事故汇总）

详细经过见一代 [CHECKLIST.md](../../muse%20dash%20test/docs/guides/CHECKLIST.md)。

- [ ] 值类型字段（一代 `MusicData`/`NoteConfigData`）直接写 `a.b.c = x` 会被**静默丢弃**。必须先取到局部变量改好，再用 setter 写回。列表元素也必须用 `list[i] = note` 写回。
- [ ] `private` + `out` 组合以及 `virtual` 方法补丁可能毫无日志直接原生崩溃。单行 setter 会被内联导致挂不上 Hook。
- [ ] Harmony **只在该类直接声明的成员中**查找目标。`PatchHealthCheck` 会连父类一起查，所以即使亮绿灯也可能其实没挂上。
- [ ] Prefix 的 `catch` 必须 `return true` 放行原方法。吞掉异常并 `false` 会让游戏卡死。访问游戏成员必须拆到独立辅助方法里，否则 `PatchInstaller` 看不到内部 JIT 失败，只有 `try` 能兜住。
- [ ] **强制 Perfect 中绝不能打开 `isPerfectNode = true`。** 游戏用该值标记“精准时机”，而在长按尾部 `TouchEndResult` 会在 `isPerfectNode` 或 `isRight` 为真的一格结束长按，导致长按在尾巴第一格就提前断掉。判定表（`m_TimeNodeOrders`）的结构标志不要碰，只改结果（`result`：`Great`/`Cool` → `Prefect`）。
- [ ] **分难度谱面中 `DBBattleStage.selectedDifficulty` 只在战斗内可信。** 在菜单曲目列表/成绩查询里会残留上一局的数值，因此菜单必须读 `DBMusicTag.selectedDiffTglIndex`。另外对于宿主曲没有的难度（如 0-4 Master），只需在 `GetMusicDataFromStageInfo` 中替换地图名即可防 NRE。
- [ ] **进度条补间 setter 等编译器生成的 lambda 方法（`_MusicProgressInit_b__48_1` 等）每次构建都会改编号。** 需要配合动态目标发现（`TargetMethods`）与静态目标回退，并做好缓存/限流避免每帧全量反射扫描。
- [ ] **解析 BMS 元数据时自动修正英文缩写多出的空格（`you'  re`、`don ' t` 等）（`TextNormalizer`）。** 防止外部谱面转码或作者手误导致 UI 各处（曲名·结算窗·RPC）出现断裂显示。
- [ ] 用反射深度遍历对象的诊断探针在音符多的曲子里会直接把进程干掉。诊断最多只打印数量与分布摘要，不要一直开着。
- [ ] 以字符串写的成员名（`[HarmonyPatch(..., "M")]`、反射、包装器）编译器看不到。务必核对转储。
- [ ] GameObject、预制体、动画名称及场景层级不会出现在转储里，只能通过日志确认。
- [ ] 覆写游戏原字段前先确认用途（一代 `MusicInfo.music` 不是标题而是音源资源键）。

## 8. 排查新类型征兆（当一代经验不管用时）

二代的问题多半是一代模式的变体（主观估计 70~80%），但发售后头一两周大概率也会遇到至少一件从未见过的新类型（80~90%，无依据直觉）。因为“和一代一样”只是假设，先按下列顺序核查：

**A. 一代体系是否依然适用（第 3·4 章刚结束时）**

- [ ] 后端与 Unity 版本是否与一代（Il2Cpp, 2019.4.41f1）一致？若不同，`SignatureDumper`、反编译路径、Hook 方式可能全部改变，不要急着进第 6 章移植，而是从 `AGENTS.md` 第 2 项重写。
- [ ] MelonLoader 能否启动？不能启动先怀疑 MelonLoader 版本与运行时文件夹（第 4 章）。
- [ ] 4 个程序集名字是否没变？若变了，调整 `compare_dumps.ps1 -IgnoreAssembly` 和转储工具第三个参数。
- [ ] 重定位报告中“无此类型”的比例是否偏高？若一代 169 个 Hook 对应率很低，说明并非改名而是结构重构。

**B. 一代没有对应项的新类型候选（第 3 章侦察时一并看）**

- [ ] 完整性校验与反作弊（EasyAntiCheat/BattlEye 文件夹、文件哈希校验、可执行文件签名）。
- [ ] 新的资源加载方式（Addressables、加密 Bundle）及 `StreamingAssets` 结构变化。
- [ ] 新的存档与服务器结构（服务器校验型记录、本地存档加密）。可能动摇第 6 章第 1 步（存档净化）的前提。
- [ ] 代码生成方式变化（DOTS/ECS、大量泛型、强力裁剪导致 Hook 目标消失）。

**C. 遇到新类型时（严禁靠猜）**

- [ ] 不要凭猜测写 Hook，先用 `CallProbe` 观察调用顺序和场景汇总（操作手册第 4 章循环）。
- [ ] 守住每个功能 2 小时上限（第 6 章），超时就搁置去做下一个功能。
- [ ] 已确认事实立刻写进下文实测记录，试过走不通的立刻记入 `AGENTS.md` 第 5 项（死胡同）。
- [ ] 先查一代仓库 `AGENTS.md` 与 `docs/guides/CHECKLIST.md` 中有没有类似事故。

**D. G-STAR 2026 试玩反馈传来的消息 (2026-11-19，DCInside 转述，未核实)**

- 相比 8 月试玩版部分谱面配置有调整（突袭登场段改为普通配置）。试玩版转储和谱面观察数据可能与正式版不同，发售后重新实测。
- 反馈选曲后加载长达 20~30 秒。若正式版也这么慢，测量谱面注入时机（`GetMusicDataFromStageInfo` 等）耗时时要把原版加载耗时与模组耗时区分开。
- 支持韩语配音。事前预约特典只有线下明信片（非游戏内道具），与存档·DLC 结构无关。冬季发售传言落空。

**E. G-STAR 2026 开发者交流·街机试玩观察 (2026-11-21~22，DCInside 爆料 + 试玩视频，未核实)**

开发者发言大多表述为“计划”，是否落地不确定。发售后对照实机前仅作假设。

- **Boss 全面翻新、部分谱面修改、宠物·皮肤·乐曲·小游戏增加。** 不要假定一代基准值（`BmsHostMaps` 地图命名规则、`BmsDtTable`）及判定·音符逻辑原封不动沿用。一代 Boss 作用是把弹幕当作音符发出来，二代 Boss 互动机制可能不同（街机试玩视频里的 CLEAR 提示是不是击中 Boss 所致，单看一帧视频看不出来）。发售后先用 `CallProbe` 观察战斗场景调用顺序。
- **多人联机（最多 2:2，4 人）可能性。** 这是一代没有的通信结构，因此第 6 章第 1 步（存档净化·拦截联网）阶段要单独确认没有误拦或破坏联机通信。另听说（不保真）除普通乐曲外还能塞小游戏，需确认场景区分，防止曲库·谱面注入 Hook 在小游戏场景误触发。
- **以移动端为基准开发（与一代相同）。** PC 版登录 Steam。街机暂只在中国国内铺设，不属于模组对象。维持 Android 移植排在 PC 完成之后的既定方针。
- **街机试玩视频**（YouTube `rYmY98vl1PU`）：4 按键桌面型机台，屏幕上出现三角形·圆环等几何图形音符。可能是街机专用构建，不直接断定 PC 版音符长这样。
- **剧情·台词尚未完成**（偏翻译腔的台词只是试玩临时文本，发售前会调整语调）。美术·贴纸功能及周边、画集整合 (vol.3) 与模组无关。

**F. 街机机台规格·采访原文核查 (2026-11-23，亲自对照 3 篇原文)**

不盲信 AI 汇总表而是核对了原文。街机可能与 PC 版分属不同构建，不是模组目标；但因为是同一团队做的同一款游戏，用作**推测 PC 版系统改动的线索**。

| 项目 | 内容 | 出处（核对原文） |
|---|---|---|
| 机台尺寸 | 40×40×52cm。评价称“作为街机机台非常小巧” | [Game*Spark 2026-11-21](https://www.gamespark.jp/article/2026/11/21/175170.html) (Amusement Expo 2026, 11/6~7) |
| 显示屏 | 16 英寸 Full HD，支持 165Hz | 同篇报道 |
| 按键 | 4 个：地面攻击 2 + 空中攻击 2。按压手感很轻。最终布局未定（原型微调中） | 同篇报道，[4Gamer 2026-05 (按 URL 日期)](https://www.4gamer.net/games/004/G100415/20260525026/) |
| 轴体 | 无段落感的线性轴 | [Fami通 2026-07-08](https://www.famitsu.com/article/202607/76096) (BitSummit PUNCH 试玩报道) |
| 外观 | 黑色版本曾在中国深圳核聚变 G-Fusion Game Fest (2026-06-28~29) 展出。大型框体计划用于有需求的场地（无详情） | Fami通、4Gamer |
| 铺设·支付 | 餐饮店门口·商场广场·影院大厅等。中国采用微信支付·支付宝预付款，价格未定。海外正寻找本地合作伙伴，日本铺开未定 | 4Gamer、Game*Spark |
| 收录内容 | `Muse Dash 2` + 节奏天国风格小游戏合集 | Game*Spark |
| PC 版 | Game*Spark 仅写“PC (Steam/macOS) 近期预定发布”。所有报道均无发售日 | Game*Spark |
| 轨道映射 | 左 2 键 = 上轨（空中），右 2 键 = 下轨（地面）。作者评价直观。部分障碍物碰到会受伤需切换轨道躲避（与一代同结构） | [Game*Spark 2026-05-23](https://www.gamespark.jp/article/2026/05/23/166813.html) (BitSummit PUNCH, CiGA 展台) |
| 菜单操作 | 最左 = 曲目排序，中间 2 个 = 左右移动，最右 = 确认 | 同篇报道 |
| 投币方式 | 使用代币游玩 `MUSEDASH 2` 或节奏模式（报道写作 `"Rythm Party"`）。试玩曲 `"BRAIN POWER"`·`"Pancake is Love"` 选最高难度游玩时**封面曲绘变成了动画** | 同篇报道 |
| 价格·档期（5月当时） | 价格未定，大概率像一代一样买断 + 后续 DLC。目标 2026 年底发售但可能推迟至 2027 年 1~2 月。主力为移动端·PC，街机先在中国铺设。如无大改机台保持现设计 | 同篇报道（开发商采访） |
| PC 最低配置 | Windows 10/11 64 位、Core i5-9400、8GB 内存、GTX 1050 Ti、3GB 以上存储。macOS 也有最低配置（10.14, 8GB）。未列推荐配置。平台含 iOS·Android·Windows·macOS·街机，发行平台 App Store·Google Play·Steam | [Namuwiki](https://namu.wiki/w/Muse%20Dash%202)（维基人人可改，需以商店页为准再核实） |
| 展会日程 | 2026-05 BitSummit PUNCH、08 釜山独立游戏节、11 Amusement Expo·G-STAR、**12 月 AGF 2026 (预定)**。下一次新情报窗口 | Namuwiki |

**机台体积直观对比 (2026-11-23，亲自验算 AI 汇总数据)**

机台尺寸 (40×40×52cm) 来自 Game*Spark 原文；作为参照的一般 ATX 中塔机箱（宽约 21~23、深约 42~47、高约 45~49cm）属于常见经验区间无固定出处。下表数值按这两项前提计算：

| 项目 | PeroPero PUNCH! | 中塔机箱（假定约 22×45×47cm） | 对比 |
|---|---|---|---|
| 宽度 | 40cm | 约 22cm | 约 2 台并排中塔的宽度（2 台并排约 44cm） |
| 进深 | 40cm | 约 45cm | 反而短了约 5cm |
| 高度 | 52cm | 约 47cm | 高出约 5cm |
| 体积（按长方体） | 约 83L (40×40×52 = 83,200cm³) | 约 46~47L | 约 1.8 倍。若顶部收窄，实际视觉体积更小 |

- 一句话总结：“两台中塔机箱并排的宽度，差不多的进深，只是个头稍微高一点的盒子”。是可以放上桌面的体积，和街机厅大型框体完全不是一回事。
- 原 AI 总结里的“16 寸笔记本宽”“27 寸显示器支架高”“比双舱海景房机箱宽 10cm”等比喻没有出处数据，故未写进文档。同总结里的 SVG 示意图也未收录（尺寸数值与上表相同）。

**对模组有直接影响的：4Gamer 采访中的 3 项谱面改动**

- **会变形（曲线）的长按音符**：按住即可完成，主要出现在高难度中。发售后确认一代的长按转换与判定表（`m_TimeNodeOrders`、`isPerfectNode`) 假设是否还适用。第 4 章转储先看长按音符数据字段是否多了路径·曲线信息。
- **传送门 + 分支谱面**：踩到谱面途中的传送门会分岔到隐藏的另一条谱面路径。**这是最可能动摇分难度 BMS 注入与宿主曲地图替换设计的候选项**。如果同一首曲子拥有多条分岔谱面，`BmsChartSet`（每难度 1 个 BMS）和 `GetMusicDataFromStageInfo` 替换假设就会失效。
- **新计分体系**：仅提到是“三大改动之一”，无详情。移植准度计算、记录合并（`PlayRecordMerge`）和结算界面（第 6 章第 5 步）时不用一代公式，直接实测。
- **操作依然是点击与长按**：制作人称“变复杂的是视觉而不是操作”。认为输入方式大改的概率较低（这句话也可能针对街机版，仅作假设保留）。
- 小游戏大概率是独立于曲库的单独场景（与 E 项相同处理）。多人联机计划登录手机与 PC 并有丢道具模式，街机对战也在考虑中。还提到主机版可能性（专用控制器），但商业化未定。

**AI 汇总表中未在原文证实的内容（不采信）**

- “家用端更有可能推出外置专用控制器”的解读：Fami通只写了街机机台“使用专用实体按键控制器游玩”，原文并无家用发售预期。4Gamer 也只是提到主机版可能性与专用控制器，并未敲定。
- 汇总表写成“2026 年 11 月展会报告与开发者采访”的合并标注：实际上是 11 月 (Game*Spark)、7 月 (Fami通)、5 月 (4Gamer) 三篇不同时期的文章。
- 小游戏名称：11 月 Game*Spark 写“节奏天国风格小游戏”，5 月 Game*Spark 写 `"Rythm Party"`（原文如此，可能是拼写失误），Namuwiki 写“节奏派对”。官方译名未定，不要按名称搜索或识别。
- 二次 AI 汇总表中的“4 个大圆按钮一字排开、带独立按钮 LED”“猫耳顶饰·LED 眼睛·扬声器格栅”“运行 Steam 版底层构建的迷你街机 (Arcade Heroes)”：在我们读过的原文里均未找到。11 月 Game*Spark 无按钮排布细节，5 月 Game*Spark 未提 LED 与轴体种类，Arcade Heroes 也只写了“迷你街机框体”，没提规格、按键或音符改动。外观描写（猫耳等）可能来自 Fami通或 11 月 Game*Spark 的图注，本次未核对。
- 5 月 Game*Spark 的“年底发售，推迟则 2027 年 1~2 月”是 5 月时的信息，G-STAR 现场消息（目标 2027 年夏）更新。两者冲突，因此发售日以 Steam 商店页为准。
- 这些机台信息本身不直接用于模组实现。有价值的是维持双轨结构（一代知识可延续）、PC 配置，以及移动端·macOS 并行发售计划（Android 移植按既定方针仍在 PC 完成后进行）。

**G. AGF 2026 首日现场反馈与工作人员对话情报 (2026-12-04，DCInside 转述，未核实)**

- **试玩构建·系统无变化**：现场人员（推测为美术设计）口述，AGF 2026 试玩版相比 8 月 BIC 试玩版在数据与系统上没有变化，连被称为 AGF 新曲的曲子也是 BIC 试玩版里就有的配置。
- **发售前最后一次韩国展**：本次 AGF 是发售前最后一次韩国展会，发售后是否开快闪店还在讨论。
- **一代·二代开发部门拆分**：据称一代与二代开发部门已分开独立运营。要做好二代代码库并非简单扩展一代而是结构大改的准备，发售后用 `RetargetScanner` 结果确认真实改动幅度。
- **剧情上线时机未定**：尚未决定是否沿用现有 Lofter 设定，也未确定正式发售时的剧情体量计划，据称正式发售时游戏内剧情可能先空着、靠后续更新补上。（从模组角度看，发售初期剧情解锁干扰可能很少，但需留意后续更新可能新增场景与 UI。）

**H. AGF 2026 实地探访确认 (2026-12-05，亲自到场，含现场口述，试玩版为准)**

- **无 Live2D，仅用 Spine。** 这直接回答了试玩检查清单第 1 章的核心问题。已据此更正一代仓库 `MUSE_DASH_2_SPECULATIVE_GUIDE.md` 中“Live2D 专辑封面”的假设。
- **口述称专辑封面混用了 Spine 与 3D。** 这是二代新增结构，列为 B 类新类型候选。Spine 部分扩展复用一代皮肤注入（提前移植的 `Spine/` 逻辑），3D 部分待发售后看清对象构成再定方案（第 3 章“专辑封面构成”条目）。
- G 中的首日传闻在本次探访中尚未单独验证，确认后随时补充于此。

**I. 官网事前预约 (2026-12-05，亲自核查官网页面)**

- [官网 md2.peropero.net](https://md2.peropero.net/en/) 底部有 **Steam 愿望单**与**事前预约 (Pre-register Now)** 按钮。页面内部按钮名称为中文“立即预约”，运营主体标注为广州公司（广州呸喽呸喽科技有限公司）。预约弹窗要填什么（如中国手机号等）未点开故不清楚。预约需填写个人信息，由用户自行操作。
- **累计预约人数 ("Total City Entrants") 阶段奖励**：1 人称号 `"If without you / Watashi"`，114,514 人头像框/档案 `"Aaaaahhhhhh♂"`，888,888 人资料卡 `"Wish for good luck"`，1,234,567 人 **3D 插画** `"After-School GACHA Club"`，2,333,333 人额外曲包 `"Muse City! Cheers!"`，10,000,000,000 人特别奖励 `"???"`（实质玩梗档位）。
- **模组视角**：奖励里有 **3D 插画**，与 H 中的“封面 Spine + 3D 混用”口述相吻合。发售后查看第 3 章“专辑封面构成”时，也要一并看这张 3D 插画在封面·插画查看器里是如何渲染的。另在发售后看曲库大小与 UID 范围（第 6 章第 2 步）时，留意可能混有“基础曲 + 预约曲”。
- **发售日**：官方尚未公布。5 月的 `"2026-12-25"` 报道依据是 BitSummit 赞助商名单，而 Steam 页面至今仍是 `"Coming soon"`（维持 G-STAR 现场反馈“目标 2027 年夏”的判断）。

---

## 实测记录（发售后填写的栏位）

| 项目 | 数值 | 确认日期 |
|---|---|---|
| Steam App ID | `4839390` | 2026-11-15 |
| Steam Build ID (`.acf` `buildid`) | | |
| Depot ID / Manifest ID | | |
| 游戏版本 (MelonLoader 日志) | | |
| Unity 版本 | | |
| 后端 (Mono / Il2Cpp) | | |
| Steam 安装文件夹名 | | |
| 工作副本路径 | `H:\muse dash 2 hwa` (预定) | |
| exe / `_Data` 文件夹名 | | |
| MelonLoader 版本 | | |
| MelonLoader 运行时文件夹 (`net6` 等) | | |
| `Game Developer` / `Game Name` | | |
| 游戏程序集列表 | | |
| 反作弊 / 服务器校验范围 | | |
| Steam DRM / 离线化 (Goldberg / Steamless / Hook) | | |
| 存档位置 | | |
| 专辑封面构成 (Spine / 3D / Live2D) | 试玩版：Spine + 3D 混用，无 Live2D（AGF 现场口述，正式版需再确认） | 2026-12-05 |
| 较一代消失 / 新增的类型数 | | |
| 重定位：Hook 原样 / 总数，API 问题数 | | |
