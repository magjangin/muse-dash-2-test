[한국어](MD2_PLAYBOOK.md) · [English](MD2_PLAYBOOK.en.md) · [日本語](MD2_PLAYBOOK.ja.md) · [简体中文](MD2_PLAYBOOK.zh-CN.md)

> 本文档为韩语原版的翻译。

# Muse Dash 2 探索与实现操作手册

如果说[检查清单](MD2_LAUNCH_CHECKLIST.zh-CN.md)解决的是“不要漏掉什么”，那么本文档解决的就是“**如何快速决策、快速制作、快速验证**”。
> **2026-12-08 结构变更**：本仓库不构建模组 DLL。模组构建和实机验证在仓库 A (`muse dash 2 wrapper`) 和 B (`muse dash 2 detour`) 进行。下文提到的 `CallProbe`、`PatchInstaller`、`PatchHealthCheck` 位于已删除的模组骨架（提交 `8ce112a`）中，只有移入课题仓库后才完全适用（因基于 Harmony，不适用于仓库 B 方案）。

核心只有三点：

1. **用报告拆分工作。** 手翻转储之前先跑一遍 `RetargetScanner check`，一次看完一代 198 个 Hook 与 482 条游戏 API 引用的状态。
2. **不重编译直接观察。** 把候选方法写进 `UserData/CallProbe.txt`，只重启游戏就能看调用顺序与参数。
3. **预先为每个功能定好“确认信号”。** 没定好看到什么算完成，同一功能就会反复看好多遍。

> [!IMPORTANT]
> **工作优先级铁律（PC 模组完成优先）**：Android Frida Gadget 适配必须在 **PC 模组（基于 MelonLoader）先开发完成并实机验证通过之后** 再尝试。开发途中不因移动端移植打断节奏，全力确保 PC 模组跑通。提交·推送·合并·分支清理不受本铁律约束，只要用户要求就随时执行 (2026-11-15 变更)。

---

## 1. 首日流程与时间上限

| 阶段 | 上限 | 结束标准 | 超时则 |
|---|---|---|---|
| 副本·版本记录·侦察 | 20分钟 | 检查清单第 2·3 章栏位填满 | — |
| MelonLoader 安装·首次运行 | 30分钟 | 生成 `Il2CppAssemblies`，日志出现 `Game Name` | 第 3 章决策表 `"MelonLoader"` |
| 转储 + 重定位报告 | 15分钟 | 生成 `scratch/retarget-report.md` | — |
| 骨架首次启动 | 15分钟 | 日志三行（检查清单第 5 章） | 核对 csproj 运行时文件夹·`MelonGame` |
| 报告分类 | 30分钟 | 按功能分为“未变 / 仅改名 / 重分析”（第 2 章） | — |
| 安全阀（存档·拦截联网） | 2小时 | 第 6 章确认信号 | **维持禁止游玩自制曲** |
| 曲库 → 谱面注入 → 虚拟曲 | 每功能 2小时 | 第 6 章确认信号 | 搁置该功能，转下一个 |

某个功能超时就别死磕，写进搁置列表跳下一个。一代绝大多数死胡同，都是想着“再试一点”结果在比根因更晚的地方修补 (一代 `AGENTS.md` 第 5 章)。

---

## 2. 如何阅读重定位报告

