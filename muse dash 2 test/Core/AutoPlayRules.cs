namespace muse_dash_2_test
{
    /// <summary>
    /// <c>DBSkill.SetAutoPlay(enable)</c>에 넘길 최종 값을 정하는 순수 규칙입니다.
    /// 게임(IL2CPP) 타입에 의존하지 않아 로직 테스트에서 직접 검증할 수 있습니다.
    /// </summary>
    public static class AutoPlayRules
    {
        /// <summary>범위 밖임을 뜻하는 프레임 값입니다.</summary>
        public const int NoFrame = -1;

        /// <summary>
        /// 최종 오토플레이 값을 정합니다.
        /// <list type="number">
        /// <item>공식 퀴즈/자동 타격 기믹 차트면 config.txt를 무시하고 게임이 넘긴 값을 그대로 씁니다.</item>
        /// <item>config.txt의 '오토플레이'가 켜져 있으면 항상 켭니다.</item>
        /// <item>스테이지 시작 스킬 적용(<c>SkillManager.Apply</c>) 도중의 켜기 요청은
        ///       몽유소녀 린(수면 린) <c>SleepSkill.Apply</c>뿐이므로 끕니다.</item>
        /// <item>그 밖(곡 진행 중 000501 기믹·84-0 퀴즈 등)은 게임 값을 그대로 둡니다.</item>
        /// </list>
        /// </summary>
        public static bool ResolveEnable(bool requested, bool configAutoPlay, bool officialGimmickChart, bool inStageSkillApply)
        {
            if (officialGimmickChart) return requested;
            if (configAutoPlay) return true;
            if (requested && inStageSkillApply) return false;
            return requested;
        }

        /// <summary>
        /// <c>SkillManager.Apply</c> 범위 플래그가 지금 프레임에 유효한지 봅니다.
        /// Apply는 한 프레임 안에서 동기로 끝나므로, Postfix가 어떤 이유로 건너뛰어져
        /// 플래그가 남아도 다음 프레임부터는 무효가 되어 곡 진행 중 기믹 오토플레이를 막지 않습니다.
        /// </summary>
        public static bool IsWithinStageSkillApply(int scopeFrame, int currentFrame)
        {
            return scopeFrame != NoFrame && scopeFrame == currentFrame;
        }

        /// <summary>
        /// 게임의 <c>BattleHelper.isAutoSleepy</c>(수면 린 오토 판정)에 돌려줄 값을 정합니다.
        /// 게임은 이 값이 true면 결과 화면 풀콤보 배너 연출(<c>UI/OnShowVictory</c>)과
        /// 신기록 표시, 퀘스트(Task) 집계를 건너뜁니다. 이번 판에 강제 오토를 해제해 직접 쳤다면 false로 돌려
        /// 일반 캐릭터와 같은 결과 화면을 보여 줍니다. 해제하지 않은 판은 게임 값을 그대로 둡니다.
        /// </summary>
        public static bool ResolveIsAutoSleepy(bool gameValue, bool suppressedThisBattle)
        {
            return gameValue && !suppressedThisBattle;
        }
    }
}
