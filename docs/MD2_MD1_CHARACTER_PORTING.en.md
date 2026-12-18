[한국어](MD2_MD1_CHARACTER_PORTING.md) · [English](MD2_MD1_CHARACTER_PORTING.en.md) · [日本語](MD2_MD1_CHARACTER_PORTING.ja.md) · [简体中文](MD2_MD1_CHARACTER_PORTING.zh-CN.md)

> This is a translation of the Korean document.

# MD1 Characters → MD2 Porting Feasibility Analysis & Implementation Guide

> **Written**: 2026-12-07 (pre-launch preliminary review)  
> **Related Docs**: [MD2_LAUNCH_CHECKLIST.en.md](MD2_LAUNCH_CHECKLIST.en.md), [MD2_PLAYBOOK.en.md](MD2_PLAYBOOK.en.md), [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)  
> **2026-12-08**: `CallProbe` referenced below was removed from this repo (commit `8ce112a`). Observe using probes moved into the assignment repos.

---

## 1. Summary Conclusion

**Very high feasibility.**

- **Strongest evidence**: On-site AGF 2026 demo verification confirmed MD2 **does not use Live2D and uses Spine only** ([MD2_LAUNCH_CHECKLIST.en.md](MD2_LAUNCH_CHECKLIST.en.md#1-pre-launch-now--d-1)). Because MD1 is also Spine-based (`SkeletonAnimation` / `SkeletonGraphic`, `.png` + `.atlas` + `.json`), the rendering pipeline lives in the same ecosystem.
- **Local state principle**: Character rendering, animation, voices, and passive logic all execute completely inside the single-player client, so once MD2 launches, measuring names/versions via dumps and `CallProbe` enables incremental porting.
- **Foundation already in place**: [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs) (`skin test/character/{set}/`, role split between `main` body and `ghost` double-note clone, broken-shader detection `IsBrokenShaderName`) has already been pre-ported into the MD2 repo.

---

## 2. Phased Porting Strategy (Ordered by Difficulty & Stability)

### Phase 1 — Override Existing MD2 Characters with MD1 Appearance (Skin Injection)
- **Difficulty**: Low–Medium (Priority #1 target)
- **Approach**: Port the MD1 mod's `CustomSkinInjector` pattern as-is, replacing `SkeletonDataAsset` of the character spawned in MD2's battle scene with `skin test/character/{set}/{set}.png·.atlas·.json`.
- **Advantage**: Immediately playable with MD1 character visuals without touching MD2 character DB, selection UI, or skill logic.
- **Considerations**: Objects using dedicated shaders such as double-note clones (`_ghost`) separate `main` / `ghost` caches and clone materials just like in MD1.

### Phase 2 — Animation Name Mapping & Voice/SFX Porting
- **Difficulty**: Medium
- **Animation mapping**:
  - Observe `AnimationState.SetAnimation` during MD2 battle with `CallProbe` to collect the animation names MD2 expects (`run`, `jump`, `attack_up`, `attack_down`, `hurt`, `fever`, `victory`, etc.).
  - If MD1 `.json` animation names differ from MD2, either (1) rename them during an offline JSON preprocessing step or (2) remap via an alias table in a runtime `SetAnimation` Prefix.
  - Newly added MD2 motions (new gimmicks, dashes, special moves, etc.) fall back to the closest MD1 motion (`attack` / `jump` / `press`, etc.).
- **Voice / SE**: Intercept MD2's audio playback methods and swap in character voices (`.wav`/`.ogg`) extracted from MD1 based on the selected character.

### Phase 3 — Register Independent Character Slots + Replicate MD1 Skills/Passives
- **Difficulty**: High (consider after custom song & tag porting finishes)
- **Adding character slots**: Inject virtual character entries into MD2's character DB (equivalent to MD1's `DBConfigCharacter`) and wire up lobby select illustrations, standing Spine, and name/description text (same pattern as virtual songs/tags).
- **Skill & HP system integration**: Because MD2 is reported to use a top-left 6-heart system, MD1's HP-based character passives (e.g., max HP 200/250/300, damage reduction, extra healing) either tie into the **MD1-style `250` HP bar restoration feature** in [MD2_PLAYBOOK.en.md Section 8](MD2_PLAYBOOK.en.md#8-md2-exclusive-ideas--additional-feature-candidates) or convert to 6-heart rules.

---

## 3. Key Technical Variables & Mitigations (Risk Matrix)

| Variable | Risk | Mitigation |
|---|---|---|
| **Spine runtime version gap** | `.json` / `.atlas` schemas between MD1 (Unity 2019.4 · Spine 3.8 family) and MD2 (possibly Spine 4.0 / 4.1 / 4.2) may be incompatible (`curve` array format, `bones`/`skins` fields, etc.) | Check Spine version in `Il2Cppspine-unity.dll` post-launch; if different, write an offline converter script transforming MD1 `.json`/`.atlas` to MD2's Spine format |
| **Shader & PMA (Premultiplied Alpha) difference** | If MD2 uses URP or new Spine shaders, hardcoding MD1 shader names causes pink (`Hidden/InternalErrorShader`) or outline artifacts | Never hardcode shader names; clone the original MD2 character's `Material` (`new Material(origMat)`) and swap only `mainTexture`. Make PMA toggleable via config |
| **Scale, pivot, lane-height gap** | MD1 characters may render too big/small on MD2 screens or have feet misaligned from the ground | Read per-set correction configs (`scale`, `offsetX`, `offsetY`) and apply to `Transform` |
| **Split lobby / results prefabs** | Battle scene uses Spine while lobby/results might use static illustrations or separate UI Spine (`SkeletonGraphic`) | Target battle scene first in Phase 1, then isolate lobby/results into separate patches |
| **Copyright & no redistribution** | Spine assets & voices extracted from MD1 are copyrighted originals | **Never include MD1 asset files in the repo or releases.** Provide only tools/guides for users to extract/convert locally from their own MD1 install into `skin test/character/` |

---

## 4. Launch-Day Verification Checklist (5-Minute Check)

Once the MD2 copy is dumped and booted for the first time, check these 4 items first and log them here:

- [ ] **Spine version**: Check `SkeletonJson` / `SkeletonBinary` / `SpineVersion` in the `Il2Cppspine-unity.dll` dump (e.g., `3.8` vs `4.1` vs `4.2`)
- [ ] **Battle character component**: Whether the character prefab uses `SkeletonAnimation`, plus `MeshRenderer` material shader name and PMA usage
- [ ] **Animation list**: Add `AnimationState::SetAnimation` to `CallProbe.txt` to collect every animation clip name triggered during one song
- [ ] **Character DB structure**: Check character list, selection index, and skill definition class names (equivalent to MD1 `DBConfigCharacter`)
