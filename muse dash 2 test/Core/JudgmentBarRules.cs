using System;

namespace muse_dash_2_test
{
    /// <summary>
    /// 판정바 오차 계산에 쓰는 게임 비의존 순수 규칙입니다.
    /// </summary>
    public static class JudgmentBarRules
    {
        /// <summary>키 입력 시각(<c>gTouch.tickTime</c>)이 현재 음악 시각과 이 범위(초) 안일 때만 신뢰합니다.</summary>
        public const float MaxTouchTickSkewSeconds = 0.25f;

        /// <summary>
        /// 판정바 오차 계산에 사용할 입력 시각(초)을 결정합니다.
        /// 캐릭터 스킬(<paramref name="isSkill"/>)이나 엘핀 스킬(<paramref name="isElfinSkill"/>) 자동 판정은
        /// 플레이어의 직전 키 입력 시각(<c>gTouch.tickTime</c>)을 빌려 쓰지 않고 <paramref name="lastMusicSec"/>를 씁니다.
        /// </summary>
        public static float ResolveInputTimeSeconds(
            float lastMusicSec,
            float touchTickTime,
            bool hasTouch,
            bool isSkill,
            bool isElfinSkill)
        {
            if (hasTouch
                && !isSkill
                && !isElfinSkill
                && touchTickTime > 0f
                && Math.Abs(touchTickTime - lastMusicSec) <= MaxTouchTickSkewSeconds)
            {
                return touchTickTime;
            }

            return lastMusicSec;
        }
    }
}
