using MelonLoader;
using System;

namespace muse_dash_2_test
{
    /// <summary>
    /// 모드 전반의 로그 출력 수준(Log Level)을 정의합니다.
    /// </summary>
    public enum ModLogLevel
    {
        /// <summary>모든 로그를 끕니다.</summary>
        Silent = 0,
        /// <summary>치명적인 오류 및 예외 로그만 출력합니다. (UMPC 기본값: 프레임 렉 최소화, <see cref="ModConfig"/> 참고)</summary>
        Error = 1,
        /// <summary>경고 및 오류 로그만 출력합니다.</summary>
        Warning = 2,
        /// <summary>일반 안내 메시지 및 중요 상태 변경 로그를 출력합니다. (일반 PC 기본값)</summary>
        Info = 3,
        /// <summary>디버깅 및 상세 진단 로그까지 모두 출력합니다.</summary>
        Verbose = 4
    }

    /// <summary>
    /// 실행 환경(UMPC vs 데스크톱) 및 설정에 따라 로그 출력을 동적으로 제어하는 로거 클래스입니다.
    /// UMPC에서는 디스크 I/O 및 콘솔 렌더링 병목으로 인한 순간적인 렉(Stuttering)을 방지하기 위해 일반 정보 로그를 억제합니다.
    ///
    /// <para><b>이 모드의 로그는 전부 이 클래스를 거칩니다.</b> <c>MelonLogger</c>를 직접 부르지 마십시오.
    /// 예전에는 <c>MelonLogger.Msg/Warning/Error</c>를 Harmony Prefix로 전역 가로채 음소거했지만,
    /// MelonLoader 0.7.3의 HarmonyX가 순수 관리 메서드를 디투어하는 경로에서
    /// <c>ILHookExtensions.GetCurrentTarget</c> NRE로 터져 <c>PatchAll</c>이 통째로 중단됐습니다
    /// (IL2CPP 대상 패치는 Il2CppInterop의 네이티브 경로를 타므로 멀쩡했고, 관리 메서드 패치만 실패했습니다).
    /// 그래서 가로채기를 걷어내고 호출부에서 레벨을 판정하는 방식으로 되돌렸습니다.</para>
    /// </summary>
    public static class ModLogger
    {
        private static volatile ModLogLevel currentLogLevel = ModLogLevel.Info;

        /// <summary>
        /// 현재 적용된 로그 레벨입니다.
        /// </summary>
        public static ModLogLevel CurrentLogLevel
        {
            get => currentLogLevel;
            set => currentLogLevel = value;
        }

        /// <summary>
        /// 특정 로그 레벨이 활성화되어 있는지 여부를 확인합니다.
        /// </summary>
        public static bool IsLevelEnabled(ModLogLevel level)
        {
            return CurrentLogLevel >= level;
        }

        /// <summary>
        /// 일반 정보 로그를 출력합니다. (LogLevel이 Info 이상일 때만 출력)
        /// </summary>
        public static void Msg(string msg)
        {
            if (CurrentLogLevel >= ModLogLevel.Info)
            {
                MelonLogger.Msg(msg);
            }
        }

        /// <summary>
        /// <c>$"..."</c>로 부르면 컴파일러가 이 오버로드를 고릅니다. Info가 꺼져 있으면 문자열을 만들지 않습니다.
        /// (자세한 배경은 <see cref="ModLogMessageHandler{TLevel}"/> 참고)
        /// </summary>
        public static void Msg(ref ModLogMessageHandler<InfoLogLevel> msg)
        {
            if (msg.IsEnabled)
            {
                MelonLogger.Msg(msg.ToStringAndClear());
            }
        }

        /// <summary>
        /// 경고 로그를 출력합니다. (LogLevel이 Warning 이상일 때만 출력)
        /// </summary>
        public static void Warning(string msg)
        {
            if (CurrentLogLevel >= ModLogLevel.Warning)
            {
                MelonLogger.Warning(msg);
            }
        }

        /// <summary><c>$"..."</c> 전용 오버로드입니다. Warning이 꺼져 있으면(UMPC 기본값 Error 등) 문자열을 만들지 않습니다.</summary>
        public static void Warning(ref ModLogMessageHandler<WarningLogLevel> msg)
        {
            if (msg.IsEnabled)
            {
                MelonLogger.Warning(msg.ToStringAndClear());
            }
        }

        /// <summary>
        /// 오류 로그를 출력합니다. (LogLevel이 Error 이상일 때만 출력)
        /// </summary>
        public static void Error(string msg)
        {
            if (CurrentLogLevel >= ModLogLevel.Error)
            {
                MelonLogger.Error(msg);
            }
        }

        /// <summary><c>$"..."</c> 전용 오버로드입니다. Error가 꺼져 있으면(Silent) 문자열을 만들지 않습니다.</summary>
        public static void Error(ref ModLogMessageHandler<ErrorLogLevel> msg)
        {
            if (msg.IsEnabled)
            {
                MelonLogger.Error(msg.ToStringAndClear());
            }
        }

