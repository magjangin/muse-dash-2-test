namespace muse_dash_2_test
{
    /// <summary>
    /// 배틀 화면이 떴는데 체력바를 한 번도 찾지 못한 판에서 체력바 검색(이름 16개 GameObject.Find 씬 전체 순회)을
    /// 일정 시간 뒤 멈추게 하는 순수 로직입니다.
    /// 공식 퀴즈 기믹 곡(예: 84-0 레전드 모드)은 체력바 대신 배틀 포인트 바(FoolQaActView)를 써서 체력바가 끝내 나오지 않고,
    /// 그동안 0.5초마다 씬 전체 검색이 판 내내 반복되어 렉이 났습니다.
    /// 한 번이라도 찾은 판(특수 연출로 잠깐 숨겨진 경우)은 기존대로 계속 검색합니다.
    /// 새 판 로드·씬 전환 때 <see cref="Reset"/>으로 처음부터 다시 셉니다.
    /// </summary>
    internal sealed class HealthBarSearchGate
    {
        /// <summary>배틀 화면이 뜬 뒤 이 시간 안에 체력바가 안 나오면 이번 판은 검색을 멈춥니다.</summary>
        internal const float GiveUpSeconds = 5f;

        private bool m_FoundThisBattle;
        private float m_FirstMissTime = -1f;
        private bool m_GaveUp;

        /// <summary>이번 판에 검색을 멈췄는지(체력바가 없는 판으로 판정).</summary>
        internal bool GaveUp => m_GaveUp;

        internal void Reset()
        {
            m_FoundThisBattle = false;
            m_FirstMissTime = -1f;
            m_GaveUp = false;
        }

        /// <summary>지금 체력바 검색을 해도 되는지. 검색을 멈춘 판이면 false.</summary>
        internal bool ShouldSearch() => !m_GaveUp;

        internal void OnFound()
        {
            m_FoundThisBattle = true;
            m_FirstMissTime = -1f;
        }

        /// <summary>
        /// 배틀 화면이 떠 있는데 체력바를 못 찾았을 때 부릅니다.
        /// 이번 호출로 검색을 멈추게 되었으면 true(로그를 한 번만 남기기 위함)를 돌려줍니다.
        /// </summary>
        internal bool OnMiss(float now)
        {
            if (m_FoundThisBattle || m_GaveUp) return false;
            if (m_FirstMissTime < 0f)
            {
                m_FirstMissTime = now;
                return false;
            }
            if (now - m_FirstMissTime < GiveUpSeconds) return false;
            m_GaveUp = true;
            return true;
        }
    }
}
