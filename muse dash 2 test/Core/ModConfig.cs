using MelonLoader;
using System;
using System.Collections.Generic;

namespace muse_dash_2_test
{
    /// <summary>
    /// 모드의 각 기능을 개별적으로 On/Off 제어할 수 있는 통합 설정 클래스입니다.
    /// MelonPreferences와 연동하여 UserData/MelonPreferences.cfg 파일에 자동 저장/로드됩니다.
    /// </summary>
    public static class ModConfig
    {
        public static MelonPreferences_Category Category { get; private set; }

        public static MelonPreferences_Entry<bool> CustomChartEntry { get; private set; }
        public static MelonPreferences_Entry<bool> CustomTagEntry { get; private set; }
        public static MelonPreferences_Entry<bool> HiddenGuideEntry { get; private set; }
        public static MelonPreferences_Entry<bool> InputOverlayEntry { get; private set; }
        public static MelonPreferences_Entry<bool> JudgmentBarEntry { get; private set; }
        public static MelonPreferences_Entry<bool> DiscordRpcEntry { get; private set; }
        public static MelonPreferences_Entry<bool> HpTextModEntry { get; private set; }
        public static MelonPreferences_Entry<bool> ApModEntry { get; private set; }
        public static MelonPreferences_Entry<bool> AllPerfectSoundEntry { get; private set; }
        public static MelonPreferences_Entry<bool> AutoPlayEntry { get; private set; }
        public static MelonPreferences_Entry<bool> ForcePerfectEntry { get; private set; }
        public static MelonPreferences_Entry<bool> BattleMediaEntry { get; private set; }
        public static MelonPreferences_Entry<bool> SpineSkinEntry { get; private set; }
        public static MelonPreferences_Entry<bool> MobileTouchEntry { get; private set; }
        public static MelonPreferences_Entry<bool> AgingCurveEntry { get; private set; }
        public static MelonPreferences_Entry<bool> QuizDiagnosticsEntry { get; private set; }
        public static MelonPreferences_Entry<bool> VerboseLogEntry { get; private set; }
        public static MelonPreferences_Entry<bool> ForceChristmasEntry { get; private set; }
        public static MelonPreferences_Entry<string> LogLevelEntry { get; private set; }

        public static bool EnableCustomChart => CustomChartEntry?.Value ?? true;
        /// <summary>곡 선택창의 '실험 모드' 커스텀 태그·가상 앨범·가상 곡 등록 여부입니다. 끄면 태그가 아예 만들어지지 않습니다.</summary>
        public static bool EnableCustomTag => CustomTagEntry?.Value ?? true;
        public static bool EnableHiddenGuide => HiddenGuideEntry?.Value ?? true;
        public static bool EnableInputOverlay => InputOverlayEntry?.Value ?? true;
        public static bool EnableJudgmentBar => JudgmentBarEntry?.Value ?? true;
        public static bool EnableDiscordRPC => DiscordRpcEntry?.Value ?? true;
        public static bool EnableHpTextMod => HpTextModEntry?.Value ?? true;
        public static bool EnableAPMod => ApModEntry?.Value ?? true;
        public static bool EnableAllPerfectSound => AllPerfectSoundEntry?.Value ?? true;
        public static bool EnableAutoPlay => AutoPlayEntry?.Value ?? true;
        public static bool EnableForcePerfect => ForcePerfectEntry?.Value ?? true;
        public static bool EnableBattleMedia => BattleMediaEntry?.Value ?? true;
        public static bool EnableSpineSkin => SpineSkinEntry?.Value ?? true;
        public static bool EnableMobileTouch => MobileTouchEntry?.Value ?? true;
        public static bool EnableAgingCurve => AgingCurveEntry?.Value ?? true;
        public static bool EnableQuizDiagnostics => QuizDiagnosticsEntry?.Value ?? false;
        public static bool EnableVerboseLog => VerboseLogEntry?.Value ?? false;

        /// <summary>
        /// 컴퓨터 날짜와 상관없이 게임을 12월 24·25일로 여기게 합니다(크리스마스 배경·보스·로딩 등, <see cref="ChristmasFestival"/>).
        /// 실기 확인용이라 기본은 꺼짐입니다.
        /// </summary>
        public static bool ForceChristmas => ForceChristmasEntry?.Value ?? false;

        private static readonly Dictionary<string, Func<bool>> FeatureMap = new Dictionary<string, Func<bool>>(StringComparer.OrdinalIgnoreCase);

