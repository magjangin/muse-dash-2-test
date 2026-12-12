using System;
using System.IO;

namespace muse_dash_2_test
{
    /// <summary>
    /// 오프라인 샌드박스 플래그 파일(<c>OFFLINE_SANDBOX.txt</c>)의 순수 텍스트 파싱 규칙입니다.
    /// 게임/Il2Cpp에 의존하지 않으므로 로직 테스트에서 직접 검증합니다.
    /// </summary>
    public static class OfflineSandboxRules
    {
        public const string FlagFileName = "OFFLINE_SANDBOX.txt";
        public const string FlagKey = "오프라인_샌드박스";
        public const string ValueOn = "활성화";
        public const string ValueOff = "비활성화";

        /// <summary>
        /// <c>OFFLINE_SANDBOX.txt</c> 본문에서 <c>오프라인_샌드박스=활성화/비활성화</c> 설정을 읽습니다.
        /// </summary>
        public static bool TryParseFlagText(string text, out bool enabled)
        {
            enabled = false;
            if (string.IsNullOrEmpty(text)) return false;

            using (var reader = new StringReader(text))
            {
                string rawLine;
                while ((rawLine = reader.ReadLine()) != null)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line[0] == '#' || line.StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    if (!string.Equals(key, FlagKey, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string val = line.Substring(eq + 1).Trim();
                    enabled = val.Equals(ValueOn, StringComparison.OrdinalIgnoreCase);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 오프라인 샌드박스에서 차단해야 하는 외부 공식·텔레메트리 호스트 URL인지 판별합니다.
        /// </summary>
        public static bool ShouldBlockHostUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            return url.IndexOf("peropero.net", StringComparison.OrdinalIgnoreCase) >= 0
                || url.IndexOf("thinkingdata", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// <c>StandardNetworkRequest.m_Url</c>은 <c>musedash/v1/approved_version</c> 같은 상대 경로가 들어오고
        /// 실제 호스트는 하위 계층에서 붙으므로, 호스트 일치뿐 아니라 스킴 없는 상대 경로도 함께 차단합니다.
        /// </summary>
        public static bool ShouldBlockStandardRequestUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (ShouldBlockHostUrl(url)) return true;

            string trimmed = url.TrimStart();
            return !trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 오프라인 샌드박스에서 외부 요청 차단(-1)이나 네트워크/게시판/알 수 없는 오류 코드로 인해
        /// 게임이 띄우는 보라색 오류 토스트(<c>ShowText</c>) 문구인지 판별합니다.
        /// </summary>
        public static bool ShouldSuppressErrorToast(string info)
        {
            if (string.IsNullOrWhiteSpace(info)) return true;

            return info.IndexOf("우리는 여전히 이 잘못된 팝업이", StringComparison.Ordinal) >= 0
                || info.IndexOf("잘못된 팝업", StringComparison.Ordinal) >= 0
                || info.IndexOf("我们至今仍未知道", StringComparison.Ordinal) >= 0
                || info.IndexOf("我們至今仍未知道", StringComparison.Ordinal) >= 0
                || info.IndexOf("We still don't know what this", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("未だにこのエラー", StringComparison.Ordinal) >= 0
                || info.IndexOf("このエラーポップアップ", StringComparison.Ordinal) >= 0
                || info.IndexOf("(´×ω×`)", StringComparison.Ordinal) >= 0
                || info.IndexOf("게시판 정보를 얻을", StringComparison.Ordinal) >= 0
                || info.IndexOf("네트워크를 다시 체크", StringComparison.Ordinal) >= 0
                || info.IndexOf("네트워크", StringComparison.Ordinal) >= 0
                || info.IndexOf("无法获取公告", StringComparison.Ordinal) >= 0
                || info.IndexOf("请检查网络", StringComparison.Ordinal) >= 0
                || info.IndexOf("网络连接", StringComparison.Ordinal) >= 0
                || info.IndexOf("网络异常", StringComparison.Ordinal) >= 0
                || info.IndexOf("ネットワーク", StringComparison.Ordinal) >= 0
                || info.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("bulletin", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Offline Sandbox Blocked", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Code:-1", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Code: -1", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
