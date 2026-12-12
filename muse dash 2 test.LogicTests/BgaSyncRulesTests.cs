using System;

namespace muse_dash_2_test.LogicTests
{
    public static class BgaSyncRulesTests
    {
        public static void ShouldLoop_OnlyForVeryShortVideos()
        {
            Assert.True(BgaSyncRules.ShouldLoop(bgmDuration: 180f, videoDuration: 15f), "25% 미만 짧은 BGA는 루프해야 합니다");
            Assert.True(!BgaSyncRules.ShouldLoop(bgmDuration: 180f, videoDuration: 120f), "일반 길이 BGA는 루프하지 않아야 합니다");
            Assert.True(!BgaSyncRules.ShouldLoop(bgmDuration: 150f, videoDuration: 180f), "BGM보다 긴 BGA는 루프하지 않아야 합니다");
        }

        public static void Evaluate_LargeDiff_HardSeeks()
        {
            var d = BgaSyncRules.Evaluate(bgaTime: 10.6f, bgmTime: 10.0f, currentPlaybackSpeed: 1.0f, videoDuration: 180f, isLooping: false);
            Assert.True(d.Kind == BgaSyncActionKind.Seek, "0.5초 초과 오차는 하드 시크해야 합니다");
            Assert.True(Math.Abs(d.TargetTime - 10.0f) < 0.0001f, $"Expected 10.0, got {d.TargetTime}");
            Assert.True(Math.Abs(d.TargetSpeed - 1.0f) < 0.0001f, $"Expected 1.0, got {d.TargetSpeed}");
        }

        public static void Evaluate_SoftSyncHysteresis_MatchesLegacySixtarGate()
        {
            // 1.0x 상태에서는 0.05초 이하 오차 무시
            var idleSmall = BgaSyncRules.Evaluate(bgaTime: 10.03f, bgmTime: 10.0f, currentPlaybackSpeed: 1.0f, videoDuration: 180f, isLooping: false);
            Assert.True(idleSmall.Kind == BgaSyncActionKind.Skip, "1.0x에서 0.05초 이내는 유지해야 합니다");

            // 0.05~0.10초 오차 -> ±2% 조절
            var startAdjust = BgaSyncRules.Evaluate(bgaTime: 10.07f, bgmTime: 10.0f, currentPlaybackSpeed: 1.0f, videoDuration: 180f, isLooping: false);
            Assert.True(startAdjust.Kind == BgaSyncActionKind.SetSpeed, "0.05초 초과는 소프트 동기화해야 합니다");
            Assert.True(Math.Abs(startAdjust.TargetSpeed - 0.98f) < 0.0001f, $"Expected 0.98, got {startAdjust.TargetSpeed}");

            // 0.10초 초과 오차 -> ±5% 조절
            var largeAdjust = BgaSyncRules.Evaluate(bgaTime: 9.85f, bgmTime: 10.0f, currentPlaybackSpeed: 1.0f, videoDuration: 180f, isLooping: false);
            Assert.True(largeAdjust.Kind == BgaSyncActionKind.SetSpeed, "0.10초 초과는 5% 소프트 동기화해야 합니다");
            Assert.True(Math.Abs(largeAdjust.TargetSpeed - 1.05f) < 0.0001f, $"Expected 1.05, got {largeAdjust.TargetSpeed}");

            // 이미 변속 중일 때는 0.01초 이하로 줄어야 1.0x 복귀
            var stillAdjusting = BgaSyncRules.Evaluate(bgaTime: 10.02f, bgmTime: 10.0f, currentPlaybackSpeed: 0.98f, videoDuration: 180f, isLooping: false);
            Assert.True(stillAdjusting.Kind == BgaSyncActionKind.SetSpeed, "조정 중에는 0.01초 초과 시 계속 조정해야 합니다");

            var stabilized = BgaSyncRules.Evaluate(bgaTime: 10.005f, bgmTime: 10.0f, currentPlaybackSpeed: 0.98f, videoDuration: 180f, isLooping: false);
            Assert.True(stabilized.Kind == BgaSyncActionKind.RestoreSpeed, "0.01초 이하로 수렴하면 1.0x로 복귀해야 합니다");
        }

        public static void Evaluate_ShorterNonLoopingBgaPastEnd_SkipsWithoutRewind()
        {
            var d = BgaSyncRules.Evaluate(bgaTime: 120.0f, bgmTime: 135.0f, currentPlaybackSpeed: 1.0f, videoDuration: 120f, isLooping: false);
            Assert.True(d.Kind == BgaSyncActionKind.Skip, "BGM이 BGA보다 길어 영상이 끝났으면 0초로 되감지 않아야 합니다");
        }
    }
}
