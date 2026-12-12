namespace muse_dash_2_test.LogicTests
{
    public static class HealthBarSearchGateTests
    {
        public static void NeverFound_GivesUpAfterTimeout_Once()
        {
            var gate = new HealthBarSearchGate();
            Assert.True(gate.ShouldSearch(), "처음엔 검색");
            Assert.False(gate.OnMiss(10f), "첫 미발견은 시작 시각만 기록");
            Assert.False(gate.OnMiss(14.9f), "제한 시간 전에는 계속 검색");
            Assert.True(gate.ShouldSearch());
            Assert.True(gate.OnMiss(15f), "제한 시간이 지나면 이번 호출에서 멈춤");
            Assert.False(gate.ShouldSearch(), "멈춘 뒤에는 검색 안 함");
            Assert.False(gate.OnMiss(30f), "멈춤 알림은 한 번만");
        }

        public static void FoundOnce_KeepsSearchingWhenHiddenLater()
        {
            var gate = new HealthBarSearchGate();
            gate.OnMiss(0f);
            gate.OnFound();
            Assert.False(gate.OnMiss(1f));
            Assert.False(gate.OnMiss(100f), "한 번 찾은 판은 연출로 숨겨져도 멈추지 않음");
            Assert.True(gate.ShouldSearch());
        }

        public static void Reset_StartsNewBattleFresh()
        {
            var gate = new HealthBarSearchGate();
            gate.OnMiss(0f);
            gate.OnMiss(10f);
            Assert.True(gate.GaveUp);
            gate.Reset();
            Assert.True(gate.ShouldSearch(), "새 판은 다시 검색");
            Assert.False(gate.OnMiss(20f));
            Assert.False(gate.OnMiss(24f));
            Assert.True(gate.OnMiss(25f));
        }
    }
}
