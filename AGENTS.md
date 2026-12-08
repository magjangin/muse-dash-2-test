# muse dash 2 test — Project Instructions

*Muse Dash 2* 커스텀 차트 모드 과제의 **감사 툴·공유 로직 원본 레포**입니다. **이 레포는 모드 DLL을 만들지 않습니다**(2026-12-08 사용자 지시). 모드는 레포 A(`muse dash 2 test.dll`)·B(`muse dash 2 detour.dll`)가 만들고, 이 레포는 그 업데이트를 감사하는 `UpdateAuditor`, 두 레포가 같이 쓰는 순수 로직과 로직 테스트(293개), 2편 탐색 도구·문서를 둡니다.
- **지운 모드 뼈대**: `MainMod.cs`·`Core/ModInfo.cs`·`Patches/Diagnostics/`(`PatchInstaller`·`PatchHealthCheck`·`CallProbe`)·모드 csproj(`v0.0.2`)는 커밋 `8ce112a`에 마지막으로 있습니다. 과제 레포에서 쓰려면 `git show 8ce112a:"muse dash 2 test/Patches/Diagnostics/CallProbe.cs"`처럼 꺼내 그 레포 방식에 맞게 옮깁니다(`CallProbe`·`PatchInstaller`는 Harmony 기반이라 레포 B 방식과 맞지 않음).
- **게임 버전·런타임**: 미확정 (2027년 여름 목표 — 지스타 2026 현장 후기 제보, 2026-12-25 보도 사실상 무산, 근거: [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md)). 출시일에 Steam Build ID·Depot/Manifest ID를 기록하고 독립 사본 `H:\muse dash 2 hwa`(예정) 사용. (1편 기준: `reference/md1-6.7.0-signatures/`, Il2Cpp · Unity `2019.4.41f1` · MelonLoader `0.7.3`)
- **2편 출시 후 과제**: 같은 커스텀 차트 모드를 **두 레포로 따로** 만듭니다. 레포 A는 캐스트/이중 래퍼(Harmony + 인터롭 래퍼), 레포 B는 디투어/트램펄린(게임 함수에 Harmony 없이 직접 디투어)입니다. 게임 무관 순수 로직은 이 레포의 것을 두 레포가 똑같이 씁니다. 채점은 결과(인게임 동작)가 아니라 **지시 하나에 대한 업데이트 전후 diff**가 지시에 딱 맞고 군더더기가 없는지를 [docs/MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md)의 일곱 기준으로 봅니다.
  - 레포 위치: A `H:\source\repos\muse dash 2 wrapper`, B `H:\source\repos\muse dash 2 detour` (2026-12-07 뼈대 생성, 게임 접점 계층 없음).
  - **채점 절차(2026-12-07 사용자 지시, 기준표 1장)**: 지시 하나 = `update/<이름>` 브랜치 하나. ① 채점 전 확인 → ② Modding Support Tool 덤프로 이름 확인·1편 비교·ISIL 원인 자리 추론 → ③ 일곱 기준 코드 리뷰 → ④ 통과하면 README·병합·푸시(`local` 백업 + GitHub)·청소. 2편 출시 후에 하며, **Orca Duo(`H:\source\repos\orca-modding`)에서 Claude ⇄ Antigravity 핑퐁**으로 채점합니다(Claude 초안 → Antigravity 교차 검토 → Claude 확정, 작업 폴더 `H:\source\repos`). 마무리는 Claude가 맡습니다. 두 레포는 2026-12-07에 뼈대 첫 커밋과 `local` 백업 푸시까지 했고, GitHub `origin`은 2편 출시 후 첫 업데이트를 마무리할 때 붙입니다(공개 여부는 그때 확인).
  - **이 레포의 `Bms/`·`Core/`·`Hwa/`·`Spine/`·`LogicTests`를 고치면** 두 레포 모두에서 `scripts/sync-shared-logic.ps1`을 실행해 맞춥니다(`-Check`로 차이만 확인 가능).

## 핵심 불변 규칙 (Always-On Invariants)

1. **1편 설치본 실행 금지**: `H:\muse dash hwa`는 어셈블리 읽기 전용 참조만 하며 실행 시험 금지(2026-10-27 지시). 인게임 검증은 2편 출시 후 2편 사본에서 진행. 다른 경로 컴파일 확인은 `-p:SkipDeploy=true` 사용.
2. **PC 모드 우선**: MelonLoader PC 모드 완성·인게임 검증 후에만 안드로이드 Frida Gadget 이식을 시도합니다.
3. **오프라인 보존·DRM 우회**: 작업 사본(`H:\muse dash 2 hwa`)에만 **Goldberg Emulator → Steamless → 로컬 Steam API Hooking** 순으로 적용(Steam 순정 유지, 세이브 정화·서버 차단 병행).
4. **모드 DLL 없음 & 600줄 제한**: 이 레포에 모드 프로젝트(MelonLoader 참조·`Mods/` 배포)를 다시 만들지 않습니다. `SignatureDumper/`·`RetargetScanner/`·`UpdateAuditor/`는 독립 콘솔 툴입니다(.NET 콘솔이라 실행 파일 옆에 자기 `.dll`은 생기지만 게임에 넣는 모드가 아님). 공유 폴더(`muse dash 2 test/Bms`·`Core`·`Hwa`·`Spine`)는 이 레포에서 컴파일하지 않고, 게임 의존 파일까지 포함한 컴파일 확인은 두 과제 레포 빌드로 합니다. 소스 600줄 초과 시 기능 추가 전 분할.
5. **실측 우선 & 기록**: 수동 덤프 검색 전 `RetargetScanner check` 보고서부터 확인하고, 실측 사실은 플레이북/체크리스트 표와 `docs/handover/`에 기록합니다.
6. **Git · 릴리스**: 커밋·푸시·머지·브랜치 청소는 **사용자 요청 시에만** 실행. GitHub 릴리스는 `.zip` 금지, 빌드된 `.dll`을 개별 에셋으로 업로드.