```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

`docs/md1-retarget/` 中放着从一代最新 `v0.17.11` 发布版 DLL 提取的列表（2026-12-03 在一代 6.7.0 上自测确认静态 Hook 196/196·API 482/482 “未变”，运行时目标 2 项）。涵盖 `v0.17.x` 的离线网络重试拦截 (`Private_SendRequest`)、购买时间绕过 (`GetEarliestPurchaseUnixTime`)、跳过 Ready-Go 同步 (`OnStageStart`)、存档净化 (`DataManager.Save`)、`Bad Apple!!` 材质覆盖 (`ReplaceBadApple`) 等全部内容。若继续修改了一代模组，请用第 7 章命令重新提取。

| 报告状态 | 含义 | 做法 | 预计耗时 |
|---|---|---|---|
| 未变 (`그대로`) | 同类型同方法、签名也相同 | 原样搬运一代补丁文件。不过**行为仍可能变化**，按第 6 章信号核实 | 分钟级 |
| 签名变更 (`시그니처 변경`) | 方法还在，但返回值·参数·是否 static 变了 | 按新签名改补丁参数（`__0`、注入名、`__instance`、`__result`） | 10~30分钟 |
| 重载不匹配 (`오버로드 불일치`) | 指定了参数类型但没有该重载 | 按线索栏真实重载修改 `new Type[]` | 10分钟 |
| 有歧义 (`모호`) | 未指定参数但同名方法不止一个 | 从线索栏挑出与一代签名一致的那个并明写参数 | 10分钟 |
| 移至父类 (`부모 클래스로 이동`) | 仅声明在父类上。**Harmony 无法挂在子类上** | 挂到父类再用 `__instance` 类型过滤（其他子类也会进来） | 30分钟 |
| 无此方法 + 相近名称 (`메서드 없음 + 비슷한 이름`) | 可能只是改名 | 把候选放进 `CallProbe.txt` 确认是否与一代同一时机被调用 | 30分钟 |
| 无此类型 + 同名类型 (`타입 없음 + 같은 이름 타입`) | 仅命名空间移动 | 只改 `using`，成员列重跑一次 | 分钟级 |
| 无线索 (`단서 없음`) | 结构变了 | **重分析目标。** 用第 4 章循环从头看 | 每功能上限 2小时 |
| 运行时目标补丁 (`런타임 대상 패치`) | 因 `TargetMethods` 无法静态检查（2 个：一代 `PnlVictoryLoggingPatch`, `PnlBattle_MusicProgressSetter_Patch`） | 搬运后看日志确认 | — |

**报告看不见的东西**（因此哪怕显示“未变”也不能大意）：
- 一代 `ModReflection`·包装器里**以字符串写的成员名**（对照一代 6.7.0 时约 50 个）。不是编译期引用，不留在元数据里。
- GameObject·预制体·动画名、场景层级（`"BGM"`、`"TxtArtist"`、`"SldHp"` 等）。只能从日志或 UnityExplorer 里看。
- 名称相同但**含义已变**的成员。如一代 `musicIndex` vs `listIndex` 那种数值凑巧对上后来才分叉的情况。

**规模判断**：如果报告摘要中 🔴 UI 层（一代 Hook 列表风险分级）Hook 大多显示“无此类型 / 无线索”，说明二代 UI 已重构。那周先把 UI 功能（标签图标、选曲界面文本、结算横幅）整体延后，只移植数据层（曲库、谱面、准度）。

一代补丁类具体在哪个文件，见 `docs/md1-retarget/patch-files.tsv`（基于一代 `v0.17.11` 共 139 条）。

---

## 3. 决策表

| 情况 | 决策 | 原因 |
|---|---|---|
| 有 `GameAssembly.dll` | Il2Cpp 路线：SignatureDumper → RetargetScanner → 方法体用 Cpp2IL ISIL | 与一代相同 |
| 只有 `Managed/Assembly-CSharp.dll` | Mono 路线：`ilspycmd -p -o Decompiled "<…>/Managed/Assembly-CSharp.dll"` 直接看方法体。RetargetScanner 基于 `Il2Cpp…` 命名体系无法直接用 → 用 `rg` 对照转储 | 能看到方法体比日志反推快 |
| MelonLoader 起不来 (Il2Cpp) | 最新稳定版 → 最新 nightly 依次试。Unity 6 系列直接跳过 0.7.3 | In Falsus Demo 前车之鉴（0.8.0 CI 未跟上 Unity 6000.3 API 变更） |
| MelonLoader 起不来 (Mono, `TypeLoadException`/`MissingMethodException`) | 被裁剪的 BCL → 从同 Unity LTS 分支供体移植 | 全局记忆“被裁剪 Mono 游戏崩溃” |
| 有反作弊 / 成绩受服务器校验 | 仅在离线专用副本工作，把拦截联网发送排功能第一位 | 唯一会影响他人·账号的路径 |
| 独立副本离了 Steam 打不开 / 强拉 Steam 客户端 | 按 **Goldberg Emulator → Steamless → 本地 Steam API Hooking** 顺序处理（原文件备份 `.bak`，禁动正版 Steam 安装） | 第一步靠替换 `steam_api64.dll` + `steam_settings/` 往往就能解决；只有加了 SteamStub 壳才需要 Steamless 脱壳 |
| 用了 Goldberg·Steamless 后游戏内仍有 DLC·所有权校验循环/锁定 | 在转储里找一代 `OfflineCustomSandbox` 模式 (`SteamApps.BIsDlcInstalled`, `SteamManager.DLCVerify`) 用模组本地 Hook 补齐 | 应对仅靠 Steam API 模拟解不开的游戏内部自检标志。务必切断在线榜单和云存档测试 |
| 某个补丁把游戏卡死 | 只摘掉那个类重启。从 `PatchInstaller` 日志留下的最后一个名字查起 | 一代：JIT 失败的 Prefix 会把原函数也拦死 |
| 版本变动导致补丁缺少数成员 | 利用 `PatchInstaller` 多重补丁部分生效特性。补丁体里调用游戏成员拆到辅助方法并用 `try/catch` 包住（Prefix catch 务必 `return true`） | `PatchInstaller` 只预校验补丁本身，抓不到内部辅助/lambda 的 JIT 失败 |
| 玩宿主曲没有的难度时 NRE/卡死 | 在 `StageBattleComponent.GetMusicDataFromStageInfo` 里只把宿主谱面资源名换成存在的难度 | 一代：选 0-4 Master 开局因缺谱面资源卡紫屏 |
| 编译器生成的 lambda (`_b__...`) 消失 | 采用动态目标 (`TargetMethods`) 搜索 + 静态目标回退结构实现 | 每次构建/编译器版本 lambda 编号都会变 |
| 没日志游戏直接闪退 | 先怀疑最后加的补丁是不是 `virtual` / `private+out` / 单行 setter | 一代 CHECKLIST 的 IL2CPP 陷阱 |
| 候选方法有好几个 | 别猜，全写进 `CallProbe.txt` 一次观察完 | 启动看一次比翻转储快 |
| 标题·文本在屏幕上对不上 | 别找显示组件，先找**查询函数** | 一代：在 `LongSongNameController.Refresh` 里改晚于根因位置 |

---

## 4. 移植单个功能的循环

每个功能走一轮 **查找 → 观察 → 实现 → 确认**。走完一轮就提交。

### 查找（在转储里）

```bash
rg -l "SetRuntimeMusicData" Decompiled
```
```bash
rg -n "class .*Stage.*Info" Decompiled
```

按一代指南的关键词系列缩小范围（注册 `Add/Register/Init`、查询 `Get…By…/Find`、保存净化 `Save/Write/Serialize`）。没改名的话报告早就找出来了，走到这里说明名字变了。按**干同一件事的一代方法的参数类型**去搜，比按名字搜更准（例如接收 `List<MusicData>` 的方法）。

### 观察（CallProbe，免重编译）

把候选写进 `H:\muse dash 2 hwa\UserData\CallProbe.txt`（首次运行会生成示例），直接重启游戏：

```text
limit=5
Il2CppAssets.Scripts.Database.DBStageInfo::SetRuntimeMusicData
Il2CppAssets.Scripts.UI.Panels.PnlStage::*
```

```bash
grep -E "\[CallProbe\]|\[Scene\]" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

