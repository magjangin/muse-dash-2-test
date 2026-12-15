# 아키텍처, 설계 의도 및 오프라인 보존 가이드

`muse dash 2 test`의 기술적 설계 결정, 순수 로직 선이식 내역, 핵심 훅 구조 및 오프라인 영구 보존 절차를 정리한 인수인계 문서입니다. (2편 미출시 상태 기준 검증은 전부 1편 `6.7.0` 기준)

---

## 1. 환경, 버전 고정 및 오프라인 보존 우선순위

- **대상 게임 버전·고정**: 미확정.
  - 출시일: 2027년 여름 목표(지스타 2026 현장 후기 제보, 미확정). 기존 2026-12-25 비공식 보도는 Steam 상점 미표기 및 지스타 제보로 사실상 무산(근거: [docs/MD2_LAUNCH_CHECKLIST.md](../../docs/MD2_LAUNCH_CHECKLIST.md) 맨 위).
  - 출시일에 Steam Build ID·Depot/Manifest ID를 기록하고, Steam 밖 독립 사본 `H:\muse dash 2 hwa`(예정)를 작업 기준으로 사용합니다. (1편은 `.acf` 없는 독립 사본으로 버전을 고정했습니다.)
- **런타임·디컴파일**: 미확정(1편은 Il2Cpp, Unity `2019.4.41f1`, MelonLoader `0.7.3`).
  - Il2Cpp이면 `SignatureDumper` → `Decompiled/`, 본문은 Cpp2IL ISIL로 분석합니다.
  - Mono이면 `ilspycmd`로 분석합니다.
  - 1편 비교 기준은 `reference/md1-6.7.0-signatures/`(2026-10-27에 현재 덤퍼로 4개 어셈블리를 다시 뜬 것)입니다.

### 오프라인 보존·DRM 우회 우선순위
작업용 독립 사본(`H:\muse dash 2 hwa`)의 Steam 독립 실행 및 오프라인 영구 보존 전환은 **Goldberg Emulator → Steamless → 로컬 Steam API Hooking** 순서로 적용합니다.

1. **Goldberg Emulator**: 사본의 `steam_api64.dll`(또는 `steam_api.dll`) 원본을 `.bak`으로 백업한 뒤 Goldberg DLL로 교체하고, `steam_settings/`(`steam_appid.txt`, 필요 시 `DLC.txt`·`offline.txt`)를 구성합니다.
2. **Steamless**: 사본 `.exe`에 SteamStub DRM이 걸려 독립 실행이 실패하거나 Steam 클라이언트를 강제 호출할 때만 언팩(`.unpacked.exe`로 교체, 원본 `.bak` 백업)합니다.
3. **로컬 Steam API Hooking**: 위 두 단계로 해결되지 않는 인게임 DLC·소유권 검증이 남아 있을 때만 모드 측 훅(`SteamApps.BIsDlcInstalled`, `SteamManager.DLCVerify` 등 1편 `OfflineCustomSandbox` 대응)으로 보완합니다.

> **원칙**: Steam 원본 설치본은 순정으로 유지하고, 위 처리는 **오프라인 작업용 독립 사본에만** 적용합니다. 온라인 랭킹·클라우드 동기화가 절대 발생하지 않도록 세이브 정화·서버 차단([docs/MD2_LAUNCH_CHECKLIST.md](../../docs/MD2_LAUNCH_CHECKLIST.md) 6장 1번)과 함께 운용합니다.

---

## 2. 설계 의도 (Design Rationale)

