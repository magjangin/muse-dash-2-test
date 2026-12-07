# muse dash 2 test — Project Instructions

*Muse Dash 2* 커스텀 차트·보존 모드 (`v0.0.2` 선이식 뼈대, 2026-12-06 테스트 293개 통과).
- **게임 버전·런타임**: 미확정 (2027년 여름 목표 — 지스타 2026 현장 후기 제보, 2026-12-25 보도 사실상 무산, 근거: [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md)). 출시일에 Steam Build ID·Depot/Manifest ID를 기록하고 독립 사본 `H:\muse dash 2 hwa`(예정) 사용. (1편 기준: `reference/md1-6.7.0-signatures/`, Il2Cpp · Unity `2019.4.41f1` · MelonLoader `0.7.3`)

## 핵심 불변 규칙 (Always-On Invariants)

1. **1편 설치본 실행 금지**: `H:\muse dash hwa`는 어셈블리 읽기 전용 참조만 하며 실행 시험 금지(2026-10-27 지시). 인게임 검증은 2편 출시 후 2편 사본에서 진행. 다른 경로 컴파일 확인은 `-p:SkipDeploy=true` 사용.
2. **PC 모드 우선**: MelonLoader PC 모드 완성·인게임 검증 후에만 안드로이드 Frida Gadget 이식을 시도합니다.
3. **오프라인 보존·DRM 우회**: 작업 사본(`H:\muse dash 2 hwa`)에만 **Goldberg Emulator → Steamless → 로컬 Steam API Hooking** 순으로 적용(Steam 순정 유지, 세이브 정화·서버 차단 병행).
4. **툴·모드 분리 & 600줄 제한**: `SignatureDumper/`·`RetargetScanner/`는 독립 콘솔 툴이며 모드 프로젝트에 넣지 않습니다(모드 내 탐색은 `CallProbe`만 허용). 소스 600줄 초과 시 기능 추가 전 분할.
5. **실측 우선 & 기록**: 수동 덤프 검색 전 `RetargetScanner check` 보고서부터 확인하고, 실측 사실은 플레이북/체크리스트 표와 `docs/handover/`에 기록합니다.
6. **Git · 릴리스**: 커밋·푸시·머지·브랜치 청소는 **사용자 요청 시에만** 실행. GitHub 릴리스는 `.zip` 금지, 빌드된 `.dll`을 개별 에셋으로 업로드.

## 빌드 · 테스트 · 배포 명령

- **모드 빌드 & 배포**: `dotnet build "muse dash 2 test/muse dash 2 test.csproj"` → `$(GamePath)\Mods\muse-dash-2-custom-chart.dll` (`[AutoDeploy] Successfully deployed`)
- **컴파일만 확인**: `dotnet build "muse dash 2 test/muse dash 2 test.csproj" -p:SkipDeploy=true`
- **로직 테스트 (293개)**: `dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"` (게임 경로 불필요)
- **독립 콘솔 툴**: `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` / `dotnet build RetargetScanner/RetargetScanner.csproj`

## 문서 라우팅 테이블

| 작업 영역 | 문서 | 포함 내용 |
|---|---|---|
| 출시일 절차 | [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md) | 버전 고정, 6장 단계별 이식 순서, 세이브 정화·서버 차단 |
| 기능 이식 | [docs/MD2_PLAYBOOK.md](docs/MD2_PLAYBOOK.md) | 기능별 결정표, 이식 루프, 확인 신호, 실측 기록 |
| 데모/이벤트 | [docs/MD2_DEMO_EVENT_CHECKLIST.md](docs/MD2_DEMO_EVENT_CHECKLIST.md) | 데모·체험 이벤트 빌드 점검 절차 |
| 안드로이드 | [docs/MD2_ANDROID_PORT_GUIDE.md](docs/MD2_ANDROID_PORT_GUIDE.md) | PC 완성 후 Frida Gadget 이식 가이드 및 Dead Ends |
| 1편 캐릭터 포팅 | [docs/MD2_MD1_CHARACTER_PORTING.md](docs/MD2_MD1_CHARACTER_PORTING.md) | Spine 기반 1편→2편 캐릭터 외형·애니메이션·음성·슬롯 포팅 가능성 및 실측 체크리스트 |
| 1편 리타겟 | [docs/md1-retarget/hooks.tsv](docs/md1-retarget/hooks.tsv) | 1편 v0.17.11 훅 198건 ([api-refs.tsv](docs/md1-retarget/api-refs.tsv) 482건, [patch-files.tsv](docs/md1-retarget/patch-files.tsv) 139개) |
| 설계·보존 | [docs/handover/architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 경로 동기화, `PatchInstaller`/`RetargetScanner`/`CallProbe` 설계, 차트·판정·선이식, 3단계 DRM 우회 |
| 이력·Dead Ends | [docs/handover/dead-ends-and-history.md](docs/handover/dead-ends-and-history.md) | 막다른 길 7건, 2026-10-27~12-03 감사·검증·원복·동기화 이력 |
| 빌드·스크립트 | [docs/handover/build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md) | 콘솔 툴 경계, `scripts/*.ps1` 목록·실행법, 릴리스 규칙 |
| 1편 저장소 | `H:\source\repos\muse dash test` | `AGENTS.md`, `docs/guides/CHECKLIST.md`, `docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md` |