- `#编号` 是全局调用序号，`f编号` 是 Unity 帧号。像“选完曲到战斗场景加载前”这种节点靠 `[Scene] 로드` 行和序号划分。
- 每次切换场景会打印一行 `[CallProbe] 요약(…)`，汇总期间被调用的目标及次数。用通配符挂上后只看这行，就能筛出“这个界面真正用到的函数”。
- 字符串·数字·enum 参数按值打印，游戏对象只打类型名。要看对象内部就另外写该功能专用的 Postfix，但也只打印数量和摘要。
- `Type::*` 会跳过 virtual·ref/out·泛型。需要它们就手写全名（会留警告）。
- 2026-10-27 已在一代 6.7.0 配合一代模组（126 个补丁）实测：`WelcomeSelect::*` 挂上 26 个目标，正常打印调用顺序 `AdjustWelcomeUI → OnEnable → Start → OnDisable` 与 `Loading` 场景前汇总行，进菜单 (`UISystem_PC`) 全程无崩溃。**当时测试没有带参方法被调用，参数值打印尚待确认。** 首次使用时先找一个带参目标验证。

### 实现

1. 在 `patch-files.tsv` 找到一代文件复制到 `muse dash 2 test/Patches/…`，并将 namespace 改为 `muse_dash_2_test`。
2. 按报告线索修正目标与参数。
3. 操作游戏成员的代码拆到独立辅助方法，在补丁体调用处用 `try/catch` 包裹（Prefix 的 catch 务必 `return true`）。`PatchInstaller` 只预检补丁方法自身的 JIT。
4. 若代码里有用字符串写的成员名，核对转储。

