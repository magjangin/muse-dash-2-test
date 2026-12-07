using System;
using System.Collections.Generic;

namespace muse_dash_2_test.LogicTests
{
    public static class AgingCurveAnalyzerTests
    {
        public static void PerfectTightPlayProducesYoungSssDiagnosis()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 60; i++)
            {
                float offset = (i % 2 == 0) ? 2f : -2f;
                samples.Add(new AgingHitSample(1.0f + (i * 0.15f), offset, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = 60,
                TotalGreat = 0,
                TotalCool = 0,
                TotalMiss = 0,
                Accuracy = 1.0f,
                IsFullCombo = true,
                IsAllPerfect = true,
            });

            Assert.False(report.IsSpecialResult);
            Assert.Equal("SSS", report.RankGrade);
            Assert.True(report.PhysicalAge >= 14 && report.PhysicalAge <= 17, $"나이={report.PhysicalAge}");
            Assert.True(report.OverallScore >= 96, $"종합점수={report.OverallScore}");
            Assert.True(report.PrecisionScore >= 95, $"정밀도={report.PrecisionScore}");
            Assert.True(report.ReactionScore >= 95, $"반응속도={report.ReactionScore}");
            Assert.True(report.UsedBurstMetric);
            Assert.True(report.DoctorNote.Contains("무결점 칼박", StringComparison.Ordinal));
        }

