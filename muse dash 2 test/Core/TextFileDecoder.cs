using System;
using System.IO;
using System.Text;

namespace muse_dash_2_test
{
    /// <summary>
    /// 사용자가 만든 텍스트 파일(BMS 채보, 곡 폴더의 <c>info.txt</c>)을 인코딩을 가려 읽습니다.
    ///
    /// <para><b>왜 필요한가</b>: 두 파일은 예전에 UTF-8로만 읽었습니다. 윈도우 메모장에서 'ANSI'로 저장하거나
    /// 한국어 BMS 에디터가 CP949로 저장하면, 한글이 전부 대체 문자(U+FFFD)로 바뀌어
    /// <c>info.txt</c>의 한글 키(<c>난이도N bms</c>, <c>크리스마스 …</c>, <c>dt를 권장 표로 고치기</c>)가 조용히 무시되고
    /// BMS의 <c>#TITLE</c>·<c>#WAV</c> 파일 이름이 깨졌습니다. <c>config.txt</c>만 따로 CP949 폴백을 갖고 있었습니다
    /// (<c>InputOverlay.ReadConfigTextRobust</c>).</para>
    ///
    /// <para>판정 순서: BOM(UTF-8/UTF-16) → 엄격한 UTF-8(잘못된 바이트가 하나라도 있으면 실패) → CP949 → Shift-JIS(일본 BMS)
    /// → 마지막으로 관대한 UTF-8. 올바른 UTF-8 파일(ASCII 포함)은 예전과 똑같이 읽힙니다.</para>
    ///
    /// <para>게임에 의존하지 않으며 로직 테스트(<c>TextFileDecoderTests</c>)로 검증됩니다.</para>
    /// </summary>
    public static class TextFileDecoder
    {
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
        private static readonly Encoding StrictCp949;
        private static readonly Encoding StrictShiftJis;

        static TextFileDecoder()
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            }
            catch (Exception)
            {
                // 등록 실패 시 아래 GetStrictCodePage가 null을 돌려주고 UTF-8로 읽습니다.
            }

