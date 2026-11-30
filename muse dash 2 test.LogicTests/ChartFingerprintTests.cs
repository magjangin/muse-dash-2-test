using System.Text;

namespace muse_dash_2_test.LogicTests
{
    public static class ChartFingerprintTests
    {
        public static void ForFile_ReturnsNoChart_WhenPathMissingOrEmpty()
        {
            Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(null));
            Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(string.Empty));
            Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.bms")));
        }

        public static void ForFile_ComputesSixteenHexCharsAndCachesResult()
        {
            ChartFingerprint.ClearCache();
            WithTempFile("#TITLE A\n#00113:01\n", path =>
            {
                string first = ChartFingerprint.ForFile(path);
                string second = ChartFingerprint.ForFile(path);

                Assert.NotNull(first);
                Assert.Equal(16, first.Length);
                Assert.True(first.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')), $"16진수 소문자여야 합니다: {first}");
                Assert.Equal(first, second);
            });
        }

        public static void ForFile_InvalidatesCacheWhenFileChanges()
        {
            ChartFingerprint.ClearCache();
            WithTempFile("#00113:01\n", path =>
            {
                string before = ChartFingerprint.ForFile(path);

                File.WriteAllText(path, "#00113:02\n#00213:03\n", Encoding.UTF8);
                string after = ChartFingerprint.ForFile(path);

                Assert.False(string.Equals(before, after, StringComparison.Ordinal), "파일 내용이 바뀌면 지문도 바뀌어야 합니다.");
            });
        }

        public static void ClearCache_AllowsRecomputingSameFile()
        {
            ChartFingerprint.ClearCache();
            WithTempFile("#00113:01\n", path =>
            {
                string first = ChartFingerprint.ForFile(path);
                ChartFingerprint.ClearCache();
                string second = ChartFingerprint.ForFile(path);

                Assert.Equal(first, second);
            });
        }

        private static void WithTempFile(string contents, Action<string> body)
        {
            string path = Path.Combine(Path.GetTempPath(), $"cf-tests-{Guid.NewGuid():N}.bms");
            File.WriteAllText(path, contents, Encoding.UTF8);
            try
            {
                body(path);
            }
            finally
            {
                try { File.Delete(path); } catch { }
            }
        }
    }
}