        public static void Load()
        {
            if (Category != null) return;

            Category = MelonPreferences.CreateCategory("muse-dash-custom-chart-features", "Muse Dash Mod Feature Toggles");

            CustomChartEntry = Category.CreateEntry("EnableCustomChart", true, description: "커스텀 차트 및 BMS 주입/로드 기능 활성화");
            CustomTagEntry = Category.CreateEntry("EnableCustomTag", true, description: "곡 선택창에 '실험 모드' 커스텀 태그·가상 앨범·가상 곡을 등록합니다. 끄면 태그가 나타나지 않습니다(게임을 새로 켜야 반영)");
            HiddenGuideEntry = Category.CreateEntry("EnableHiddenGuide", true, description: "곡 선택창에 히든 해금 조건(예: Master 버튼 여러 번 연타) 표시 활성화");
            InputOverlayEntry = Category.CreateEntry("EnableInputOverlay", true, description: "인게임 키 입력 오버레이 HUD 표시 활성화");
            JudgmentBarEntry = Category.CreateEntry("EnableJudgmentBar", true, description: "인게임 판정바 UI 그래픽 표시 활성화");
            DiscordRpcEntry = Category.CreateEntry("EnableDiscordRPC", true, description: "Discord Rich Presence 연동 상태 표시 활성화");
            HpTextModEntry = Category.CreateEntry("EnableHpTextMod", true, description: "체력바 텍스트 워터마크 및 HitPoint 표시 연동 활성화");
            ApModEntry = Category.CreateEntry("EnableAPMod", true, description: "올 퍼펙트 및 판정/정확도 계산 오버라이드 활성화");
            AllPerfectSoundEntry = Category.CreateEntry("EnableAllPerfectSound", true, description: "올 퍼펙트 달성 시 기본 풀콤보 효과음(sfx_full_combo) 뮤트 활성화");
            AutoPlayEntry = Category.CreateEntry("EnableAutoPlay", true, description: "오토 플레이 기능 패치 활성화");
            ForcePerfectEntry = Category.CreateEntry("EnableForcePerfect", true, description: "강제 올 퍼펙트 (All-Perfect Parameter Mod) 기능 활성화");
            BattleMediaEntry = Category.CreateEntry("EnableBattleMedia", true, description: "배틀 커스텀 BGA 비디오/미디어 재생기 활성화");
            SpineSkinEntry = Category.CreateEntry("EnableSpineSkin", true, description: "Spine 커스텀 스킨 텍스처/아틀라스 주입 활성화");
            MobileTouchEntry = Category.CreateEntry("EnableMobileTouch", true, description: "모바일 터치 조작 모드 및 마우스-터치 브릿지 기능 활성화");
            AgingCurveEntry = Category.CreateEntry("EnableAgingCurve", true, description: "에이징 커브 진단 재미 모드 기능 활성화 (실제 켜고 끄기는 config.txt의 '에이징커브진단' 사용)");
            QuizDiagnosticsEntry = Category.CreateEntry("EnableQuizDiagnostics", false, description: "퀴즈/물음표 배틀(84-0 FoolQaAct · BattleQuestion) 메서드 호출 진단 로그 활성화 (테스트용, 평소에는 꺼두세요)");
            VerboseLogEntry = Category.CreateEntry("EnableVerboseLog", false, description: "진단 로그 상세 출력 활성화 (개발/디버깅용, 평소에는 꺼두세요)");
            ForceChristmasEntry = Category.CreateEntry("ForceChristmas", false, description: "날짜와 상관없이 크리스마스(12월 24·25일) 연출 켜기: 5번 씬 크리스마스 배경·보스 등 (테스트용, 평소에는 꺼두세요)");
            LogLevelEntry = Category.CreateEntry("LogLevel", "Auto", description: "로그 출력 수준 ('Auto', 'Silent', 'Error', 'Warning', 'Info', 'Verbose'). Auto 설정 시 UMPC(ROG Ally, Steam Deck 등)에서는 자동으로 Error(치명적 오류만) 레벨로 작동하여 불필요한 로그 출력이 완전히 차단(음소거)됩니다.");

            ConfigureLogLevel();
            RegisterFeatureMapping();
            ModLogger.Verbose("[ModConfig] 개별 기능 토글 설정 로드 완료.");
        }

        private static void ConfigureLogLevel()
        {
            string configuredLevel = LogLevelEntry?.Value?.Trim() ?? "Auto";

            if (string.Equals(configuredLevel, "Auto", StringComparison.OrdinalIgnoreCase))
            {
                // TODO: DeviceDetector 이식 후 UMPC 분기(ModLogLevel.Error) 복원
                if (EnableVerboseLog)
                {
                    ModLogger.CurrentLogLevel = ModLogLevel.Verbose;
                }
                else
                {
                    ModLogger.CurrentLogLevel = ModLogLevel.Info;
                }
            }
            else if (Enum.TryParse<ModLogLevel>(configuredLevel, true, out var parsedLevel)
                && Enum.IsDefined(typeof(ModLogLevel), parsedLevel))
            {
                ModLogger.CurrentLogLevel = parsedLevel;
            }
            else
            {
                ModLogger.CurrentLogLevel = ModLogLevel.Info;
            }
        }

