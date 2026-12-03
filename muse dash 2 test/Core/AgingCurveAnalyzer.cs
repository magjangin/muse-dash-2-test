using System;
using System.Collections.Generic;
using System.Globalization;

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

    /// <summary>
    /// 게임 비의존 순수 에이징 커브 분석 엔진입니다.
    /// 타격 오차 편향, 분산(UR), 후반부 지구력 저하, 고밀도 연타 처리력을 종합해 피지컬 나이와 진단명을 산출합니다.
    /// </summary>
    public static class AgingCurveAnalyzer
    {
        public const int MinimumSampleCount = 10;
        public const int MaxAllowedStarLevel = 6;
        public const float JustThresholdMs = 15f;
        public const float BurstIntervalSec = 0.18f;
        public const int MinimumBurstSamples = 5;
        public const int MinimumStaminaSamples = 20;

        private readonly struct SampleStats
        {
            public readonly float Mean;
            public readonly float MeanAbs;
            public readonly float StdDev;
            public readonly int EarlyCount;
            public readonly int JustCount;
            public readonly int LateCount;

            public SampleStats(float mean, float meanAbs, float stdDev, int earlyCount, int justCount, int lateCount)
            {
                Mean = mean;
                MeanAbs = meanAbs;
                StdDev = stdDev;
                EarlyCount = earlyCount;
                JustCount = justCount;
                LateCount = lateCount;
            }
        }

        private readonly struct TierSpec
        {
            public readonly int MinScore;
            public readonly int MaxScore;
            public readonly int MinAge;
            public readonly int MaxAge;
            public readonly string RankGrade;
            public readonly string Title;
            public readonly string DefaultNote;

            public TierSpec(int minScore, int maxScore, int minAge, int maxAge, string rankGrade, string title, string defaultNote)
            {
                MinScore = minScore;
                MaxScore = maxScore;
                MinAge = minAge;
                MaxAge = maxAge;
                RankGrade = rankGrade;
                Title = title;
                DefaultNote = defaultNote;
            }
        }

        private static readonly TierSpec[] Tiers =
        {
            new TierSpec(96, 100, 14, 17, "SSS", "전성기 초인 (에이징 커브 미검출)", "손가락이 아직 10대입니다. 뇌와 손 사이의 지연 시간이 거의 없습니다."),
            new TierSpec(88, 95, 18, 21, "S", "팔팔한 청춘 리듬게이머", "반응과 정밀도 모두 최상위권입니다. 아직 노화는 남 이야기입니다."),
            new TierSpec(78, 87, 22, 27, "A", "건강한 20대 피지컬", "전반적으로 탄탄합니다. 가끔 엇박이 나도 금세 페이스를 찾습니다."),
            new TierSpec(66, 77, 28, 34, "B", "초기 에이징 커브 주의보", "조금씩 박자가 밀리거나 흔들리기 시작했습니다. 스트레칭을 권장합니다."),
            new TierSpec(52, 65, 35, 44, "C", "에이징 커브 진행 중 (2단계)", "눈은 보이는데 손이 반 박자 늦게 따라옵니다. 무리한 고레벨 연타는 주의하세요."),
            new TierSpec(38, 51, 45, 59, "D", "중증 에이징 커브 (관절 보호 요망)", "리듬감보다 손목 피로가 먼저 찾아옵니다. 따뜻한 차 한 잔과 휴식을 처방합니다."),
            new TierSpec(0, 37, 60, 85, "F", "리듬계 원로 (요양 처방)", "손가락이 파업을 선언했습니다. 오늘은 저난이도 힐링 곡으로 요양하세요."),
        };

        /// <summary>
        /// 배틀 난이도 표기 문자열(<c>selectMusicLevelStr</c> 등)과 숫자(<c>selectedMusicLevel</c>)에서 성급(별 수)을 읽습니다.
        /// </summary>
        public static bool TryParseStarLevel(string levelStr, int numericLevel, out int starLevel)
        {
            if (!string.IsNullOrWhiteSpace(levelStr)
                && int.TryParse(levelStr.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                && parsed > 0)
            {
                starLevel = parsed;
                return true;
            }

            if (numericLevel > 0)
            {
                starLevel = numericLevel;
                return true;
            }

            starLevel = 0;
            return false;
        }

        /// <summary>
        /// 에이징 커브 진단 대상 난이도(1성 이상, 6성 이하)인지 판정합니다.
        /// </summary>
        public static bool IsStarLevelEligible(string levelStr, int numericLevel, out int resolvedStarLevel)
        {
            return TryParseStarLevel(levelStr, numericLevel, out resolvedStarLevel)
                && resolvedStarLevel >= 1
                && resolvedStarLevel <= MaxAllowedStarLevel;
        }

        /// <summary>
        /// 수집된 타격 표본과 결과 화면 수치를 바탕으로 에이징 커브 진단서를 생성합니다.
        /// </summary>
        public static AgingCurveReport Analyze(AgingCurveInput input)
        {
            var safeInput = input ?? new AgingCurveInput();
            List<AgingHitSample> sorted = FilterAndSortSamples(safeInput.Samples);
            SampleStats stats = ComputeStats(sorted, 0, sorted.Count);
            float displayAccuracy = ResolveDisplayAccuracy(safeInput, sorted);

            if (safeInput.UsedAutoPlay)
            {
                return BuildAutoPlayReport(sorted.Count, stats, displayAccuracy);
            }

            if (sorted.Count < MinimumSampleCount)
            {
                return BuildInsufficientReport(sorted.Count, stats, displayAccuracy);
            }

            int reactionScore = ComputeReactionScore(stats.Mean, stats.MeanAbs);
            int precisionScore = ComputePrecisionScore(stats.StdDev);
            int staminaScore = ComputeStaminaScore(sorted, out float staminaDeltaMs);
            int burstScore = ComputeBurstScore(sorted, displayAccuracy, out bool usedBurstMetric, out float burstMetricValue);

            float baseScore = (reactionScore * 0.25f)
                + (precisionScore * 0.35f)
                + (staminaScore * 0.20f)
                + (burstScore * 0.20f);

            float missPenalty = ComputeMissPenalty(safeInput, sorted.Count);
            float apBonus = (!safeInput.UsedForcePerfect && safeInput.IsAllPerfect) ? 5f : 0f;
            int overallScore = ClampInt((int)Math.Round(baseScore - missPenalty + apBonus), 0, 100);

            TierSpec tier = ResolveTier(overallScore);
            int physicalAge = InterpolateAge(overallScore, tier);
            string title = safeInput.UsedForcePerfect
                ? $"{tier.Title} [강제퍼펙트 도핑]"
                : tier.Title;
            string note = BuildDoctorNote(safeInput, stats, precisionScore, staminaScore, staminaDeltaMs, tier.DefaultNote);

            return new AgingCurveReport
            {
                IsSpecialResult = false,
                IsAutoPlayDetected = false,
                IsForcePerfectDetected = safeInput.UsedForcePerfect,
                IsInsufficientSamples = false,
                PhysicalAge = physicalAge,
                AgeDisplay = $"{physicalAge}세",
                RankGrade = tier.RankGrade,
                DiagnosisTitle = title,
                DoctorNote = note,
                OverallScore = overallScore,
                ReactionScore = reactionScore,
                PrecisionScore = precisionScore,
                StaminaScore = staminaScore,
                BurstScore = burstScore,
                SampleCount = sorted.Count,
                EarlyCount = stats.EarlyCount,
                JustCount = stats.JustCount,
                LateCount = stats.LateCount,
                MeanOffsetMs = stats.Mean,
                MeanAbsOffsetMs = stats.MeanAbs,
                StdDevMs = stats.StdDev,
                UnstableRate = stats.StdDev * 10f,
                StaminaDeltaMs = staminaDeltaMs,
                BurstRatioOrAccuracy = burstMetricValue,
                UsedBurstMetric = usedBurstMetric,
                DisplayAccuracyPercent = displayAccuracy,
            };
        }

        private static AgingCurveReport BuildAutoPlayReport(int sampleCount, SampleStats stats, float displayAccuracy)
        {
            return new AgingCurveReport
            {
                IsSpecialResult = true,
                IsAutoPlayDetected = true,
                IsForcePerfectDetected = false,
                IsInsufficientSamples = false,
                PhysicalAge = 0,
                AgeDisplay = "0세 (AI)",
                RankGrade = "AI",
                DiagnosisTitle = "오토플레이 도핑 적발!",
                DoctorNote = "기계한테 대신 치게 하고 진단받으시면 안 됩니다.",
                OverallScore = 100,
                ReactionScore = 100,
                PrecisionScore = 100,
                StaminaScore = 100,
                BurstScore = 100,
                SampleCount = sampleCount,
                EarlyCount = stats.EarlyCount,
                JustCount = stats.JustCount,
                LateCount = stats.LateCount,
                MeanOffsetMs = stats.Mean,
                MeanAbsOffsetMs = stats.MeanAbs,
                StdDevMs = stats.StdDev,
                UnstableRate = stats.StdDev * 10f,
                StaminaDeltaMs = 0f,
                BurstRatioOrAccuracy = displayAccuracy,
                UsedBurstMetric = false,
                DisplayAccuracyPercent = displayAccuracy,
            };
        }

        private static AgingCurveReport BuildInsufficientReport(int sampleCount, SampleStats stats, float displayAccuracy)
        {
            return new AgingCurveReport
            {
                IsSpecialResult = true,
                IsAutoPlayDetected = false,
                IsForcePerfectDetected = false,
                IsInsufficientSamples = true,
                PhysicalAge = 0,
                AgeDisplay = "측정 불가",
                RankGrade = "-",
                DiagnosisTitle = "표본 부족 (재검 요망)",
                DoctorNote = "노트를 최소 10개 이상 친 곡에서 진단해 주세요.",
                OverallScore = 0,
                ReactionScore = 0,
                PrecisionScore = 0,
                StaminaScore = 0,
                BurstScore = 0,
                SampleCount = sampleCount,
                EarlyCount = stats.EarlyCount,
                JustCount = stats.JustCount,
                LateCount = stats.LateCount,
                MeanOffsetMs = stats.Mean,
                MeanAbsOffsetMs = stats.MeanAbs,
                StdDevMs = stats.StdDev,
                UnstableRate = stats.StdDev * 10f,
                StaminaDeltaMs = 0f,
                BurstRatioOrAccuracy = displayAccuracy,
                UsedBurstMetric = false,
                DisplayAccuracyPercent = displayAccuracy,
            };
        }

        private static List<AgingHitSample> FilterAndSortSamples(IReadOnlyList<AgingHitSample> raw)
        {
            var list = new List<AgingHitSample>(raw != null ? raw.Count : 0);
            if (raw == null) return list;

            for (int i = 0; i < raw.Count; i++)
            {
                AgingHitSample s = raw[i];
                if (!float.IsFinite(s.NoteTimeSec) || !float.IsFinite(s.OffsetMs)) continue;
                list.Add(s);
            }

            list.Sort((a, b) => a.NoteTimeSec.CompareTo(b.NoteTimeSec));
            return list;
        }

        private static SampleStats ComputeStats(List<AgingHitSample> samples, int start, int count)
        {
            if (count <= 0)
            {
                return new SampleStats(0f, 0f, 0f, 0, 0, 0);
            }

            double sum = 0d;
            double sumAbs = 0d;
            int early = 0;
            int just = 0;
            int late = 0;

            int end = start + count;
            for (int i = start; i < end; i++)
            {
                float offset = samples[i].OffsetMs;
                sum += offset;
                sumAbs += Math.Abs(offset);

                if (offset < -JustThresholdMs) early++;
                else if (offset > JustThresholdMs) late++;
                else just++;
            }

            double mean = sum / count;
            double meanAbs = sumAbs / count;

            double varianceSum = 0d;
            for (int i = start; i < end; i++)
            {
                double diff = samples[i].OffsetMs - mean;
                varianceSum += diff * diff;
            }

            double stdDev = Math.Sqrt(varianceSum / count);
            return new SampleStats((float)mean, (float)meanAbs, (float)stdDev, early, just, late);
        }

        private static int ComputeReactionScore(float meanOffsetMs, float meanAbsOffsetMs)
        {
            float latePenalty = Math.Max(0f, meanOffsetMs - 4f) * 1.8f;
            float earlyPenalty = Math.Max(0f, -meanOffsetMs - 8f) * 0.9f;
            float absPenalty = Math.Max(0f, meanAbsOffsetMs - 14f) * 1.2f;
            return ClampInt(100 - (int)Math.Round(latePenalty + earlyPenalty + absPenalty), 0, 100);
        }

        private static int ComputePrecisionScore(float stdDevMs)
        {
            float penalty = Math.Max(0f, stdDevMs - 8f) * 1.9f;
            return ClampInt(100 - (int)Math.Round(penalty), 0, 100);
        }

        private static int ComputeStaminaScore(List<AgingHitSample> sorted, out float staminaDeltaMs)
        {
            if (sorted.Count < MinimumStaminaSamples)
            {
                staminaDeltaMs = 0f;
                return 75;
            }

            int segmentCount = Math.Max(1, (int)(sorted.Count * 0.4f));
            SampleStats first = ComputeStats(sorted, 0, segmentCount);
            SampleStats second = ComputeStats(sorted, sorted.Count - segmentCount, segmentCount);

            float stdDelta = second.StdDev - first.StdDev;
            float lateDelta = second.Mean - first.Mean;
            float absDelta = second.MeanAbs - first.MeanAbs;
            staminaDeltaMs = absDelta;

            float dropPenalty = (Math.Max(0f, stdDelta) * 2.0f)
                + (Math.Max(0f, lateDelta) * 1.4f)
                + (Math.Max(0f, absDelta) * 1.5f);

            float improvementBonus = (absDelta < 0f && stdDelta <= 0f)
                ? Math.Min(5f, (-absDelta) * 0.6f)
                : 0f;

            return ClampInt((int)Math.Round(95f - dropPenalty + improvementBonus), 0, 100);
        }

        private static int ComputeBurstScore(
            List<AgingHitSample> sorted,
            float displayAccuracyPercent,
            out bool usedBurstMetric,
            out float burstRatioOrAccuracy)
        {
            int burstTotal = 0;
            int burstPerfect = 0;
            double burstAbsSum = 0d;

            for (int i = 1; i < sorted.Count; i++)
            {
                float dt = sorted[i].NoteTimeSec - sorted[i - 1].NoteTimeSec;
                if (dt > 0.001f && dt <= BurstIntervalSec)
                {
                    burstTotal++;
                    if (sorted[i].Grade == AgingHitGrade.Perfect) burstPerfect++;
                    burstAbsSum += Math.Abs(sorted[i].OffsetMs);
                }
            }

            if (burstTotal >= MinimumBurstSamples)
            {
                usedBurstMetric = true;
                float perfectRate = (float)burstPerfect / burstTotal;
                float burstMeanAbs = (float)(burstAbsSum / burstTotal);
                burstRatioOrAccuracy = perfectRate * 100f;

                float accuracyPart = perfectRate * 70f;
                float timingPart = Math.Clamp(1f - (burstMeanAbs / 60f), 0f, 1f) * 30f;
                return ClampInt((int)Math.Round(accuracyPart + timingPart), 0, 100);
            }

            usedBurstMetric = false;
            burstRatioOrAccuracy = displayAccuracyPercent;
            return ClampInt((int)Math.Round((displayAccuracyPercent - 50f) * 2f), 0, 100);
        }

        private static float ResolveDisplayAccuracy(AgingCurveInput input, List<AgingHitSample> sorted)
        {
            if (float.IsFinite(input.Accuracy) && input.Accuracy >= 0f)
            {
                float pct = input.Accuracy <= 1.001f ? input.Accuracy * 100f : input.Accuracy;
                return Math.Clamp(pct, 0f, 100f);
            }

            if (sorted.Count == 0) return 0f;

            double weightSum = 0d;
            for (int i = 0; i < sorted.Count; i++)
            {
                switch (sorted[i].Grade)
                {
                    case AgingHitGrade.Perfect:
                        weightSum += 1.0d;
                        break;
                    case AgingHitGrade.Great:
                        weightSum += 0.5d;
                        break;
                    default:
                        weightSum += 0.25d;
                        break;
                }
            }

            int miss = Math.Max(0, input.TotalMiss);
            return Math.Clamp((float)((weightSum / (sorted.Count + miss)) * 100d), 0f, 100f);
        }

        private static float ComputeMissPenalty(AgingCurveInput input, int sampleCount)
        {
            if (input.TotalMiss <= 0) return 0f;

            int counted = Math.Max(0, input.TotalPerfect)
                + Math.Max(0, input.TotalGreat)
                + Math.Max(0, input.TotalCool)
                + input.TotalMiss;
            int denom = Math.Max(sampleCount + input.TotalMiss, counted);
            float missRate = (float)input.TotalMiss / Math.Max(1, denom);

            return Math.Min(25f, (missRate * 180f) + (Math.Min(input.TotalMiss, 10) * 0.8f));
        }

        private static TierSpec ResolveTier(int overallScore)
        {
            for (int i = 0; i < Tiers.Length; i++)
            {
                if (overallScore >= Tiers[i].MinScore)
                {
                    return Tiers[i];
                }
            }
            return Tiers[Tiers.Length - 1];
        }

        private static int InterpolateAge(int overallScore, TierSpec tier)
        {
            if (tier.MaxScore <= tier.MinScore) return tier.MinAge;
            float t = Math.Clamp((float)(tier.MaxScore - overallScore) / (tier.MaxScore - tier.MinScore), 0f, 1f);
            return ClampInt((int)Math.Round(tier.MinAge + (t * (tier.MaxAge - tier.MinAge))), tier.MinAge, tier.MaxAge);
        }

        private static string BuildDoctorNote(
            AgingCurveInput input,
            SampleStats stats,
            int precisionScore,
            int staminaScore,
            float staminaDeltaMs,
            string defaultNote)
        {
            if (input.UsedForcePerfect)
            {
                return "판정은 보정했지만 손의 진실은 숨길 수 없습니다.";
            }
            if (input.IsAllPerfect)
            {
                return "무결점 칼박! 담당 의사도 박수치고 갔습니다.";
            }
            if (staminaScore <= precisionScore - 15 && staminaDeltaMs >= 5f)
            {
                return "후반부 급노화형 — 곡 뒤쪽에서 손목 체력이 급락합니다.";
            }
            if (stats.Mean >= 15f)
            {
                return "느긋한 후반응형 — 보고 치느라 박자가 한 템포 늦습니다.";
            }
            if (stats.Mean <= -15f)
            {
                return "성격 급한 예측타형 — 노트 오기 전에 손이 먼저 나갑니다.";
            }
            if (stats.StdDev >= 35f)
            {
                return "손떨림 경보 — 리듬 기복이 큽니다. 워밍업이 필요합니다.";
            }

            return defaultNote;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
