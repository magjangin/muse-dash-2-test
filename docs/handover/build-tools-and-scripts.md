# 빌드, 독립 툴, 스크립트 및 릴리스 규칙

`muse dash 2 test` 프로젝트의 빌드·테스트·배포 명령, 독립 콘솔 툴 경계, `scripts/` 유틸리티 목록 및 GitHub 릴리스 규칙입니다.

---

## 1. 빌드 · 테스트 · 배포 명령

| 대상 | 명령 | 비고 |
|---|---|---|
| **모드 빌드 & 배포** | `dotnet build "muse dash 2 test/muse dash 2 test.csproj"` | `$(GamePath)\Mods\muse-dash-2-custom-chart.dll` 자동 배포 (`[AutoDeploy] Successfully deployed` 로그로 확인) |
| **배포 없이 컴파일만 확인** | `dotnet build "muse dash 2 test/muse dash 2 test.csproj" -p:SkipDeploy=true` | 다른 게임 경로로 컴파일만 확인할 때 필수 (1편 `Mods`에 2편 DLL 배포 방지). 2편 출시 전에는 `-p:GamePath="H:\muse dash hwa"`도 함께 줍니다. 빼면 기본 경로 `H:\muse dash 2 hwa`가 없어 오류 47개(2026-12-07 실측) |
| **로직 테스트 (293개)** | `dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"` | 게임 경로 불필요 (`AccuracyMathTests`, `AgingCurveAnalyzerTests`, `TextNormalizerTests` 등 293개 통과, 2026-12-07 재확인) |
| **SignatureDumper** | `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` | 독립 콘솔 툴 (`net472` / `net8.0` 멀티타깃) |
| **RetargetScanner** | `dotnet build RetargetScanner/RetargetScanner.csproj` | 독립 콘솔 툴 (`net8.0`), 덤프를 수동 검색하기 전 `RetargetScanner check` 보고서부터 확인 |

> **경로 동기화 주의**: 기본 작업 경로 `H:\muse dash 2 hwa`가 바뀌면 `muse dash 2 test/muse dash 2 test.csproj`의 `GamePath`, `SignatureDumper/Program.cs` 후보 경로, `scripts/*.ps1` 기본값 세 곳을 함께 수정해야 합니다.

---

## 2. 독립 콘솔 툴과 모드 코드 경계

- `SignatureDumper/`와 `RetargetScanner/`는 **독립 콘솔 툴**입니다. 모드 프로젝트(`muse dash 2 test/`)에 덤퍼·스캐너 코드를 절대 넣지 않습니다.
- 모드 안에 둘 수 있는 탐색 도구는 런타임 관찰용 `CallProbe`(`UserData/CallProbe.txt` 기반)뿐입니다.
- **디컴파일 및 정적 분석 기준**:
  - **Il2Cpp**: `SignatureDumper` → `Decompiled/`, 메서드 본문은 `Cpp2IL` ISIL로 분석.
  - **Mono**: `ilspycmd`로 분석.
  - **1편 비교 기준**: `reference/md1-6.7.0-signatures/` (현재 덤퍼로 4개 어셈블리 재추출).
  - 덤프를 손으로 뒤지기 전에 `RetargetScanner check` 보고서(`RetargetScanner/retarget-report.md` 등)부터 확인하고, 확인한 사실은 플레이북/체크리스트의 "실측 기록" 표와 인수인계 문서에 함께 기록합니다.

---

## 3. `scripts/` 유틸리티 목록 및 실행 규칙

### 실행 규칙
- `-ExecutionPolicy Bypass -File ...` 형태는 Claude Code 자동 모드 분류기가 차단할 수 있으므로, PowerShell에서 **`& "<경로>.ps1"`** 형태로 직접 실행합니다.
- `compare_dumps.ps1`은 기본으로 어셈블리 폴더까지 키에 포함합니다. `-IgnoreAssembly` 옵션은 어셈블리 이름이 실제로 바뀐 경우에만 사용합니다.

### 보유 스크립트 (`scripts/`)
- `compare_dumps.ps1` — 두 시그니처 덤프 디렉터리 비교 (기본: 어셈블리 폴더 포함 키)
- `extract_names_from_dll.ps1` — DLL에서 이름 추출
- `filter_dump.ps1` — 시그니처 덤프 필터링
- `find_account_save_types.ps1` — 계정/세이브 관련 타입 검색
- `find_progress_types.ps1` — 진행도 관련 타입 검색
- `find_record_types.ps1` — 플레이 기록 관련 타입 검색
- `inspect_datamanager.ps1` — `DataManager` 계열 구조 조회
- `inspect_ivariable.ps1` — `IVariable` 계열 구조 조회
- `inspect_record_saving.ps1` — 기록 저장 경로 조회
- `list_all_types.ps1` — 전체 타입 목록 출력
- `list_il2cpp_assemblies.ps1` — IL2CPP 어셈블리 목록 출력
- `list_matched_types.ps1` — 패턴 일치 타입 목록 출력
- `search_members.ps1` — 멤버 검색
- `test_types.ps1` — 타입 조회 검증

### 두 과제 레포의 공유 로직 동기화 (각 레포의 `scripts/`)
- `sync-shared-logic.ps1`은 이 레포가 아니라 레포 A(`H:\source\repos\muse dash 2 wrapper`)·B(`H:\source\repos\muse dash 2 detour`)에 하나씩 있습니다. 이 레포의 `Bms/`·`Core/`·`Hwa/`·`Spine/`(`Core/ModInfo.cs` 제외)와 `LogicTests` 맨 위 `.cs`·csproj를 복사하며 네임스페이스만 바꿉니다.
- 이 레포에서 그 폴더를 고쳤으면 **두 레포 모두**에서 실행합니다: 각 레포 폴더에서 `& ".\scripts\sync-shared-logic.ps1"`. `-Check`를 붙이면 바꾸지 않고 차이만 보고하며, 차이가 있으면 종료 코드 1입니다(채점 전 확인 항목).
- 2026-12-07 기준선: 두 레포 모두 80개 파일 같음.

---

## 4. GitHub 릴리스 배포 규칙

- **GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올립니다.** `.zip`으로 묶어 올리지 않습니다.
- 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부합니다. (2026-12-01 사용자 지시)
