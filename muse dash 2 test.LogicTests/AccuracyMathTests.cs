using System;

namespace muse_dash_2_test.LogicTests
{
    public static class AccuracyMathTests
    {
        public static void ComputeTrueAccuracy_UsesTotalStandardWhenPositive()
        {
            float acc = AccuracyMath.ComputeTrueAccuracy(perfect: 80, great: 10, miss: 10, totalStandard: 100);
            Assert.True(Math.Abs(acc - 0.85f) < 0.0001f, $"Expected 0.85, got {acc}");
        }

        public static void ComputeTrueAccuracy_ClampsToOne()
        {
            float acc = AccuracyMath.ComputeTrueAccuracy(perfect: 120, great: 0, miss: 0, totalStandard: 100);
            Assert.True(Math.Abs(acc - 1.0f) < 0.0001f, $"Expected 1.0, got {acc}");
        }

        public static void ComputeTrueAccuracy_FallsBackToJudgedTotalWhenTotalStandardIsZero()
        {
            float acc = AccuracyMath.ComputeTrueAccuracy(perfect: 3, great: 2, miss: 5, totalStandard: 0);
            Assert.True(Math.Abs(acc - 0.4f) < 0.0001f, $"Expected 0.4, got {acc}");
        }

        public static void ComputeTrueAccuracy_ReturnsOneWhenEverythingIsZero()
        {
            float acc = AccuracyMath.ComputeTrueAccuracy(perfect: 0, great: 0, miss: 0, totalStandard: 0);
            Assert.True(Math.Abs(acc - 1.0f) < 0.0001f, $"Expected 1.0, got {acc}");
        }

        public static void ComputeTrueAccuracyNew_IncludesGearsHeartsAndBlueNotes()
        {
            // (800 + 20*0.5 + 10 + 5 + 25) / (850 + 10 + 5 + 25) = 850 / 890
            float acc = AccuracyMath.ComputeTrueAccuracyNew(
                perfect: 800, great: 20, miss: 30,
                jumpOver: 10, energy: 5, musicCount: 25,
                totalStandard: 850, totalGears: 10, totalHearts: 5, totalBlueNotes: 25);
            float expected = 850f / 890f;
            Assert.True(Math.Abs(acc - expected) < 0.0001f, $"Expected {expected}, got {acc}");
        }

        public static void ComputeTrueAccuracyNew_FallsBackToStandardNotesWhenDenominatorIsZero()
        {
            float acc = AccuracyMath.ComputeTrueAccuracyNew(
                perfect: 6, great: 2, miss: 2,
                jumpOver: 0, energy: 0, musicCount: 0,
                totalStandard: 0, totalGears: 0, totalHearts: 0, totalBlueNotes: 0);
            Assert.True(Math.Abs(acc - 0.7f) < 0.0001f, $"Expected 0.7, got {acc}");
        }

        public static void IsAllPerfect_RequiresFullComboAndZeroGreatAndMiss()
        {
            Assert.True(AccuracyMath.IsAllPerfect(true, 0, 0), "FC + Great 0 + Miss 0 must be AP");
            Assert.False(AccuracyMath.IsAllPerfect(false, 0, 0), "not FC must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 1, 0), "Great 1 must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 1), "Miss 1 must not be AP");
        }

        public static void IsAllPerfect_UnreadableCountsAreNotAllPerfect()
        {
            // 업데이트로 판정 수 멤버를 못 읽었을 때(-1) 모든 풀콤보가 AP로 오판되지 않아야 합니다.
            int unreadable = AccuracyMath.UnreadableJudgeCount;
            Assert.False(AccuracyMath.IsAllPerfect(true, unreadable, 0), "unreadable Great must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, unreadable), "unreadable Miss must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, unreadable, unreadable), "unreadable both must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, unreadable, 1.0f), "unreadable Cool must not be AP");
        }

        public static void IsAllPerfect_RequiresZeroCoolAndFullTrueAccuracy()
        {
            Assert.True(AccuracyMath.IsAllPerfect(true, 0, 0, 0, 1.0f), "FC + Great/Miss/Cool 0 + 100% accuracy must be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, 1, 1.0f), "Cool 1 must not be AP");
            // 음표·하트 누락 시 콤보가 유지되어 FC=true, Great=0, Miss=0이어도 100% 미만(은별)이면 AP가 아닙니다.
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, 0, 0.998f), "missing heart/blue note (99.8%) must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, 0, 0.9995f), "99.95% (rounds to 100.0% at 3 decimals) must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, 0, float.NaN), "NaN accuracy must not be AP");
            Assert.False(AccuracyMath.IsAllPerfect(true, 0, 0, 0, float.PositiveInfinity), "+Infinity accuracy must not be AP");
        }

        public static void CountForRecord_ClampsUnreadableToZero()
        {
            Assert.Equal(0, AccuracyMath.CountForRecord(AccuracyMath.UnreadableJudgeCount));
            Assert.Equal(0, AccuracyMath.CountForRecord(0));
            Assert.Equal(17, AccuracyMath.CountForRecord(17));
        }

        public static void ComputeTrueAccuracy_ClampsNegativeCountsToZero()
        {
            float acc = AccuracyMath.ComputeTrueAccuracy(perfect: -5, great: -2, miss: 10, totalStandard: 10);
            Assert.True(Math.Abs(acc) < 0.0001f, $"Expected 0.0, got {acc}");

            float fallbackAcc = AccuracyMath.ComputeTrueAccuracy(perfect: -5, great: 0, miss: 0, totalStandard: 0);
            Assert.True(Math.Abs(fallbackAcc - 1.0f) < 0.0001f, $"Expected 1.0 when all negative counts clamp to zero, got {fallbackAcc}");
        }

        public static void ComputeTrueAccuracyNew_ClampsNegativeCountsAndResultRange()
        {
            float acc = AccuracyMath.ComputeTrueAccuracyNew(
                perfect: -1, great: -1, miss: 5,
                jumpOver: -1, energy: -1, musicCount: -1,
                totalStandard: 10, totalGears: 0, totalHearts: 0, totalBlueNotes: 0);
            Assert.True(Math.Abs(acc) < 0.0001f, $"Expected 0.0, got {acc}");

            float capped = AccuracyMath.ComputeTrueAccuracyNew(
                perfect: 20, great: 0, miss: 0,
                jumpOver: 5, energy: 0, musicCount: 0,
                totalStandard: 10, totalGears: 0, totalHearts: 0, totalBlueNotes: 0);
            Assert.True(Math.Abs(capped - 1.0f) < 0.0001f, $"Expected 1.0, got {capped}");
        }
    }
}
