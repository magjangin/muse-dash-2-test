# muse dash 2 test

뮤즈대시 2(2027년 여름 출시 목표 — 지스타 2026 현장 제보, Steam 미표기) 커스텀 차트 모드를 위한 준비 저장소입니다.
지금은 **탐색 도구 + 모드 뼈대 + 출시일 체크리스트**만 있습니다. 게임 기능 코드는 출시 후 1편([`H:\source\repos\muse dash test`](../muse%20dash%20test))에서 하나씩 옮깁니다.

**현재 상태 (2026-11-30)**
- 모드 버전: `0.0.2` (단일 출처: `muse dash 2 test/Core/ModInfo.cs`)
- 릴리즈·태그: 없음. 2편 출시(2027년 여름 목표, 미확정)와 인게임 검증 뒤에 첫 릴리즈를 냅니다.
- 게임 기능 없음. 기능은 `CallProbe`(관찰 전용 탐침)뿐입니다.
- 1편의 게임 무관 순수 로직(BMS 파서·info.txt 파서·텍스트 정규화·기록 병합 규칙 등 약 2,900줄)과 로직 테스트 176개는 선이식 및 감사 보강 완료(아래 "구성").
- 1편 훅·API 목록(`docs/md1-retarget/`)은 1편 최신 v0.12.1+ 배포 DLL 기준으로 재추출 완료(정적 훅 167건, 런타임 동적 대상 2건, 게임 API 참조 428건, 패치 클래스 126개). 1편 6.7.0 어셈블리 대조 결과 100% "그대로" 확인.

**출시일에 할 일은 [docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md)를 위에서부터 따라가면 됩니다.**
빨리 결정하고 구현·확인하는 방법(보고서 읽기, 결정표, 기능별 확인 신호)은 [docs/MD2_PLAYBOOK.md](docs/MD2_PLAYBOOK.md).

## 구성

| 경로 | 내용 |
|---|---|
| `SignatureDumper/` | 1편에서 옮긴 Il2Cpp 시그니처 덤퍼(독립 콘솔, System.Reflection, net472;net8.0). 기본 입력 경로만 2편용으로 바꿈 |
| `RetargetScanner/` | 1편 모드 DLL에서 훅 대상·게임 API 참조를 뽑아(`extract`) 다른 빌드에 대조하는(`check`) 독립 콘솔. 상태별 보고서와 "어디로 갔을지" 후보 |
| `scripts/` | 1편에서 옮긴 PowerShell 탐색 스크립트 + 새로 만든 `compare_dumps.ps1` |
| `muse dash 2 test/` | MelonLoader 모드 뼈대. `MainMod`, `ModLogger`, 1편의 `PatchInstaller`·`PatchHealthCheck`(범용 부분만), 설정 파일 기반 호출 탐침 `CallProbe` |
| `muse dash 2 test/Bms/`, `Hwa/`, `Spine/`, `Core/`(일부) | 1편에서 옮긴 게임 무관 순수 로직. BMS·WAV 파서, 난이도별 채보(`BmsChartSet`), 홀드·샌드백 짝 맞추기, info.txt 파서(`HwaManifestLoader`), 스킨 폴더 규칙, `TextNormalizer`, `PlayRecordMerge`, `ChartFingerprint`(파일 지문만), `GameVersionCheck`(검증 버전 미정 `0.0.0`) 등 |
| `muse dash 2 test.LogicTests/` | 위 순수 로직의 테스트(176개). 게임 없이 실행됩니다 |
| `docs/` | 출시 대비 체크리스트, 플레이북, PC 모드 완성 뒤에 볼 안드로이드 이식 안내(`MD2_ANDROID_PORT_GUIDE.md`) |
| `docs/md1-retarget/` | 1편 최신 v0.12.1+에서 뽑은 `hooks.tsv`(169건)·`api-refs.tsv`(428건)·`patch-files.tsv`(패치 클래스→1편 파일 126개) |
| `reference/md1-6.7.0-signatures/` | 1편 6.7.0 시그니처 고정 스냅샷(로컬 전용, git 제외). 2편 덤프와 비교할 기준 |
| `Decompiled/`, `scratch/` | 2편 덤프·임시 출력(로컬 전용, git 제외) |

## 탐색 스크립트

기본 경로는 전부 `H:\muse dash 2 hwa`(출시 후 확정할 작업용 사본)입니다. 경로가 다르면 `param` 기본값이나 맨 위 변수만 고치면 됩니다.

