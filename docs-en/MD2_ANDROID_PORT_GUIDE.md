[한국어](../docs/MD2_ANDROID_PORT_GUIDE.md) · [English](MD2_ANDROID_PORT_GUIDE.md) · [日本語](../docs-ja/MD2_ANDROID_PORT_GUIDE.md) · [简体中文](../docs-zh-CN/MD2_ANDROID_PORT_GUIDE.md)

> This is a translation of the Korean document.

# Android Porting Guide (Frida Gadget)

> **Read this document only after the PC mod is finished and verified in-game.** ([AGENTS.md](../AGENTS.md) "PC mod first principle")
> Nothing has been confirmed yet for the MD2 Android release. Release status, engine, and backend are all unknown. The steps below were **verified on real hardware with MD1 Android 6.8.0**, and compatibility with MD2 will be re-checked then.

The MD1 Android mod rewrote the PC mod (C# · Harmony) in **Frida Gadget + TypeScript (frida-il2cpp-bridge)**. This document collects only what is likely reusable for MD2; RVAs and hook tables tied to MD1 have been intentionally omitted.

## 1. Detailed Docs (MD1 Public Repository)

| Document | Contents |
|---|---|
| [modder_guide_frida_gadget.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_guide_frida_gadget.md) | Why Gadget, cloned package, script mode & hot-reload, bridge, Scoped Storage handling |
| [BUILD_CLONE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/BUILD_CLONE.md) | Manual clone APK build steps (apktool → manifest → smali → Gadget → signing → OBB) |
| [modder_cookbook_step_by_step.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_cookbook_step_by_step.md) | Step-by-step from device connection to deployment; code porting 5 Harmony patterns to Frida |
| [modder_study_roadmap_cs_to_ts.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_study_roadmap_cs_to_ts.md) | For C# modders: value/reference types, reading `dump.cs`, ARM64 calling convention, 1:1 Harmony↔Frida table |
| [ARCHITECTURE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/ARCHITECTURE.md) | MD1 Android mod source layout and hook locations |
| [install/install.ps1](https://github.com/magjangin/muse-dash-phone/blob/main/install/install.ps1) | Script that automatically builds a clone from the official APK on device (change package & OBB name for MD2) |

More chronological trial-and-error notes exist in Section 5 (Dead Ends) of `AGENTS.md` in the private MD1 source repo (`H:\source\repos\com.prpr.musedash_v6.8.0-unity-android`).

## 2. Check First After Release

1. **Does an Android version exist, and what is the architecture?**: Pull the APK with `adb shell pm path <package>`; if `lib/arm64-v8a/` has `libil2cpp.so`, it is IL2CPP. If `libmono*.so` / `assets/bin/Data/Managed/*.dll` are present, it is Mono — take another route instead of this document's bridge approach.
2. **Metadata dump**: `assets/bin/Data/Managed/Metadata/global-metadata.dat` + `libil2cpp.so` → Il2CppDumper → `dump.cs` · `script.json`. If metadata is encrypted, this is a blocker (it was plaintext in MD1).
3. **Do names match the PC version?**: Compare types/method names in the dump against the PC MD2 dump (`Decompiled/`). In MD1, C# names on PC and Android were nearly identical so PC hooks could be found directly by name. However, **some methods were stripped on Android** (e.g., `AudioSettings.get_outputSampleRate`, `Skeleton.get_Skin`). In those cases, read fields directly.
4. **Check value types**: On MD1 Android, types such as `MusicData` were structs. Structs inside a `List` are embedded by value in the array, so mutating objects in-place like on PC did not work; we had to allocate a new array and swap it in.
5. **Official app protections**: `allowBackup`, self-signature checks, anti-cheat libraries, server-side cheater flags. MD1 had no self-signature check; the practical risk was server flags. **Never upload modified scores on a live account.**

## 3. Core Architecture (What Worked on MD1)

- **Cloned package**: Keep the official app untouched and install a separate copy with package name `<original>.mod`. Re-signing over the official app wipes its data. Change `package`, all `android:authorities`, app-specific permissions, `taskAffinity`, and deep-link hosts in the manifest while **keeping class names intact**.
- **Gadget loading**: Place `System.loadLibrary("frida-gadget")` at the top of `UnityPlayerActivity.onCreate`. Bundle `lib/arm64-v8a/libfrida-gadget.so` + `libfrida-gadget.config.so`.
- **script mode**: Config `interaction.type = "script"`, `path` = `files/mod.js`, `on_change: "reload"`. Runs without a PC, and `adb push` reloads immediately. `listen` mode detached hooks once the PC session ended, making it unsuitable for a standing mod.
- **TS project**: `frida-compile` + `frida-il2cpp-bridge` (`0.14.0` on MD1). Ported one PC patch class to one TS module.
- **For distribution**: On Android 11+, users have trouble placing files under `Android/data`. Packaging `mod.js` inside the APK as `lib/arm64-v8a/libfrida-gadget.script.so` and pointing the config `path` to that relative path (`on_change: "ignore"`) makes it work purely by installing the APK.

## 4. PC (Harmony) → Frida Equivalents

| PC | Android |
|---|---|
| Change return value in Postfix | `retval.replace` in `Interceptor.attach` `onLeave` |
| Prefix `return false` | `Interceptor.replace` (skips calling original) |
| Path where original may throw an exception | **Never attach.** Unhandled original exceptions cannot unwind through Frida's frame and abort the process. Use `replace` without calling original |
| Per-frame hook (`Update`) | Must locate the game's true frame function. In MD1 we thought `GameMusicScene.Run` ran per frame, but it ran only once |
| Structs like `new Color(...)` | `Class.alloc().unbox()` then assign fields. `.new()` with no args throws |
| Enum return value | Bridge returns a `ValueType` rather than a raw number → `.field("value__").value` |
| Private fields via reflection | Read/write directly using field offsets from the dump |
| `File.*` (`System.IO`) | Frida `File`, or libc `open`/`stat` via `NativeFunction` |

## 5. Do Not Step On Again (Observed on MD1)

- **No `Process.attachModuleObserver`**: Triggered SIGABRT via linker CHECK in `UnityMain`. Poll with a 5ms `setInterval` until `libil2cpp.so` appears. Because bridge 0.14's `Il2Cpp.initialize` also uses this API when the module is missing, invoke `Il2Cpp.perform` only after the module is visible.
- **Do not treat `il2cpp_get_corlib() != NULL` as init complete**: It is populated mid-init. Attaching then caused null dereferences and deadlocks.
- **`Il2Cpp.perform(..., "free")`**: Detaches the script thread from IL2CPP after installing hooks. Staying attached was suspected (unconfirmed) to interact with GC/locks and freeze on the loading screen.
- Functions called inside a hook's `onEnter`/`onLeave` bypass other `Interceptor.replace` hooks. Call replacement computations directly as JS functions.
- Passing `bool`/`float` value args to `il2cpp_runtime_invoke` corrupted values (`true` became `false`, scale became `0`). Invoke value-arg methods directly through the bridge.
- Make `System.Decimal` flags unsigned with `>>> 0`. Otherwise negative signed values cause `writeU32` to throw and fail the hook silently.
- Frida 17.24.3 `File.seek(n, SEEK_CUR)` moves relative to the buffer position → use `seek(tell()+n, SEEK_SET)`.
- **No libc `system()` from scripts**: Forked child hung before `exec`.
- `/proc/self/cmdline`: `readAllText` throws at trailing NUL → use `readAllBytes`.
- Gadget does not show up in `Process.findModuleByName("libfrida-gadget.so")`. Locate the lib folder from sibling `libil2cpp.so`'s path.
- Files created by the app via Frida have mode `0600` so `adb` cannot read them. Pre-create the log file via `adb` (`666`) and let the app append. `console.log` does not appear in logcat in `script` mode.
- Unity `UI.Text` renders nothing if `font` is null → find a font in the scene and call `set_font`.
- Iterating over `Resources.FindObjectsOfTypeAll` results (10,000+) one by one via the bridge takes hundreds of milliseconds. Narrow the search by component type.
- `adb`: Mixing two `adb` client versions turns devices `offline`. In Git Bash use `MSYS_NO_PATHCONV=1`. Always `mkdir -p` the target folder before `adb push`.
- Android 11+: Only apps granted "Install unknown apps" permission can create `Android/obb/<other_package>/`. Opening an `.apk` locks the package to the system package installer.

## 6. Public Repository Rules

This repository is public. Just like MD1, **never include paid DLC / Muse Plus unlock code or instructions in the public repo** (MD1 used a sync script keeping it only in the private build and excluding it from the public repo). Also never commit game APKs, OBBs, libraries, or dumps.
