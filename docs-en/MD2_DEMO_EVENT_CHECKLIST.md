[한국어](../docs/MD2_DEMO_EVENT_CHECKLIST.md) · [English](MD2_DEMO_EVENT_CHECKLIST.md) · [日本語](../docs-ja/MD2_DEMO_EVENT_CHECKLIST.md) · [简体中文](../docs-zh-CN/MD2_DEMO_EVENT_CHECKLIST.md)

> This is a translation of the Korean document.

# Muse Dash 2 Demo Event Observation Checklist

Event: Around 2026-12-05, Gyeonggi-do (double-check date and venue). This is the only chance to see the real build before launch (targeting Summer 2027 — reported from G-STAR 2026, unconfirmed).

**There is only one goal: decide what to start with on launch day.** Determining **"whether animated album covers use Live2D or Spine"** is the single most critical question.
Everything observed here is **based on the demo build.** Because the release build may differ, mark notes as "demo build" when copying them into docs and re-verify on launch.

Kept short for reading on a phone. Even if you miss some items, **just checking the ★ items is enough.**

---

## 0. First Things Upon Arrival

- [ ] ★ **Hardware type**: PC / arcade cabinet / console (Switch, etc.) / mobile
      → If arcade or console, it may differ from the Steam build. Treat results below as "reference only."
- [ ] **Input method**: keyboard / arcade buttons / touchscreen / controller
- [ ] **Version display**: whether a version number appears in the corner of the title or settings screen (photograph if present)
- [ ] Check first **whether filming is permitted.** If allowed, record the ★ items below on video for later review.

> **Look only** on demo kiosks. Never extract files, install software, or touch system settings.

### On-Site Tips (2026-12-04 AGF Day 1 Report, Unverified)

- Staff reportedly said this is the **last Korean exhibition before release** (post-launch pop-up store is under discussion).
- **Wait times**: On Friday, entry wristbands took 1–2 hours, and the Muse Dash booth averaged 30+ minutes after lunch. Expect longer waits on weekends — bring a folding stool and visit in the morning.
- **Mind the 2-song rule**: Default is 2 plays per person. Some players ended after 1 song if the person ahead only played 1, so verify before starting and play both rounds.
- **Free postcard**: 1 per person freely available without wishlist/follow checks.
- **Demo build**: On-site staff reportedly said data and systems are unchanged from the BIC demo build (verify actual hardware and logos directly).

---

## 1. ★ Album Covers: Live2D or Spine?

We saw animated covers in the trailer. The remaining question is **what technology powers them.**
If Live2D, custom cover injection is limited (roughly texture swapping); if Spine, the skin-injection technique already used in MD1 will likely work directly.

