using System;
using System.IO;
using System.Text;

namespace muse_dash_2_test.LogicTests
{
    // TextFileDecoder 검증. 메모장 'ANSI'(CP949)·일본 BMS(Shift-JIS)로 저장한 파일의 한글/일본어가 깨지지 않아야 하고,
    // 올바른 UTF-8 파일은 예전(UTF-8 고정)과 똑같이 읽혀야 합니다.
    public static class TextFileDecoderTests
    {
        private const string KoreanManifest = "제목 = 테스트 곡\n난이도3 bms = hard.bms\n크리스마스 씬 = 활성화\n";

        static TextFileDecoderTests()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public static void Decode_Utf8WithoutBom_IsUnchanged()
        {
            string text = TextFileDecoder.Decode(new UTF8Encoding(false).GetBytes(KoreanManifest), out string enc);
            Assert.Equal(KoreanManifest, text);
            Assert.Equal("utf-8", enc);
        }

        public static void Decode_Utf8Bom_IsStripped()
        {
            byte[] bytes = new UTF8Encoding(true).GetPreamble();
            byte[] body = Encoding.UTF8.GetBytes(KoreanManifest);
            byte[] all = new byte[bytes.Length + body.Length];
            Buffer.BlockCopy(bytes, 0, all, 0, bytes.Length);
            Buffer.BlockCopy(body, 0, all, bytes.Length, body.Length);

            string text = TextFileDecoder.Decode(all, out string enc);
            Assert.Equal(KoreanManifest, text);
            Assert.Equal("utf-8-bom", enc);
        }

        public static void Decode_Cp949_ReadsKorean()
        {
            byte[] bytes = Encoding.GetEncoding(949).GetBytes(KoreanManifest);
            string text = TextFileDecoder.Decode(bytes, out string enc);
            Assert.Equal(KoreanManifest, text);
            Assert.Equal("cp949", enc);
            Assert.True(TextFileDecoder.IsLegacyEncoding(enc));
        }

        public static void Decode_Utf16LeBom_ReadsText()
        {
            byte[] bytes = Encoding.Unicode.GetPreamble();
            byte[] body = Encoding.Unicode.GetBytes(KoreanManifest);
            byte[] all = new byte[bytes.Length + body.Length];
            Buffer.BlockCopy(bytes, 0, all, 0, bytes.Length);
            Buffer.BlockCopy(body, 0, all, bytes.Length, body.Length);

            Assert.Equal(KoreanManifest, TextFileDecoder.Decode(all, out string enc));
            Assert.Equal("utf-16le", enc);
        }

        public static void Decode_Utf16BeBom_ReadsText()
        {
            byte[] bytes = Encoding.BigEndianUnicode.GetPreamble();
            byte[] body = Encoding.BigEndianUnicode.GetBytes(KoreanManifest);
            byte[] all = new byte[bytes.Length + body.Length];
            Buffer.BlockCopy(bytes, 0, all, 0, bytes.Length);
            Buffer.BlockCopy(body, 0, all, bytes.Length, body.Length);

            Assert.Equal(KoreanManifest, TextFileDecoder.Decode(all, out string enc));
            Assert.Equal("utf-16be", enc);
        }

        public static void Decode_ShiftJis_ReadsJapaneseKanaAndKanjiWithoutCp949Mojibake()
        {
            // Shift-JIS 히라가나·전각 가타카나·1수준 한자 바이트 쌍은 CP949(UHC)의 희귀 확장 한글 영역에도 포함됩니다.
            // 문자군 판별이 없으면 CP949가 먼저 성공해 "#TITLE 긡긚긣"처럼 깨집니다.
            Encoding sjis = Encoding.GetEncoding(932);
            foreach (string japaneseBms in new[]
            {
                "#TITLE テスト\r\n#ARTIST 削除\r\n#BPM 150\r\n",
                "#TITLE さくらさくら\r\n#GENRE 和風\r\n",
                "#TITLE 東方Project\r\n#SUBTITLE 幻想郷\r\n"
            })
            {
                string decoded = TextFileDecoder.Decode(sjis.GetBytes(japaneseBms), out string enc);
                Assert.Equal(japaneseBms, decoded);
                Assert.Equal("shift_jis", enc);
                Assert.True(TextFileDecoder.IsLegacyEncoding(enc));
            }

            // 반대로 한국어 CP949 KS X 1001 한자·한글은 여전히 cp949로 읽혀야 합니다.
            Encoding cp949 = Encoding.GetEncoding(949);
            const string koreanWithHanja = "#TITLE 東方\r\n#ARTIST 화영왕\r\n";
            Assert.Equal(koreanWithHanja, TextFileDecoder.Decode(cp949.GetBytes(koreanWithHanja), out string kEnc));
            Assert.Equal("cp949", kEnc);
        }

        public static void Decode_InvalidBytes_FallsBackToLossyUtf8()
        {
            // 후행 바이트 없이 끊긴 멀티바이트 선행 바이트(0x81)는 UTF-8·CP949·Shift-JIS 모두에서 유효하지 않으므로 관대한 UTF-8로 물러납니다.
            byte[] invalid = { (byte)'A', (byte)'B', 0x81 };
            string decoded = TextFileDecoder.Decode(invalid, out string enc);
            Assert.Equal("utf-8-lossy", enc);
            Assert.True(decoded.StartsWith("AB", StringComparison.Ordinal));
            Assert.True(TextFileDecoder.IsLegacyEncoding(enc));
        }

        public static void Decode_AsciiAndEmpty()
        {
            Assert.Equal("#TITLE abc", TextFileDecoder.Decode(Encoding.ASCII.GetBytes("#TITLE abc"), out string enc));
            Assert.Equal("utf-8", enc);
            Assert.Equal(string.Empty, TextFileDecoder.Decode(Array.Empty<byte>(), out _));
            Assert.Equal(string.Empty, TextFileDecoder.Decode(null, out _));
        }

        public static void BmsParser_ParseFile_ReadsCp949Title()
        {
            string path = Path.Combine(Path.GetTempPath(), "textdecoder-" + Guid.NewGuid().ToString("N") + ".bms");
            try
            {
                string bms = "#TITLE 한글 제목\r\n#ARTIST 화영\r\n#BPM 120\r\n";
                File.WriteAllBytes(path, Encoding.GetEncoding(949).GetBytes(bms));

                var chart = BmsParser.ParseFile(path);
                Assert.Equal("한글 제목", chart.Title);
                Assert.Equal("화영", chart.Artist);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
