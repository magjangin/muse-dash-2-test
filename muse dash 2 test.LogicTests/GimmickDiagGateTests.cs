using System.Collections.Generic;

namespace muse_dash_2_test.LogicTests
{
    public static class GimmickDiagGateTests
    {
        public static void Pending_BuffersThenFlushesOnGimmickChart()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            gate.Write("menu-1");
            gate.Write("load-1");
            Assert.Equal(0, output.Count, "판별 전에는 내보내지 않음");

            int flushed = gate.Decide(true);
            Assert.Equal(2, flushed);
            Assert.Equal("menu-1", output[0]);
            Assert.Equal("load-1", output[1]);

            gate.Write("in-song");
            Assert.Equal("in-song", output[2]);
        }

        public static void NormalChart_DropsBufferAndLaterLines()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            gate.Write("before");
            Assert.Equal(0, gate.Decide(false));
            Assert.False(gate.IsCapturing, "일반 곡에서는 문자열 조립 생략 가능");
            gate.Write("during");
            Assert.Equal(0, output.Count);
        }

        public static void GimmickBattleEnd_KeepsLoggingUntilNextDecision()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            gate.Decide(true);
            gate.OnBattleEnded();
            gate.Write("victory-after-end");
            Assert.Equal(1, output.Count, "기믹 판 종료 후 결과 화면 호출도 남김");

            gate.Decide(false);
            gate.OnBattleEnded();
            Assert.Equal(GimmickDiagGate.DiagState.Pending, gate.State, "일반 판이 끝나면 다음 판 판별까지 모아 둠");
            gate.Write("menu-again");
            Assert.Equal(1, output.Count);
            gate.Decide(true);
            Assert.Equal("menu-again", output[1]);
        }

        public static void ForceAll_EmitsEverywhereImmediately()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add) { ForceAll = true };
            gate.Write("a");
            gate.Decide(false);
            gate.Write("b");
            Assert.Equal(2, output.Count);
            Assert.True(gate.IsCapturing);
        }

        public static void Buffer_IsCappedAndReportsOmitted()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            for (int i = 0; i < GimmickDiagGate.MaxBuffered + 5; i++) gate.Write("l" + i);
            Assert.Equal(GimmickDiagGate.MaxBuffered, gate.BufferedCount);
            gate.Decide(true);
            Assert.Equal(GimmickDiagGate.MaxBuffered + 1, output.Count, "생략 안내 1줄 + 버퍼");
            Assert.Equal("l5", output[1], "오래된 줄부터 버림");
        }
        public static void Count_SummarizesHighFrequencyCalls()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            for (int i = 0; i < 1000; i++) gate.Count("BindView", i % 4 == 0 ? "null" : "view");
            gate.Write("important");
            gate.Decide(true);
            Assert.Equal(2, output.Count, "요약 1줄 + 버퍼 1줄(버퍼를 차지하지 않음)");
            Assert.Equal("[QuizDiag] BindView 반복 호출 1000회 (판별 전: null 250, view 750)", output[0]);
            Assert.Equal("important", output[1]);

            gate.Count("BindView", "view");
            gate.OnBattleEnded();
            Assert.Equal("[QuizDiag] BindView 반복 호출 1회 (판 진행 중: view 1)", output[2]);
        }

        public static void Count_DiscardedOnNormalChart()
        {
            var output = new List<string>();
            var gate = new GimmickDiagGate(output.Add);
            gate.Count("BindView", "view");
            gate.Decide(false);
            gate.Count("BindView", "view");
            gate.OnBattleEnded();
            Assert.Equal(0, output.Count);
        }
    }
}