        public static void LateBiasReducesReactionScoreAndAddsLateNote()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 40; i++)
            {
                float offset = 35f + ((i % 3) - 1) * 3f;
                samples.Add(new AgingHitSample(2.0f + (i * 0.4f), offset, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = 40,
                TotalGreat = 0,
                TotalCool = 0,
                TotalMiss = 0,
                Accuracy = 1.0f,
                IsFullCombo = true,
                IsAllPerfect = false,
            });

            Assert.True(report.MeanOffsetMs > 30f);
            Assert.True(report.LateCount == 40);
            Assert.True(report.ReactionScore < 40, $"반응속도={report.ReactionScore}");
            Assert.True(report.DoctorNote.Contains("느긋한 후반응형", StringComparison.Ordinal));
        }

        public static void EarlyBiasHasGentlerReactionPenaltyAndEarlyNote()
        {
            var earlySamples = new List<AgingHitSample>();
            var lateSamples = new List<AgingHitSample>();
            for (int i = 0; i < 40; i++)
            {
                earlySamples.Add(new AgingHitSample(1.0f + (i * 0.4f), -25f, AgingHitGrade.Perfect));
                lateSamples.Add(new AgingHitSample(1.0f + (i * 0.4f), 25f, AgingHitGrade.Perfect));
            }

            var earlyReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = earlySamples,
                Accuracy = 1.0f,
            });
            var lateReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = lateSamples,
                Accuracy = 1.0f,
            });

            Assert.Equal(40, earlyReport.EarlyCount);
            Assert.True(earlyReport.ReactionScore > lateReport.ReactionScore,
                $"Early={earlyReport.ReactionScore}, Late={lateReport.ReactionScore}");
            Assert.True(earlyReport.DoctorNote.Contains("성격 급한 예측타형", StringComparison.Ordinal));
        }

        public static void LateSongFatigueDropsStaminaScoreAndFlagsStaminaNote()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 60; i++)
            {
                if (i < 30)
                {
                    float offset = (i % 2 == 0) ? 3f : -3f;
                    samples.Add(new AgingHitSample(1.0f + (i * 0.35f), offset, AgingHitGrade.Perfect));
                }
                else
                {
                    float offset = (i % 2 == 0) ? 45f : -5f;
                    samples.Add(new AgingHitSample(1.0f + (i * 0.35f), offset, AgingHitGrade.Great));
                }
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = 30,
                TotalGreat = 30,
                TotalCool = 0,
                TotalMiss = 0,
                Accuracy = 0.75f,
            });

            Assert.True(report.StaminaDeltaMs >= 15f, $"staminaDelta={report.StaminaDeltaMs}");
            Assert.True(report.StaminaScore < 50, $"staminaScore={report.StaminaScore}");
            Assert.True(report.DoctorNote.Contains("후반부 급노화형", StringComparison.Ordinal));
        }

        public static void SparseChartFallsBackFromBurstMetricToAccuracy()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 20; i++)
            {
                samples.Add(new AgingHitSample(1.0f + (i * 0.5f), 5f, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = 20,
                TotalGreat = 0,
                TotalCool = 0,
                TotalMiss = 0,
                Accuracy = 0.90f,
            });

            Assert.False(report.UsedBurstMetric);
            Assert.Equal(90f, report.BurstRatioOrAccuracy);
            Assert.Equal(80, report.BurstScore);
        }

        public static void TooFewSamplesReturnsInsufficientSamplesReport()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < AgingCurveAnalyzer.MinimumSampleCount - 1; i++)
            {
                samples.Add(new AgingHitSample(i * 0.5f, 0f, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput { Samples = samples });

            Assert.True(report.IsSpecialResult);
            Assert.True(report.IsInsufficientSamples);
            Assert.Equal(0, report.PhysicalAge);
            Assert.Equal("측정 불가", report.AgeDisplay);
            Assert.Equal("-", report.RankGrade);
        }

        public static void AutoPlayReturnsZeroAgeAiDopingReport()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 25; i++)
            {
                samples.Add(new AgingHitSample(i * 0.25f, 0f, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                UsedAutoPlay = true,
                Accuracy = 1.0f,
                IsAllPerfect = true,
            });

            Assert.True(report.IsSpecialResult);
            Assert.True(report.IsAutoPlayDetected);
            Assert.Equal(0, report.PhysicalAge);
            Assert.Equal("0세 (AI)", report.AgeDisplay);
            Assert.Equal("AI", report.RankGrade);
            Assert.Equal("오토플레이 도핑 적발!", report.DiagnosisTitle);
        }

        public static void ForcePerfectKeepsRealTimingAgeAndMarksDoping()
        {
            var samples = new List<AgingHitSample>();
            for (int i = 0; i < 30; i++)
            {
                samples.Add(new AgingHitSample(1.0f + (i * 0.3f), (i % 2 == 0) ? 28f : -28f, AgingHitGrade.Great));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = 30,
                TotalGreat = 0,
                TotalCool = 0,
                TotalMiss = 0,
                Accuracy = 1.0f,
                IsAllPerfect = true,
                UsedForcePerfect = true,
            });

            Assert.False(report.IsSpecialResult);
            Assert.True(report.IsForcePerfectDetected);
            Assert.True(report.PhysicalAge >= 25, $"실제 손 기준 나이여야 함: {report.PhysicalAge}");
            Assert.True(report.DiagnosisTitle.Contains("[강제퍼펙트 도핑]", StringComparison.Ordinal));
            Assert.True(report.DoctorNote.Contains("손의 진실", StringComparison.Ordinal));
        }

        public static void HandlesUnreadableMetricsAndNonFiniteSamplesGracefully()
        {
            var samples = new List<AgingHitSample>
            {
                new AgingHitSample(float.NaN, 5f, AgingHitGrade.Perfect),
                new AgingHitSample(1.0f, float.PositiveInfinity, AgingHitGrade.Perfect),
            };
            for (int i = 0; i < 15; i++)
            {
                samples.Add(new AgingHitSample(2.0f + (i * 0.3f), 6f, AgingHitGrade.Perfect));
            }

            var report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = AccuracyMath.UnreadableJudgeCount,
                TotalGreat = AccuracyMath.UnreadableJudgeCount,
                TotalCool = AccuracyMath.UnreadableJudgeCount,
                TotalMiss = AccuracyMath.UnreadableJudgeCount,
                Accuracy = float.NaN,
            });

            Assert.False(report.IsSpecialResult);
            Assert.Equal(15, report.SampleCount);
            Assert.True(report.PhysicalAge >= 14 && report.PhysicalAge <= 85);
            Assert.True(float.IsFinite(report.DisplayAccuracyPercent));
        }

        public static void StarLevelEligibilityAllowsSixOrBelowAndRejectsSevenOrUnknown()
        {
            Assert.True(AgingCurveAnalyzer.IsStarLevelEligible("1", 1, out int s1) && s1 == 1);
            Assert.True(AgingCurveAnalyzer.IsStarLevelEligible("6", 6, out int s6) && s6 == 6);
            Assert.True(AgingCurveAnalyzer.IsStarLevelEligible(" 6 ", 0, out int s6Trim) && s6Trim == 6);
            Assert.True(AgingCurveAnalyzer.IsStarLevelEligible("", 6, out int s6Num) && s6Num == 6);

            Assert.False(AgingCurveAnalyzer.IsStarLevelEligible("7", 7, out int s7));
            Assert.Equal(7, s7);
            Assert.False(AgingCurveAnalyzer.IsStarLevelEligible("11", 11, out _));
            Assert.False(AgingCurveAnalyzer.IsStarLevelEligible("?", 0, out _));
            Assert.False(AgingCurveAnalyzer.IsStarLevelEligible("", 0, out _));
            Assert.False(AgingCurveAnalyzer.IsStarLevelEligible("-1", -1, out _));
        }

        public static void HandlesNullSamplesMissPenaltyChordBurstAndAutoWithForcePerfect()
        {
            // 1) Samples == null 일 때 표본 부족으로 안전하게 처리
            var nullReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput { Samples = null });
            Assert.True(nullReport.IsInsufficientSamples);
            Assert.Equal(0, nullReport.SampleCount);

            // 2) 동시타(time == prevTime)가 섞여도 연타 버스트 카운트가 누락되지 않음
            var burstSamples = new List<AgingHitSample>();
            for (int i = 0; i < 12; i++)
            {
                float t = 1.0f + (i * 0.1f);
                burstSamples.Add(new AgingHitSample(t, 2f, AgingHitGrade.Perfect));
                burstSamples.Add(new AgingHitSample(t, -2f, AgingHitGrade.Perfect)); // 동시타
            }
            var burstReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = burstSamples,
                TotalPerfect = 24,
                Accuracy = 1.0f,
                IsAllPerfect = true,
            });
            Assert.True(burstReport.UsedBurstMetric);
            Assert.True(burstReport.BurstScore >= 80, $"동시타 버스트 점수 부족: {burstReport.BurstScore}");

            // 3) Miss 포함 판정 vs FC
            var missReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = burstSamples,
                TotalPerfect = 24,
                TotalMiss = 5,
                Accuracy = 0.82f,
                IsFullCombo = false,
                IsAllPerfect = false,
            });
            Assert.True(missReport.OverallScore < burstReport.OverallScore);

            // 4) UsedAutoPlay && UsedForcePerfect 둘 다 켜진 경우 AutoPlay가 우선되며 ForcePerfect 플래그도 유지
            var bothReport = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = burstSamples,
                UsedAutoPlay = true,
                UsedForcePerfect = true,
                Accuracy = 1.0f,
            });
            Assert.True(bothReport.IsAutoPlayDetected);
            Assert.True(bothReport.IsForcePerfectDetected);
        }
    }
}
