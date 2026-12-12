namespace muse_dash_2_test.LogicTests
{
    public static class AutoPlayRulesTests
    {
        public static void ResolveEnable_SleepyRinStageInit_IsSuppressedWhenConfigOff()
        {
            // 수면 린 SleepSkill.Apply: SkillManager.Apply 범위 안에서 true 요청 → 끔
            Assert.False(AutoPlayRules.ResolveEnable(requested: true, configAutoPlay: false, officialGimmickChart: false, inStageSkillApply: true));
        }

        public static void ResolveEnable_MidSongGimmick_IsKeptWhenConfigOff()
        {
            // 곡 진행 중 000501 기믹·84-0 퀴즈(범위 밖)는 게임 값 그대로
            Assert.True(AutoPlayRules.ResolveEnable(true, false, false, false));
            Assert.False(AutoPlayRules.ResolveEnable(false, false, false, false));
            // 범위 안이라도 끄기 요청은 그대로 통과
            Assert.False(AutoPlayRules.ResolveEnable(false, false, false, true));
        }

        public static void ResolveEnable_ConfigOn_AlwaysEnables()
        {
            Assert.True(AutoPlayRules.ResolveEnable(false, true, false, false));
            Assert.True(AutoPlayRules.ResolveEnable(false, true, false, true));
            Assert.True(AutoPlayRules.ResolveEnable(true, true, false, true));
        }

        public static void ResolveEnable_OfficialGimmickChart_KeepsGameValue()
        {
            // 공식 기믹 차트는 config.txt와 수면 린 해제를 모두 우회
            Assert.True(AutoPlayRules.ResolveEnable(true, false, true, true));
            Assert.False(AutoPlayRules.ResolveEnable(false, true, true, false));
        }

        public static void ResolveIsAutoSleepy_ManualPlayClearsGameFlag()
        {
            // 강제 오토를 해제한 판: 결과 화면·신기록·퀘스트를 일반 캐릭터처럼 처리
            Assert.False(AutoPlayRules.ResolveIsAutoSleepy(gameValue: true, suppressedThisBattle: true));
            // 해제하지 않은 판(config 오토 켜짐·공식 기믹 차트)은 게임 값 그대로
            Assert.True(AutoPlayRules.ResolveIsAutoSleepy(true, false));
            Assert.False(AutoPlayRules.ResolveIsAutoSleepy(false, false));
            Assert.False(AutoPlayRules.ResolveIsAutoSleepy(false, true));
        }

        public static void IsWithinStageSkillApply_OnlySameFrame()
        {
            Assert.True(AutoPlayRules.IsWithinStageSkillApply(120, 120));
            // Postfix가 건너뛰어져 플래그가 남아도 다음 프레임부터는 무효
            Assert.False(AutoPlayRules.IsWithinStageSkillApply(120, 121));
            Assert.False(AutoPlayRules.IsWithinStageSkillApply(AutoPlayRules.NoFrame, 120));
            Assert.False(AutoPlayRules.IsWithinStageSkillApply(AutoPlayRules.NoFrame, AutoPlayRules.NoFrame));
        }
    }
}
