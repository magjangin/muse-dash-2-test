using System;

namespace muse_dash_2_test
{
    /// <summary>
    /// 커스텀 곡의 정확도(TrueAccuracy / TrueAccuracyNew)를 계산하는 순수 수식 헬퍼입니다.
    /// 게임 객체(<c>TaskStageTarget</c>)와 분리해 로직 테스트에서 직접 검증할 수 있도록 둡니다.
    /// </summary>
    public static class AccuracyMath
    {
        /// <summary>
        /// 판정 수를 게임 객체에서 읽지 못했을 때 쓰는 표식입니다(<c>ModReflection.GetInt</c>의 fallback).
        /// <para>0으로 물러나면 안 됩니다. 업데이트로 <c>m_GreatResult</c>/<c>m_MissResult</c> 이름이 바뀐 날
        /// Great 0·Miss 0으로 읽혀 모든 풀콤보가 ALL PERFECT로 오판되고(배너·효과음 뮤트·기록 배지), 기록에도 AP가 남습니다.</para>
        /// </summary>
        public const int UnreadableJudgeCount = -1;

        /// <summary>
        /// ALL PERFECT 판정 시 요구되는 최소 실제 정확도 비율(0~1)입니다.
        /// 하트·음표(블루노트) 누락 시 콤보가 유지되어 FC=true, Great=0, Miss=0이어도
        /// 정확도가 100% 미만(은별)이 되므로, 반올림 전 실제 정확도(<c>GetTrueAccuracyNew</c>)로 걸러냅니다.
        /// </summary>
        public const float AllPerfectAccuracyThreshold = 0.99999f;

        /// <summary>
        /// ALL PERFECT(풀콤보 + Great 0 + Miss 0 + Cool 0 + 실제 정확도 100%)인지 판정합니다.
        /// 읽지 못한 판정 수(<see cref="UnreadableJudgeCount"/>)나 <c>NaN</c> 정확도는 AP가 아닙니다.
        /// 승리 배너(<c>VictoryBannerPatch</c>), 효과음 뮤트(<c>AllPerfectSound</c>), 기록 저장이 모두 이 한 곳을 씁니다.
        /// </summary>
        public static bool IsAllPerfect(bool isFullCombo, int great, int miss, int cool = 0, float trueAccuracy = 1.0f)
        {
            return isFullCombo
                && great == 0
                && miss == 0
                && cool == 0
                && float.IsFinite(trueAccuracy)
                && trueAccuracy >= AllPerfectAccuracyThreshold;
        }

        /// <summary>읽지 못한 판정 수(음수)를 기록용 0으로 바꿉니다. AP 판정에는 원래 값을 쓰십시오(<see cref="IsAllPerfect"/>).</summary>
        public static int CountForRecord(int judgeCount)
        {
            return judgeCount < 0 ? 0 : judgeCount;
        }

        public static float ComputeTrueAccuracy(int perfect, int great, int miss, int totalStandard)
        {
            int safePerfect = CountForRecord(perfect);
            int safeGreat = CountForRecord(great);
            int safeMiss = CountForRecord(miss);

            if (totalStandard > 0)
            {
                float numerator = safePerfect + safeGreat * 0.5f;
                return Math.Clamp(numerator / totalStandard, 0.0f, 1.0f);
            }

            float total = safePerfect + safeGreat + safeMiss;
            if (total > 0f)
            {
                return Math.Clamp((safePerfect + safeGreat * 0.5f) / total, 0.0f, 1.0f);
            }
            return 1.0f;
        }

        public static float ComputeTrueAccuracyNew(
            int perfect, int great, int miss,
            int jumpOver, int energy, int musicCount,
            int totalStandard, int totalGears, int totalHearts, int totalBlueNotes)
        {
            int safePerfect = CountForRecord(perfect);
            int safeGreat = CountForRecord(great);
            int safeMiss = CountForRecord(miss);
            int safeJumpOver = CountForRecord(jumpOver);
            int safeEnergy = CountForRecord(energy);
            int safeMusicCount = CountForRecord(musicCount);

            int denominator = totalStandard + totalGears + totalHearts + totalBlueNotes;
            if (denominator > 0)
            {
                float numerator = safePerfect + (safeGreat * 0.5f) + safeJumpOver + safeEnergy + safeMusicCount;
                return Math.Clamp(numerator / denominator, 0.0f, 1.0f);
            }

            float total = safePerfect + safeGreat + safeMiss;
            if (total > 0f)
            {
                return Math.Clamp((safePerfect + safeGreat * 0.5f) / total, 0.0f, 1.0f);
            }
            return 1.0f;
        }
    }
}
