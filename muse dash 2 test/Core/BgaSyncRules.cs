using System;

namespace muse_dash_2_test
{
    public enum BgaSyncActionKind
    {
        Skip,
        Seek,
        SetSpeed,
        RestoreSpeed,
    }

    public readonly struct BgaSyncDecision
    {
        public BgaSyncActionKind Kind { get; }
        public float Diff { get; }
        public float AbsDiff { get; }
        public float TargetTime { get; }
        public float TargetSpeed { get; }

        public BgaSyncDecision(BgaSyncActionKind kind, float diff, float absDiff, float targetTime, float targetSpeed)
        {
            Kind = kind;
            Diff = diff;
            AbsDiff = absDiff;
            TargetTime = targetTime;
            TargetSpeed = targetSpeed;
        }
    }

    /// <summary>
    /// 식스타게이트 레거시 모드(sxtg2 <c>BGABGMSyncHook</c>)의 BGA-BGM 동기화 규칙을 그대로 이식한 순수 로직입니다.
    /// </summary>
    public static class BgaSyncRules
    {
        public const float HardSyncThreshold = 0.5f;
        public const float AdjustingThreshold = 0.01f;
        public const float NormalThreshold = 0.05f;
        public const float LargeDiffThreshold = 0.1f;
        public const float LargeDiffAdjustment = 0.05f;
        public const float SmallDiffAdjustment = 0.02f;

        public static bool ShouldLoop(float bgmDuration, float videoDuration)
        {
            if (!float.IsFinite(bgmDuration) || bgmDuration <= 0.5f) return true;
            if (!float.IsFinite(videoDuration) || videoDuration <= 0.5f) return false;
            return (videoDuration / bgmDuration) < 0.25f;
        }

        public static BgaSyncDecision Evaluate(
            float bgaTime,
            float bgmTime,
            float currentPlaybackSpeed,
            float videoDuration,
            bool isLooping)
        {
            if (!float.IsFinite(bgaTime) || !float.IsFinite(bgmTime) || bgaTime <= 0f || bgmTime <= 0f)
            {
                return new BgaSyncDecision(BgaSyncActionKind.Skip, 0f, 0f, 0f, 1f);
            }

            if (!isLooping && float.IsFinite(videoDuration) && videoDuration > 0.5f && bgmTime >= videoDuration)
            {
                // BGM이 BGA보다 길어서 영상이 이미 끝에 도달한 경우 0초로 되감지 않습니다.
                return new BgaSyncDecision(BgaSyncActionKind.Skip, 0f, 0f, videoDuration, 1f);
            }

            float expectedBgaTime = isLooping && float.IsFinite(videoDuration) && videoDuration > 0.5f
                ? (bgmTime % videoDuration)
                : bgmTime;

            float timeDifference = bgaTime - expectedBgaTime;
            if (isLooping && float.IsFinite(videoDuration) && videoDuration > 0.5f)
            {
                if (timeDifference > videoDuration * 0.5f) timeDifference -= videoDuration;
                else if (timeDifference < -videoDuration * 0.5f) timeDifference += videoDuration;
            }

            float absDifference = Math.Abs(timeDifference);
            if (absDifference > HardSyncThreshold)
            {
                return new BgaSyncDecision(BgaSyncActionKind.Seek, timeDifference, absDifference, expectedBgaTime, 1f);
            }

            bool isAdjusting = Math.Abs(currentPlaybackSpeed - 1.0f) > 0.001f;
            float threshold = isAdjusting ? AdjustingThreshold : NormalThreshold;

            if (absDifference > threshold)
            {
                float adjustmentFactor = absDifference > LargeDiffThreshold ? LargeDiffAdjustment : SmallDiffAdjustment;
                float targetSpeed = timeDifference > 0f ? (1.0f - adjustmentFactor) : (1.0f + adjustmentFactor);
                return new BgaSyncDecision(BgaSyncActionKind.SetSpeed, timeDifference, absDifference, expectedBgaTime, targetSpeed);
            }

            if (isAdjusting)
            {
                return new BgaSyncDecision(BgaSyncActionKind.RestoreSpeed, timeDifference, absDifference, expectedBgaTime, 1f);
            }

            return new BgaSyncDecision(BgaSyncActionKind.Skip, timeDifference, absDifference, expectedBgaTime, 1f);
        }
    }
}