| 스크립트 | 하는 일 | 2편에서 주의 |
|---|---|---|
| `compare_dumps.ps1` | 두 덤프 폴더를 타입 파일 단위로 비교(사라진/새/공통, `-Detail`이면 시그니처 줄 차이) | 기본 비교 기준은 `reference/md1-6.7.0-signatures`. 어셈블리 이름이 바뀌면 `-IgnoreAssembly` |
| `list_il2cpp_assemblies.ps1` | `Il2CppAssemblies` 폴더의 DLL 목록 | 그대로 사용 |
| `test_types.ps1` | `Assembly-CSharp.dll`의 `GetTypes()`가 되는지, 실패하면 LoaderExceptions 출력 | 그대로 사용 |
| `extract_names_from_dll.ps1` | DLL 바이트에서 `Il2Cpp*`/`UnityEngine.*` 이름 문자열을 뽑음 | 그대로 사용 |
| `find_account_save_types.ps1`, `find_record_types.ps1`, `find_progress_types.ps1`, `inspect_datamanager.ps1`, `inspect_record_saving.ps1`, `inspect_ivariable.ps1` | 세이브·기록·진행도 관련 타입을 리플렉션으로 찾아 멤버 출력 | **1편 타입 이름이 박혀 있는 견본**입니다(`AccountGameDatas`, `SavedSongResult` 등). 2편 덤프를 보고 검색어를 바꿔 쓰십시오 |
| `filter_dump.ps1`, `list_all_types.ps1`, `search_members.ps1`, `list_matched_types.ps1` | 현재 폴더의 `HwaTypesDump.txt`(`[Type]`/`[Field]` 줄 형식 텍스트)를 걸러 봄 (`list_matched_types.ps1`은 `search_members_output.txt`에서 `Type:` 줄 필터링) | 그 텍스트를 만들던 1편 런타임 덤퍼는 이제 없습니다. 같은 형식의 텍스트가 있을 때만 쓸 수 있습니다 |

## RetargetScanner와 CallProbe

```bash
dotnet build RetargetScanner/RetargetScanner.csproj
```
```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

- 상태: 그대로 / 시그니처 변경 / 오버로드 불일치 / 모호 / 부모 클래스로 이동 / 메서드 없음 / 타입 없음. 판정 규칙은 Harmony와 같습니다(그 타입에 직접 선언된 멤버만).
- 못 보는 것: 문자열로 쓴 멤버 이름(1편 `ModReflection`), GameObject·에셋 이름, 이름은 같은데 의미가 바뀐 멤버.
- CallProbe: 게임 폴더 `UserData/CallProbe.txt`에 `타입전체이름::메서드`(또는 `::*`)를 적고 게임을 재시작하면 `[CallProbe]` 로그로 호출 순서·인자, 씬마다 호출 횟수 요약이 남습니다. 모드 재빌드 불필요. 파일이 없으면 첫 실행 때 견본을 만들고 아무것도 걸지 않습니다.

## 옮기지 않은 것

- 게임 타입을 쓰는 기능 코드(`Patches/`, `HwaResourceManager`, `CustomRecordStore` 등): 2편 타입을 확인한 뒤 기능 단위로 옮깁니다. 순수 로직 중에도 게임에 묶인 부분은 뺐습니다: `ChartFingerprint.ForUid`(`HwaResourceManager` 의존), `CustomRecordStore.Serialization`(본체가 게임 의존인 partial), `CustomContentIds`(1편 UID 형식 `1999-N` 전제), `EmbeddedResource`(내장 리소스 필요), 오프셋 훅 테스트(`OffsetHookPatches` 의존).
- `reset_progress.bat`: 1편 세이브·레지스트리 전용이라 2편 세이브 위치를 알기 전엔 위험합니다.
- `_complexity_analyze.py`: 게임 탐색이 아니라 모드 코드 품질 도구입니다(1편 경로 고정).
- 1편 `docs/`: 링크로만 참조합니다(문서 안 링크가 1편 소스 파일을 가리킴).

## 빌드

```bash
dotnet build "muse dash 2 test/muse dash 2 test.csproj"
```

2편이 없을 때 컴파일만 확인하려면 1편 어셈블리를 참조하고 배포를 끕니다(1편 `Mods`에 2편 DLL이 들어가지 않게):

```bash
dotnet build "muse dash 2 test/muse dash 2 test.csproj" -p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true
```

로직 테스트(게임 경로 불필요, 인자로 이름 일부를 주면 그 테스트만):

```bash
dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"
```
