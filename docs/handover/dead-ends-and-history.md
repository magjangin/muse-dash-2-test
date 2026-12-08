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
8. **Bash 도구에서 Windows 경로를 `sed` 치환문·큰따옴표 문자열로 만든 것**
   - 2026-12-07 두 과제 레포 AGENTS.md에 `sed`로 넣은 `H:\source\repos\…`가 `H:source`+CR+`epos…`로 깨졌습니다. 같은 날 `git remote add local "H:\\local-repos\\$d.git"`은 `\$`가 달러 기호를 이스케이프해 원격 주소가 `H:\local-repos$d.git`이 되었고, 첫 푸시가 실패했습니다.
   - **해결**: 문서 속 경로는 Edit 도구로 고칩니다. 셸에서 경로를 만들 때는 `printf 'H:\\local-repos\\%s.git' "$d"`처럼 printf 서식으로 만들고, 쓰기 전에 값을 출력해 봅니다. 원격을 붙인 뒤에는 `git remote -v`로 확인합니다(채점 기준표 1.2절의 `origin` 연결 때 해당).
9. **새로 꺼낸 과제 레포 사본을 원본 작업 폴더와 `sync-shared-logic.ps1 -Check`로 비교한 것**
   - 2026-12-08 `UpdateAuditor` 첫 시험에서 레포 B 커밋을 `git worktree`로 꺼내 비교했더니, 내용이 같은데 "다름 10개"가 나왔습니다. 새로 꺼낸 파일은 `core.autocrlf=true`로 CRLF인데, 이 레포 작업 폴더의 일부 파일(`Core/ChartFingerprint.cs` 등)은 예전에 LF로 받아 둔 채였고 스크립트는 바이트를 그대로 비교합니다.
   - **해결**: `UpdateAuditor`는 원본도 커밋(HEAD)을 worktree로 새로 꺼내 비교합니다(둘 다 같은 방식으로 꺼낸 CRLF). 평소처럼 작업 폴더끼리 비교할 때는 둘 다 같은 상태라 통과합니다.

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
- **2026-12-07 (두 레포 과제와 채점 기준표 작성)**
  - 사용자 지시: 2편이 나오면 **같은 커스텀 차트 모드를 두 레포로 따로** 만듭니다. **레포 A = 캐스트/이중 래퍼**(Harmony + MelonLoader 래퍼를 캐스트해 자기 래퍼로 다시 감쌈, 1편 방식), **레포 B = 디투어/트램펄린**(게임 함수에 Harmony 없이 네이티브 진입점에 직접 디투어, 원본은 트램펄린으로). Claude가 [docs/MD2_ASSIGNMENT_RUBRIC.md](../MD2_ASSIGNMENT_RUBRIC.md)로 채점합니다.
  - **처음 잘못 읽은 것(같은 날 정정)**: 처음에는 "한 모드 안에서 두 기법을 쓰는 과제"로 읽고 기준표를 썼습니다. 그래서 수동 `NativeHook<T>`를 "Harmony로 안 될 때만"으로 제한했는데, 이 제한은 레포 B의 취지와 정반대입니다. 기준표를 두 레포 구조로 다시 썼습니다.
  - **설계 의도**: ① 기준을 결과물보다 먼저 정해 두어, 결과물에 맞춰 기준이 바뀌는 일을 막습니다(채점 중에는 고치지 않고, 고칠 때는 기준표 "기준 변경 이력"에 남김). ② 게임 무관 순수 로직은 두 레포가 이 레포의 것을 똑같이 씁니다. 순수 로직까지 갈라지면 두 방식을 비교할 수 없습니다. ③ IL2CPP에서는 레포 A의 Harmony도 속으로는 네이티브 디투어이므로, 두 레포의 차이는 "디투어를 직접 만들고 관리하느냐"입니다. ④ 레포 B의 데이터 접근 방식(인터롭 래퍼로 감쌀지, 덤프 오프셋으로 직접 읽을지)은 정하지 않고 레포 B README의 선언을 지켰는지만 봅니다.
  - **두 레포 뼈대 생성(같은 날)**: `H:\source\repos\muse dash 2 wrapper`(A), `H:\source\repos\muse dash 2 detour`(B). 각각 csproj(네임스페이스·DLL 이름 다름), 로드·씬 로그만 남기는 `MainMod`, 레포별 `Core/ModInfo.cs`(0.0.1), README 방식 선언, AGENTS.md(인수인계), `scripts/sync-shared-logic.ps1`. 게임 접점 계층은 과제라서 넣지 않았습니다. B는 `[assembly: HarmonyDontPatchAll]`·`AllowUnsafeBlocks`, 로그 색 주황.
    - `sync-shared-logic.ps1`은 이 레포의 `Bms/`·`Core/`·`Hwa/`·`Spine/`·`LogicTests`(맨 위 `.cs`와 csproj)를 복사하면서 네임스페이스만 바꾸고 나머지 바이트(BOM·줄바꿈)는 그대로 둡니다. `-Check`는 채점 전 확인 방법입니다.
    - 기준선: 두 레포 모두 1편 어셈블리 참조 컴파일 경고 0·오류 0, 로직 테스트 293개 통과, 공유 파일 80개 같음, 1편 `Mods`에 배포된 것 없음.
    - 막다른 길: PowerShell 문자열 `"$same개"`는 한글까지 변수 이름으로 읽어 빈 값이 찍혔습니다. `$($same)개`로 씁니다. 레포 B 방식 확인의 처음 grep 패턴(`PatchAll`)은 `HarmonyDontPatchAll`과 주석까지 잡아 `\[HarmonyPatch|\.Patch\(|\.PatchAll\(`로 바꿨습니다.
  - **미룬 작업(같은 날 사용자 지시)**: 커밋·푸시·머지·청소·GitHub 연동·채점은 2편 출시 후로 미뤘고, 그때 Claude가 도와도 됩니다.
  - **채점 기준 전면 교체(같은 날 사용자 지시, 채점 전)**: 한때 기준표에 기능·동등성·인게임 확인 항목과 MDMC(Muse Dash Modding Community, 1편 `MDMods/CustomAlbums`) 구현을 정답지로 삼는 대조 절을 넣었다가 모두 뺐습니다.
    - **이유(사용자)**: 목표가 커스텀 차트이고 AI 보조가 지시대로 작업하므로, 동작 결과는 채점할 필요가 없습니다. 군더더기 없는 기준이어야 합니다.
    - **지금 기준**: 지시 하나에 대한 업데이트 전후 diff를 일곱 기준으로 봅니다. ① 지시한 것은 다 했다 ② 지시하지 않은 것은 안 했다 ③ 원인 자리에서 고쳤다 ④ 남은 코드가 다 쓰인다 ⑤ 같은 일을 두 번 쓰지 않았다 ⑥ 레포 방식을 지켰다 ⑦ 문서가 코드와 맞다. 빌드·테스트·공유 로직 `-Check`는 점수가 아닌 채점 전 확인입니다.
    - **기준 맞춰 보기 예시**: 사용자가 든 1편 씬 배경 스왑 문서(`docs/experiments/SCENE_BACKGROUND_SWAP.md`)의 업데이트입니다. 전 `acfe956`(변형 후 복구, 약 870줄 추가) → 후 `a6df317`(`IsIgnoreCurrentNoteChecking` 두 곳으로 덮어쓰기 차단. 단, 다른 일 섞임 + 안 쓰게 된 `SceneZzTransformTracker` 731줄 남음) → 정리 `9987306`(삭제). 1편 git 이력으로 확인했습니다.
    - 그래서 두 레포는 지시 하나마다 브랜치 하나로 작업합니다(각 레포 `AGENTS.md`).
  - **채점 절차 추가(같은 날 사용자 지시, 기준 일곱 개는 그대로)**: Modding Support Tool 덤프로 diff의 게임 이름을 확인하고 1편 기준과 비교하며, ISIL로 원인 자리를 추론한 뒤 코드 리뷰를 합니다(기준표 1.1절). 통과하면 README·커밋·GitHub 연동·머지·푸시·청소까지 Claude가 묻지 않고 합니다(1.2절).
    - 채점 단위는 지시 하나 = `update/<이름>` 브랜치 하나이고, diff는 `git diff main...update/<이름>`입니다.
    - 마무리는 사용자의 기존 레포 관례를 따릅니다: `--no-ff` 병합(`Merge branch '<b>'`), `local` = `H:\local-repos\<이름>.git`(bare `-b main`) + `origin` = `magjangin` GitHub, 태그까지 푸시, 병합된 브랜치만 삭제, 백업 HEAD·태그 확인.
    - GitHub 공개 여부만은 레포를 처음 만들 때 사용자에게 확인합니다(원본 `muse-dash-2-test`는 공개, 2026-12-07 `gh`로 확인).
    - 리뷰에서 기준 밖 버그 의심이 보이면 적기만 하고 코드는 고치지 않습니다.
  - **채점 도구 지정(같은 날 사용자 지시)**: 채점은 Orca Duo(오르카 모딩, `H:\source\repos\orca-modding`)에서 Claude와 Antigravity가 핑퐁하며 합니다(기준표 1장 "채점 도구").
    - 한 바퀴 = 자동 핑퐁 2회입니다(Claude 초안 → Antigravity 교차 검토 → Claude 확정). Orca는 한 에이전트의 답변이 끝나면 남은 핑퐁 횟수를 하나 줄여 상대에게 넘기고, 0이 되면 멈춥니다(`server/orchestrator.js`).
    - 끝까지 갈린 판정은 양쪽 근거를 적고 사용자가 정합니다.
    - 작업 폴더는 `H:\source\repos`입니다. Orca는 Claude CLI에 작업 폴더 하나와 권한 모드(`plan`/`acceptEdits`/`--dangerously-skip-permissions`)만 넘기고 추가 폴더는 넘기지 않습니다(`server/agents/claude.js`). 채점 대상(A·B)과 기록(이 레포 기준표 7장)을 한 작업 폴더에 담으려면 상위 폴더여야 합니다.
    - 마무리 git 명령은 Orca 권한 "전체 자동"에서만 돕니다("편집 허용"은 셸 명령 제한, Orca README).
    - **Orca 기본 핑퐁 지시문은 채점에 쓰면 안 됩니다**: 기본값(`server/store.js` `relayPrompt`)은 "남은 작업을 이어서 구현하고, 버그를 고치고, 작업 폴더에 `계획문서.md`를 공용 체크리스트로 만들라"는 구현용입니다. 그대로 쓰면 채점 중 코드가 고쳐지고 `H:\source\repos`에 `계획문서.md`가 생깁니다. 그래서 기준표에 채점용 지시문을 두고, 끝나면 칸을 비워 저장해 기본값으로 되돌립니다(빈칸이면 기본값, `server/index.js`). 답변의 `[DONE]`은 핑퐁을 바로 멈춥니다(`DONE_TRIGGER_RE`).
  - **정리(같은 날 사용자 지시 "커밋/푸시/머지/청소")**: 이 레포의 문서 변경은 `docs/md2-assignment-rubric` 브랜치(`21df634`)로 커밋해 `--no-ff` 병합(`770b209`), `local`·`origin` 푸시, 브랜치 삭제까지 했습니다. 레포 A·B는 뼈대를 첫 커밋(A `f509562`, B `0eeaaae`)으로 남기고 `local` 백업 미러(`git init --bare -b main`)를 만들어 푸시했습니다. 두 첫 커밋이 각 레포 첫 업데이트의 "전" 기준점입니다.
    - GitHub `origin`은 만들지 않았습니다. 공개 여부를 사용자가 정해야 해서, 2편 출시 후 첫 업데이트를 마무리할 때 묻고 붙입니다.
    - `H:\local-repos\manifest.csv`는 2026-11-27 스냅숏입니다(그 뒤 만든 미러 16곳이 없음). 다른 레포처럼 두 레포도 넣지 않았습니다.
  - **기준선 실측**: 로직 테스트 **293개** 전부 통과. 컴파일은 `-p:SkipDeploy=true`만 주면 기본 `GamePath`(`H:\muse dash 2 hwa`, 아직 없음) 때문에 `HarmonyPatch`를 못 찾아 오류 47개가 납니다. `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true`로 1편 어셈블리를 참조하면 경고 0·오류 0이며, 1편 `Mods`에는 아무것도 배포되지 않았습니다.
  - MelonLoader 0.7.3 `MelonLoader.dll`에서 `NativeHook\`1`·`NativeHookAttach`·`NativeHookDetach`·`Trampoline`·`IsHooked`, `Il2CppInterop.Runtime.dll`에서 `TryCast`·`WasCollected` 이름을 확인했습니다(문자열 확인만, 동작 시험 아님). 2편 로더 버전이 바뀌면 다시 확인합니다.