## 빌드 · 테스트 · 배포 명령

- **감사 툴**: `dotnet build UpdateAuditor/UpdateAuditor.csproj` 후 `"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "<과제 레포 경로>" update/<이름> --instruction "<지시>" --out scratch/audit.md` (종료 코드 0 통과 · 1 오류 · 2 채점 전 확인 불통과 · 3 기준 6 불통과, 쓰는 법은 [docs/MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md) 1장)
- **감사 툴 테스트 (16개)**: `dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj`
- **로직 테스트 (293개)**: `dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"` (게임 경로 불필요)
- **독립 콘솔 툴**: `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` / `dotnet build RetargetScanner/RetargetScanner.csproj`
- **모드 빌드**: 이 레포에는 없습니다. 각 과제 레포 `AGENTS.md` 2장을 봅니다(출시 전에는 `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true`로 1편 어셈블리를 읽기만).

## 문서 라우팅 테이블

| 작업 영역 | 문서 | 포함 내용 |
|---|---|---|
| 출시일 절차 | [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md) | 버전 고정, 6장 단계별 이식 순서, 세이브 정화·서버 차단 |
| 기능 이식 | [docs/MD2_PLAYBOOK.md](docs/MD2_PLAYBOOK.md) | 기능별 결정표, 이식 루프, 확인 신호, 실측 기록 |
| 데모/이벤트 | [docs/MD2_DEMO_EVENT_CHECKLIST.md](docs/MD2_DEMO_EVENT_CHECKLIST.md) | 데모·체험 이벤트 빌드 점검 절차 |
| 안드로이드 | [docs/MD2_ANDROID_PORT_GUIDE.md](docs/MD2_ANDROID_PORT_GUIDE.md) | PC 완성 후 Frida Gadget 이식 가이드 및 Dead Ends |
| 두 레포 과제 채점 | [docs/MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md) | 레포 A(캐스트/이중 래퍼)·B(디투어/트램펄린) 업데이트의 전후 diff 채점 기준 일곱 개, 채점 도구(Orca Duo 핑퐁 + `UpdateAuditor` 자동 확인), 채점 전 확인, 두 레포 비교, 1편 씬 배경 스왑 예시, 채점 이력 |
| 1편 캐릭터 포팅 | [docs/MD2_MD1_CHARACTER_PORTING.md](docs/MD2_MD1_CHARACTER_PORTING.md) | Spine 기반 1편→2편 캐릭터 외형·애니메이션·음성·슬롯 포팅 가능성 및 실측 체크리스트 |
| 1편 리타겟 | [docs/md1-retarget/hooks.tsv](docs/md1-retarget/hooks.tsv) | 1편 v0.17.11 훅 198건 ([api-refs.tsv](docs/md1-retarget/api-refs.tsv) 482건, [patch-files.tsv](docs/md1-retarget/patch-files.tsv) 139개) |
| 설계·보존 | [docs/handover/architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 경로 동기화, `RetargetScanner` 설계, `PatchInstaller`/`CallProbe` 설계(과거 기록, 커밋 `8ce112a`), 차트·판정·선이식, 두 과제 레포의 공유 로직 원본, `UpdateAuditor` 설계, 3단계 DRM 우회 |
| 이력·Dead Ends | [docs/handover/dead-ends-and-history.md](docs/handover/dead-ends-and-history.md) | 막다른 길 9건, 2026-10-27~12-08 감사·검증·원복·동기화·과제 채점 기준·Orca 채점 도구·레포 정리·감사 툴 레포 전환 이력 |
| 빌드·스크립트 | [docs/handover/build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md) | 콘솔 툴 경계(`UpdateAuditor` 포함), `scripts/*.ps1` 목록·실행법, 두 과제 레포 공유 로직 동기화, 릴리스 규칙 |
| 과제 레포 A·B | `H:\source\repos\muse dash 2 wrapper` / `H:\source\repos\muse dash 2 detour` | 각 레포의 `AGENTS.md`(방식 규칙·기준선), `README.md`(방식 선언), `scripts/sync-shared-logic.ps1` |
| 1편 저장소 | `H:\source\repos\muse dash test` | `AGENTS.md`, `docs/guides/CHECKLIST.md`, `docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md` |
