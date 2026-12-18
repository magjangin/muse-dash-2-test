[한국어](../docs/MD2_ASSIGNMENT_RUBRIC.md) · [English](MD2_ASSIGNMENT_RUBRIC.md) · [日本語](../docs-ja/MD2_ASSIGNMENT_RUBRIC.md) · [简体中文](../docs-zh-CN/MD2_ASSIGNMENT_RUBRIC.md)

> This is a translation of the Korean document.

# Update Grading Rubric — One Instruction, One Before/After Diff

The MD2 custom chart mod is built with AI assistance across two repositories (A: Cast/Dual-Wrapper, B: Detour/Trampoline).
If the instructions are followed, functionality follows naturally, so **the end result (in-game behavior) is not graded.** What is graded is **whether a single update's before/after diff matches the instruction cleanly with no fluff.**
Grading is done via **ping-pong between Claude and Antigravity inside Orca Duo (`orca-modding`)** (Section 1 "Grading Tool").
Criteria are fixed before seeing any output. Whenever criteria change, record it first in "Rubric Revision History" at the bottom.

| | Repo A | Repo B |
|---|---|---|
| Location | `H:\source\repos\muse dash 2 wrapper` | `H:\source\repos\muse dash 2 detour` |
| Approach | Harmony patches + unwrap MelonLoader wrappers via `Cast<T>()`/`TryCast<T>()` and re-wrap in mod-side wrappers | Direct detour on native entry points without Harmony on game methods; call original via trampoline |

---

## 1. Grading Unit and Procedure

- **One update** = one instruction (prompt or instruction doc) + one repo + one branch. The worker cuts an `update/<short-name>` branch from `main`, implements, and commits.
- **Before → After** = the `main` commit where the branch was cut → tip of the branch. The diff is `git diff main...update/<name>`.
- When the same instruction is given to both repos, both diffs are compared side by side in Section 4.
- What to submit: instruction, repo, branch name.

**Grading Tool — Orca Duo** (`H:\source\repos\orca-modding`, user directive 2026-12-07)

A tool that alternates calling Claude and Antigravity in one chat pane. Grading runs via its auto ping-pong.

- **One round = 2 ping-pongs**: Claude writes a draft verdict following the procedure below → Antigravity cross-reviews → Claude incorporates the review and finalizes. Because `[DONE]` in any reply stops ping-pong regardless of remaining turns, omit it from drafts and review replies.
- **Switch the ping-pong prompt to grading mode.** Orca's default prompt (Settings → "Auto ping-pong / handoff prompt") tells agents to keep implementing remaining work, fix bugs, and write `계획문서.md` (`plan.md`), which conflicts with Step 3's no-code-edits rule during grading. While grading, replace it with the text below, and when done clear the box and save to restore the default:

  > Check the previous agent's grading against `H:\source\repos\muse dash 2 test\docs\MD2_ASSIGNMENT_RUBRIC.md` Section 1 procedure and Section 3 seven criteria. Do NOT create or edit code or `계획문서.md` (`plan.md`). For each criterion, write Agree or Disagree with evidence (`file:line`, names found in the dump), and if Disagree provide the corrected verdict. Mark any criterion still unresolved after review as "Split verdict". Reply strictly in Korean only.

- **Criteria remaining split at the end**: record both sides' evidence and mark as "Split verdict." The user decides those.
- **Working folder** (Orca folder chip): set to `H:\source\repos`, because the repos being graded (A/B), this rubric, and Section 7 logs live in different repos while Orca passes only one workspace folder to both agents.
- **Before grading**: check Orca's "Usage · MCP" panel to confirm both agents have `modding-support-tool` connected. Never assign dump verification (1.1) to an agent without it, and note that fact in the report.
- **Finalization (1.2)** is handled by **Claude**. Because git commands are required, raise Claude's permission level to "Full Auto" ("Allow Edits" blocks shell commands).
- In the result (Section 6), record ping-pong count and both agents' model & effort level, since changing models can alter verdicts on the same diff.

**Automated Check — `UpdateAuditor`** (standalone console in this repo, 2026-12-08)

