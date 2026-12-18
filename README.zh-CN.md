[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# muse dash 2 test

这是 Muse Dash 2（喵斯快跑2）（目标于 2027 年夏季发售 — 来自 G-STAR 2026 现场消息，Steam 尚未标注）自制谱面模组课题的**审计工具与共享逻辑源仓库**。
**本仓库不构建模组 DLL**（2026-12-08）。模组本体由两个课题仓库以不同方式实现相同功能。

| 仓库 | 方式 | 模组 DLL |
|---|---|---|
| A [`muse dash 2 wrapper`](../muse%20dash%202%20wrapper) | 强制转换 / 双重包装（Harmony + 互操作包装） | `muse dash 2 test.dll` |
| B [`muse dash 2 detour`](../muse%20dash%202%20detour) | Detour / 跳板（不对游戏函数使用 Harmony） | `muse dash 2 detour.dll` |

本仓库包含用于审计这些更新的 `UpdateAuditor`、两个仓库共同使用的与游戏无关的纯逻辑及逻辑测试、二代的探索工具，以及发售日检查清单、操作手册和评分标准表。

**当前状态（2026-12-08）**
- 模组骨架（`MainMod`、`PatchInstaller`·`PatchHealthCheck`·`CallProbe`、模组 `v0.0.2` 的 csproj）已删除，最后存在于提交 `8ce112a` 中。
- Release 与标签：无。需要发布的模组在两个课题仓库中。
- 一代中与游戏无关的纯逻辑（BMS 解析器、info.txt 解析器、文本规范化、记录合并规则等）及 293 个逻辑测试已完成预先移植和审计加固（见下方“结构”）。两个课题仓库通过 `scripts/sync-shared-logic.ps1` 原样拉取。
- 一代的 Hook·API 列表（`docs/md1-retarget/`）已基于一代最新 v0.12.1+ 发布版 DLL 重新提取（静态 Hook 167 个、运行时动态目标 2 个、游戏 API 引用 428 个、补丁类 126 个）。与一代 6.7.0 程序集比对，确认 100%“未变化”。

**发售日要做的事，只需按 [docs-zh-CN/MD2_LAUNCH_CHECKLIST.md](docs-zh-CN/MD2_LAUNCH_CHECKLIST.md) 从上往下执行即可。**
快速决策、实现与确认的方法（阅读报告、决策表、各功能的确认信号）见 [docs-zh-CN/MD2_PLAYBOOK.md](docs-zh-CN/MD2_PLAYBOOK.md)。

## 结构

| 路径 | 内容 |
|---|---|
| `SignatureDumper/` | 从一代移植的 Il2Cpp 签名转储工具（独立控制台，System.Reflection，net472;net8.0）。仅将默认输入路径改为二代用 |
| `RetargetScanner/` | 从一代模组 DLL 中提取 Hook 目标和游戏 API 引用（`extract`），并与其他构建比对（`check`）的独立控制台。输出按状态分类的报告以及“可能移到了哪里”的候选 |
| `UpdateAuditor/` | 按评分标准表中可机械判定的部分（评分前检查、标准 6、三个数字、标准 2·4·7 的参考信号）审计课题仓库的更新分支，并撰写结果表草稿的独立控制台。测试位于 `UpdateAuditor.Tests/`（16 个） |
| `scripts/` | 从一代移植的 PowerShell 探索脚本 + 新编写的 `compare_dumps.ps1` |
| `muse dash 2 test/Bms/`、`Hwa/`、`Spine/`、`Core/` | 两个课题仓库拉取的共享逻辑源码（本仓库中只放源码，不含 csproj）。包括从一代移植的与游戏无关的纯逻辑，以及 `ModLogger`·`ModConfig` 这类依赖游戏的公共文件。含 BMS·WAV 解析器、按难度划分的谱面（`BmsChartSet`）、长按·连打配对、info.txt 解析器（`HwaManifestLoader`）、皮肤文件夹规则、`TextNormalizer`、`PlayRecordMerge`、`ChartFingerprint`（仅文件指纹）、`GameVersionCheck`（验证版本未定 `0.0.0`）等 |
| `muse dash 2 test.LogicTests/` | 上述纯逻辑的测试（293 个）。无需游戏即可运行 |
| `docs/` | 发售准备检查清单、操作手册，以及 PC 版模组完成后再看的 Android 移植指南（`MD2_ANDROID_PORT_GUIDE.md`） |
| `docs/md1-retarget/` | 从一代最新 v0.12.1+ 提取的 `hooks.tsv`（169 条）·`api-refs.tsv`（428 条）·`patch-files.tsv`（补丁类→一代文件 126 个） |
| `reference/md1-6.7.0-signatures/` | 一代 6.7.0 签名的固定快照（仅本地，不纳入 git）。作为与二代转储比较的基准 |
| `Decompiled/`、`scratch/` | 二代转储与临时输出（仅本地，不纳入 git） |

## 探索脚本

默认路径均为 `H:\muse dash 2 hwa`（发售后确定的工作副本）。路径不同时，只需修改 `param` 默认值或最上方的变量。

| 脚本 | 作用 | 二代注意事项 |
|---|---|---|
| `compare_dumps.ps1` | 按类型文件比较两个转储文件夹（消失 / 新增 / 共有；加 `-Detail` 时显示签名行差异） | 默认比较基准为 `reference/md1-6.7.0-signatures`。程序集名称改变时使用 `-IgnoreAssembly` |
| `list_il2cpp_assemblies.ps1` | 列出 `Il2CppAssemblies` 文件夹中的 DLL | 直接使用 |
| `test_types.ps1` | 检查 `Assembly-CSharp.dll` 的 `GetTypes()` 能否成功，失败时输出 LoaderExceptions | 直接使用 |
| `extract_names_from_dll.ps1` | 从 DLL 字节中提取 `Il2Cpp*`/`UnityEngine.*` 名称字符串 | 直接使用 |
| `find_account_save_types.ps1`、`find_record_types.ps1`、`find_progress_types.ps1`、`inspect_datamanager.ps1`、`inspect_record_saving.ps1`、`inspect_ivariable.ps1` | 通过反射查找与存档、记录、进度相关的类型并输出其成员 | 这些是**写死了一代类型名的示例**（`AccountGameDatas`、`SavedSongResult` 等）。请参照二代转储修改搜索词后再使用 |
| `filter_dump.ps1`、`list_all_types.ps1`、`search_members.ps1`、`list_matched_types.ps1` | 筛选查看当前文件夹中的 `HwaTypesDump.txt`（`[Type]`/`[Field]` 行格式的文本）（`list_matched_types.ps1` 筛选 `search_members_output.txt` 中的 `Type:` 行） | 生成该文本的一代运行时转储工具已不存在。仅在有相同格式的文本时才能使用 |

## RetargetScanner 与 CallProbe

```bash
dotnet build RetargetScanner/RetargetScanner.csproj
```
```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

- 状态：未变化 / 签名变更 / 重载不匹配 / 有歧义 / 移至父类 / 无此方法 / 无此类型。判定规则与 Harmony 相同（仅限直接声明在该类型上的成员）。
- 无法检测的内容：以字符串形式书写的成员名（一代的 `ModReflection`）、GameObject·资源名称，以及名称相同但含义已改变的成员。
- CallProbe（已删除，存在于提交 `8ce112a` 中 — 以下为移到课题仓库使用时的说明）：在游戏文件夹的 `UserData/CallProbe.txt` 中写入 `FullTypeName::Method`（或 `::*`）并重启游戏，`[CallProbe]` 日志中会留下调用顺序、参数以及每个场景的调用次数汇总。无需重新构建模组。如果文件不存在，首次运行时会生成示例，且不挂接任何内容。

## 未移植的内容

- 使用游戏类型的功能代码（`Patches/`、`HwaResourceManager`、`CustomRecordStore` 等）：确认二代类型后按功能逐个移植。纯逻辑中与游戏绑定的部分也已排除：`ChartFingerprint.ForUid`（依赖 `HwaResourceManager`）、`CustomRecordStore.Serialization`（主体依赖游戏的 partial）、`CustomContentIds`（以一代 UID 格式 `1999-N` 为前提）、`EmbeddedResource`（需要内嵌资源）、偏移 Hook 测试（依赖 `OffsetHookPatches`）。
- `reset_progress.bat`：专用于一代存档与注册表，在弄清二代存档位置之前使用很危险。
- `_complexity_analyze.py`：这是模组代码质量工具，而非游戏探索工具（一代路径写死）。
- 一代的 `docs/`：仅通过链接引用（文档中的链接指向一代源文件）。

## 构建

本仓库不包含模组构建（见两个课题仓库 `AGENTS.md` 第 2 章）。审计工具：

```bash
dotnet build UpdateAuditor/UpdateAuditor.csproj
```
```bash
"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "H:\source\repos\muse dash 2 wrapper" update/<名称> --instruction "<指示>" --out scratch/audit-A.md
```

退出码：0 通过（自动检查范围内）· 1 错误 · 2 评分前检查未通过 · 3 标准 6 未通过。详细行为见 [docs/handover/build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md) 第 4 章，评分流程见 [docs-zh-CN/MD2_ASSIGNMENT_RUBRIC.md](docs-zh-CN/MD2_ASSIGNMENT_RUBRIC.md)。

审计工具测试：

```bash
dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj
```

逻辑测试（无需游戏路径；传入名称的一部分作为参数，则只运行这些测试）：

```bash
dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"
```
