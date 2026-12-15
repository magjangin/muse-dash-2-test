# 빌드, 독립 툴, 스크립트 및 릴리스 규칙

`muse dash 2 test` 프로젝트의 빌드·테스트·배포 명령, 독립 콘솔 툴 경계, `scripts/` 유틸리티 목록 및 GitHub 릴리스 규칙입니다.

---

## 1. 빌드 · 테스트 · 배포 명령

| 대상 | 명령 | 비고 |
|---|---|---|
| **모드 빌드** | (이 레포에는 없음) | 2026-12-08부터 이 레포는 모드 DLL을 만들지 않습니다. 레포 A `muse dash 2 test.dll`·B `muse dash 2 detour.dll`은 각 레포 `AGENTS.md` 2장의 명령으로 빌드합니다(출시 전에는 `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true`로 1편 어셈블리를 읽기만 하며, 다른 경로 컴파일 확인은 `-p:SkipDeploy=true` 사용). 지운 모드 csproj(`muse-dash-2-custom-chart.dll`)는 커밋 `8ce112a`에 있습니다 |
| **UpdateAuditor** | `dotnet build UpdateAuditor/UpdateAuditor.csproj` | 독립 콘솔 툴 (`net8.0`). 과제 레포 업데이트 브랜치 감사, 쓰는 법은 4장 |
| **UpdateAuditor 테스트 (16개)** | `dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj` | diff 해석·빌드 출력 세기·기준 6 grep·보고서 양식 |
| **로직 테스트 (293개)** | `dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"` | 게임 경로 불필요 (`AccuracyMathTests`, `AgingCurveAnalyzerTests`, `TextNormalizerTests` 등 293개 통과, 2026-12-07 재확인) |
| **SignatureDumper** | `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` | 독립 콘솔 툴 (`net472` / `net8.0` 멀티타깃) |
| **RetargetScanner** | `dotnet build RetargetScanner/RetargetScanner.csproj` | 독립 콘솔 툴 (`net8.0`), 덤프를 수동 검색하기 전 `RetargetScanner check` 보고서부터 확인 |

> **경로 동기화 주의**: 기본 작업 경로 `H:\muse dash 2 hwa`가 바뀌면 두 과제 레포 csproj의 `GamePath`, `SignatureDumper/Program.cs` 후보 경로, `UpdateAuditor/PreChecks.cs`의 `DefaultGamePath`, `scripts/*.ps1` 기본값을 함께 수정해야 합니다.

---

## 2. 독립 콘솔 툴과 모드 코드 경계

- `SignatureDumper/`·`RetargetScanner/`·`UpdateAuditor/`는 **독립 콘솔 툴**입니다(.NET 콘솔이라 실행 파일 옆에 자기 `.dll`은 생기지만 게임에 넣는 모드가 아님). 이 레포에는 모드 프로젝트가 없고(2026-12-08), 과제 레포 모드에도 덤퍼·스캐너·감사 코드를 넣지 않습니다.
- 공유 폴더(`muse dash 2 test/Bms`·`Core`·`Hwa`·`Spine`)는 이 레포에서 컴파일하지 않고, 게임 의존 파일까지 포함한 컴파일 확인은 두 과제 레포 빌드로 합니다.
- **소스 600줄 제한**: 소스 파일이 600줄을 초과하면 기능 추가 전에 분할합니다.
- **모드 뼈대 복원**: 지운 모드 뼈대(`MainMod.cs`·`Core/ModInfo.cs`·`Patches/Diagnostics/`[`PatchInstaller`·`PatchHealthCheck`·`CallProbe`]·모드 csproj `v0.0.2`)는 커밋 `8ce112a`에 마지막으로 있습니다. 과제 레포에서 쓰려면 `git show 8ce112a:"muse dash 2 test/Patches/Diagnostics/CallProbe.cs"`처럼 꺼내 그 레포 방식으로 옮깁니다(`CallProbe`·`PatchInstaller`는 Harmony 기반이라 레포 B 방식과 맞지 않음).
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
- **줄바꿈 주의**: 스크립트는 바이트를 그대로 비교합니다. 이 레포 작업 폴더에는 예전에 LF로 받아 둔 파일이 섞여 있어, 새로 꺼낸(CRLF) 과제 레포 사본과 비교하면 내용이 같아도 "다름"이 나옵니다(2026-12-08 실측 10개). 평소 작업 폴더끼리 비교는 둘 다 같은 상태라 통과합니다. `UpdateAuditor`는 이 때문에 원본도 커밋에서 새로 꺼내 비교합니다.

