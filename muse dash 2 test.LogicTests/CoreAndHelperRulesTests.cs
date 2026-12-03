using System;
using System.Collections.Generic;
using System.IO;

namespace muse_dash_2_test.LogicTests
{
    public static class CoreAndHelperRulesTests
    {
        public static void CustomContentIds_DistinguishesAlbumAndVirtualSongs()
        {
            Assert.Equal("1999-1", CustomContentIds.CreateVirtualSongUid(0));
            Assert.Equal("1999-2", CustomContentIds.CreateVirtualSongUid(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CustomContentIds.CreateVirtualSongUid(-1));
            Assert.True(CustomContentIds.IsVirtualSong("1999-1"));
            Assert.True(CustomContentIds.IsVirtualSong("1999-42"));
            Assert.False(CustomContentIds.IsVirtualSong(CustomContentIds.AlbumUid));
            Assert.False(CustomContentIds.IsVirtualSong("0-0"));
            Assert.False(CustomContentIds.IsVirtualSong(null));

            Assert.True(CustomContentIds.IsVirtualContent(CustomContentIds.AlbumUid));
            Assert.True(CustomContentIds.IsVirtualContent("1999-1"));
            Assert.False(CustomContentIds.IsVirtualContent("0-0"));
        }

        public static void UnlockAllMasterGuard_CapturesOnlyFirstSessionValue()
        {
            try
            {
                UnlockAllMasterGuard.ResetForTests();
                Assert.False(UnlockAllMasterGuard.IsCaptured);
                Assert.False(UnlockAllMasterGuard.GetRestoreValue());

                UnlockAllMasterGuard.CaptureOnce(false);
                UnlockAllMasterGuard.CaptureOnce(true);
                Assert.True(UnlockAllMasterGuard.IsCaptured);
                Assert.False(UnlockAllMasterGuard.GetRestoreValue());

                UnlockAllMasterGuard.ResetForTests();
                UnlockAllMasterGuard.CaptureOnce(true);
                UnlockAllMasterGuard.CaptureOnce(false);
                Assert.True(UnlockAllMasterGuard.GetRestoreValue());
            }
            finally
            {
                UnlockAllMasterGuard.ResetForTests();
            }
        }

        public static void SafeAccess_ReturnsFallbackWhenNullOrThrowing()
        {
            Assert.Equal(42, SafeAccess.Get(() => 42, -1));
            Assert.Equal(-1, SafeAccess.Get<int>(null, -1));
            Assert.Equal("fallback", SafeAccess.Get<string>(() => throw new InvalidOperationException("boom"), "fallback", "unit-test"));
        }

        public static void ChartFingerprint_HashesOpenFilesAndInvalidatesOnChange()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "md2_fp_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string bmsPath = Path.Combine(tempDir, "chart.bms");
            try
            {
                ChartFingerprint.ClearCache();
                Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(null));
                Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(bmsPath));

                File.WriteAllText(bmsPath, "#TITLE Test\n#00111:01\n");
                string fp1;
                using (var writerLock = new FileStream(bmsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                {
                    fp1 = ChartFingerprint.ForFile(bmsPath);
                }
                Assert.NotNull(fp1);
                Assert.Equal(16, fp1.Length);
                Assert.Equal(fp1, ChartFingerprint.ForFile(bmsPath));

                File.WriteAllText(bmsPath, "#TITLE Test Modified Content Longer\n#00111:0102\n");
                string fp2 = ChartFingerprint.ForFile(bmsPath);
                Assert.NotNull(fp2);
                Assert.False(string.Equals(fp1, fp2, StringComparison.Ordinal));
            }
            finally
            {
                ChartFingerprint.ClearCache();
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
                catch (IOException) { }
            }
        }

        public static void AssertEqual_FloatAndDoubleRejectNaNAndMismatchedInfinity()
        {
            Assert.Throws<AssertionException>(() => Assert.Equal(1.0f, float.NaN));
            Assert.Throws<AssertionException>(() => Assert.Equal(float.NaN, 1.0f));
            Assert.Throws<AssertionException>(() => Assert.Equal(1.0, double.NaN));
            Assert.Throws<AssertionException>(() => Assert.Equal(float.PositiveInfinity, float.NegativeInfinity));
            Assert.Equal(float.NaN, float.NaN);
            Assert.Equal(double.PositiveInfinity, double.PositiveInfinity);
        }

