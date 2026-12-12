using System;

namespace muse_dash_2_test
{
    /// <summary>
    /// 모드 프레임 고정 설정과 게임 그래픽 설정(<c>GameConfig.Fps</c>·<c>vsync_sets</c>) 사이 값 변환 규칙입니다(게임 비의존, 로직 테스트 대상).
    /// 게임은 '제한 없음'을 <c>-1</c>로 저장하고, 수직동기화는 <c>vsync_sets</c> 파일에 <c>bool.ToString()</c>("True"/"False")으로 저장합니다
    /// (<c>PnlGraphicSetting.OnVSyncSettingChanged</c>, ISIL 6.7.0). 파일이 없거나 읽을 수 없으면 게임은 꺼짐으로 봅니다(<c>MainManager.InitGraphic</c>의 <c>TryParse</c> 실패).
    /// </summary>
    internal static class FrameRateSyncRules
    {
        /// <summary>게임 그래픽 설정 화면의 프레임 선택지(<c>PnlGraphicSetting.m_FpsArray</c>, 메타데이터 실측 2026-12-12).</summary>
        internal static readonly int[] GameMenuFpsOptions = { 60, 120, 240, -1 };

        /// <summary>0 이하는 모두 '제한 없음'(<c>-1</c>)으로 맞춥니다.</summary>
        internal static int NormalizeFps(int fps) => fps <= 0 ? -1 : fps;

        /// <summary>게임 화면에 그 값의 선택지가 있는지(없으면 설정 화면은 첫 선택지를 가리킵니다).</summary>
        internal static bool IsGameMenuOption(int fps) => Array.IndexOf(GameMenuFpsOptions, NormalizeFps(fps)) >= 0;

        /// <summary><c>vsync_sets</c> 문자열을 읽습니다. 비었거나 형식이 틀리면 <c>null</c>(게임은 이때 꺼짐으로 봄).</summary>
        internal static bool? ParseVSync(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            return bool.TryParse(text.Trim(), out bool value) ? value : (bool?)null;
        }

        /// <summary>게임과 같은 형식("True"/"False")으로 씁니다.</summary>
        internal static string FormatVSync(bool vSync) => vSync ? bool.TrueString : bool.FalseString;

        /// <summary>표시용: "수직동기화 켬, 120fps" / "수직동기화 끔, 제한 없음".</summary>
        internal static string Describe(int fps, bool vSync)
        {
            int normalized = NormalizeFps(fps);
            string fpsText = normalized < 0 ? "제한 없음" : normalized + "fps";
            return $"수직동기화 {(vSync ? "켬" : "끔")}, {fpsText}";
        }
    }
}