### 경로, 스냅샷 및 덤프 비교
- **작업용 사본 경로 동기화**: `H:\muse dash 2 hwa`는 1편 `H:\muse dash hwa` 관례를 따른 **추정**입니다. 두 과제 레포 csproj의 `GamePath`, `SignatureDumper/Program.cs` 후보 경로, `UpdateAuditor/PreChecks.cs`의 `DefaultGamePath`, `scripts/*.ps1` 기본값이 모두 이 경로를 씁니다. 경로가 바뀌면 모두 함께 수정해야 합니다.
- **신규 1편 스냅샷(`reference/md1-6.7.0-signatures/`) 사용 이유**: 1편 `Decompiled/`는 예전 덤퍼 출력이라 같은 `6.7.0`끼리도 `params Int32[]` ↔ `int[]` 차이 3건이 발생했습니다. 2편 덤프와 동일한 덤퍼(`SignatureDumper`)로 뜬 기준이어야 차이가 곧 게임 변경을 의미합니다.
- **`compare_dumps.ps1` 어셈블리 폴더 키 포함**: 기본으로 어셈블리 폴더까지 키에 넣습니다. 빼면 1편 `firstpass`와 `spine-unity`의 같은 이름 타입(`Il2CppSpine\Unity\MecanimTranslator` 등)이 겹쳐 가짜 차이가 납니다(2026-10-27 자체 시험).

### 감사 툴 레포 (2026-12-08)
- **이 레포가 DLL을 만들지 않는 이유**: 모드는 두 과제 레포가 서로 다른 방식으로 만들고, 이 레포는 그 업데이트를 감사하는 자리입니다. 여기에도 모드가 있으면 `Mods/`에 세 번째 DLL이 끼어들 수 있고, 감사하는 쪽과 감사받는 쪽이 섞입니다(사용자 지시).
- **`UpdateAuditor`가 판정하는 범위**: 채점 기준표가 grep 식으로 정의한 기준 6과, 점수가 아닌 2장 "채점 전 확인"만 판정합니다. 1~5·7은 지시문을 읽어야 해서 후보("참고")만 적고 Orca 핑퐁에 넘깁니다. 기계 판정이 사람 판정을 덮어쓰지 않게 하려는 것입니다.
- **임시 worktree를 쓰는 이유**: 전·후 커밋을 둘 다 빌드해 경고·오류 수를 비교해야 하고, 작업자 체크아웃(다른 세션이 쓰고 있을 수 있음)을 건드리면 안 됩니다. worktree 폴더 이름을 레포 이름과 같게 두는 것은 동기화 스크립트가 폴더 이름으로 네임스페이스를 정하기 때문입니다. 원본도 커밋에서 새로 꺼내는 이유는 막다른 길 9번(줄바꿈).
- **영어 MSBuild 출력**: `DOTNET_CLI_UI_LANGUAGE=en`으로 부르고 `warning XX0000`/`error XX0000` 줄을 셉니다. 한국어 출력은 형식이 달라 세지 못합니다. MSBuild가 같은 진단을 두 번 찍으므로 같은 줄은 한 번만 셉니다.

### 모드 뼈대 및 안전성 (과거 기록 — 2026-12-08 이 레포에서 지움, 커밋 `8ce112a`)
- **지운 모드 뼈대 복원 방법**: `MainMod.cs`·`Core/ModInfo.cs`·`Patches/Diagnostics/`(`PatchInstaller`·`PatchHealthCheck`·`CallProbe`)·모드 csproj(`v0.0.2`)는 커밋 `8ce112a`에 마지막으로 있습니다. 과제 레포에서 쓰려면 `git show 8ce112a:"muse dash 2 test/Patches/Diagnostics/CallProbe.cs"`처럼 꺼내 그 레포 방식에 맞게 옮깁니다(`CallProbe`·`PatchInstaller`는 Harmony 기반이라 레포 B 방식과 맞지 않음).
- **`PatchInstaller` · `PatchHealthCheck` 선구축**: 출시 직후 핫픽스로 게임 멤버가 바뀌면, 깨진 패치가 걸려 게임 원본까지 멈추는 대신 해당 클래스만 빠지고 로그가 남도록 합니다(1편 `6.7.0` 업데이트 대응 및 `v0.12.1`에서 검증).
  - `PatchInstaller`는 다중 타깃 패치에서 일부 타깃이 사라져도 살아남은 정상 타깃에는 개별 패치를 적용(`ApplySurvivingMethodPatches`)하고 `Prepare() == false`인 패치 클래스를 제외합니다.
  - 단, 패치 메서드 자체의 JIT만 검사하므로 패치 메서드가 호출하는 **하위 헬퍼 메서드나 대리자의 JIT 실패**는 사전에 잡지 못합니다. 따라서 버전 변경 위험이 있는 게임 멤버 접근은 별도 헬퍼 메서드로 빼고 본문에서 `try/catch`로 감싸되, Prefix의 `catch`는 반드시 `return true`로 원본을 실행시킵니다.
