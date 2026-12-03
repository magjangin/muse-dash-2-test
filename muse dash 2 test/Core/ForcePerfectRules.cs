using System.Collections.Generic;

namespace muse_dash_2_test
{
    /// <summary>
    /// 강제 퍼펙트 판정 승격 규칙과 사전 판정 테이블(<c>m_TimeNodeOrders</c>) 원본 백업 모델입니다.
    /// 게임(IL2CPP) 타입에 의존하지 않아 로직 테스트에서 직접 검증할 수 있습니다.
    /// </summary>
    public static class ForcePerfectRules
    {
        // TaskResult: None=0, Miss=1, Cool=2, Great=3, Prefect=4(게임 원본 오타), JumpOver=5, Fever=6
        public const uint ResultNone = 0;
        public const uint ResultMiss = 1;
        public const uint ResultCool = 2;
        public const uint ResultGreat = 3;
        public const uint ResultPerfect = 4;
        public const uint ResultJumpOver = 5;
        public const uint ResultFever = 6;

        /// <summary>
        /// Perfect로 승격할 판정인지 판단합니다. 실제 타격 등급인 Cool/Great만 대상입니다.
        /// Miss(미스)는 순정 유지하며, None(판정 전), JumpOver(톱니 회피), Fever는
        /// 종류가 다른 결과이므로 건드리면 정확도 분모와 톱니/피버 집계가 어긋납니다.
        /// </summary>
        public static bool ShouldPromote(uint result)
        {
            return result == ResultCool || result == ResultGreat;
        }
    }

    /// <summary>
    /// 강제 퍼펙트가 <c>m_TimeNodeOrders</c>의 <c>result</c>를 승격하기 전에 원본 값을 보관하고,
    /// 배틀 도중 설정이 꺼졌을 때 원복할 수 있게 해 주는 순수 백업 테이블입니다.
    /// </summary>
    public sealed class TimeNodeOrderBackup
    {
        private readonly Dictionary<(int DictKey, int Index), byte> originals = new Dictionary<(int, int), byte>();

        public int Count => originals.Count;

        public IReadOnlyDictionary<(int DictKey, int Index), byte> Originals => originals;

        /// <summary>
        /// <paramref name="currentResult"/>가 승격 대상(Cool/Great)이면 최초 1회만 원본 값을 저장하고
        /// <c>true</c>를 반환합니다. 이미 백업된 슬롯을 다시 만나도 최초 원본 값을 덮어쓰지 않습니다.
        /// </summary>
        public bool TryCaptureForPromote(int dictKey, int index, byte currentResult)
        {
            if (!ForcePerfectRules.ShouldPromote(currentResult)) return false;

            var key = (dictKey, index);
            if (!originals.ContainsKey(key))
            {
                originals[key] = currentResult;
            }
            return true;
        }

        public void Clear() => originals.Clear();
    }
}
