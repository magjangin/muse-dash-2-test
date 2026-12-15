# muse dash 2 test (AGENTS.md)

*Muse Dash 2* 커스텀 차트 모드 과제의 **감사 툴·순수 로직 원본 레포**입니다(모드 DLL 미빌드).
- **스택 · 과제**: C#/.NET 8 콘솔 툴(`UpdateAuditor`, `SignatureDumper`, `RetargetScanner`), 순수 로직(`Bms/`, `Core/`, `Hwa/`, `Spine/` · `LogicTests` 293개), 과제 레포 A(`muse dash 2 wrapper`)·B(`muse dash 2 detour`) 동기화 원본.
- **게임 · 검증 상태**: 2편 버전·런타임 미확정(2027년 여름 목표, 사본 `H:\muse dash 2 hwa` 예정). 1편 기준 `reference/md1-6.7.0-signatures/`(Il2Cpp · Unity `2019.4.41f1` · MelonLoader `0.7.3`)로 로직 테스트 293개 및 감사 툴 테스트 16개 검증.

## 핵심 불변 규칙 (Always-On Invariants)

1. **1편 설치본 실행 금지**: `H:\muse dash hwa`는 어셈블리 읽기 전용 참조만 하며 실행 시험 금지(다른 경로 컴파일 확인은 `-p:SkipDeploy=true`).
2. **PC 모드 우선**: MelonLoader PC 모드 완성·인게임 검증 후에만 안드로이드 Frida Gadget 이식 진행.
3. **오프라인 보존·DRM 우회**: 작업 사본(`H:\muse dash 2 hwa`)에만 **Goldberg Emulator → Steamless → 로컬 Steam API Hooking** 순 적용(Steam 순정 유지, 세이브 정화·서버 차단 병행).
4. **모드 DLL 없음 & 600줄 제한**: 이 레포에 모드 프로젝트를 두지 않으며 공유 로직 변경 시 두 과제 레포에서 `scripts/sync-shared-logic.ps1` 실행. 소스 600줄 초과 시 기능 추가 전 분할.
5. **실측 우선 & 기록**: 수동 덤프 검색 전 `RetargetScanner check` 보고서 확인, 실측 사실은 체크리스트·`docs/handover/`에 기록.
6. **Git · 릴리스**: 커밋·푸시·머지·브랜치 청소는 사용자 요청 시에만 실행. 과제 레포 GitHub 릴리스는 `.zip` 금지, `.dll` 개별 에셋 업로드.

## 빌드 · 테스트 · 실행

- **로직 테스트 (293개)**: `dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"`
- **감사 툴 & 테스트 (16개)**: `dotnet build UpdateAuditor/UpdateAuditor.csproj` · `dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj`
- **감사 실행**: `"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "<과제 레포 경로>" update/<이름> --instruction "<지시>" --out scratch/audit.md`
- **독립 콘솔 툴**: `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` · `dotnet build RetargetScanner/RetargetScanner.csproj`
- **모드 빌드**: 이 레포에 없음(두 과제 레포 `AGENTS.md` 참조, 출시 전 `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true`).

## 상세 문서 라우팅 (docs/handover/)

| 영역 | 문서 | 내용 |
|---|---|---|
| 설계·보존 | [architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 2편 버전·DRM 3단계 우회, 감사·과제(A/B)·Orca 핑퐁 설계, `RetargetScanner`·선이식 내역, `8ce112a` 모드 뼈대 |
| 빌드·스크립트 | [build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md) | 콘솔 툴 경계·빌드, `scripts/*.ps1`·공유 로직 동기화, `UpdateAuditor` 상세, 릴리스 규칙 |
| 이력·Dead Ends | [dead-ends-and-history.md](docs/handover/dead-ends-and-history.md) | 막다른 길 9건 및 2026-10-27~12-08 세션·감사·규칙 변경 이력 |
| 과제 채점 기준 | [MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md) | 레포 A·B 업데이트 diff 일곱 기준, Orca Duo 핑퐁·`UpdateAuditor` 절차 |
| 출시·기능·이식 | [MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md) | 출시일 절차([플레이북](docs/MD2_PLAYBOOK.md), [데모](docs/MD2_DEMO_EVENT_CHECKLIST.md), [안드로이드](docs/MD2_ANDROID_PORT_GUIDE.md), [캐릭터](docs/MD2_MD1_CHARACTER_PORTING.md)) |
| 1편 리타겟 | [hooks.tsv](docs/md1-retarget/hooks.tsv) | 1편 v0.17.11 훅 198건([api-refs.tsv](docs/md1-retarget/api-refs.tsv) 482건, [patch-files.tsv](docs/md1-retarget/patch-files.tsv) 139개) |
| 저장소 개요 | [README.md](README.md) | 레포 개요 및 구조 안내 |

> 연관 외부 저장소(`muse dash 2 wrapper` · `muse dash 2 detour` · `muse dash test`) 경로와 상세 내용은 [architecture-and-rationale.md](docs/handover/architecture-and-rationale.md)에 정리되어 있습니다.
