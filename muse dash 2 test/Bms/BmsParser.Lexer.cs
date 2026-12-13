using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace muse_dash_2_test
{
    // BMS 한 줄을 토큰으로 해석하는 저수준 헬퍼 모음(정규식 매칭, 셀 폭/제로셀 판정, 주석 제거 등).
    public static partial class BmsParser
    {
        private static readonly Regex HeaderBpmRegex = new Regex(@"^#BPM\s+([+-]?[0-9]+(?:\.[0-9]+)?)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // 표준 BMS는 "#BPM01 240"처럼 공백으로 값을 적습니다. 2자리(#BPM01)와 3자리 확장(#BPM001) 별칭을 모두 받습니다.
        private static readonly Regex BpmAliasRegex = new Regex(@"^#BPM([0-9A-Za-z]{2,3})(?:\s*[:=]\s*|\s+)([+-]?[0-9]+(?:\.[0-9]+)?)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex MeasureLineRegex = new Regex(@"^#(?<measure>\d{3})(?<channel>[0-9A-Fa-f]{2})\s*:\s*(?<data>[0-9A-Za-z\s]+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex MeasureLengthLineRegex = new Regex(@"^#\d{3}02\s*:", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex MetadataRegex = new Regex(@"^#(?<key>[A-Za-z0-9_]+)\s+(?<value>.+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static bool IsMeasureLengthLine(string line) => MeasureLengthLineRegex.IsMatch(line);

        private static bool TryParseHeaderBpm(string line, out float bpm)
        {
            bpm = 0f;
            var match = HeaderBpmRegex.Match(line);
            if (!match.Success)
            {
                return false;
            }

            return float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out bpm)
                && float.IsFinite(bpm);
        }

        private static bool TryParseBpmAlias(string line, out string key, out float bpm)
        {
            key = null;
            bpm = 0f;

            var match = BpmAliasRegex.Match(line);
            if (!match.Success)
            {
                return false;
            }

            key = match.Groups[1].Value.ToUpperInvariant();
            if (key == "CMD" || key == "MAX" || key == "MIN" || key == "INFO")
            {
                key = null;
                return false;
            }
            return float.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out bpm)
                && float.IsFinite(bpm);
        }

        private static bool TryParseMetadata(string line, out string key, out string value)
        {
            key = null;
            value = null;

            if (!line.StartsWith("#", StringComparison.Ordinal))
            {
                return false;
            }

            // Other types of # lines (measure lines, header bpms, and bpm aliases) are already checked before
            // calling TryParseMetadata in the loop, so we don't need redundant Regex IsMatch checks.
            var match = MetadataRegex.Match(line);
            if (!match.Success)
            {
                return false;
            }

            key = match.Groups["key"].Value.Trim();
            value = match.Groups["value"].Value.Trim();
            return !string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value);
        }

        private static bool TryParseMeasureLine(string line, out int measure, out int channel, out string data)
        {
            measure = 0;
            channel = 0;
            data = null;

            var match = MeasureLineRegex.Match(line);
            if (!match.Success)
            {
                return false;
            }

            if (!int.TryParse(match.Groups["measure"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out measure))
            {
                return false;
            }

            if (!int.TryParse(match.Groups["channel"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out channel))
            {
                return false;
            }

            data = match.Groups["data"].Value;
            return !string.IsNullOrWhiteSpace(data);
        }

        private static int GetCellCount(string data, int cellWidth)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                return 0;
            }

            int width = Math.Max(2, cellWidth);
            return data.Length / width;
        }

        private static int DetectWavCellWidth(IReadOnlyDictionary<string, string> metadata)
        {
            int width = 2;
            if (metadata == null || metadata.Count == 0)
            {
                return width;
            }

            foreach (var key in metadata.Keys)
            {
                if (string.IsNullOrWhiteSpace(key) || !key.StartsWith("WAV", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string rawKey = key.Substring(3);
                // BMS 표준에서 WAV 키는 2자리 또는 3자리 영숫자(Base36)입니다.
                // #WAVETABLE 등 WAV로 시작하는 임의의 비-WAV 헤더 키로 인해 셀 폭이 4 이상으로 오판되는 것을 방지합니다.
                if (rawKey.Length != 2 && rawKey.Length != 3)
                {
                    continue;
                }
                if (!IsAlphanumeric(rawKey))
                {
                    continue;
                }

                if (rawKey.Length > width)
                {
                    width = rawKey.Length;
                }
            }

            return width;
        }

        private static bool IsAlphanumeric(string str)
        {
            for (int i = 0; i < str.Length; i++)
            {
                if (!char.IsLetterOrDigit(str[i])) return false;
            }
            return true;
        }

        private static bool IsZeroCell(string data, int offset, int width)
        {
            for (int i = offset; i < offset + width; i++)
            {
                if (data[i] != '0')
                {
                    return false;
                }
            }

            return true;
        }

        private static string NormalizeHexData(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                return string.Empty;
            }

            // 표준 BMS 마디 데이터는 이미 공백 없는 대문자 영숫자([0-9A-Z])이므로, 그대로면 StringBuilder·문자열 할당을 건너뜁니다.
            bool alreadyNormalized = true;
            for (int i = 0; i < data.Length; i++)
            {
                char ch = data[i];
                if (!((ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'Z')))
                {
                    alreadyNormalized = false;
                    break;
                }
            }
            if (alreadyNormalized)
            {
                return data;
            }

            var builder = new StringBuilder(data.Length);
            for (int i = 0; i < data.Length; i++)
            {
                char ch = data[i];
                if (char.IsLetterOrDigit(ch))
                {
                    builder.Append(char.ToUpperInvariant(ch));
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// 줄 뒤에 붙은 '//' 또는 ';' 주석을 떼어 냅니다. 마디·BPM 줄에만 씁니다.
        /// <para>두 표식이 섞여 있으면 먼저 나온 쪽에서 자릅니다. 예전에는 '//'를 늘 먼저 찾아서
        /// "01 ; 메모 // 메모"가 ';' 뒤까지 남았고, 그 줄은 마디 줄로 읽히지 않았습니다.</para>
        /// </summary>
        private static string StripComments(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return string.Empty;
            }

            int slashIndex = line.IndexOf("//", StringComparison.Ordinal);
            int semicolonIndex = line.IndexOf(';');

            int commentIndex = slashIndex < 0
                ? semicolonIndex
                : (semicolonIndex < 0 ? slashIndex : Math.Min(slashIndex, semicolonIndex));

            return commentIndex >= 0 ? line.Substring(0, commentIndex) : line;
        }
    }
}
