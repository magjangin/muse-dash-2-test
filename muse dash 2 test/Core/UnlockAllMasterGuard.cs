namespace muse_dash_2_test
{
    /// <summary>
    /// FixLocksPatch(PnlStagePatch)가 화면 표시용으로 강제 true 처리하는 IsUnlockAllMaster의
    /// 원래 값을 세션당 한 번만 캡처해두고, 세이브 시 SaveDataManagerPatch가 이 값으로 원복할 수 있게 합니다.
    /// 강제 true 값이 그대로 디스크에 영구 기록되는 걸 막기 위한 목적입니다.
    /// </summary>
    public static class UnlockAllMasterGuard
    {
        private static bool s_captured;
        private static bool s_originalValue;

        public static void CaptureOnce(bool currentValue)
        {
            if (s_captured) return;
            s_captured = true;
            s_originalValue = currentValue;
            ModLogger.Verbose($"[UnlockAllMasterGuard] 원본 IsUnlockAllMaster 값 캡처: {s_originalValue}");
        }

        /// <summary>한 번이라도 강제 설정했는지(= 원본을 캡처했는지)입니다. 강제한 적이 없으면 저장 패치가 손대지 않습니다.</summary>
        public static bool IsCaptured => s_captured;

        /// <summary>저장 직전에 디스크로 보낼 원래 값입니다. <see cref="IsCaptured"/>가 true일 때만 의미가 있습니다.</summary>
        public static bool GetRestoreValue()
        {
            return s_captured ? s_originalValue : false;
        }

        internal static void ResetForTests()
        {
            s_captured = false;
            s_originalValue = false;
        }
    }
}