- **`MelonGame` 어트리뷰트 주석 처리**: 2편의 개발사·게임 이름을 모르는 상태라 주석으로 둡니다. 출시일에 MelonLoader 로그를 보고 채웁니다.
- **`CallProbe` 설계**:
  - `Prefix(void)`라 원본을 막지 않으며, 스레드 안전성을 확보했습니다.
  - 인자는 문자열·숫자·enum만 값으로 기록합니다(1편에서 객체를 리플렉션으로 깊게 훑는 진단이 노트 많은 곡에서 프로세스를 날린 전례 때문).
  - `Type::*` 와일드카드는 `virtual`·`ref`/`out`·제네릭을 제외합니다(1편 IL2CPP 네이티브 크래시 전례).
  - 대상이 없으면 `Prepare()`가 `false`를 반환해 패치 클래스 자체를 걸지 않습니다.

### `RetargetScanner` 설계
- **1편 소스가 아닌 배포 DLL 기준 추출**: 1편 패치 대상 문자열 상당수가 `GameBindings` 상수와 메서드 레벨 `[HarmonyPatch]`에 있어 소스 정규식으로는 추적할 수 없습니다. 컴파일된 어트리뷰트(`CustomAttributeData`)에는 상수가 박혀 있고 어트리뷰트 인스턴스를 만들지 않아 모드 코드도 실행되지 않습니다.
- **API 참조 추출**: 메타데이터 `TypeRef`/`MemberRef` 표에서 뽑아 2편에서 빌드 시 발생할 컴파일 오류 목록을 빌드 전에 후보와 함께 산출합니다. (2026-12-03에 1편 최신 `v0.17.11` DLL로부터 **훅 198건(정적 196 + 동적 2), API 참조 482건, 패치 클래스 139개**를 추출 완료했습니다.)
- **판정 규칙**: Harmony 규칙(해당 타입에 직접 선언된 멤버만, 인자 미지정 + 오버로드 여럿이면 모호)을 따릅니다. 1편 `PatchHealthCheck`는 부모까지 찾아 부모로 옮겨진 메서드에 초록불을 켰기 때문에 `RetargetScanner`에서는 **"부모 클래스로 이동"** 상태를 별도로 둡니다.
- **시그니처 비교 및 후보 색인**: 1편 시그니처를 `docs/md1-retarget/hooks.tsv`에 저장해 두므로 이름이 같아도 반환·매개변수·`static`이 바뀌면 **"시그니처 변경"**으로 잡힙니다. 후보 검색 색인에는 게임 어셈블리만 넣고 `UnityEngine` 계열은 이름 조회에만 사용합니다(엔진 타입까지 색인에 넣으면 단서가 엔진 멤버로 덮이고, 반대로 아예 빼면 1편이 훅한 `UnityEngine.AudioSource` 3건이 "타입 없음"으로 오진됨 — 2026-10-27 자체 시험).

