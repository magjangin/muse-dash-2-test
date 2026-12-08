# Changelog

이 프로젝트의 주요 변경 사항을 기록합니다.
뮤즈대시 2는 미출시 상태(2027년 여름 목표)이므로 첫 인게임 검증 전까지는 GitHub Release 및 git 태그를 생성하지 않습니다.

## [감사 툴 레포 전환] - 2026-12-08

이 레포는 더 이상 모드 DLL을 만들지 않습니다. 모드 버전 번호(`0.0.2`)는 여기서 끝나고, 이후 모드 버전은 두 과제 레포가 따로 매깁니다.

### 추가
- `UpdateAuditor`: 과제 레포(A `muse dash 2 wrapper`, B `muse dash 2 detour`)의 업데이트 브랜치를 채점 기준표의 기계적인 부분으로 감사하는 독립 콘솔. 임시 worktree로 전·후 빌드 경고·오류 비교, 로직 테스트, 공유 로직 비교, 기준 6 grep, 숫자 세 개, 기준 2·4·7 참고 신호를 보고 6장 양식 초안을 씁니다.
- `UpdateAuditor.Tests`: 16개.

### 제거
- 모드 csproj(`muse-dash-2-custom-chart.dll`), `MainMod.cs`, `Core/ModInfo.cs`, `Patches/Diagnostics/`(`PatchInstaller`·`PatchHealthCheck`·`CallProbe`). 커밋 `8ce112a`에 마지막으로 있습니다.

### 변경 (과제 레포)
- 레포 A DLL 이름 `muse dash 2 test`, 레포 B DLL 이름 `muse dash 2 detour`(사용자 지정).

## [0.0.2] - 2026-11-30

### 개선 (모드 뼈대 · 진단)
- `PatchInstaller`: 다중 타깃 패치 클래스에서 일부 메서드/타깃이 실패해도 살아남은 정상 타깃을 개별 적용(`ApplySurvivingMethodPatches`)하도록 보강하고, `Prepare()`가 `false`를 반환한 클래스(`CallProbe` 대상 없음 등)는 `applied`에 세지 않도록 수정.
- `PatchHealthCheck`: `ResolveTargetMethod`를 `DeclaredOnly` 조회로 제한하여 부모 클래스로 이동한 메서드의 초록불 오진을 방지하고 `MethodType.StaticConstructor` 지원 추가.
- `CallProbe`: `Counts`, `CountsSinceFlush`, `_sequence` 접근을 `lock`으로 동기화하고 `FlushSummary` 스냅샷 처리 보완.

### 개선 (RetargetScanner)
- `HookExtractor`: `[HarmonyTargetMethod]` / `[HarmonyTargetMethods]` 어트리뷰트 기반 동적 타깃 인식 및 `ArgumentType.Ref` / `Out` (`&` 접미사) 지원 추가.
- `RetargetChecker` / `HarmonyRules`: 죽은 변수 `changedSig` 제거, 누락 타입 묶음과 무관하게 `okRefs + problemRefs == refs.Count` 일관성 유지, O(N²) `refs.Count(...)` 제거, `.ctor` 및 `HasInheritedMember`의 멤버 종류·시그니처 검증 강화.
- `GameAssemblies` / `ApiRefExtractor`: 다중 어셈블리 간 중복 `FullName` 안전 보관 및 `TypeSpecification` 검사로 제네릭 기반 게임 타입/멤버 참조 추출 지원.

### 수정 (BMS · WAV · 매니페스트 · 코어 · 스크립트)
- `BmsParser` / `BmsParser.Lexer`: base-36 `#BPM([0-9A-Za-z]{2})` 지원, `DetectWavCellWidth`에서 `#WAVLIST`/`#WAVEXT`/`#WAVCMD`가 셀 폭을 키우지 않도록 검증, `#BPMxx <= 0` 경고, `#` 및 `:` 고속 분기 가드, `(Tick, Channel)` 안정 정렬 적용.
- `BmsWavParser`: 보스 씬 정규식 경계 강화(`boss2` 오탐 방지) 및 컴파일된 정적 `Regex` 필드로 끌어올림, 도달 불가능한 dead code 제거.
- `HwaManifestLoader` / `BmsNoteMatcher`: `"커스텀 곡 아티스트"` 키 매핑 추가, `CultureInfo.InvariantCulture` 지정, 구분자 배열 상수화, `VerboseEnabled` 가드, 미사용 `using MelonLoader;` 제거.
- `AtomicFile` / `GameVersionCheck`: `Guid` 기반 고유 임시 파일명 및 `finally` 삭제 예외 방어, `docs/MD2_LAUNCH_CHECKLIST.md` 경로 갱신.
- `scripts/*.ps1`: `inspect_record_saving.ps1`(`-bor`), `extract_names_from_dll.ps1`(`ReadAllBytes`), `compare_dumps.ps1`(상대 `-Out` 해결·빈 파일 방어·`StreamWriter` 정리), `find_progress_types.ps1`(`AssemblyResolve` 재진입 가드) 수정.

### 테스트 · 문서
- `ChartFingerprintTests` 추가 및 회귀 테스트 보강(총 176개 통과), 중복 테스트 제거, 버전 `0.0.2` 및 문서 최신화.

## [0.0.1] - 2026-11-15

### 초기 구성
- 탐색 도구(`SignatureDumper`, `RetargetScanner`, `scripts/`), 모드 뼈대(`CallProbe`, `PatchInstaller`, `PatchHealthCheck`), 1편 순수 로직(`Bms/`, `Hwa/`, `Spine/`, `Core/`) 및 로직 테스트 170개 선이식.
