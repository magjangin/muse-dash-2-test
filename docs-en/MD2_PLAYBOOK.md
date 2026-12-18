[한국어](../docs/MD2_PLAYBOOK.md) · [English](MD2_PLAYBOOK.md) · [日本語](../docs-ja/MD2_PLAYBOOK.md) · [简体中文](../docs-zh-CN/MD2_PLAYBOOK.md)

> This is a translation of the Korean document.

# Muse Dash 2 Exploration & Implementation Playbook

If the [Checklist](MD2_LAUNCH_CHECKLIST.md) answers "what must we not miss?", this document answers "**how to decide fast, build fast, and verify fast.**"
> **2026-12-08 architecture change**: This repo does not build a mod DLL. Mod building and live testing happen in Repo A (`muse dash 2 wrapper`) and Repo B (`muse dash 2 detour`). `CallProbe`, `PatchInstaller`, and `PatchHealthCheck` below lived in the removed mod skeleton (commit `8ce112a`) and apply literally only when copied into an assignment repo (Harmony-based, so not directly matching Repo B's approach).

Three core principles:

1. **Triage work via reports.** Before digging through dumps manually, run `RetargetScanner check` to see the status of all 198 MD1 hooks and 482 game API refs at once.
2. **Observe without rebuilding.** List candidate methods in `UserData/CallProbe.txt` and simply restart the game to log call order and arguments.
3. **Define a "verification signal" per feature upfront.** Without knowing what proves completion, you end up revisiting the same feature repeatedly.

> [!IMPORTANT]
> **Hard Priority Rule (PC Mod First)**: Android Frida Gadget porting is attempted **only after the PC mod (MelonLoader-based) is finished first and verified on real gameplay.** Pour everything into getting the PC mod working without breaking focus on mobile mid-development. Commits, pushes, merges, and branch cleanup are exempt from this rule and happen whenever requested by the user (updated 2026-11-15).

---

## 1. Day-1 Flow & Time Caps

| Step | Cap | Done Criteria | If Exceeded |
|---|---|---|---|
| Copy · version log · recon | 20 min | Checklist Sections 2 & 3 filled | — |
| MelonLoader install · first run | 30 min | `Il2CppAssemblies` generated, `Game Name` in log | Section 3 Decision Table `"MelonLoader"` |
| Dump + retargeting report | 15 min | `scratch/retarget-report.md` generated | — |
| First skeleton boot | 15 min | Three log lines (Checklist Section 5) | Check csproj runtime folder & `MelonGame` |
| Report triage | 30 min | Categorized per feature as `"unchanged / rename / re-analyze"` (Section 2) | — |
| Safety guards (save · server block) | 2 hr | Section 6 verification signals | **Keep custom-song play forbidden** |
| Song DB → Chart injection → Virtual song | 2 hr / feature | Section 6 verification signals | Defer feature, move to next |

If any single feature hits its time cap, stop clinging to it, add it to the deferred list, and move on. Most MD1 dead ends came from trying `"just a bit more"` and patching downstream of the root cause (MD1 `AGENTS.md` Section 5).

---

## 2. How to Read the Retargeting Report

```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

`docs/md1-retarget/` contains lists extracted from the latest MD1 `v0.17.11` release DLL (self-tested against MD1 6.7.0 on 2026-12-03: 196/196 static hooks & 482/482 APIs `"unchanged"`, plus 2 runtime dynamic targets). Includes `v0.17.x`'s offline network retry block (`Private_SendRequest`), purchase-time bypass (`GetEarliestPurchaseUnixTime`), Ready-Go skip sync (`OnStageStart`), save sanitization (`DataManager.Save`), `Bad Apple!!` material override (`ReplaceBadApple`), etc. If you modify the MD1 mod further, re-extract with Section 7's command.

| Report Status | Meaning | Action | Est. Time |
|---|---|---|---|
| Unchanged (`그대로`) | Same type, same method, same signature | Port MD1 patch file as-is. **Behavior may still differ**, so verify with Section 6 signals | Minutes |
| Signature changed (`시그니처 변경`) | Method exists, return/params/`static` changed | Update patch args (`__0`, name injection, `__instance`, `__result`) to new signature | 10–30 min |
| Overload mismatch (`오버로드 불일치`) | Arg types were specified, that overload doesn't exist | Update `new Type[]` using actual overload from Clue column | 10 min |
| Ambiguous (`모호`) | No arg types specified, multiple same-named methods | Pick the match for MD1 signature from Clue column and specify arg types | 10 min |
| Moved to parent (`부모 클래스로 이동`) | Declared on base type only. **Harmony cannot hook via child type** | Hook parent type and filter by `__instance` type (since other children fire too) | 30 min |
| Missing method + similar name (`메서드 없음 + 비슷한 이름`) | Possibly just renamed | Put candidates in `CallProbe.txt` to check if called at the same point as MD1 | 30 min |
| Missing type + same-named type (`타입 없음 + 같은 이름 타입`) | Namespace moved only | Fix `using` only, then re-run member check | Minutes |
| No clue (`단서 없음`) | Architecture changed | **Re-analysis target.** Start fresh via Section 4 loop | 2 hr cap/feature |
| Runtime-targeted patch (`런타임 대상 패치`) | `TargetMethods`, uncheckable statically (2: MD1 `PnlVictoryLoggingPatch`, `PnlBattle_MusicProgressSetter_Patch`) | Port and check via logs | — |

**What the report CANNOT see** (so never relax just because it says `"unchanged"`):
- Member names written **as strings** in MD1 `ModReflection` / wrappers (~50 when checked against MD1 6.7.0). Not compile-time refs, so absent from metadata.
- GameObject, prefab, animation names, scene hierarchy (`"BGM"`, `"TxtArtist"`, `"SldHp"`, etc.). Visible only in logs or UnityExplorer.
- Members with the same name whose **semantics changed** — e.g., MD1 `musicIndex` vs `listIndex` accidentally matching values before diverging.

**Scale gauge**: In the report summary, if most 🔴 UI-layer hooks (risk level in MD1's hook table) show `"missing type / no clue"`, MD2's UI was redesigned. That week, postpone UI features (tag icons, song-select UI text, result banners) wholesale and port only the data layer (song DB, charts, accuracy).

Which file holds each MD1 patch class is listed in `docs/md1-retarget/patch-files.tsv` (139 entries based on MD1 `v0.17.11`).

---

## 3. Decision Table

| Situation | Decision | Rationale |
|---|---|---|
| `GameAssembly.dll` present | Il2Cpp path: SignatureDumper → RetargetScanner → method bodies via Cpp2IL ISIL | Same as MD1 |
| Only `Managed/Assembly-CSharp.dll` present | Mono path: `ilspycmd -p -o Decompiled "<…>/Managed/Assembly-CSharp.dll"` for full bodies. RetargetScanner assumes `Il2Cpp…` naming so it won't run verbatim → compare dumps with `rg` | Seeing method bodies beats log backtracking |
| MelonLoader fails to start (Il2Cpp) | Try latest stable → latest nightly. Skip 0.7.3 from the start if Unity 6 | In Falsus Demo precedent (0.8.0 CI missed Unity 6000.3 API changes) |
| MelonLoader fails to start (Mono, `TypeLoadException`/`MissingMethodException`) | Stripped BCL → transplant from matching Unity LTS donor | Global memory `"Stripped Mono game crash"` |
| Anti-cheat present / server-validated records | Work strictly on offline copy; make blocking server sends Priority #1 | Only path that can impact other players/accounts |
| Standalone copy won't boot without Steam / forces Steam client | Apply in order: **Goldberg Emulator → Steamless → Local Steam API Hooking** (back up originals to `.bak`; never touch clean Steam install) | Often solved just by swapping `steam_api64.dll` + `steam_settings/`; Steamless needed only if SteamStub-packed |
| In-game DLC/ownership lock remains even after Goldberg + Steamless | Locate MD1 `OfflineCustomSandbox` pattern (`SteamApps.BIsDlcInstalled`, `SteamManager.DLCVerify`) in dump and supplement with local mod hooks | Handles internal game flags not cleared by Steam API emulation alone. Test with rankings/cloud blocked |
| One patch freezes the game | Exclude just that class and relaunch, starting from the last name in `PatchInstaller` log | MD1: JIT failure in Prefix blocks original too |
| Version change drops some members in a patch | Use `PatchInstaller` partial multi-patch application; isolate game-member calls from patch body into helpers wrapped in `try/catch` (Prefix catch MUST `return true`) | `PatchInstaller` only pre-JITs the patch method itself, not inner helpers/lambdas |
| Playing a difficulty absent on host causes NRE/freeze | Swap only the host chart asset name in `StageBattleComponent.GetMusicDataFromStageInfo` to an existing difficulty | MD1: starting 0-4 Master caused purple freeze due to missing chart asset |
| Compiler-generated lambda (`_b__...`) disappears | Implement dynamic `TargetMethods` discovery + static target fallback | Lambda indices shift per build/compiler |
| Game closes with no log | First suspect whether the last added patch is `virtual`, `private+out`, or a 1-line setter | IL2CPP pitfalls from MD1 CHECKLIST |
| Multiple candidate methods | Don't guess — add all of them to `CallProbe.txt` and observe in one run | One launch beats reading dumps |
| Title/text doesn't update on screen | Search for the **query/lookup function**, not the display component | MD1: fixing inside `LongSongNameController.Refresh` was downstream of the root cause |

---

## 4. The Loop for Porting One Feature

Run one cycle of **Find → Observe → Implement → Verify** per feature. Commit after each cycle.

### Find (in Dump)

```bash
rg -l "SetRuntimeMusicData" Decompiled
```
```bash
rg -n "class .*Stage.*Info" Decompiled
```

Narrow down using MD1 guide keyword families (registration `Add/Register/Init`, lookup `Get…By…/Find`, save/flush `Save/Write/Serialize`). Unchanged names would already be found by the report, so methods reaching this step were renamed. Searching by **the parameter types of the equivalent MD1 method** works better than searching by name (e.g., methods taking `List<MusicData>`).

### Observe (CallProbe, No Rebuild)

Write candidates to `H:\muse dash 2 hwa\UserData\CallProbe.txt` (sample created on first boot) and simply restart the game:

```text
limit=5
Il2CppAssets.Scripts.Database.DBStageInfo::SetRuntimeMusicData
Il2CppAssets.Scripts.UI.Panels.PnlStage::*
```

```bash
grep -E "\[CallProbe\]|\[Scene\]" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

- `#N` is global call sequence; `fN` is Unity frame number. Points like `"after selecting song, before battle scene loads"` are separated using `[Scene] 로드` lines and sequence numbers.
- Whenever scenes change, a `[CallProbe] 요약(…)` line logs methods called and counts in between. Using wildcards and checking just this line narrows down `"methods actually used on this screen"`.
- String, numeric, and enum args log by value; game objects log by type name only. To inspect inside objects, write a feature-specific Postfix printing counts/summaries only.
- `Type::*` skips `virtual`, `ref/out`, and generic methods. If needed, write the exact method name explicitly (logs a warning).
- Tested on MD1 6.7.0 alongside the MD1 mod (126 patches) on 2026-10-27: `WelcomeSelect::*` matched 26 targets, logged call order `AdjustWelcomeUI → OnEnable → Start → OnDisable` and the summary line before `Loading` scene, and reached menu (`UISystem_PC`) with zero crashes. **Argument value logging remained unverified in that run because no parameterized method fired.** Test one parameterized target on first use.

### Implement

1. Find the MD1 file in `patch-files.tsv`, copy it to `muse dash 2 test/Patches/…`, and change namespace to `muse_dash_2_test`.
2. Update targets and parameters per report clues.
3. Extract code touching game members into a separate helper method and wrap the call inside the patch body with `try/catch` (Prefix `catch` MUST `return true`). `PatchInstaller` pre-checks JIT only for the patch method itself.
4. Cross-check any string-referenced member names against the dump.

### Verify

```bash
dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"
```

(Or `muse dash 2 detour/muse dash 2 detour.csproj` for Repo B, from each repo folder)

1. `[AutoDeploy] Successfully deployed` line
2. Game log `[PatchInstaller] 패치 클래스 N개를 적용했습니다.` — verify N increased and the `"제외"` (excluded) list is empty
3. `[PatchHealth] … 전부 정상`
4. Per-feature confirmation signals in Section 6 below
5. **Fallback path**: also enter battle on an official song with no BMS/album (top item of MD1 CHECKLIST)

---

## 5. Fast Log Triage

```bash
grep -E "PatchInstaller|PatchHealth|\[Scene\]|trampoline|Exception|Error" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

| Seen in Log | Meaning |
|---|---|
| Repeated `During invoking native->managed trampoline` | Patch method is throwing; if Prefix, it is also blocking the original |
| `[PatchInstaller] … 제외: X` | Patch class X fails to compile against current build (referenced member gone) |
| `[PatchHealth] … 해석되지 않았습니다` | Target method missing (should match the report) |
| Log abruptly cuts off at the last line | Native crash. Suspect the last added patch or probe first |
| `[CallProbe] 타입을 찾지 못했습니다` | Typo in full type name or missing `Il2Cpp` prefix (matching the dump folder path fixes it) |

---

## 6. Per-Feature Verification Signals

Exact pass/fail criteria used in MD1. Judge "done" strictly from this table.

| Feature (MD1 Target) | Verification Signal | Common Failure → Cause Found in MD1 |
|---|---|---|
| Offline preservation / DRM bypass (Goldberg / Steamless / local Steam API hooks) | Copy launches standalone with Steam client completely closed → title, menus, local play normal, zero online ranking/cloud requests | Wrong `steam_api64.dll` path (missed `Plugins/x86_64/`), missing `steam_appid.txt`, SteamStub still packed, in-game DLC flag left active |
| Save sanitization (`DataManager.Save`) | Save file has **no** fake UIDs (MD1 `1999-`) after playing a custom song. Diff save before vs after play | Two save paths (file + registry) and blocked only one |
| Block server uploads (`StandardNetworkRequest.SendRequest`, `PnlRank.*`) | Ranking request log on custom song results screen ends with block message | — |
| Song DB injection (`dbMusicTag.m_AllMusicInfo`) | `GetMusicInfoFromAll("<virtual UID>")` returns non-null (MD1 `[대성공]` log) | Lookup queries by list index rather than UID (`…ByIndex`) |
| Chart injection (`DBStageInfo.SetRuntimeMusicData` Postfix) | Injected note count == BMS note count; first note arrives at BMS timestamp | Value-type write dropped (`a.b.c = x`), missing list element write-back |
| Per-difficulty charts (`BmsChartSet`, `info.txt`) | Switching difficulty tabs loads separate BMS charts and records. Selecting a difficulty absent on host (0-4 Master) enters cleanly without crash | Menu read `DBBattleStage.selectedDifficulty` (must use `DBMusicTag.selectedDiffTglIndex`). Forgot to swap host map name in `GetMusicDataFromStageInfo` when host asset was missing |
| Text normalization (`TextNormalizer`) | English contractions (`you're`, `don't`, `it's`, `I'm`) render cleanly without split spaces | Missed a parsing path |
| Note speed & appearance | Speed 2/3 notes visible and arrive on time at judgment line | Prefab suffixes (MD1 `_2`/`_3`); altering `dt` alone breaks rendering |
| Song title | List & bottom title show custom title, **correct even right when scrolling past songs** | Session's selected song updates later than lookup (MD1 `DrawingUid`) |
| BGM swap | Battle plays custom audio; progress bar length matches custom audio | Update added a new AudioSource field (MD1 6.7.0 `m_BgmOneShotSource`). Seeking backward in BGM (decoder hitch) |
| Accuracy & results screen | All-Perfect play displays 100% | Hearts/music-notes omitted from numerator/denominator |
| Forced Perfect | All judgments Perfect **and holds stay held until the tail** | Setting `isPerfectNode` cuts holds at the first tail slot (promote only result code) |
| Tag tab & icon | Custom tab visible and shows song list when clicked | Most likely area for MD2 UI redesign; songs play without the icon, so leave last |

---

## 7. Quick Command Cheat Sheet

| Task | Command |
|---|---|
| Build dumper | `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` |
| Run dump | Checklist Section 4 |
| Compare types with MD1 | `& .\scripts\compare_dumps.ps1 -Detail` in PowerShell |
| Retargeting report | Top of Section 2 |
| Re-extract MD1 lists (after updating MD1 mod) | `RetargetScanner extract "H:\muse dash hwa\Mods\muse-dash-custom-chart.dll" "H:\muse dash hwa\MelonLoader\Il2CppAssemblies" docs/md1-retarget` |
| Build & deploy mod | Inside assignment repo: `dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"` or `"muse dash 2 detour/muse dash 2 detour.csproj"` |
| Audit update | `UpdateAuditor audit "<assignment-repo>" update/<name>` ([Grading Rubric](MD2_ASSIGNMENT_RUBRIC.md) Section 1) |
| Compile without MD2 | Append `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true` |
| Method bodies (ISIL) | Checklist Section 4 Cpp2IL |
| Pseudocode for one function | `H:\source\repos\rea-hwa\tools\pe_slice.py --dll "<GameAssembly.dll>" --rva <RVA> --out <slice.dll>` → REA `open_binary` (ghidra) → `procedure_pseudo_code`. Get RVA via `ilspycmd -t <Type>` in `cpp2il_out` |

---

## 8. MD2-Exclusive Ideas & Additional Feature Candidates

MD2-exclusive ideas to evaluate post-launch once core custom-chart and preservation features stabilize (recorded 2026-12-07):

- **Hide top-left 6-heart HUD + restore MD1-style `250` HP bar**: Disable the top-left 6-heart container in MD2's battle HUD (`SetActive(false)` or `CanvasGroup.alpha = 0`), and render an MD1-style green HP bar + `250` numeric overlay above the character's head.
  - Internal logic options: (A) Intercept hit/heal/death checks via Harmony so gameplay actually runs on an `HP = 250` system (including optional `200/250/300` scaling proportional to each character's max hearts), or (B) keep the game's internal heart logic and simply map remaining heart ratio onto `0~250` for display.
- **Show a `made in 화영왕` signature badge in place of the hidden hearts**: Reuse the 6-heart container's `RectTransform` position/anchors to place `made in 화영왕` text (in-game Korean font) or a transparent PNG badge (embedded resource + external override, same mechanism as `tag_icon.png`).
- **Port MD1 characters**: 3-phase strategy — Spine appearance override → animation mapping & voice → independent slots/skills. See [MD2_MD1_CHARACTER_PORTING.md](MD2_MD1_CHARACTER_PORTING.md) for details.
- Design all HUD/customization features above to be individually toggleable in `ModConfig`.
