using System.Collections.Generic;

namespace muse_dash_2_test
{
    public enum AgingHitGrade
    {
        Cool = 2,
        Great = 3,
        Perfect = 4,
    }

    /// <summary>
    /// 한 번의 노트 타격에서 수집한 타이밍·등급 표본입니다.
    /// </summary>
    public readonly struct AgingHitSample
    {
        public float NoteTimeSec { get; }
        public float OffsetMs { get; }
        public AgingHitGrade Grade { get; }

        public AgingHitSample(float noteTimeSec, float offsetMs, AgingHitGrade grade)
        {
            NoteTimeSec = noteTimeSec;
            OffsetMs = offsetMs;
            Grade = grade;
        }
    }

    /// <summary>
    /// 에이징 커브 진단 분석기에 전달하는 판정·표본 입력입니다.
    /// </summary>
    public sealed class AgingCurveInput
    {
        public IReadOnlyList<AgingHitSample> Samples { get; set; }
        public int TotalPerfect { get; set; } = -1;
        public int TotalGreat { get; set; } = -1;
        public int TotalCool { get; set; } = -1;
        public int TotalMiss { get; set; } = -1;
        public float Accuracy { get; set; } = float.NaN;
        public bool IsFullCombo { get; set; }
        public bool IsAllPerfect { get; set; }
        public bool UsedAutoPlay { get; set; }
        public bool UsedForcePerfect { get; set; }
    }

    /// <summary>
    /// 에이징 커브 진단서 결과 모델입니다.
    /// </summary>
    public sealed class AgingCurveReport
    {
        public bool IsSpecialResult { get; set; }
        public bool IsAutoPlayDetected { get; set; }
        public bool IsForcePerfectDetected { get; set; }
        public bool IsInsufficientSamples { get; set; }

        public int PhysicalAge { get; set; }
        public string AgeDisplay { get; set; }
        public string RankGrade { get; set; }
        public string DiagnosisTitle { get; set; }
        public string DoctorNote { get; set; }

        public int OverallScore { get; set; }
        public int ReactionScore { get; set; }
        public int PrecisionScore { get; set; }
        public int StaminaScore { get; set; }
        public int BurstScore { get; set; }

        public int SampleCount { get; set; }
        public int EarlyCount { get; set; }
        public int JustCount { get; set; }
        public int LateCount { get; set; }

        public float MeanOffsetMs { get; set; }
        public float MeanAbsOffsetMs { get; set; }
        public float StdDevMs { get; set; }
        public float UnstableRate { get; set; }
        public float StaminaDeltaMs { get; set; }
        public float BurstRatioOrAccuracy { get; set; }
        public bool UsedBurstMetric { get; set; }
        public float DisplayAccuracyPercent { get; set; }
    }
}