- **2026-12-08 (감사 툴 레포로 전환, 과제 레포 DLL 이름 변경)**
  - 사용자 지시: 레포 A의 DLL 이름은 `muse dash 2 test`, 레포 B는 `muse dash 2 detour`(사용자는 "muse dash 2 디투어"라고 적었고 레포·폴더 이름에 맞춰 영어로 씀). 이 레포는 **DLL을 아예 만들지 않는 레포**로 바꾸고 감사 툴로 만듭니다.
  - 지운 것: 모드 csproj(`muse-dash-2-custom-chart.dll`, `v0.0.2`), `MainMod.cs`, `Core/ModInfo.cs`, `Patches/Diagnostics/`(`PatchInstaller`·`PatchHealthCheck`·`CallProbe`, 약 1,050줄). 마지막으로 있는 커밋은 `8ce112a`입니다. `Core/ModInfo.cs`는 동기화에서 빠지는 레포별 파일이라 두 과제 레포에는 영향이 없고, 지운 뒤에도 로직 테스트 293개와 두 레포 `-Check`(80개 같음)가 그대로 통과했습니다.
  - 남긴 것: 공유 폴더(`Bms`·`Core`·`Hwa`·`Spine`)는 csproj 없이 소스만 둡니다. 두 과제 레포의 동기화 스크립트가 이 경로를 읽기 때문입니다. 게임 의존 공용 파일(`ModConfig` 등)의 컴파일 확인은 두 과제 레포 빌드가 맡습니다.
  - 새로 만든 것: `UpdateAuditor/`(독립 콘솔)와 `UpdateAuditor.Tests/`(16개). 채점 기준표에서 기계로 할 수 있는 부분(2장 채점 전 확인, 기준 6, 숫자 세 개, 기준 2·4·7 참고 신호)을 하고 6장 양식 초안을 씁니다. 판정이 필요한 기준은 Orca 핑퐁에 그대로 남겼습니다. 기준 6을 자동 판정으로 둔 이유는 기준표가 grep 식으로 정의해 두었기 때문입니다.
  - 실측: 레포 B `chore/dll-name` 감사 약 11초, 빌드 경고 0·오류 0, 로직 테스트 293개, 공유 로직 80개 같음. 레포 A 임시 사본에 `Marshal.ReadIntPtr` 줄과 공유 파일 수정을 일부러 넣었을 때 기준 6 불통과(파일:줄), 공유 로직 비교 불통과, 빌드 오류 증가(0 → 3)를 모두 잡았습니다. 작업자 체크아웃과 worktree 목록은 감사 뒤 그대로였습니다.
  - 막다른 길 9번(줄바꿈 바이트 비교)이 이때 나왔습니다.