        /// <summary>
        /// 예외와 함께 오류 로그를 출력합니다. (LogLevel이 Error 이상일 때만 출력)
        /// </summary>
        public static void Error(string msg, Exception ex)
        {
            if (CurrentLogLevel >= ModLogLevel.Error)
            {
                MelonLogger.Error(ex != null ? $"{msg}: {ex}" : msg);
            }
        }

        private static readonly System.Collections.Generic.HashSet<string> s_ErrorOnceKeys =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// 같은 <paramref name="key"/>에서 처음 난 예외만 스택 전체를 Error로 남기고, 이후는 Verbose 한 줄로 낮춥니다.
        ///
        /// <para><b>언제 쓰는가</b>: 타격·프레임·노트마다 불리는 Harmony 훅의 catch. 이런 훅은 본문을 try로 감싸 예외를
        /// 삼키므로 <see cref="FeatureGuard"/>의 로그 스로틀링이 닿지 않습니다. 게임 업데이트로 멤버가 바뀌어 매번 던지기
        /// 시작하면 예전에는 타격마다 스택 전체가 찍혀, 로그 I/O가 그 자체로 렉이 됐습니다(37~43차 감사에서 같은 패턴 여러 곳).
        /// 첫 줄은 남으므로 원인 추적에는 지장이 없습니다. 게임을 다시 켜면 다시 셉니다.</para>
        /// </summary>
        public static void ErrorOnce(string key, string message, Exception ex)
        {
            bool first;
            lock (s_ErrorOnceKeys) first = s_ErrorOnceKeys.Add(key ?? string.Empty);
            if (first)
            {
                Error($"{message} (같은 자리의 이후 예외는 Verbose로만 남깁니다): {ex}");
            }
            else if (CurrentLogLevel >= ModLogLevel.Verbose)
            {
                MelonLogger.Msg($"{message} (반복): {ex?.GetType().Name}: {ex?.Message}");
            }
        }

        /// <summary>
        /// <see cref="ErrorOnce"/>의 경고 버전입니다. 같은 <paramref name="key"/>의 첫 경고만 Warning으로, 이후는 Verbose로 남깁니다.
        /// 노트가 생길 때마다 불리는 스킨 주입처럼 "기능 하나가 안 될 뿐 게임은 계속되는" 고빈도 실패에 씁니다.
        /// </summary>
        public static void WarningOnce(string key, string message)
        {
            bool first;
            lock (s_ErrorOnceKeys) first = s_ErrorOnceKeys.Add("W:" + (key ?? string.Empty));
            if (first)
            {
                Warning($"{message} (같은 자리의 이후 경고는 Verbose로만 남깁니다)");
            }
            else if (CurrentLogLevel >= ModLogLevel.Verbose)
            {
                MelonLogger.Msg($"{message} (반복)");
            }
        }

        /// <summary>
        /// 상세 진단 로그를 출력합니다. (LogLevel이 Verbose일 때만 출력)
        ///
        /// <para><b>어느 레벨에 남길지 고르는 기준.</b> 항목마다 한 줄씩 나가는 <b>열거</b>는
        /// 여기(Verbose)에 둡니다. 곡·작업당 한 줄인 <b>요약</b>은 <see cref="Msg(string)"/>,
        /// 사용자가 고쳐야 할 <b>문제</b>는 <see cref="Warning(string)"/>입니다.
        /// 곡 폴더 하나가 시작 로그에 30줄씩 쏟아내 정작 봐야 할 줄이 묻힌 적이 있습니다.
        /// 열거를 만드는 계산이 무겁다면 <see cref="IsLevelEnabled"/>로 루프째 건너뛰세요.
        /// (한 줄짜리 <c>$"..."</c>는 아래 핸들러 오버로드가 알아서 건너뛰므로 따로 감쌀 필요가 없습니다.)</para>
        /// </summary>
        public static void Verbose(string msg)
        {
            if (CurrentLogLevel >= ModLogLevel.Verbose)
            {
                MelonLogger.Msg(msg);
            }
        }

        /// <summary><c>$"..."</c> 전용 오버로드입니다. Verbose가 꺼져 있으면(기본값) 문자열도, 구멍 안의 식도 실행하지 않습니다.</summary>
        public static void Verbose(ref ModLogMessageHandler<VerboseLogLevel> msg)
        {
            if (msg.IsEnabled)
            {
                MelonLogger.Msg(msg.ToStringAndClear());
            }
        }

        /// <summary>
        /// 로그 레벨과 무관하게 최초 1회 필수 안내(예: UMPC 최적화 적용 알림)를 출력합니다.
        /// 레벨 판정을 거치지 않고 MelonLogger로 바로 내보냅니다.
        /// </summary>
        public static void LogAlways(string msg)
        {
            MelonLogger.Msg(msg);
        }
    }
}