### 차트, UI, 판정 및 순수 로직 선이식
- **난이도별 채보 설계**: `info.txt`에서 `난이도N bms`로 난이도마다 다른 BMS를 지정합니다(`BmsChartSet`). 게임에서 배틀 씬 준비 시 `DBBattleStage.selectedDifficulty`가 채워지므로 배틀에서는 이 값을 쓰고(`ResolveBattleDifficulty`), 메뉴 UI에서는 탭 선택 상태인 `DBMusicTag.selectedDiffTglIndex`를 읽습니다(`ResolveSelectedDifficulty`). 게임이 호스트 곡의 맵(`_map<N>`)을 요구하므로 호스트 곡에 해당 난이도가 없는 경우(예: 0-4 Master) `StageBattleComponent.GetMusicDataFromStageInfo` Prefix에서 맵 이름만 존재하는 난이도로 치환하여 NRE를 방지합니다.
- **BMS 메타데이터 정규화**: 외부 BMS/`info.txt` 인코딩 변환이나 오타로 인해 발생하는 영문 축약형의 공백 분리(`you'  re`, `don ' t`, `it ’ s` 등)는 `TextNormalizer.NormalizeEnglishContractions`로 파싱 단계에서 교정하여 곡명/결과창/RPC 전체에서 정상 표기를 보장합니다.
- **강제 퍼펙트 판정표 조작**: 사전 구워진 판정표(`m_TimeNodeOrders`)에서 `result`(`Great`/`Cool` → `Prefect`)만 승격하고 `isPerfectNode` 플래그는 건드리지 않습니다. 게임이 이 플래그를 홀드 완료 트리거로 써서 홀드가 꼬리 첫 칸에서 조기 종료되는 버그를 방지합니다.
- **게임 무관 순수 로직 선이식 (2026-11-15 선이식, 2026-11-30 `v0.0.2` 보강, 2026-12-03 `v0.17.11` 동기화, 2026-12-06 1편 `v0.17.23` 동기화)**:
  - 1편 `Bms/*`(11개: `BmsGimmickNotes` 포함), `Patches/Media/HwaManifest*` → `Hwa/`, `Patches/Skin/NoteSkinRules`·`SkinFolderRules` → `Spine/`, `Core/` 순수·로더 전용 모듈(`AgingCurveModels`, `CustomQuizQuestionParser`, `EmbeddedResource`, `LogFormatRules`, `ModConfig` 등 추가)을 네임스페이스 `muse_dash_2_test`로 동기화했습니다.
  - 게임 타입을 참조하지 않으며 로직 테스트 **293개**(`muse dash 2 test.LogicTests/`)가 전부 통과합니다.
  - 2편 고유 조정 4곳: `GameVersionCheck` 상수는 미확정 기본값(`VerifiedGameVersion = "0.0.0"`, `VerifiedGameAssemblySize = 0L`, `VerifiedLoaderVersion = "0.0.0"`) 유지, `ChartFingerprint.ForUid`는 `HwaResourceManager` 이식 시 복원, `FeatureGuard`는 `FeatureCheckerResolver` 주입 훅 + `ResetForTests()` 유지, `ModConfig`의 `DeviceDetector.IsUmpc` 분기는 `DeviceDetector` 이식 시 복원.
  - `BmsHostMaps`·`BmsDtTable`처럼 1편 게임 값(맵 이름 규칙, dt 표)을 전제로 한 파일은 출시 후 값을 다시 확인해야 합니다.
