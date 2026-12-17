[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README. Linked documents are written in Korean.

# muse dash 2 test

This is the **source repository for the audit tool and shared logic** of the Muse Dash 2 custom chart mod assignment (Muse Dash 2 is targeting a summer 2027 release — reported on-site at G-STAR 2026, not yet listed on Steam).
**This repository does not build a mod DLL** (2026-12-08). The mod itself is built by two assignment repositories that implement the same features in different ways.

| Repository | Approach | Mod DLL |
|---|---|---|
| A [`muse dash 2 wrapper`](../muse%20dash%202%20wrapper) | Cast / dual wrapper (Harmony + interop wrapper) | `muse dash 2 test.dll` |
| B [`muse dash 2 detour`](../muse%20dash%202%20detour) | Detour / trampoline (no Harmony on game functions) | `muse dash 2 detour.dll` |

This repository contains `UpdateAuditor`, which audits those updates, the game-independent pure logic and logic tests that both repositories use identically, MD2 exploration tools, and the launch-day checklist, playbook and grading rubric.

**Current status (2026-12-08)**
- The mod skeleton (`MainMod`, `PatchInstaller`, `PatchHealthCheck`, `CallProbe`, and the mod `v0.0.2` csproj) has been removed. It last exists in commit `8ce112a`.
- Releases and tags: none. The mods to release live in the two assignment repositories.
- The game-independent pure logic from MD1 (BMS parser, info.txt parser, text normalization, record merge rules, etc.) and its 293 logic tests have been pre-ported and reinforced through auditing (see "Layout" below). Both assignment repositories pull them as-is with `scripts/sync-shared-logic.ps1`.
- The MD1 hook and API lists (`docs/md1-retarget/`) have been re-extracted from the latest MD1 v0.12.1+ release DLL (167 static hooks, 2 runtime dynamic targets, 428 game API references, 126 patch classes). Comparison against the MD1 6.7.0 assemblies confirmed 100% "unchanged".

**On launch day, just follow [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md) from the top.**
For how to decide, implement and verify quickly (reading reports, decision tables, per-feature confirmation signals), see [docs/MD2_PLAYBOOK.md](docs/MD2_PLAYBOOK.md).

## Layout

| Path | Contents |
|---|---|
| `SignatureDumper/` | Il2Cpp signature dumper ported from MD1 (standalone console, System.Reflection, net472;net8.0). Only the default input path was changed for MD2 |
| `RetargetScanner/` | Standalone console that extracts hook targets and game API references from the MD1 mod DLL (`extract`) and checks them against another build (`check`). Produces a report by status plus "where it probably went" candidates |
| `UpdateAuditor/` | Standalone console that audits an assignment repository's update branch against the mechanical parts of the grading rubric (pre-grading checks, criterion 6, the three numbers, reference signals for criteria 2, 4 and 7) and writes a draft of the result form. Tests are in `UpdateAuditor.Tests/` (16) |
| `scripts/` | PowerShell exploration scripts ported from MD1 + the newly written `compare_dumps.ps1` |
| `muse dash 2 test/Bms/`, `Hwa/`, `Spine/`, `Core/` | Source of the shared logic that both assignment repositories pull (kept here as source only, without a csproj). Game-independent pure logic ported from MD1 and game-dependent shared files such as `ModLogger` and `ModConfig`. Includes the BMS and WAV parsers, per-difficulty charts (`BmsChartSet`), hold and masher pairing, the info.txt parser (`HwaManifestLoader`), skin folder rules, `TextNormalizer`, `PlayRecordMerge`, `ChartFingerprint` (file fingerprints only), `GameVersionCheck` (verified version undecided, `0.0.0`), and more |
| `muse dash 2 test.LogicTests/` | Tests for the pure logic above (293). They run without the game |
| `docs/` | Launch preparation checklist, playbook, and the Android porting guide to read after the PC mod is finished (`MD2_ANDROID_PORT_GUIDE.md`) |
| `docs/md1-retarget/` | `hooks.tsv` (169 entries), `api-refs.tsv` (428 entries) and `patch-files.tsv` (patch class → 126 MD1 files) extracted from the latest MD1 v0.12.1+ |
| `reference/md1-6.7.0-signatures/` | Fixed snapshot of the MD1 6.7.0 signatures (local only, excluded from git). The baseline to compare MD2 dumps against |
| `Decompiled/`, `scratch/` | MD2 dumps and temporary output (local only, excluded from git) |

## Exploration scripts

All default paths are `H:\muse dash 2 hwa` (the working copy to be finalized after launch). If your path differs, just change the `param` default or the variable at the top.

| Script | What it does | Caveats for MD2 |
|---|---|---|
| `compare_dumps.ps1` | Compares two dump folders type file by type file (removed / new / common; with `-Detail`, signature line differences) | The default comparison baseline is `reference/md1-6.7.0-signatures`. If the assembly name changes, use `-IgnoreAssembly` |
| `list_il2cpp_assemblies.ps1` | Lists the DLLs in the `Il2CppAssemblies` folder | Use as-is |
| `test_types.ps1` | Checks whether `GetTypes()` works on `Assembly-CSharp.dll`, and prints the LoaderExceptions if it fails | Use as-is |
| `extract_names_from_dll.ps1` | Extracts `Il2Cpp*`/`UnityEngine.*` name strings from DLL bytes | Use as-is |
| `find_account_save_types.ps1`, `find_record_types.ps1`, `find_progress_types.ps1`, `inspect_datamanager.ps1`, `inspect_record_saving.ps1`, `inspect_ivariable.ps1` | Finds save, record and progress types via reflection and prints their members | These are **samples with MD1 type names hard-coded** (`AccountGameDatas`, `SavedSongResult`, etc.). Look at the MD2 dump and change the search terms before using them |
| `filter_dump.ps1`, `list_all_types.ps1`, `search_members.ps1`, `list_matched_types.ps1` | Filters `HwaTypesDump.txt` in the current folder (text in `[Type]`/`[Field]` line format) (`list_matched_types.ps1` filters `Type:` lines in `search_members_output.txt`) | The MD1 runtime dumper that produced that text no longer exists. These can only be used when text in the same format is available |

## RetargetScanner and CallProbe

```bash
dotnet build RetargetScanner/RetargetScanner.csproj
```
```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

- Statuses: unchanged / signature changed / overload mismatch / ambiguous / moved to parent class / method missing / type missing. The matching rules are the same as Harmony's (only members declared directly on that type).
- What it cannot see: member names written as strings (MD1's `ModReflection`), GameObject and asset names, and members whose name is the same but whose meaning has changed.
- CallProbe (removed, exists in commit `8ce112a` — this describes using it after moving it into an assignment repository): write `FullTypeName::Method` (or `::*`) in `UserData/CallProbe.txt` in the game folder and restart the game, and `[CallProbe]` logs record the call order and arguments, plus a summary of call counts per scene. No mod rebuild is needed. If the file does not exist, a sample is created on first run and nothing is hooked.

## Not ported

- Feature code that uses game types (`Patches/`, `HwaResourceManager`, `CustomRecordStore`, etc.): to be ported feature by feature after the MD2 types are confirmed. Even among the pure logic, the parts tied to the game were left out: `ChartFingerprint.ForUid` (depends on `HwaResourceManager`), `CustomRecordStore.Serialization` (a partial whose main body depends on the game), `CustomContentIds` (assumes the MD1 UID format `1999-N`), `EmbeddedResource` (needs embedded resources), and the offset hook tests (depend on `OffsetHookPatches`).
- `reset_progress.bat`: it is specific to MD1 saves and the registry, so it is dangerous until the MD2 save location is known.
- `_complexity_analyze.py`: it is a code quality tool for the mod, not for game exploration (MD1 path hard-coded).
- MD1 `docs/`: referenced by link only (the links inside those documents point to MD1 source files).

## Build

This repository has no mod build (chapter 2 of `AGENTS.md` in the two assignment repositories). The audit tool:

```bash
dotnet build UpdateAuditor/UpdateAuditor.csproj
```
```bash
"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "H:\source\repos\muse dash 2 wrapper" update/<name> --instruction "<instruction>" --out scratch/audit-A.md
```

Exit codes are 0 pass (within the automatically checked scope) · 1 error · 2 pre-grading checks failed · 3 criterion 6 failed. For detailed behavior, see chapter 4 of [docs/handover/build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md); for the grading procedure, see [docs/MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md).

Audit tool tests:

```bash
dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj
```

Logic tests (no game path needed; pass part of a name as an argument to run only those tests):

```bash
dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"
```