### 确认

```bash
dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"
```

（若为仓库 B 则在各自仓库目录运行 `"muse dash 2 detour/muse dash 2 detour.csproj"`）

1. `[AutoDeploy] Successfully deployed` 行
2. 游戏日志 `[PatchInstaller] 패치 클래스 N개를 적용했습니다.` — 确认 N 增加、且 `"제외"` 列表为空
3. `[PatchHealth] … 전부 정상`
4. 下文第 6 章中对应功能的确认信号
5. **回退路径**：不放 BMS 与专辑的曲子也要进一次战斗试试（一代 CHECKLIST 最上方项）

---

## 5. 快速读日志

```bash
grep -E "PatchInstaller|PatchHealth|\[Scene\]|trampoline|Exception|Error" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

| 日志里看到的内容 | 含义 |
|---|---|
| 不断重复 `During invoking native->managed trampoline` | 补丁方法正在抛异常。若是 Prefix 则连原函数也被挡住 |
| `[PatchInstaller] … 제외: X` | X 的补丁方法在当前构建编译失败（引用成员已消失） |
| `[PatchHealth] … 해석되지 않았습니다` | 找不到目标方法。应当与报告结论一致 |
| 最后一行突然截断 | 原生崩溃。先查最后加上的补丁或探针 |
| `[CallProbe] 타입을 찾지 못했습니다` | 类型全名拼错或漏了 `Il2Cpp` 前缀（照抄转储目录路径就不会错） |

---

## 6. 各功能确认信号

一代实际使用的验收标准。是否“成了”只看这张表：

| 功能（一代目标） | 确认信号 | 常见失败 → 在一代找到的原因 |
|---|---|---|
| 离线保存·DRM 绕过 (Goldberg / Steamless / 本地 Steam API Hook) | 完全退出 Steam 客户端后副本独立启动 → 进标题·菜单·本地游玩正常，无在线榜单·云请求 | 放错 `steam_api64.dll` 路径（漏进 `Plugins/x86_64/`）、漏放 `steam_appid.txt`、SteamStub 未脱壳、游戏内自检 DLC 标志残留 |
| 存档净化 (`DataManager.Save`) | 玩完自制曲后存档里**没有**假 UID（一代 `1999-`）。对比游玩前后的存档文件 | 保存路径有两套（文件 + 注册表）只拦了一边 |
| 拦截服务器发送 (`StandardNetworkRequest.SendRequest`, `PnlRank.*`) | 自制曲结算界面上榜请求日志以拦截提示收尾 | — |
| 曲库注入 (`dbMusicTag.m_AllMusicInfo`) | `GetMusicInfoFromAll("<虚拟 UID>")` 非 null（一代 `[대성공]` 日志） | 查询函数按索引而非 UID 查找 (`…ByIndex`) |
| 谱面注入 (`DBStageInfo.SetRuntimeMusicData` Postfix) | 注入音符数 = BMS 音符数，首音符时间与 BMS 一致 | 值类型字段写入丢失 (`a.b.c = x`)、漏写回列表元素 |
| 分难度谱面 (`BmsChartSet`, `info.txt`) | 切换难度标签时分别加载对应 BMS 谱面与成绩。选宿主曲没有的难度 (0-4 Master) 也能无崩溃正常进歌 | 菜单里读了 `DBBattleStage.selectedDifficulty`（必须改用 `DBMusicTag.selectedDiffTglIndex`）。宿主缺图资源时 `GetMusicDataFromStageInfo` 漏替换 |
| 文本规范化 (`TextNormalizer`) | 英文缩写（`you're`、`don't`、`it's`、`I'm`）无空格撕裂异常 | 漏了某个解析阶段 |
| 音符速度与外观 | 速度 2·3 的音符可见且准时到达判定线 | 预制体后缀（一代 `_2`/`_3`）；只改 dt 会破坏渲染 |
| 曲目标题 | 列表与底部标题显示自定义标题，**且切歌瞬间也对** | 会话当前选中曲目更新晚于查询（一代 `DrawingUid`） |
| BGM 替换 | 战斗中播放自定义音频，进度条长度按自定义音频算 | 更新后多了新的 AudioSource 字段（一代 6.7.0 `m_BgmOneShotSource`）。尝试回拖 BGM 进度（解码器卡顿） |
| 准度·结算界面 | 全 Perfect 通关显示 100% | 红心·音符计分漏进分子或分母 |
| 强制 Perfect | 判定全为 Perfect **且长按一直保持到尾部** | 打开 `isPerfectNode` 会让长按在尾巴第一格就截断（只能提升结果码） |
| 标签 Tab·图标 | 看得到自定义标签且点开有曲目列表 | 二代 UI 最可能大改的位置。没图标曲子照样能玩，放最后 |

---

## 7. 常用命令速查

| 需求 | 命令 |
|---|---|
| 构建转储器 | `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` |
| 运行转储 | 检查清单第 4 章 |
| 与一代比对类型 | PowerShell 中 `& .\scripts\compare_dumps.ps1 -Detail` |
| 重定位报告 | 第 2 章最上方 |
| 重新提取一代列表（改了一代模组后） | `RetargetScanner extract "H:\muse dash hwa\Mods\muse-dash-custom-chart.dll" "H:\muse dash hwa\MelonLoader\Il2CppAssemblies" docs/md1-retarget` |
| 构建并部署模组 | 在课题仓库中 `dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"` 或 `"muse dash 2 detour/muse dash 2 detour.csproj"` |
| 更新审计 | `UpdateAuditor audit "<课题仓库>" update/<名称>` ([评分标准表](MD2_ASSIGNMENT_RUBRIC.zh-CN.md) 第 1 章) |
| 无二代纯编译 | 加上 `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true` |
| 方法体 (ISIL) | 检查清单第 4 章 Cpp2IL |
| 单个函数伪代码 | `H:\source\repos\rea-hwa\tools\pe_slice.py --dll "<GameAssembly.dll>" --rva <RVA> --out <切片.dll>` → REA `open_binary` (ghidra) → `procedure_pseudo_code`。RVA 用 `ilspycmd -t <类型>` 从 `cpp2il_out` 查 |

