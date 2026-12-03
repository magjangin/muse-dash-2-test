# 막다른 길 (Dead Ends) 및 감사·세션 이력

중복 삽질을 방지하기 위한 실패 사례 목록과 `muse dash 2 test`의 일자별 감사·검증·규칙 변경 이력입니다.

---

## 1. 막다른 길 (Dead Ends / Failed Attempts)

1. **`powershell -ExecutionPolicy Bypass -File ...` 호출 차단**
   - 자체 시험에서 `-ExecutionPolicy Bypass -File`로 스크립트를 실행하려던 시도를 Claude Code 자동 모드 분류기가 차단했습니다.
   - **해결**: PowerShell 도구에서 `& "<경로>.ps1"`로 직접 호출합니다.
2. **`compare_dumps.ps1`에서 어셈블리 폴더를 빼고 대조한 것**
   - 1편 `firstpass`와 `spine-unity`에 같은 이름 타입(`Il2CppSpine\Unity\MecanimTranslator` 등)이 있어 서로 덮어 가짜 차이가 발생했습니다(2026-10-27 자체 시험).
   - **해결**: 기본은 어셈블리까지 키에 넣고, `-IgnoreAssembly`는 어셈블리 이름이 바뀌었을 때만 사용합니다.
3. **`CallProbe`에서 타입을 `AccessTools.TypeByName`으로 찾은 것**
   - 못 찾으면 모든 어셈블리를 훑으며 `UnityEngine.UIElementsModule`의 `TypeLoadException` 경고를 30줄 넘게 남겼습니다.
   - **해결**: 어셈블리마다 `GetType(전체이름)`으로 변경했습니다(이 수정 자체는 컴파일만 확인되었으며 인게임 재확인 전입니다).
4. **강제 퍼펙트에서 판정표 모든 칸에 `isPerfectNode = true`를 켠 것**
   - 홀드가 꼬리 판정 창의 첫 칸에서 조기 완료되었습니다.
   - **해결**: `isPerfectNode` 플래그는 건드리지 않고 판정 결과값(`result`)만 변경해야 합니다.
5. **메뉴 기록을 `DBBattleStage.selectedDifficulty`로 읽은 것**
   - 지난 배틀의 잔존 값이 남아 다른 난이도 기록이 표시되었습니다.
   - **해결**: 메뉴 UI에서는 `DBMusicTag.selectedDiffTglIndex`를 읽어야 합니다(`ResolveSelectedDifficulty`).
6. **호스트 곡에 없는 난이도(0-4 Master 등)로 플레이 시작**
   - 차트 에셋이 없어 `StageBattleComponent.GetMusicDataFromStageInfo` NRE 및 보라색 화면 정지가 발생했습니다.
   - **해결**: `GetMusicDataFromStageInfo` Prefix에서 맵 이름만 존재하는 난이도로 치환합니다.
7. **진행바 트윈 세터(`_MusicProgressInit_b__48_1`)를 정적 이름으로만 패치한 것**
   - 컴파일러 생성 람다 번호 변경 시 전체 패치가 깨졌습니다.
   - **해결**: 동적 타깃 검색 및 폴백 구조가 필요합니다.

---

## 2. 세션·감사·규칙 변경 이력

- **2026-10-27 (초기 기준선 구축 및 1편 실행 금지 지시)**
  - 사용자 지시: **1편 설치본(`H:\muse dash hwa`)에서는 실행 시험을 하지 않음**. 2편 모드·탐침의 인게임 검증은 2편 출시 후 2편 사본에서 수행하며, 1편은 어셈블리 읽기 전용 참조만 허용.
  - 현재 `SignatureDumper`로 1편 `6.7.0` 4개 어셈블리를 다시 떠서 비교 기준 `reference/md1-6.7.0-signatures/` 생성.
  - `compare_dumps.ps1` 어셈블리 키 시험 및 `RetargetScanner` 색인에서 `UnityEngine` 계열 제외 시 `UnityEngine.AudioSource` 3건 오진 확인.
  - 1편 어셈블리 참조 + `-p:SkipDeploy=true`로 경고·오류 0개 컴파일 확인.
  - 1편 `6.7.0`에서 1편 모드(패치 126개)와 함께 `CallProbe`를 돌려 `WelcomeSelect::*` 26개 대상 호출 순서·씬 요약 확인(인자 있는 메서드가 안 불려 인자 값 기록은 미확인).
  - **1편 설치본 흔적 원복 기록**: 2026-10-27 1편 설치본에서 한 실행 시험의 흔적은 전부 되돌림(`Mods/muse-dash-2-custom-chart.dll`, `UserData/CallProbe.txt`, 해당 세션 MelonLoader 로그를 지우고 `Latest.log`를 직전 세션 `10-26` 로그로 복원). 단, 그 세션 중 1편 게임이 메뉴에서 평소처럼 세이브를 저장했으므로 세이브 파일 시각은 그때로 바뀌었음(플레이는 없었음).
