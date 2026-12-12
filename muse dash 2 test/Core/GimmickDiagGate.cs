using System;
using System.Collections.Generic;

namespace muse_dash_2_test
{
    /// <summary>
    /// 기믹 차트(물음표/퀴즈·자동 타격) 메서드 호출 진단 로그를 '기믹 차트일 때만' 내보내는 순수 게이트입니다.
    /// 게임 타입에 의존하지 않아 로직 테스트에서 직접 검증합니다.
    /// </summary>
    /// <remarks>
    /// 기믹 차트 여부는 <c>StageBattleComponent.Load</c>에서 판별되지만, 관찰 대상 메서드 일부(퀴즈 곡 선택 확인 등)는
    /// 그보다 먼저 불릴 수 있습니다. 그래서 판별 전(<see cref="DiagState.Pending"/>) 줄은 모아 두었다가
    /// 기믹 차트로 판정되면 한꺼번에 내보내고, 일반 곡이면 버립니다.
    /// 기믹 차트가 끝난 뒤(결과 화면·종료 처리)의 호출도 남도록, 판 종료 시에는 일반 곡이었을 때만 대기 상태로 되돌립니다.
    /// </remarks>
    public sealed class GimmickDiagGate
    {
        public enum DiagState { Pending, Gimmick, Normal }

        /// <summary>판별 전에 모아 둘 최대 줄 수입니다. 넘치면 오래된 줄부터 버립니다.</summary>
        public const int MaxBuffered = 200;

        private readonly Action<string> _sink;
        private readonly Queue<string> _buffer = new Queue<string>();
        private int _droppedFromBuffer;
        // 한 판에 수천 번 불리는 메서드(예: BattleQuestionContext.BindView)는 줄 대신 횟수만 모아 요약 한 줄로 냅니다.
        // 줄로 남기면 판별 전 버퍼를 다 채워 앞선 중요한 호출이 밀려납니다(2026-12-08 실측: 84-0 진입 전 7411회).
        private readonly SortedDictionary<string, SortedDictionary<string, int>> _counts =
            new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);

        public GimmickDiagGate(Action<string> sink)
        {
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        }

        public DiagState State { get; private set; } = DiagState.Pending;

        /// <summary>true면 기믹 여부와 관계없이 모든 줄을 바로 내보냅니다(설정 <c>EnableQuizDiagnostics</c>).</summary>
        public bool ForceAll { get; set; }

        /// <summary>지금 줄을 받으면 내보내거나 모아 두는지 여부입니다. false면 호출 측이 문자열 조립을 건너뛸 수 있습니다.</summary>
        public bool IsCapturing => ForceAll || State != DiagState.Normal;

        public int BufferedCount => _buffer.Count;

        public void Write(string line)
        {
            if (line == null) return;
            if (ForceAll || State == DiagState.Gimmick)
            {
                _sink(line);
                return;
            }

            if (State == DiagState.Normal) return;

            if (_buffer.Count >= MaxBuffered)
            {
                _buffer.Dequeue();
                _droppedFromBuffer++;
            }
            _buffer.Enqueue(line);
        }

        /// <summary>
        /// 자주 불리는 메서드 호출을 줄 대신 횟수로 셉니다. <paramref name="variant"/>별로 나눠 셉니다.
        /// 기믹 판정 시점과 기믹 판 종료 시점에 <c>{name} 반복 호출 N회 (variant a, …)</c> 한 줄로 내보냅니다.
        /// </summary>
        public void Count(string name, string variant)
        {
            if (name == null || !IsCapturing) return;
            if (!_counts.TryGetValue(name, out var byVariant))
            {
                byVariant = new SortedDictionary<string, int>(StringComparer.Ordinal);
                _counts[name] = byVariant;
            }
            string key = variant ?? string.Empty;
            byVariant.TryGetValue(key, out int n);
            byVariant[key] = n + 1;
        }

        private void FlushCounts(string phase)
        {
            foreach (var entry in _counts)
            {
                int total = 0;
                var parts = new List<string>();
                foreach (var v in entry.Value)
                {
                    total += v.Value;
                    parts.Add(v.Key.Length == 0 ? v.Value.ToString() : $"{v.Key} {v.Value}");
                }
                _sink($"[QuizDiag] {entry.Key} 반복 호출 {total}회 ({phase}: {string.Join(", ", parts)})");
            }
            _counts.Clear();
        }

        /// <summary>
        /// 이번 판의 기믹 차트 판별 결과를 반영합니다. 기믹 차트면 모아 둔 줄을 내보내고 그 수를 돌려줍니다.
        /// </summary>
        public int Decide(bool isGimmickChart)
        {
            State = isGimmickChart ? DiagState.Gimmick : DiagState.Normal;
            int flushed = 0;
            if (isGimmickChart || ForceAll)
            {
                FlushCounts("판별 전");
            }
            else
            {
                _counts.Clear();
            }
            if (isGimmickChart && !ForceAll)
            {
                if (_droppedFromBuffer > 0)
                {
                    _sink($"[GimmickDiag] (판별 전 로그 {_droppedFromBuffer}줄은 버퍼 한도로 생략)");
                }
                while (_buffer.Count > 0)
                {
                    _sink(_buffer.Dequeue());
                    flushed++;
                }
            }
            _buffer.Clear();
            _droppedFromBuffer = 0;
            return flushed;
        }

        /// <summary>판이 끝났을 때 호출합니다. 일반 곡이었으면 다음 판 판별까지 다시 모아 둡니다.</summary>
        public void OnBattleEnded()
        {
            if (State == DiagState.Gimmick || ForceAll)
            {
                FlushCounts("판 진행 중");
            }
            else
            {
                _counts.Clear();
            }

            if (State == DiagState.Normal)
            {
                State = DiagState.Pending;
            }
        }
    }
}
