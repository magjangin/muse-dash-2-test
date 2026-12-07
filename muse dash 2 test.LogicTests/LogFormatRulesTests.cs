namespace muse_dash_2_test.LogicTests
{
    public static class LogFormatRulesTests
    {
        public static void GetLastPathSegment_HandlesBothSeparatorsAndTrailingSlashes()
        {
            Assert.Equal("song_folder", LogFormatRules.GetLastPathSegment(@"H:\muse dash hwa\hwa\song_folder"));
            Assert.Equal("chart.bms", LogFormatRules.GetLastPathSegment("/storage/hwa/song_folder/chart.bms/"));
            Assert.Equal("plain", LogFormatRules.GetLastPathSegment("plain"));
            Assert.Equal(string.Empty, LogFormatRules.GetLastPathSegment("  "));
            Assert.Equal(string.Empty, LogFormatRules.GetLastPathSegment(null));
        }

        public static void FormatSongLabel_CombinesTitleUidAndDistinctFolder()
        {
            Assert.Equal(
                "「My Song」 (1999-1, 폴더: my_song_dir)",
                LogFormatRules.FormatSongLabel("1999-1", "My Song", @"H:\muse dash hwa\hwa\my_song_dir"));

            Assert.Equal(
                "「My Song」 (1999-1)",
                LogFormatRules.FormatSongLabel("1999-1", "My Song", @"H:\muse dash hwa\hwa\my song"));

            Assert.Equal(
                "「only_dir」 (1999-2)",
                LogFormatRules.FormatSongLabel("1999-2", null, @"H:\muse dash hwa\hwa\only_dir"));

            Assert.Equal(
                "「My Song」 (1999-3)",
                LogFormatRules.FormatSongLabel("1999-3", "My Song", null));

            Assert.Equal("(알 수 없음)", LogFormatRules.FormatSongLabel(null, null, null));
        }

        public static void FormatDifficultyName_MapsAllStandardDifficulties()
        {
            Assert.Equal("Easy", LogFormatRules.FormatDifficultyName(1));
            Assert.Equal("Hard", LogFormatRules.FormatDifficultyName(2));
            Assert.Equal("Master", LogFormatRules.FormatDifficultyName(3));
            Assert.Equal("Hidden", LogFormatRules.FormatDifficultyName(4));
            Assert.Equal("Special", LogFormatRules.FormatDifficultyName(5));
            Assert.Equal("Diff 0", LogFormatRules.FormatDifficultyName(0));
        }

        public static void FormatDuration_FormatsSecondsAndHandlesInvalidValues()
        {
            Assert.Equal("2:14", LogFormatRules.FormatDuration(134.2f));
            Assert.Equal("1:05", LogFormatRules.FormatDuration(65f));
            Assert.Equal(string.Empty, LogFormatRules.FormatDuration(0f));
            Assert.Equal(string.Empty, LogFormatRules.FormatDuration(-5f));
            Assert.Equal(string.Empty, LogFormatRules.FormatDuration(float.NaN));
            Assert.Equal(string.Empty, LogFormatRules.FormatDuration(float.PositiveInfinity));
        }

        public static void FormatActiveOptions_ListsEnabledOrReturnsNone()
        {
            Assert.Equal(
                "판정바, 시네마",
                LogFormatRules.FormatActiveOptions(("오버레이", false), ("판정바", true), ("시네마", true)));
            Assert.Equal(
                "없음",
                LogFormatRules.FormatActiveOptions(("오버레이", false), ("판정바", false)));
            Assert.Equal("없음", LogFormatRules.FormatActiveOptions(null));
            Assert.Equal("없음", LogFormatRules.FormatActiveOptions(("  ", true)));
            Assert.Equal("1:00", LogFormatRules.FormatDuration(60f));
            Assert.Equal(string.Empty, LogFormatRules.FormatDuration(0.4f));
        }
    }
}
