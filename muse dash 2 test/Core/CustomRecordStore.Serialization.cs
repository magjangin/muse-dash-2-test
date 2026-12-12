using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace muse_dash_2_test
{
    public static partial class CustomRecordStore
    {
        internal const string NoChartFingerprint = "none";
        private static readonly char[] LineSplitChars = { '\n', '\r' };
        private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

        public class PlayRecord
        {
            public string uid = string.Empty;
            public int noteCount;
            public int standard;
            public int gears;
            public int hearts;
            public int blueNotes;
            public int perfect;
            public int great;
            public int miss;
            public int score;
            public int maxCombo;
            public float accuracy;
            public bool isFullCombo;
            public bool isAllPerfect;
            public int playCount = 1;
            public string savedAtUtc = string.Empty;

            /// <summary>이 기록을 만든 채보의 지문입니다. 지문을 적기 전(v0.10.1 이하)의 기록은 비어 있습니다.</summary>
            public string chartFingerprint = string.Empty;

            /// <summary>기록 파일의 키로 쓰인 곡 폴더 이름입니다(파일을 열었을 때 어느 곡인지 알아보기 위한 것).</summary>
            public string songFolder = string.Empty;

            internal PlayRecord Clone() => (PlayRecord)MemberwiseClone();
        }

        internal static int ComboNoteCount(int noteCount, int hearts, int blueNotes)
        {
            return Math.Max(0, noteCount - hearts - blueNotes);
        }

        /// <summary>비었거나 내용이 없는 기록 파일을 이미 경고한 경로입니다. 패널 갱신마다 같은 경고를 찍지 않으려고 둡니다.</summary>
        private static readonly System.Collections.Generic.HashSet<string> WarnedEmptyRecordPaths =
            new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static PlayRecord ReadRecordFile(string filePath)
        {
            string json = AtomicFile.ReadAllTextShared(filePath, Encoding.UTF8);
            // 0바이트·공백뿐인 파일(디스크 가득 참, 외부 도구가 비운 경우)은 기록이 아닙니다. 예전에는 모든 값이 0인
            // 기록으로 읽혀 "채보 지문이 없는 옛 기록(v0.10.1 이하)"이라는 엉뚱한 경고가 났습니다. 다음 판 저장이
            // 새 기록으로 덮고, 그 전에 .bak 백업이 남습니다.
            if (string.IsNullOrWhiteSpace(json))
            {
                bool first;
                lock (WarnedEmptyRecordPaths) first = WarnedEmptyRecordPaths.Add(filePath ?? string.Empty);
                if (first) ModLogger.Warning($"[CustomRecordStore] 기록 파일이 비어 있어 기록이 없는 것으로 봅니다(다음 플레이가 새로 씁니다): {filePath}");
                return null;
            }

            var record = ParseJson(json);
            if (record != null && record.playCount <= 0) record.playCount = 1;
            return record;
        }

        internal static PlayRecord ParseJson(string json)
        {
            var record = new PlayRecord();
            if (string.IsNullOrEmpty(json)) return record;
            var ci = CultureInfo.InvariantCulture;
            var lines = json.Split(LineSplitChars, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var clean = line.Trim();
                int idx = clean.IndexOf(':');
                if (idx < 0) continue;
                var key = clean.Substring(0, idx).Replace("\"", "").Trim();
                var val = clean.Substring(idx + 1).Trim().TrimEnd(',');

                switch (key)
                {
                    case "uid":
                        record.uid = UnescapeJsonString(val);
                        break;
                    case "noteCount":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.noteCount);
                        break;
                    case "standard":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.standard);
                        break;
                    case "gears":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.gears);
                        break;
                    case "hearts":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.hearts);
                        break;
                    case "blueNotes":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.blueNotes);
                        break;
                    case "perfect":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.perfect);
                        break;
                    case "great":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.great);
                        break;
                    case "miss":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.miss);
                        break;
                    case "score":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.score);
                        break;
                    case "maxCombo":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.maxCombo);
                        break;
                    case "accuracy":
                        if (float.TryParse(val, NumberStyles.Float, ci, out float parsedAcc) && float.IsFinite(parsedAcc))
                        {
                            record.accuracy = parsedAcc;
                        }
                        break;
                    case "isFullCombo":
                        record.isFullCombo = val.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                    case "isAllPerfect":
                        record.isAllPerfect = val.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                    case "playCount":
                        int.TryParse(val, NumberStyles.Integer, ci, out record.playCount);
                        break;
                    case "savedAtUtc":
                        record.savedAtUtc = UnescapeJsonString(val);
                        break;
                    case "chartFingerprint":
                        record.chartFingerprint = UnescapeJsonString(val);
                        break;
                    case "songFolder":
                        record.songFolder = UnescapeJsonString(val);
                        break;
                }
            }
            return record;
        }

        // 사람이 열어볼 수 있도록 들여쓰기된 평문 JSON을 직접 구성합니다.
        internal static string BuildJson(
            string uid, int noteCount,
            int standard, int gears, int hearts, int blueNotes,
            int perfect, int great, int miss,
            int score, int maxCombo,
            float accuracy, bool isFullCombo, bool isAllPerfect,
            int playCount, string savedAtUtc, string chartFingerprint, string songFolder)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(384);
            sb.Append('{').Append('\n');
            sb.Append("  \"uid\": \"").Append(EscapeJson(uid)).Append("\",\n");
            sb.Append("  \"noteCount\": ").Append(noteCount.ToString(ci)).Append(",\n");
            sb.Append("  \"standard\": ").Append(standard.ToString(ci)).Append(",\n");
            sb.Append("  \"gears\": ").Append(gears.ToString(ci)).Append(",\n");
            sb.Append("  \"hearts\": ").Append(hearts.ToString(ci)).Append(",\n");
            sb.Append("  \"blueNotes\": ").Append(blueNotes.ToString(ci)).Append(",\n");
            sb.Append("  \"perfect\": ").Append(perfect.ToString(ci)).Append(",\n");
            sb.Append("  \"great\": ").Append(great.ToString(ci)).Append(",\n");
            sb.Append("  \"miss\": ").Append(miss.ToString(ci)).Append(",\n");
            sb.Append("  \"score\": ").Append(score.ToString(ci)).Append(",\n");
            sb.Append("  \"maxCombo\": ").Append(maxCombo.ToString(ci)).Append(",\n");
            float safeAccuracy = float.IsFinite(accuracy) ? accuracy : 0f;
            sb.Append("  \"accuracy\": ").Append(safeAccuracy.ToString("0.000000", ci)).Append(",\n");
            sb.Append("  \"isFullCombo\": ").Append(isFullCombo ? "true" : "false").Append(",\n");
            sb.Append("  \"isAllPerfect\": ").Append(isAllPerfect ? "true" : "false").Append(",\n");
            sb.Append("  \"playCount\": ").Append(playCount.ToString(ci)).Append(",\n");
            string safeSavedAt = string.IsNullOrEmpty(savedAtUtc) ? DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", ci) : savedAtUtc;
            sb.Append("  \"savedAtUtc\": \"").Append(EscapeJson(safeSavedAt)).Append("\",\n");
            sb.Append("  \"chartFingerprint\": \"").Append(EscapeJson(string.IsNullOrEmpty(chartFingerprint) ? NoChartFingerprint : chartFingerprint)).Append("\",\n");
            sb.Append("  \"songFolder\": \"").Append(EscapeJson(songFolder)).Append("\"\n");
            sb.Append('}').Append('\n');
            return sb.ToString();
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }

        private static string UnescapeJsonString(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string s = raw.Trim();
            if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            {
                s = s.Substring(1, s.Length - 2);
            }
            if (s.IndexOf('\\') < 0) return s;

            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char next = s[++i];
                    if (next == 'u' && i + 4 < s.Length
                        && ushort.TryParse(s.AsSpan(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                    {
                        sb.Append((char)code);
                        i += 4;
                    }
                    else
                    {
                        sb.Append(next == 'n' ? '\n' : next == 'r' ? '\r' : next == 't' ? '\t' : next == 'b' ? '\b' : next == 'f' ? '\f' : next);
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        internal static string SanitizeFileName(string uid)
        {
            if (string.IsNullOrEmpty(uid) || uid.IndexOfAny(InvalidFileNameChars) < 0) return uid;
            foreach (char c in InvalidFileNameChars)
            {
                uid = uid.Replace(c, '_');
            }
            return uid;
        }
    }
}
