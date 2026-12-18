[한국어](MD2_MD1_CHARACTER_PORTING.md) · [English](../docs-en/MD2_MD1_CHARACTER_PORTING.md) · [日本語](../docs-ja/MD2_MD1_CHARACTER_PORTING.md) · [简体中文](../docs-zh-CN/MD2_MD1_CHARACTER_PORTING.md)

# 뮤즈대시 1편 캐릭터 → 2편 포팅 가능성 분석 및 구현 가이드

> **작성일**: 2026-12-07 (출시 전 사전 검토)  
> **관련 문서**: [MD2_LAUNCH_CHECKLIST.md](MD2_LAUNCH_CHECKLIST.md), [MD2_PLAYBOOK.md](MD2_PLAYBOOK.md), [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)  
> **2026-12-08**: 아래에서 쓰는 `CallProbe`는 이 레포에서 지웠습니다(커밋 `8ce112a`). 관찰은 과제 레포에 옮긴 탐침으로 합니다.

---

## 1. 결론 요약

**가능성이 매우 높습니다.**

- **가장 큰 근거**: AGF 2026 현장 시연 확인 결과 2편은 **Live2D를 쓰지 않고 Spine만 사용**합니다([MD2_LAUNCH_CHECKLIST.md](MD2_LAUNCH_CHECKLIST.md#1-출시-전-지금--d-1)). 1편 역시 Spine(`SkeletonAnimation` / `SkeletonGraphic`, `.png` + `.atlas` + `.json`) 기반이므로 렌더링 파이프라인이 같은 생태계에 놓여 있습니다.
- **로컬 상태 원칙**: 캐릭터 렌더링·애니메이션·보이스·패시브 처리는 모두 싱글플레이 클라이언트 내부에서 완결되므로, 2편 출시 후 덤프와 `CallProbe`로 이름·버전만 실측하면 단계적으로 포팅할 수 있습니다.
- **이미 준비된 기반**: 2편 저장소에 [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)(`skin test/character/{세트}/`, 본체 `main` / 동시치기 분신 `ghost` 역할 분리, 셰이더 회수 감지 `IsBrokenShaderName`)가 이미 선이식되어 있습니다.

---

## 2. 단계별 포팅 전략 (난이도·안정성 순)

### Phase 1 — 기존 2편 캐릭터 위에 1편 외형 덮어쓰기 (스킨 주입)
- **난이도**: 낮음~중간 (1순위 목표)
- **방식**: 1편 모드의 `CustomSkinInjector` 패턴을 그대로 이식해, 2편 배틀 씬에 스폰된 캐릭터의 `SkeletonDataAsset`을 `skin test/character/{세트}/{세트}.png·.atlas·.json`으로 교체합니다.
- **장점**: 2편 캐릭터 DB·선택 UI·스킬 로직을 건드리지 않고도 1편 캐릭터 외형으로 바로 플레이할 수 있습니다.
- **고려 사항**: 동시치기 분신(`_ghost`)처럼 전용 셰이더를 쓰는 오브젝트는 1편과 마찬가지로 `main` / `ghost` 캐시를 분리해 머티리얼을 복제합니다.

### Phase 2 — 애니메이션 이름 매핑 & 보이스/효과음 포팅
- **난이도**: 중간
- **애니메이션 매핑**:
  - 2편 배틀 중 `AnimationState.SetAnimation`을 `CallProbe`로 관찰해 2편이 요구하는 애니메이션 이름 목록(`run`, `jump`, `attack_up`, `attack_down`, `hurt`, `fever`, `victory` 등)을 수집합니다.
  - 1편 `.json`의 애니메이션 이름이 2편과 다르면 ① 오프라인 JSON 전처리 단계에서 이름을 치환하거나 ② 런타임 `SetAnimation` Prefix에서 별칭 테이블로 매핑합니다.
  - 2편에 새로 추가된 동작(신규 기믹·대시·특수 모션 등)은 1편의 가장 유사한 동작(`attack` / `jump` / `press` 등)으로 폴백 매핑합니다.
- **보이스/SE**: 1편에서 추출한 캐릭터 음성(`.wav`/`.ogg`)을 2편의 오디오 재생 메서드 훅에서 선택 캐릭터 기준으로 치환합니다.

### Phase 3 — 독립 캐릭터 슬롯 등록 + 1편 스킬/패시브 재현
- **난이도**: 높음 (커스텀 곡·태그 이식 완료 후 검토)
- **캐릭터 슬롯 추가**: 2편 캐릭터 DB(1편의 `DBConfigCharacter` 대응)에 가상 캐릭터 엔트리를 주입하고, 로비 선택 화면 일러스트·스탠딩 Spine·이름/설명 텍스트를 함께 연결합니다(가상 곡/가상 태그 주입과 동일 구조).
- **스킬·체력 체계 연계**: 2편은 왼쪽 상단 6하트 시스템으로 알려져 있으므로, 1편의 HP 기반 캐릭터 패시브(예: 최대 체력 200/250/300, 피격 피해 감소, 회복량 증가 등)는 [MD2_PLAYBOOK.md 8장](MD2_PLAYBOOK.md#8-2편-전용-아이디어추가-기능-후보)의 **1편식 `250` 체력바 복원 기능**과 연계하거나 6하트 규칙으로 환산합니다.

---

## 3. 핵심 기술 변수 및 대응책 (리스크 매트릭스)

| 변수 | 위험 내용 | 대응책 |
|---|---|---|
| **Spine 런타임 버전 차이** | 1편(Unity 2019.4 · Spine 3.8 계열)과 2편(Spine 4.0 / 4.1 / 4.2 가능성)의 `.json` / `.atlas` 스키마가 호환되지 않을 수 있음 (`curve` 배열 형식, `bones`/`skins` 필드 구조 등) | 출시 후 `Il2Cppspine-unity.dll`에서 Spine 버전을 확인하고, 버전이 다르면 1편 `.json`/`.atlas`를 2편 Spine 포맷으로 자동 변환하는 오프라인 컨버터 스크립트 작성 |
| **셰이더 · PMA(Premultiplied Alpha) 차이** | 2편이 URP 또는 새 Spine 셰이더를 쓰면 1편 셰이더 이름 하드코딩 시 분홍색(`Hidden/InternalErrorShader`) 또는 테두리 깨짐 발생 | 셰이더 이름을 하드코딩하지 않고 2편 원본 캐릭터의 `Material`을 복제(`new Material(origMat)`)해 `mainTexture`만 교체. PMA 여부는 설정으로 전환 가능하게 설계 |
| **스케일 · 피벗 · 레인 높이 차이** | 1편 캐릭터가 2편 화면에서 너무 크거나 작거나, 발 위치가 바닥과 어긋날 수 있음 | 세트 폴더별 보정 설정(`scale`, `offsetX`, `offsetY`)을 읽어 `Transform`에 반영 |
| **로비 / 결과 화면 프리팹 분리** | 배틀 씬은 Spine인데 로비·결과 화면은 정적 일러스트나 별도 UI Spine(`SkeletonGraphic`)을 쓸 수 있음 | Phase 1은 배틀 씬 우선 적용 후, 로비·결과 화면은 별도 패치로 분리 |
| **저작권 · 재배포 금지** | 1편 게임에서 추출한 Spine 에셋·보이스는 원저작물 | **저장소·릴리스에 1편 에셋 파일 절대 미포함.** 사용자가 소유한 1편 설치본에서 로컬 추출·변환해 `skin test/character/`에 배치하는 도구/가이드만 제공 |

---

## 4. 출시 당일 실측 체크리스트 (5분 확인)

2편 사본 덤프 및 첫 실행이 끝나면 아래 4가지만 먼저 확인해 이 문서에 기록합니다.

- [ ] **Spine 버전**: `Il2Cppspine-unity.dll` 덤프에서 `SkeletonJson` / `SkeletonBinary` / `SpineVersion` 확인 (예: `3.8` vs `4.1` vs `4.2`)
- [ ] **배틀 캐릭터 컴포넌트**: 캐릭터 프리팹이 `SkeletonAnimation`인지, `MeshRenderer` 머티리얼 셰이더 이름과 PMA 사용 여부 확인
- [ ] **애니메이션 목록**: `CallProbe.txt`에 `AnimationState::SetAnimation`을 등록해 1곡 플레이 중 호출되는 모든 애니메이션 클립 이름 수집
- [ ] **캐릭터 DB 구조**: 캐릭터 목록·선택 인덱스·스킬 정의 클래스 이름(1편 `DBConfigCharacter` 대응) 확인