---

## 4. UpdateAuditor (과제 업데이트 감사)

채점 기준표([MD2_ASSIGNMENT_RUBRIC.md](../MD2_ASSIGNMENT_RUBRIC.md) 1장)에서 기계로 할 수 있는 부분을 대신합니다. 판정이 필요한 기준(1~5, 7)은 Orca 핑퐁에 그대로 남깁니다.

```bash
dotnet build UpdateAuditor/UpdateAuditor.csproj
"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "<과제 레포 경로>" update/<이름> --instruction "<지시>" --out scratch/audit.md
# 예: "UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "H:\source\repos\muse dash 2 wrapper" update/<이름> --instruction "<지시>" --out scratch/audit-A.md
```

| 하는 일 | 방법 |
|---|---|
| 전·후 커밋 | `git merge-base main <브랜치>` → 브랜치 끝 (`--base`로 기준 브랜치 변경) |
| 숫자 세 개 | `git diff --numstat` 추가·삭제 줄, 바뀐 파일 수, `git rev-list --count` 커밋 수 |
| 채점 전 확인(2장) | 전·후 커밋과 원본(HEAD)을 임시 `git worktree`로 꺼내 빌드 경고·오류 비교(`DOTNET_CLI_UI_LANGUAGE=en`, 같은 진단 줄은 한 번), 로직 테스트, `sync-shared-logic.ps1 -Check`. 작업자 체크아웃은 건드리지 않고 끝나면 worktree를 지움 |
| 기준 6 | 추가된 C# 줄에 기준표 grep 식 그대로(A `NativeHook\|Marshal\.(Read\|Write)\|il2cpp_`, B `\[HarmonyPatch\|\.Patch\(\|\.PatchAll\(`). 문서 줄은 보지 않음 |
| 참고 신호(판정 아님) | 기준 2: 공유 로직을 손으로 고친 파일 / 기준 4: 주석 처리한 코드·`Console.Write`·`Debug.Log(`·`TODO`·`FIXME`·`HACK` / 기준 7: 코드만 바뀌고 `.md` 변경 없음 / 브랜치 이름 `update/…` / 바뀐 C# 파일 600줄 초과 |
| 출력 | 기준표 6장 양식 초안(마크다운). 자동으로 못 채우는 칸은 `(핑퐁 판정)`·`<…>`로 남김 |

- 게임 경로: `H:\muse dash 2 hwa\MelonLoader`가 있으면 그 사본, 없으면(출시 전) `H:\muse dash hwa`를 읽기만 합니다(`-p:SkipDeploy=true`). `--game-path`로 바꿀 수 있습니다.
- 과제 레포 폴더 이름이 `muse dash 2 wrapper`/`muse dash 2 detour`여야 A/B를 알아봅니다(동기화 스크립트도 폴더 이름으로 네임스페이스를 정함).
- 종료 코드: 0 통과(자동 확인 범위) · 1 사용법/git 오류 · 2 채점 전 확인 불통과 · 3 기준 6 불통과.
- 2026-12-08 실측: 레포 B `chore/dll-name`(DLL 이름 변경) 감사 약 11초, 빌드 경고 0·오류 0, 로직 테스트 293개, 공유 로직 80개 같음. 레포 A 임시 사본에 `Marshal.ReadIntPtr` 줄과 공유 파일 수정을 일부러 넣었을 때 기준 6 불통과(파일:줄), 공유 로직 비교 불통과, 빌드 오류 증가를 모두 잡음.

---

## 5. Git 작업 및 GitHub 릴리스 배포 규칙

- **Git · 이식 순서**: 커밋·푸시·머지·브랜치 청소는 **사용자 요청 시에만** 실행합니다. 안드로이드 Frida Gadget 이식은 PC MelonLoader 모드 완성·인게임 검증 후에만 시도합니다.
- 이 레포는 모드 DLL을 만들지 않으므로 릴리스할 모드가 없습니다. 아래 규칙은 두 과제 레포의 모드 DLL에 적용합니다.
- **GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올립니다.** `.zip`으로 묶어 올리지 않습니다.
- 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부합니다. (2026-12-01 사용자 지시)