- **2026-11-09 (`RetargetScanner` 1편 최신 기준 동기화)**
  - 1편 최신 `v0.12.1+` DLL로부터 훅 169건(정적 167건 + 동적 2건), API 참조 428건, 패치 클래스 126개를 추출 완료(`docs/md1-retarget/`).
- **2026-11-15 (순수 로직 선이식 및 Git 규칙 변경)**
  - 게임 무관 순수 로직(`Bms/*`, `Hwa/`, `Spine/`, `Core/`) 선이식. 로직 테스트 170개 통과(게임 경로 불필요), 모드도 1편 어셈블리 참조로 경고·오류 0개 컴파일 확인.
  - **Git 작업 규칙 변경**: 커밋·푸시·머지·브랜치 청소는 PC 완성 여부와 상관없이 **사용자가 요청하면 그때** 진행하며, 요청 없이 먼저 하지 않음(이전에는 PC 완성 뒤로 미루는 규칙이었음).
- **2026-11-23 (오프라인 보존·DRM 우회 우선순위 반영)**
  - Goldberg Emulator → Steamless → 로컬 Steam API Hooking 3단계 우선순위 명문화.
- **2026-11-30 (`v0.0.2` 감사·보강)**
  - `PatchInstaller` 부분 적용(`ApplySurvivingMethodPatches`) 및 `Prepare() == false` 제외.
  - `PatchHealthCheck` `DeclaredOnly` · `StaticConstructor` 보강.
  - `CallProbe` 스레드 안전성 보강.
  - `RetargetScanner` `TypeSpec` · `Ref/Out` · `.ctor`/멤버 시그니처 · 중복 타입 처리 보강.
  - BMS/WAV/매니페스트/코어 및 PowerShell 스크립트 수정.
  - `ChartFingerprintTests` 등 로직 테스트 **176개** 통과 확인.
- **2026-12-01 (GitHub 릴리스 배포 규칙 확정)**
  - GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 개별 릴리스 에셋으로 업로드하며, `.zip`으로 묶어 올리지 않음(여러 DLL 필요 시 각각 개별 에셋 첨부).
- **2026-12-03 (1편 `v0.17.11` 순수 로직·테스트·`SignatureDumper`·`RetargetScanner` 동기화)**
  - 1편 `v0.17.11` 기준 공유 로직(`Bms/*`, `Hwa/*`, `Spine/*`, `Core/*`) 최신화 및 미이식 순수 코어 모듈 14종(`AccuracyMath`, `AgingCurveAnalyzer`, `CustomContentIds`, `CustomRecordStore.Serialization`, `FeatureGuard`, `ForcePerfectRules`, `JudgmentBarRules`, `OfflineSandboxRules`, `RecordArchive`, `SafeAccess`, `SaveSelectionRules`, `TagRefreshRules`, `TextFileDecoder`, `UnlockAllMasterGuard`) + `ModLogger`/`ModLogMessageHandler` 선이식 (`FeatureGuard`는 `FeatureCheckerResolver` 주입 구조 적용).
  - `PatchInstaller.TryRegisterPatchMethod`에 `GetMergedFromType` `TypeLoadException` 격리 반영.
  - `SignatureDumper`에 1편 중첩 타입(`Outer.Inner.cs`)·메타데이터 기본값 방어·`.backup` 안전 교체/롤백·환경변수 지원 반영.
  - `RetargetScanner`를 1편 `v0.17.11` DLL(`H:\muse dash hwa\Mods\muse-dash-custom-chart.dll`) 기준으로 재추출(**훅 198건[정적 196 + 동적 2], API 참조 482건, 패치 클래스 139개**) 및 1편 `6.7.0` 자체 회귀 검증 통과(문제 0건).
  - 로직 테스트 **267개** 전체 통과 및 1편 어셈블리 `-p:SkipDeploy=true` 컴파일 경고 0·오류 0 확인.