        private static void RegisterFeatureMapping()
        {
            FeatureMap.Clear();

            // Custom Chart / BMS
            FeatureMap["Init.PreloadManifest"] = () => EnableCustomChart || EnableCustomTag;
            FeatureMap["ExperimentStage"] = () => EnableCustomChart;
            FeatureMap["Scene.ResetHitPoint"] = () => EnableCustomChart;
            FeatureMap["ExperimentHitPoint"] = () => EnableCustomChart;

            // Spine Skin
            FeatureMap["Init.SpineSkinFolder"] = () => EnableSpineSkin;

            // Overlay & Judgment UI
            FeatureMap["Scene.ResetInputOverlay"] = () => EnableInputOverlay;
            FeatureMap["InputOverlay.Draw"] = () => EnableInputOverlay;
            FeatureMap["JudgmentBar.Draw"] = () => EnableJudgmentBar;
            FeatureMap["AgingCurve.Draw"] = () => EnableAgingCurve;

            // Discord RPC
            FeatureMap["Init.DiscordRPC"] = () => EnableDiscordRPC;

            // Hwa Media
            FeatureMap["HwaSync.Battle"] = () => EnableBattleMedia || EnableCustomChart;

            // ────────────────────────────────────────────────────────────────────────
            //  의도적으로 등록하지 않는 키
            //
            //  미등록 키는 IsEnabled가 true를 반환하므로, 등록하지 않는 것이 곧 "항상 실행"입니다.
            //  아래 셋은 전부 "A 기능의 토글이 B 기능을 조용히 죽이던" 같은 사고로 한 번씩 당한
            //  자리입니다. FeatureGuard는 게이트에 걸리면 로그 없이 return하므로, 잘못 묶으면
            //  증상만 남고 원인을 추적할 방법이 없습니다. 다시 묶기 전에 반드시 읽어 주세요.
            //
            //  • "Init.ConfigFile" / "ConfigFile.Reload"  (예전: EnableInputOverlay)
            //      config.txt는 키 오버레이 전용이 아니라 오토플레이·강제퍼펙트·피버충전금지·
            //      시네마·고스트노트·판정바까지 담은 모드 공용 설정 파일입니다. 오버레이 하나를
            //      끄면 파일이 읽히지도 생성되지도 않아 나머지 설정이 전부 기본값에 고정됐습니다.
            //
            //  • "StageCheck"  (예전: EnableCustomChart)
            //      HywStageManager.CheckForStageAndModify는 체력바 워터마크만 담당하는 것처럼
            //      보이지만, 배틀 진입/이탈을 추적해 IsInStage / IsInStageStatic을 유지하는
            //      유일한 곳입니다. 그 값을 쓰는 쪽은 커스텀 차트와 무관합니다.
            //        - MainMod.OnGUI : !IsInStage면 통째로 return → 키 오버레이 + 판정바 전체
            //        - ExperimentHitPointInstaller.Update(IsInStage)
            //        - InputOverlay.LoadConfigIfNeeded : 배틀 중 디스크 I/O 회피
            //      워터마크 적용 자체는 안쪽 HywHpText.ShouldApply가 이미 거르므로, 게이트를
            //      빼도 체력바 텍스트가 원치 않게 덮어써지지 않습니다.
            //
            //  • "Init.OfflineSandbox"  (예전: EnableCustomChart)
            //      오프라인 샌드박스는 DLC 허용 / DLCVerify 바이패스 / 콜라보 만료 우회를 다루는
            //      기능이라 커스텀 차트와 관련이 없고, 자체 제어 수단
            //      (save custom key/OFFLINE_SANDBOX.txt)을 이미 가집니다. 게다가 Initialize()가
            //      그 플래그 파일을 만드는 유일한 경로라, 묶여 있으면 파일 생성조차 되지 않아
            //      사용자가 설정할 방법 자체가 사라집니다.
            // ────────────────────────────────────────────────────────────────────────
        }

        /// <summary>
        /// 기능 식별자에 매핑된 동적 체크 대리자를 조회합니다. (FeatureGuard 1회성 캐싱용)
        /// </summary>
        public static bool TryGetFeatureChecker(string featureName, out Func<bool> checkFunc)
        {
            if (!string.IsNullOrEmpty(featureName) && FeatureMap.TryGetValue(featureName, out checkFunc))
            {
                return true;
            }
            checkFunc = null;
            return false;
        }

        /// <summary>
        /// <see cref="EnableVerboseLog"/> 또는 Verbose 로그 레벨이 켜져 있을 때만 로그를 출력하는 헬퍼입니다.
        /// 진단성 로그를 조건부로 출력하여 릴리스 플레이 중 로그 노이즈를 방지합니다.
        /// </summary>
        public static void VerboseLog(string msg)
        {
            ModLogger.Verbose(msg);
        }

        /// <summary><c>$"..."</c> 전용 오버로드입니다. Verbose가 꺼져 있으면 문자열을 만들지 않습니다(<see cref="ModLogMessageHandler{TLevel}"/>).</summary>
        public static void VerboseLog(ref ModLogMessageHandler<VerboseLogLevel> msg)
        {
            ModLogger.Verbose(ref msg);
        }
    }
}
