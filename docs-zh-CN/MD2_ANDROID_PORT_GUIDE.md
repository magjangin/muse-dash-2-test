[한국어](../docs/MD2_ANDROID_PORT_GUIDE.md) · [English](../docs-en/MD2_ANDROID_PORT_GUIDE.md) · [日本語](../docs-ja/MD2_ANDROID_PORT_GUIDE.md) · [简体中文](MD2_ANDROID_PORT_GUIDE.md)

> 本文档为韩语原版的翻译。

# Android 移植指南 (Frida Gadget)

> **本文档在 PC 版模组开发完成并完成实机验证之后再查看。** ([AGENTS.md](../AGENTS.md) “PC 模组优先原则”)
> 二代 Android 版目前没有任何已确认的信息。是否发售、引擎、后端一概未知。以下方法均在 **一代 Android 6.8.0 真机上实测确认**，是否适用于二代届时再核实。

一代 Android 模组是用 **Frida Gadget + TypeScript (`frida-il2cpp-bridge`)** 重写 PC 版模组（C# · Harmony）而成。本文档只收录其中二代也能复用的经验；与一代游戏绑定的 RVA 与 Hook 表已刻意删去。

## 1. 详细文档（一代公开仓库）

| 文档 | 内容 |
|---|---|
| [modder_guide_frida_gadget.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_guide_frida_gadget.md) | 为什么选 Gadget、克隆包、script 模式与热重载、bridge、Scoped Storage 应对 |
| [BUILD_CLONE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/BUILD_CLONE.md) | 手动制作克隆 APK 的步骤（apktool → manifest → smali → Gadget → 签名 → OBB） |
| [modder_cookbook_step_by_step.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_cookbook_step_by_step.md) | 从连接设备到部署的分步指南、将 5 种 Harmony 模式迁移到 Frida 的代码 |
| [modder_study_roadmap_cs_to_ts.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_study_roadmap_cs_to_ts.md) | 面向 C# 模组作者：值/引用类型、阅读 `dump.cs`、ARM64 调用约定、Harmony↔Frida 1:1 对照表 |
| [ARCHITECTURE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/ARCHITECTURE.md) | 一代 Android 模组源码结构与 Hook 位置 |
| [install/install.ps1](https://github.com/magjangin/muse-dash-phone/blob/main/install/install.ps1) | 利用设备上的正版 APK 自动制作克隆版的脚本（二代需替换包名与 OBB 名） |

一代仓库的私人原版（`H:\source\repos\com.prpr.musedash_v6.8.0-unity-android`）`AGENTS.md` 第 5 章 Dead Ends 中还有按日期记录的更多踩坑过程。

## 2. 发售后首先检查的项目

1. **是否有 Android 版、架构是什么**：用 `adb shell pm path <包名>` 导出 APK，若 `lib/arm64-v8a/` 下有 `libil2cpp.so` 则为 IL2CPP。若有 `libmono*.so` / `assets/bin/Data/Managed/*.dll` 则为 Mono，需另寻方案而非本文档的 bridge 路线。
2. **元数据转储**：`assets/bin/Data/Managed/Metadata/global-metadata.dat` + `libil2cpp.so` → Il2CppDumper → `dump.cs` · `script.json`。若元数据已加密就会卡在这里（一代为明文）。
3. **名称是否与 PC 版一致**：将转储中的类型/方法名与 PC 二代转储 (`Decompiled/`) 对照。一代 PC 与 Android 的 C# 名称几乎相同，能直接按名字找到 PC Hook。但存在**Android 端被裁剪掉的方法**（如 `AudioSettings.get_outputSampleRate`、`Skeleton.get_Skin`），此时直接读取字段。
4. **检查值类型**：一代 Android 中 `MusicData` 等是 struct。`List` 里的 struct 以值形式嵌在数组中，像 PC 那样原地改对象无效，必须新建数组替换回去。
5. **正版应用保护机制**：`allowBackup`、自签名校验、反作弊库、服务器端作弊标记。一代没有应用自签名校验，实际风险在于服务器标记。**切勿用正式账号上传修改后的成绩。**

## 3. 基本结构（在一代跑通的方案）

- **克隆包**：保留正版不动，单独安装一个包名改为 `<原包名>.mod` 的副本。直接重签名覆盖正版会清空数据。修改清单中的 `package`、所有 `android:authorities`、应用专用 permission、`taskAffinity`、深链 host，而**类名保持不变**。
- **加载 Gadget**：在 `UnityPlayerActivity.onCreate` 最前面加入 `System.loadLibrary("frida-gadget")`。配合 `lib/arm64-v8a/libfrida-gadget.so` + `libfrida-gadget.config.so`。
- **script 模式**：配置 `interaction.type = "script"`，`path` 设为 `files/mod.js`，`on_change: "reload"`。无需连 PC 即可启动，只需 `adb push` 就会立刻热重载。`listen` 模式在 PC 会话结束后 Hook 也会失效，不适合常驻模组。
- **TS 工程**：`frida-compile` + `frida-il2cpp-bridge`（一代为 0.14.0）。将一个 PC 补丁类迁移为一个 TS 模块。
- **用于分发**：在 Android 11+ 上用户很难往 `Android/data` 放文件。把 `mod.js` 作为 `lib/arm64-v8a/libfrida-gadget.script.so` 打进 APK，并将配置 `path` 改为该相对路径 (`on_change: "ignore"`)，安装即可运行。

## 4. PC (Harmony) → Frida 迁移对照

| PC | Android |
|---|---|
| Postfix 修改返回值 | 在 `Interceptor.attach` 的 `onLeave` 中调用 `retval.replace` |
| Prefix `return false` | `Interceptor.replace`（不调用原函数） |
| 原函数可能抛异常的路径 | **禁止 attach。** 原函数异常无法穿过 Frida 栈帧，会导致进程 abort。应使用不调原函数的 `replace` |
| 每帧 Hook (`Update`) | 必须找到游戏真正的帧函数。一代曾误以为 `GameMusicScene.Run` 是帧函数，结果只调用一次 |
| `new Color(...)` 这类 struct | `Class.alloc().unbox()` 后给字段赋值。无参 `.new()` 会抛异常 |
| 枚举返回值 | bridge 返回的是 `ValueType` 而非纯数字 → `.field("value__").value` |
| 通过反射读写 private 字段 | 直接按转储中的字段偏移读写 |
| `File.*` (`System.IO`) | Frida `File`，或通过 `NativeFunction` 调用 libc `open`/`stat` |

## 5. 切勿再踩的坑（一代实测）

- 禁止 `Process.attachModuleObserver`：在 UnityMain 中因 linker CHECK 触发 SIGABRT。应使用 5ms `setInterval` 轮询直到看到 `libil2cpp.so`。bridge 0.14 的 `Il2Cpp.initialize` 在模块尚未加载时也会用该 API，因此要在模块可见后再调用 `Il2Cpp.perform`。
- 不要把 `il2cpp_get_corlib() != NULL` 当作初始化完成：它在初始化中途就会被填充，此时挂载会导致空指针访问和死锁。
- `Il2Cpp.perform(..., "free")`：安装完 Hook 后把脚本线程从 IL2CPP 解绑。一直挂着曾被怀疑会与 GC/锁纠缠导致卡在加载界面（未能证实）。
- 在 Hook 的 `onEnter`/`onLeave` 内部调用的函数不会触发其他 `Interceptor.replace`。替换后的计算直接写成 JS 函数调用。
- 向 `il2cpp_runtime_invoke` 传入 bool/float 值参数会损坏数值（true 变 false、scale 变 0）。带值参数的调用直接通过 bridge 触发。
- `System.Decimal` 标志位要用 `>>> 0` 转为无符号。否则负数时 `writeU32` 会抛异常导致 Hook 静默失败。
- Frida 17.24.3 的 `File.seek(n, SEEK_CUR)` 按缓冲区位置移动 → 改用 `seek(tell()+n, SEEK_SET)`。
- 禁止在脚本中调用 libc `system()`：fork 出的子进程会在 `exec` 前卡死。
- `/proc/self/cmdline` 用 `readAllText` 会在末尾 NUL 处抛异常 → 改用 `readAllBytes`。
- Gadget 不会被 `Process.findModuleByName("libfrida-gadget.so")` 查到。请通过同目录下的 `libil2cpp.so` 路径定位 lib 文件夹。
- 应用通过 Frida 创建的文件权限为 `0600`，adb 无法读取。请先用 adb 建好日志文件 (`666`) 再让应用追加写入。script 模式下 `console.log` 不会输出到 logcat。
- Unity `UI.Text` 若 `font` 为 null 则什么都不绘制 → 从场景里找到字体后调用 `set_font`。
- 通过 bridge 逐个读取 `Resources.FindObjectsOfTypeAll` 结果（1 万个以上）要耗时数百毫秒。按组件类型缩小范围再找。
- `adb`：混用两个不同客户端版本的 `adb` 会让设备变成 offline。Git Bash 中需加 `MSYS_NO_PATHCONV=1`。`adb push` 前先对目标目录执行 `mkdir -p`。
- Android 11+：只有获得“允许安装未知应用”权限的应用才能创建 `Android/obb/<其他包名>/`。打开 `.apk` 时系统安装器会校验锁定包名。

## 6. 公开仓库规则

本仓库为公开仓库。与一代一样，**绝对不要把付费 DLC / Muse Plus 解锁代码和说明放进公开版**（一代采用了仅留在私人版、从公开版剔除的同步脚本）。也不要上传游戏 APK、OBB、原生库或转储文件。
