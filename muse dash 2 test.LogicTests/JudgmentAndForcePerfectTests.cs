using System;

namespace muse_dash_2_test.LogicTests
{
    public static class JudgmentAndForcePerfectTests
    {
        public static void ForcePerfectRules_ShouldPromote_OnlyPromotesCoolAndGreat()
        {
            Assert.True(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultCool), "Cool must promote");
            Assert.True(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultGreat), "Great must promote");

            Assert.False(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultNone), "None must not promote");
            Assert.False(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultMiss), "Miss must not promote");
            Assert.False(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultPerfect), "Perfect must not promote");
            Assert.False(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultJumpOver), "JumpOver must not promote");
            Assert.False(ForcePerfectRules.ShouldPromote(ForcePerfectRules.ResultFever), "Fever must not promote");
        }

        public static void TimeNodeOrderBackup_CapturesOriginalsOnceAndClears()
        {
            var backup = new TimeNodeOrderBackup();

            // Cool(2)과 Great(3)만 백업 대상이며, Perfect(4)·Miss(1)는 저장하지 않습니다.
            Assert.True(backup.TryCaptureForPromote(0, 1, (byte)ForcePerfectRules.ResultCool));
            Assert.True(backup.TryCaptureForPromote(1, 2, (byte)ForcePerfectRules.ResultGreat));
            Assert.False(backup.TryCaptureForPromote(0, 3, (byte)ForcePerfectRules.ResultPerfect));
            Assert.False(backup.TryCaptureForPromote(0, 4, (byte)ForcePerfectRules.ResultMiss));
            Assert.Equal(2, backup.Count);

            // 이미 백업된 슬롯을 다른 승격 값으로 다시 호출해도 최초 원본이 덮이지 않아야 합니다.
            Assert.True(backup.TryCaptureForPromote(0, 1, (byte)ForcePerfectRules.ResultGreat));
            Assert.Equal((byte)ForcePerfectRules.ResultCool, backup.Originals[(0, 1)]);
            Assert.Equal((byte)ForcePerfectRules.ResultGreat, backup.Originals[(1, 2)]);

            backup.Clear();
            Assert.Equal(0, backup.Count);
        }

        public static void JudgmentBarRules_ResolveInputTimeSeconds_UsesTouchTickForManualHit()
        {
            float resolved = JudgmentBarRules.ResolveInputTimeSeconds(
                lastMusicSec: 12.500f,
                touchTickTime: 12.480f,
                hasTouch: true,
                isSkill: false,
                isElfinSkill: false);

            Assert.True(Math.Abs(resolved - 12.480f) < 0.0001f, $"Expected 12.480, got {resolved}");
        }

        public static void JudgmentBarRules_ResolveInputTimeSeconds_ExcludesSkillAndElfinAutoHits()
        {
            // 스킬/엘핀 자동 판정은 직전 키 입력 시각(gTouch.tickTime)을 빌려 쓰지 않고 lastMusicSec를 써야 합니다.
            float skillResolved = JudgmentBarRules.ResolveInputTimeSeconds(
                lastMusicSec: 12.500f,
                touchTickTime: 12.350f,
                hasTouch: true,
                isSkill: true,
                isElfinSkill: false);
            Assert.True(Math.Abs(skillResolved - 12.500f) < 0.0001f, $"Skill hit should use lastMusicSec, got {skillResolved}");

            float elfinResolved = JudgmentBarRules.ResolveInputTimeSeconds(
                lastMusicSec: 12.500f,
                touchTickTime: 12.350f,
                hasTouch: true,
                isSkill: false,
                isElfinSkill: true);
            Assert.True(Math.Abs(elfinResolved - 12.500f) < 0.0001f, $"Elfin hit should use lastMusicSec, got {elfinResolved}");
        }

        public static void JudgmentBarRules_ResolveInputTimeSeconds_FallsBackWhenStaleOrMissingTouch()
        {
            // 0.25초를 넘게 어긋난 직전 입력이나 0 이하/미존재 터치는 lastMusicSec로 폴백해야 합니다.
            float stale = JudgmentBarRules.ResolveInputTimeSeconds(12.500f, 12.100f, hasTouch: true, isSkill: false, isElfinSkill: false);
            Assert.True(Math.Abs(stale - 12.500f) < 0.0001f, $"Stale touch should fall back, got {stale}");

            float missing = JudgmentBarRules.ResolveInputTimeSeconds(12.500f, 12.480f, hasTouch: false, isSkill: false, isElfinSkill: false);
            Assert.True(Math.Abs(missing - 12.500f) < 0.0001f, $"Missing touch should fall back, got {missing}");

            float zeroTick = JudgmentBarRules.ResolveInputTimeSeconds(0.100f, 0f, hasTouch: true, isSkill: false, isElfinSkill: false);
            Assert.True(Math.Abs(zeroTick - 0.100f) < 0.0001f, $"Zero touchTick should fall back, got {zeroTick}");
        }
    }
}