---

## 8. 二代专属点子与附加功能候选

发售后待核心自制谱与保存功能稳定下来再评估的二代专属点子 (2026-12-07 记录)。

- **隐藏左上角 6 颗心 HUD + 还原一代风格 `250` 血条**：隐藏二代战斗 HUD 左上角 6 颗心容器 (`SetActive(false)` 或 `CanvasGroup.alpha = 0`)，并在角色头顶显示一代风格的绿色血条 + `250` 数字浮层。
  - 内部逻辑选项：(A) 用 Harmony 接管受伤·回血·死亡判定，按真实 `HP = 250` 体系运转（含按角色最大心数等比缩放 `200/250/300` 可选项），(B) 保留游戏原本的心数判定，只把剩余心数比例折算为 `0~250` 显示。
- **在隐藏的上方心位显示 `made in 화영왕` 签名徽章**：原样复用 6 颗心容器的 `RectTransform` 位置与锚点，放上 `made in 화영왕` 文本（游戏内置韩文字体）或透明 PNG 徽章（与 `tag_icon.png` 相同的内置资源 + 外部替换结构）。
- **一代角色移植**：Spine 覆盖外观 → 动画映射与语音 → 独立槽位与技能复现三步策略。详细分析见 [MD2_MD1_CHARACTER_PORTING.zh-CN.md](MD2_MD1_CHARACTER_PORTING.zh-CN.md)。
- 以上 HUD 与定制功能全部设计为可在 `ModConfig` 中逐项开关。