            StrictCp949 = GetStrictCodePage(949);
            StrictShiftJis = GetStrictCodePage(932);
        }

        /// <summary>파일을 읽어 문자열로 돌려줍니다. 다른 프로그램이 쓰는 중이어도 읽을 수 있게 공유 모드로 엽니다.</summary>
        public static string ReadAllText(string path, out string encodingName)
        {
            byte[] bytes = AtomicFile.ReadAllBytesShared(path);
            return Decode(bytes, out encodingName);
        }

        /// <summary>바이트를 위 순서대로 해석합니다. <paramref name="encodingName"/>은 로그용 이름입니다.</summary>
        public static string Decode(byte[] bytes, out string encodingName)
        {
            if (bytes == null || bytes.Length == 0)
            {
                encodingName = "empty";
                return string.Empty;
            }

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encodingName = "utf-8-bom";
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                encodingName = "utf-16le";
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                encodingName = "utf-16be";
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (TryDecode(StrictUtf8, bytes, out string text))
            {
                encodingName = "utf-8";
                return text;
            }

            string cp949Text = null;
            string shiftJisText = null;
            bool cp949Ok = StrictCp949 != null && TryDecode(StrictCp949, bytes, out cp949Text);
            bool shiftJisOk = StrictShiftJis != null && TryDecode(StrictShiftJis, bytes, out shiftJisText);

            if (cp949Ok && shiftJisOk)
            {
                // CP949(통합완성형 UHC)의 선행·후행 바이트 범위는 Shift-JIS 히라가나·가타카나·1수준 한자 대부분을
                // 희귀 확장 한글 음절로 포함합니다. 그래서 순서만으로 CP949를 먼저 고르면 일본어 Shift-JIS BMS가
                // 예외 없이 깨진 희귀 한글("긡긚긣" 등)로 읽힙니다. 둘 다 디코딩된 경우에는 실제 문자군 점수로 가립니다.
                if (PreferShiftJisOverCp949(bytes, cp949Text, shiftJisText))
                {
                    encodingName = "shift_jis";
                    return shiftJisText;
                }

                encodingName = "cp949";
                return cp949Text;
            }

            if (cp949Ok)
            {
                encodingName = "cp949";
                return cp949Text;
            }
            if (shiftJisOk)
            {
                encodingName = "shift_jis";
                return shiftJisText;
            }

            encodingName = "utf-8-lossy";
            return Encoding.UTF8.GetString(bytes);
        }

        /// <summary>UTF-8 말고 다른 인코딩으로 읽었는지(로그에 한 줄 남길 만한지) 판정합니다.</summary>
        public static bool IsLegacyEncoding(string encodingName)
        {
            return string.Equals(encodingName, "cp949", StringComparison.Ordinal)
                || string.Equals(encodingName, "shift_jis", StringComparison.Ordinal)
                || string.Equals(encodingName, "utf-8-lossy", StringComparison.Ordinal);
        }

        private static Encoding GetStrictCodePage(int codePage)
        {
            try
            {
                return Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool TryDecode(Encoding encoding, byte[] bytes, out string text)
        {
            try
            {
                text = encoding.GetString(bytes);
                return true;
            }
            catch (DecoderFallbackException)
            {
                text = null;
                return false;
            }
        }

        /// <summary>
        /// CP949와 Shift-JIS가 모두 예외 없이 디코딩됐을 때 어느 쪽이 자연스러운 한·일 텍스트인지 판별합니다.
        /// <list type="bullet">
        /// <item>CP949 KS X 1001 상용 한글 음절(<c>0xB0..0xC8</c>, <c>0xA1..0xFE</c>)은 Shift-JIS에서 반각 가타카나 쌍으로 깨집니다.</item>
        /// <item>Shift-JIS 히라가나·전각 가타카나·1수준 한자(<c>0x81..0x9F</c>)는 CP949에서 비KS 확장 희귀 한글로 깨집니다.</item>
        /// </list>
        /// 동점이면 한국어 메모장 ANSI 폴백 관행대로 CP949를 유지합니다.
        /// </summary>
        private static bool PreferShiftJisOverCp949(byte[] bytes, string cp949Text, string shiftJisText)
        {
            int cp949Score = ScoreCp949BytesAndText(bytes, cp949Text);
            int shiftJisScore = ScoreShiftJisText(shiftJisText);
            return shiftJisScore > cp949Score;
        }

        private static int ScoreCp949BytesAndText(byte[] bytes, string cp949Text)
        {
            int score = 0;
            for (int i = 0; i < bytes.Length; i++)
            {
                byte lead = bytes[i];
                if (lead < 0x80) continue;
                if (i + 1 >= bytes.Length) break;
                byte trail = bytes[++i];

                // KS X 1001 상용 한글 2,350자 영역
                if (lead >= 0xB0 && lead <= 0xC8 && trail >= 0xA1 && trail <= 0xFE)
                {
                    score += 3;
                }
                // UHC 확장 희귀 한글 영역 (Shift-JIS 가나·1수준 한자 바이트가 여기에 겹침)
                else if (lead <= 0xA0 || (lead <= 0xC8 && trail < 0xA1))
                {
                    score -= 1;
                }
            }

            for (int i = 0; i < cp949Text.Length; i++)
            {
                char ch = cp949Text[i];
                if (ch >= '\u3131' && ch <= '\u3163') score += 2; // 한글 호환 자모
                else if (ch >= '\u4E00' && ch <= '\u9FFF') score += 2; // KS X 1001 한자
            }

            return score;
        }

        private static int ScoreShiftJisText(string shiftJisText)
        {
            int score = 0;
            for (int i = 0; i < shiftJisText.Length; i++)
            {
                char ch = shiftJisText[i];
                if (ch >= '\u3041' && ch <= '\u3096') score += 3; // 전각 히라가나
                else if ((ch >= '\u30A1' && ch <= '\u30FA') || ch == '\u30FC') score += 3; // 전각 가타카나·장음부
                else if (ch >= '\u3000' && ch <= '\u303F') score += 2; // 일본어·한중일 전각 문장부호
                else if (ch >= '\u4E00' && ch <= '\u9FFF') score += 2; // CJK 통합 한자
                else if (ch >= '\uFF61' && ch <= '\uFF9F') score -= 2; // 반각 가타카나 (CP949 한글 오독 시 대량 발생)
            }

            return score;
        }
    }
}