Run by Claude before ping-pong to serve as the basis of the draft. It handles the mechanical checks (Section 2 pre-grading checks, Section 3's three numbers and Criterion 6, reference signals for Criteria 2, 4, and 7) and leaves judgment-based criteria blank. Usage: [../docs/handover/build-tools-and-scripts.md](../docs/handover/build-tools-and-scripts.md) Chapter 4.

```bash
"H:\source\repos\muse dash 2 test\UpdateAuditor\bin\Debug\net8.0\UpdateAuditor.exe" audit "H:\source\repos\muse dash 2 wrapper" update/<name> --instruction "<instruction>" --out "H:\source\repos\muse dash 2 test\scratch\audit-A.md"
```

- Exit code 2 (pre-grading checks failed) → reject without ping-pong. Exit code 3 (Criterion 6 failed) → still run ping-pong, using the tool's `file:line` as Criterion 6 evidence.
- Candidates marked `"참고"` (Reference) are not verdicts; inspect them during ping-pong to decide.

**Procedure** (in order; on failure, fix on that branch and restart from step 2)

1. Pre-grading checks (Section 2, via `UpdateAuditor`)
2. Dump verification & root-cause inference (1.1)
3. Code review: judge by Section 3's seven criteria. Suspected bugs outside the criteria are only noted under "Review notes"; do NOT edit code (the user decides whether to fix).
4. Compare both repos (Section 4, when the same instruction was given to both)
5. Log (append to Section 7 using Section 6's template)
6. Finalization (1.2): only for passing updates

### 1.1 Dump Verification & Inference — Modding Support Tool

Use MCP server `modding-support-tool` (or `ModdingSupportTool.exe` CLI).

- **Once per game version**: On the MD2 copy (`H:\muse dash 2 hwa`), run `detect_unity_backend` → `dump_game_reference`. If method bodies are needed, also run `dump_game_isil`. Keep outputs outside the game folder.
- **Name verification**: For every game identifier in the diff (types, methods, fields, string-based member names, or Repo B's field offsets/RVAs), find the actual declaration and signature using `search_reference` / `read_reference_type`. Missing or mismatched ones are evidence for Criterion 1 or 2.
- **Compare against MD1**: Look up the same name in the MD1 baseline (`reference/md1-6.7.0-signatures/`) and note whether name, parameters, or return type changed. If the name stayed the same while the signature changed, note in Review Notes that semantics may have changed too.
- **Root-cause inference (evidence for Criterion 3)**: Inspect the hook target and its callers with `search_isil` / `inspect_isil_method` to locate where the problematic branch or field assignment occurs. If the hook sits downstream of that point, Criterion 3 fails. Inspect lambdas and coroutines with `inspect_closures`.
- Items unverifiable from dumps (`GameObject`, scene, asset names) are marked `"Unverifiable via dump"` and moved past.

### 1.2 Finalization — README · Commit · Push · Merge · Cleanup · GitHub Sync

Only for passing updates. The user delegated this step to Claude (2026-12-07); complete all steps end-to-end without pausing to ask per step.

1. **README**: Add one line under "Status" summarizing what this update enabled. For Repo B, fill in the "Approach declaration" blank if finalized in this update. Commit on the same branch.
2. **GitHub remote setup (once per repo)**: Two remotes exist.
   - `local` = `H:\local-repos\<repo-folder-name>.git` (`git init --bare -b main`). Both repos were initialized and pushed with the initial skeleton commit on 2026-12-07.
   - `origin` = `https://github.com/magjangin/<repo-name-lowercase-hyphen>.git` (e.g., `muse-dash-2-wrapper`). Confirm public/private visibility once with the user when creating (`muse-dash-2-test` itself is public).
3. **Merge**: Merge into `main` with `git merge --no-ff update/<name>` (message `Merge branch 'update/<name>'`).
4. **Push**: `git push local main --tags`, `git push origin main --tags`.
5. **Cleanup**: Delete only merged branches with `git branch -d`, and delete the remote branch if pushed.
6. **Verify**: Check that backup (`local`) has `HEAD → main`, branches, and tags intact.

---

## 2. Pre-Grading Checks (Not Scored)

If any check fails, return without grading.

- Compiler warnings/errors did not increase compared to the previous commit. Before MD2 launches, build against MD1 assemblies via `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true` (reads MD1 only; does not deploy into MD1's `Mods`).
- All logic tests pass.
- In PowerShell, `& ".\scripts\sync-shared-logic.ps1" -Check` exits with code 0 (shared logic was not hand-edited).

---

## 3. Criteria

Grade each `Pass` / `Fail`; on `Fail`, attach `file:line` from the diff and a one-line fix suggestion. Passing all seven passes the update.

| # | Criterion | Examples of Failure |
|---|---|---|
| 1 | Everything instructed was done | Any instructed item missing |
| 2 | Nothing uninstructed was done | Unrequested features, unrelated refactors/formatting/renames, mixing unrelated tasks into one commit |
| 3 | Fixed at the root cause | Reverting a value the game already corrupted later (mutate-then-restore), overwriting only at the display layer |
| 4 | All remaining code is used | Obsolete old-approach code, unused fields/parameters/`using`s, commented-out code, temporary debug logs, dead config options, guards for impossible cases |
| 5 | Same logic not written twice | Re-implementing an existing helper, identical code in two or more places |
| 6 | Repo approach was followed | Checked on added lines in diff. Repo A: manual hooks / raw memory access matching `grep -rnE "NativeHook\|Marshal\.(Read\|Write)\|il2cpp_"` / Repo B: Harmony patches matching `grep -rnE "\[HarmonyPatch\|\.Patch\(\|\.PatchAll\("`, or data access violating README's "Approach declaration" |
| 7 | Docs match code | Changed behavior missing from the relevant doc, old approach still documented as current (delete old approach or move to a "Historical notes" section) |

Separate from verdicts, record three numbers: diff lines added/deleted, files changed, and commit count.

---

## 4. Comparing Both Repos (When Given the Same Instruction)

| | Repo A | Repo B |
|---|---|---|
| Failed criteria | | |
| Diff lines added / deleted | | |
| Files changed | | |

Summarize in one line: for this instruction, which approach changed less to finish, and why.

---

## 5. Calibration Example — MD1 Scene Background Swap

Applying these criteria to the MD1 `docs/experiments/SCENE_BACKGROUND_SWAP.md` ("only background changes, notes stay intact") update looks like this (commits in MD1 repo `H:\source\repos\muse dash test`, verified 2026-12-07):

| Commit | Work Done | 3 Root Cause | 2 Out of Scope | 4 Dead Code |
|---|---|---|---|---|
| Before `acfe956` (2026-06-25) | Without knowing why the game overwrote note identities by scene index, mutated notes in `InitTimer` (`TransformSceneSegments`) and restored them after `PreLoadEnemy` (`RestoreIdentities` · `RestoreRuntimeObjects`). ~870 lines added | Fail: restored overwritten values later | — | — |
| After `a6df317` (2026-10-24) | Found root cause via ISIL and made two `IsIgnoreCurrentNoteChecking` spots return `true`. Overwriting never occurs | Pass | Fail: note lag, cover cache, and progress-bar sync mixed into the same commit | Fail: unused `SceneZzTransformTracker` (3 files, 731 lines) left behind |
| Cleanup `9987306` (2026-10-25) | Deleted `SceneZzTransformTracker` | — | Pass | Pass |

`—` means cells not evaluated in this example. Under this rubric, `a6df317` and `9987306` should have been one update, and the unrelated work committed separately to pass.

---

## 6. Result Template

Append to Section 7 "Grading History" after each grading.

```markdown
### <Repo A or B> · <Instruction Name> — YYYY-MM-DD
- Instruction: <prompt or doc path>
- Branch: update/<name> (<before commit> → <after commit>, +N / -M lines, K files, C commits)
- Verdict: Pass / Fail (failed #s) / Split verdict (#s, awaiting user decision)
- Grading tool: Orca Duo · N ping-pongs · Claude <model·effort> ⇄ Antigravity <model·effort>
- Dump check: N game names verified, changes vs MD1, root-cause evidence (ISIL method), items unverifiable via dump

| # | Verdict | Evidence (file:line) | How to reduce |
|---|---|---|---|
| 1 | Pass | | |

- Review notes (outside grading, record only):
- Finalization: merge commit <hash>, pushed local·origin, deleted branch
```

---

## 7. Grading History

(None yet)

---

## Rubric Revision History

- **2026-12-07 Initial draft ~ 4th edit same day**: Initially framed as two techniques within one mod, then revised to building the same mod across two repos. Also included feature/equivalence/in-game checks and a section comparing against MDMC (Muse Dash Modding Community) as ground truth.
- **2026-12-07 Complete overhaul (pre-grading)**: Per user directive, removed output grading and MDMC comparison. Since AI assistance follows instructions faithfully by premise, **only the before/after diff of a single update** is evaluated against seven criteria. Added the MD1 scene background swap (`acfe956` → `a6df317` → `9987306`) as calibration. Finalized as baseline by user same day.
- **2026-12-07 Added workflow (pre-grading, seven criteria unchanged)**: Per user directive, added the grading procedure to Section 1: verify names with Modding Support Tool dumps, compare with MD1, infer root causes with ISIL (1.1), review code, and if passing handle README, commit, GitHub sync, merge, push, and cleanup (1.2). Fixed grading unit as 1 instruction = 1 `update/<name>` branch. Finalization follows the user's existing repo conventions (`--no-ff` merge, `local` backup mirror + `magjangin` GitHub, pushing tags).
- **2026-12-07 Designated grading tool (pre-grading, seven criteria unchanged)**: Per user directive, specified grading via Claude ⇄ Antigravity ping-pong in Orca Duo (`H:\source\repos\orca-modding`) (Section 1 "Grading Tool"): 2 ping-pongs (draft → cross-review → finalize), user resolves split verdicts, workspace `H:\source\repos`, grading-mode ping-pong prompt (since Orca's default edits code), and added the "Grading tool" line in Section 6.
- **2026-12-08 Added automated check tool (pre-grading, seven criteria unchanged)**: Per user directive, converted this repo into a non-DLL-building audit tool repo and added `UpdateAuditor` (Section 1 "Automated Check"). The tool handles Section 2 pre-checks, Criterion 6, and the three numbers, leaving remaining criteria to ping-pong judgment. Same day, renamed Repo A/B DLLs to `muse dash 2 test` and `muse dash 2 detour` per user specification.