- **두 과제 레포의 공유 로직 원본 (2026-12-07)**: 위 순수 로직과 `LogicTests`는 레포 A(`H:\source\repos\muse dash 2 wrapper`, 캐스트/이중 래퍼: Harmony + 인터롭 래퍼, DLL `muse dash 2 test.dll`)·B(`H:\source\repos\muse dash 2 detour`, 디투어/트램펄린: 게임 함수에 Harmony 없이 직접 디투어, DLL `muse dash 2 detour.dll`)가 각자의 `scripts/sync-shared-logic.ps1`로 그대로 복사해 씁니다(네임스페이스만 바꿈, `Core/ModInfo.cs` 제외, `-Check`로 차이만 확인 가능). 순수 로직까지 갈라지면 두 방식의 차이를 가릴 수 없기 때문입니다. 그래서 이 레포에서 고치면 두 레포 모두 동기화합니다.
  - **2편 출시 후 과제 및 채점 절차 (2026-12-07 사용자 지시, 기준표 1장)**: 두 레포는 2026-12-07에 뼈대(게임 접점 계층 없음) 첫 커밋과 `local` 백업 푸시까지 완료했고, GitHub `origin`은 2편 출시 후 첫 업데이트를 마무리할 때 붙입니다(공개 여부는 그때 확인). 채점은 결과(인게임 동작)가 아니라 **지시 하나에 대한 업데이트 전후 diff**가 지시에 딱 맞고 군더더기가 없는지를 [MD2_ASSIGNMENT_RUBRIC.md](../MD2_ASSIGNMENT_RUBRIC.md)의 일곱 기준으로 봅니다. 지시 하나 = `update/<이름>` 브랜치 하나이며 절차는 ① 채점 전 확인 → ② Modding Support Tool 덤프로 이름 확인·1편 비교·ISIL 원인 자리 추론 → ③ 일곱 기준 코드 리뷰 → ④ 통과하면 README·병합·푸시(`local` 백업 + GitHub)·청소 순입니다. 2편 출시 후 **Orca Duo(`H:\source\repos\orca-modding`)에서 Claude ⇄ Antigravity 핑퐁**으로 채점하며(Claude 초안 → Antigravity 교차 검토 → Claude 확정, 작업 폴더 `H:\source\repos`), 마무리는 Claude가 맡습니다.
- **연관 외부 저장소 파일 참조**:
  - **과제 레포 A·B** (`H:\source\repos\muse dash 2 wrapper` / `H:\source\repos\muse dash 2 detour`): 각 레포의 `AGENTS.md`(방식 규칙·기준선), `README.md`(방식 선언), `scripts/sync-shared-logic.ps1`
  - **1편 저장소** (`H:\source\repos\muse dash test`): `AGENTS.md`, `docs/guides/CHECKLIST.md`, `docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md`

---

## 3. 핵심 훅 현황 및 이식 순서

- **현재 모드 패치 상태**: 이 레포에는 모드가 없습니다(2026-12-08). 두 과제 레포도 게임 접점 계층이 없는 뼈대입니다. 지우기 전 뼈대의 유일한 패치는 `CallProbe`(`[HarmonyPatch]` + `Prepare()` + `TargetMethods()`, `Prefix(MethodBase __originalMethod, object[] __args)`, 대상 목록 `UserData/CallProbe.txt`)입니다.
- **1편 6.7.0 검증 결과**: 1편 모드(패치 126개)와 함께 돌려 `WelcomeSelect::*` 26개 대상의 호출 순서·씬 요약을 확인했습니다(인자 값 기록은 인자 있는 메서드가 호출되지 않아 미확인).
- **이식 대상 전체 목록**:
  - 1편 `H:\source\repos\muse dash test\docs\muse-dash-2\MD2_TAG_RETARGET_MAP.md`의 "1편 훅 전체 목록"(MD2 이름 칸)
  - [docs/md1-retarget/hooks.tsv](../../docs/md1-retarget/hooks.tsv) (198건), [api-refs.tsv](../../docs/md1-retarget/api-refs.tsv) (482건), [patch-files.tsv](../../docs/md1-retarget/patch-files.tsv) (139개)
- **이식 순서** ([docs/MD2_LAUNCH_CHECKLIST.md](../../docs/MD2_LAUNCH_CHECKLIST.md) 6장):
  1. 세이브 정화 · 서버 차단
  2. 곡 DB
  3. 차트 주입 · 난이도별 에셋 보정
  4. 가상 곡 등록
  5. 오디오 · 정확도
  6. 태그 UI