> **Result (2026-12-05 AGF 2026 on-site visit, demo build, including staff remarks)**
> - **Live2D is NOT used — only Spine is used.**
> - Staff stated that **album covers mix Spine and 3D.** Whether one cover combines a Spine layer and 3D objects together, or covers are split between Spine covers and 3D covers, is not yet known.
> - Accordingly, in Section 6 we take the "No Live2D branding" branch. However, because 3D elements exist, Spine skin injection alone may not replace every part of a cover. On launch day, check cover composition first in [Launch Checklist Section 3](MD2_LAUNCH_CHECKLIST.md#3-recon-5-min-checking-game-files-only).
> - Detailed items below (cursor tracking, loops, which screens animate) were not recorded on this visit.

- [ ] ★ **Is there a Live2D logo in the startup logos or credits?**
      Games using Live2D usually show a Live2D credit in startup logos or credits. **The most reliable clue.**
      Watch the startup logos all the way through and open credits if available. Look for Spine branding too.
- [ ] ★ **Does the cover react to cursor or touch?**
      On PC, move the mouse over the cover; on touchscreen, tap/drag on it.
      If the character turns their head or eyes toward it, it leans toward Live2D (Spine can do it too, though rarely).
- [ ] **Is every loop identical?**
      Watch a cover through several cycles. If every loop is pixel-identical, it is pre-authored animation.
      If hair/ribbons sway differently with inertia when flipping rapidly through songs, it uses real-time physics.
      (Not conclusive on its own; reference only.)
- [ ] **Do all covers animate, or only some?**
- [ ] **Where do they animate?**: song select / album list / results screen / loading screen
      → Determines how many UI spots custom covers must hook into.

---

## 2. Gameplay Rules (Used Directly for Porting MD1 Mod)

- [ ] ★ **Lanes**: 2 lanes — upper (air) and lower (ground) — like MD1?
- [ ] ★ **Number & names of difficulties**: 3 + hidden difficulty like MD1, or 4+?
      Check if there is a gesture to unlock hidden difficulty (in MD1 it unlocked via a specific input).
- [ ] ★ **Judgment names**: exact wording displayed on screen (Perfect / Great / Miss, etc.)
- [ ] **Hold notes**: do you need to release at the tail end, or just hold through the end?
- [ ] **Note types**: any new note types absent in MD1 (remember appearance or photograph)
- [ ] **Boss**: does a boss appear mid-song?
- [ ] **Scroll speed changes**: do notes speed up/slow down within the same song?
- [ ] **Settings menu**: are offset calibration, note speed, and judgment display options present?

---

## 3. Menu Structure

- [ ] **Album / tag screen**: are category tabs lined up along the top like MD1, or completely redesigned?
      → MD1's tag-icon replacement patch is the single most fragile spot (Retarget Map 🔴).
- [ ] **Demo song count** (approximate)
- [ ] **Character / Elfin selection**: chosen separately like in MD1?
- [ ] **Results screen**: layout of rank, score, and accuracy
- [ ] **Achievement card / sticker decoration feature** (like MD1's `PnlAchCard`)?
- [ ] **Online elements**: login, leaderboards, or server-connection indicators?

---

## 4. Platform-Specific Extras

**If PC**
- [ ] Window title, resolution / fullscreen settings
- [ ] Whether a keybinding screen exists
- [ ] Whether the Unity logo appears at startup

**If Arcade Cabinet**
- [ ] Button layout (how many, positions) and touchscreen presence
- [ ] Aspect ratio (ultrawide?)
- [ ] Since arcade builds may differ from PC menus/input code, mark Section 2 & 3 results as "reference only."

---

## 5. Observation Log Table (Fill During or Right After Event)

Confidence: **Certain** (seen directly / photo exists) / **Likely** (seen, ambiguous) / **Unseen**

| Item | Observed | Confidence | Photo/Video |
|---|---|---|---|
| Hardware / input method | | | |
| Version string | | | |
| Live2D branding (logo / credits) | Live2D not used (Spine only) | Likely (incl. staff remark, 2026-12-05) | None |
| Spine branding | Spine used | Likely (incl. staff remark, 2026-12-05) | None |
| Album cover composition | Spine + 3D hybrid | Likely (staff remark, 2026-12-05) | None |
| Cover reacts to cursor / touch | | | |
| Cover loop identical each time | | | |
| Screens where covers animate | | | |
| Lane count | | | |
| Difficulty count & names | | | |
| Judgment labels | | | |
| Hold note mechanic | | | |
| New note types | | | |
| Album / tag UI layout | | | |
| Character / Elfin selection | | | |
| Result card / sticker feature | | | |
| Online elements | | | |
| Other notable details | | | |

---

## 6. After Returning

1. Fill in the table above roughly and share it or any photos in the Claude session.
2. Record confirmed facts in the **Observed Measurements** table at the bottom of [MD2_LAUNCH_CHECKLIST.md](MD2_LAUNCH_CHECKLIST.md) and in the MD1 repo's `MUSE_DASH_2_SPECULATIVE_GUIDE.md` (Live2D warning column), labeled **"demo build"**.
3. Decide launch-day priority based on the Live2D finding:
   - **Live2D present** → during launch-day recon (Checklist Section 3), check for `Live2DCubismCore.dll` and `Live2D.Cubism.*` assemblies and add them to dump targets. Start custom covers with texture swapping.
   - **No Live2D** → animated covers are almost certainly Spine. Extend MD1 Spine skin injection to covers.
   - **Undetermined** → defer to launch-day file inspection (takes 10 minutes).
   - **Outcome (2026-12-05 AGF on-site)**: No Live2D, Spine only, covers are Spine + 3D hybrid (staff remark). → Taking the second path. Inspect 3D elements separately during launch-day recon.