        public static void FeatureGuard_TripsCircuitBreakerAndRearmsOnSceneChange()
        {
            string feature = "UnitTest.Feature." + Guid.NewGuid().ToString("N");
            Func<string, Func<bool>> prevResolver = FeatureGuard.FeatureCheckerResolver;
            try
            {
                FeatureGuard.ResetForTests();
                FeatureGuard.FeatureCheckerResolver = null;
                int runs = 0;
                for (int i = 0; i < 5; i++)
                {
                    bool ok = FeatureGuard.Run(feature, () =>
                    {
                        runs++;
                        throw new InvalidOperationException("boom");
                    }, maxConsecutiveFailures: 3);
                    Assert.False(ok);
                }

                // 3회 연속 실패에서 서킷 브레이커가 내려가 4·5회차는 본문을 실행하지 않아야 합니다.
                Assert.Equal(3, runs);

                // 씬 전환(RearmAll) 후에는 다시 1회 실행 기회를 얻고 성공하면 정상 복구됩니다.
                FeatureGuard.RearmAll();
                Assert.True(FeatureGuard.Run(feature, () => runs++, maxConsecutiveFailures: 3));
                Assert.Equal(4, runs);
            }
            finally
            {
                FeatureGuard.FeatureCheckerResolver = prevResolver;
                FeatureGuard.ResetForTests();
            }
        }

        public static void ModLogMessageHandler_SkipsInterpolationExpressionsWhenLevelDisabled()
        {
            ModLogLevel prev = ModLogger.CurrentLogLevel;
            try
            {
                ModLogger.CurrentLogLevel = ModLogLevel.Error;
                int evaluated = 0;
                int Eval() { evaluated++; return 42; }

                // Disabled 레벨(Verbose/Msg)에서는 핸들러가 구멍 식을 평가조차 하지 않아야 합니다.
                ModLogger.Verbose($"disabled {Eval()}");
                ModLogger.Msg($"disabled {Eval()}");
                ModLogger.Warning($"disabled {Eval()}");
                Assert.Equal(0, evaluated);

                // Enabled 레벨(Warning)에서는 구멍 식을 평가해 정상 출력 경로로 넘어갑니다.
                ModLogger.CurrentLogLevel = ModLogLevel.Warning;
                ModLogger.Warning($"enabled {Eval()}");
                Assert.Equal(1, evaluated);
            }
            finally
            {
                ModLogger.CurrentLogLevel = prev;
            }
        }

        public static void OfflineSandboxRules_TryParseFlagText_ParsesEnabledDisabledAndComments()
        {
            Assert.False(OfflineSandboxRules.TryParseFlagText(null, out _));
            Assert.False(OfflineSandboxRules.TryParseFlagText("# comment only\n// another", out _));

            Assert.True(OfflineSandboxRules.TryParseFlagText("# header\n오프라인_샌드박스 = 활성화\n", out bool on));
            Assert.True(on);

            Assert.True(OfflineSandboxRules.TryParseFlagText("오프라인_샌드박스 = 비활성화", out bool off));
            Assert.False(off);
        }

        public static void CustomRecordStore_ComboNoteCount_SubtractsItemsAndClampsZero()
        {
            Assert.Equal(90, CustomRecordStore.ComboNoteCount(100, 3, 7));
            Assert.Equal(0, CustomRecordStore.ComboNoteCount(5, 3, 7));
            Assert.Equal(0, CustomRecordStore.ComboNoteCount(0, 0, 0));
        }

        public static void FeatureGuard_HandlesNullFeatureZeroThresholdStubFalseAndRecoveryReset()
        {
            int ranNull = 0;
            Assert.False(FeatureGuard.Run(null, () => ranNull++));
            Assert.Equal(0, ranNull);

            Func<string, Func<bool>> prevResolver = FeatureGuard.FeatureCheckerResolver;
            try
            {
                FeatureGuard.ResetForTests();
                FeatureGuard.FeatureCheckerResolver = _ => () => false;
                int skipped = 0;
                Assert.False(FeatureGuard.Run("GuardStubFalseFeature", () => skipped++));
                Assert.Equal(0, skipped);

                FeatureGuard.FeatureCheckerResolver = _ => () => true;
                Assert.False(FeatureGuard.Run("GuardZeroThresholdFeature", () => throw new InvalidOperationException("boom"), maxConsecutiveFailures: 0));
                int ranAfterZeroThreshold = 0;
                Assert.True(FeatureGuard.Run("GuardZeroThresholdFeature", () => ranAfterZeroThreshold++, maxConsecutiveFailures: 0));
                Assert.Equal(1, ranAfterZeroThreshold);

                Assert.False(FeatureGuard.Run("GuardRecoverFeature", () => throw new InvalidOperationException("trip"), maxConsecutiveFailures: 1));
                int blockedAfterDisable = 0;
                Assert.False(FeatureGuard.Run("GuardRecoverFeature", () => blockedAfterDisable++, maxConsecutiveFailures: 1));
                Assert.Equal(0, blockedAfterDisable);

                int recovered = 0;
                FeatureGuard.RearmAll();
                Assert.True(FeatureGuard.Run("GuardRecoverFeature", () => recovered++, maxConsecutiveFailures: 1));
                Assert.Equal(1, recovered);
            }
            finally
            {
                FeatureGuard.FeatureCheckerResolver = prevResolver;
                FeatureGuard.ResetForTests();
            }
        }
    }
}
