using System;
using System.Collections.Generic;
using System.Globalization;

namespace muse_dash_2_test
{
    /// <summary>
    /// 로그 메시지를 읽기 좋게 정리하는 순수 포매팅 규칙입니다. (Unity/Il2Cpp 비의존)
    /// </summary>
    public static class LogFormatRules
    {
        private static readonly char[] PathSeparators = { '\\', '/' };

        /// <summary>
        /// Windows(<c>\</c>)·POSIX(<c>/</c>) 구분자를 모두 처리해 마지막 폴더·파일 이름을 반환합니다.
        /// </summary>
        public static string GetLastPathSegment(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;

            string trimmed = path.Trim().TrimEnd(PathSeparators);
            if (trimmed.Length == 0) return string.Empty;

            int sepIdx = trimmed.LastIndexOfAny(PathSeparators);
            return sepIdx >= 0 ? trimmed.Substring(sepIdx + 1) : trimmed;
        }

        /// <summary>
        /// 곡 제목·UID·폴더 이름을 조합해 로그용 곡 표기를 만듭니다.
        /// </summary>
        public static string FormatSongLabel(string uid, string title, string folderPathOrName)
        {
            string cleanUid = string.IsNullOrWhiteSpace(uid) ? null : uid.Trim();
            string cleanTitle = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
            string folderName = GetLastPathSegment(folderPathOrName);

            if (cleanTitle != null)
            {
                if (cleanUid == null) return $"「{cleanTitle}」";
                if (!string.IsNullOrEmpty(folderName) && !string.Equals(cleanTitle, folderName, StringComparison.OrdinalIgnoreCase))
                {
                    return $"「{cleanTitle}」 ({cleanUid}, 폴더: {folderName})";
                }
                return $"「{cleanTitle}」 ({cleanUid})";
            }

            if (!string.IsNullOrEmpty(folderName))
            {
                return cleanUid != null ? $"「{folderName}」 ({cleanUid})" : $"「{folderName}」";
            }

            return cleanUid ?? "(알 수 없음)";
        }

        /// <summary>난이도 번호를 읽기 쉬운 영문 난이도 이름으로 변환합니다.</summary>
        public static string FormatDifficultyName(int difficulty)
        {
            switch (difficulty)
            {
                case 1: return "Easy";
                case 2: return "Hard";
                case 3: return "Master";
                case 4: return "Hidden";
                case 5: return "Special";
                default: return string.Format(CultureInfo.InvariantCulture, "Diff {0}", difficulty);
            }
        }

        /// <summary>초 단위 길이를 <c>m:ss</c> 형식으로 변환합니다. 0 이하이거나 비유한 값이면 빈 문자열을 반환합니다.</summary>
        public static string FormatDuration(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds <= 0f) return string.Empty;
            int totalSeconds = (int)MathF.Round(seconds);
            if (totalSeconds <= 0) return string.Empty;
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:D2}", totalSeconds / 60, totalSeconds % 60);
        }

        /// <summary>켜져 있는 옵션 이름만 골라 쉼표로 잇습니다. 활성 옵션이 없으면 <c>"없음"</c>을 반환합니다.</summary>
        public static string FormatActiveOptions(params (string Label, bool Enabled)[] options)
        {
            if (options == null || options.Length == 0) return "없음";

            var enabled = new List<string>(options.Length);
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Enabled && !string.IsNullOrWhiteSpace(options[i].Label))
                {
                    enabled.Add(options[i].Label);
                }
            }

            return enabled.Count > 0 ? string.Join(", ", enabled) : "없음";
        }
    }
}
