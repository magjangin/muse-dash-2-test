namespace MelonLoader
{
    /// <summary>
    /// 테스트용 MelonLogger 대역입니다. 출력은 버리고 레벨별 호출 횟수만 셉니다
    /// (<c>ModLogger.ErrorOnce</c>/<c>WarningOnce</c>가 첫 번째만 Error/Warning으로 남기는지 확인용).
    /// </summary>
    public static class MelonLogger
    {
        public static int MsgCount;
        public static int WarningCount;
        public static int ErrorCount;

        public static void ResetCounts() { MsgCount = 0; WarningCount = 0; ErrorCount = 0; }

        public static void Msg(string message) { MsgCount++; }
        public static void Msg(object message) { MsgCount++; }
        public static void Warning(string message) { WarningCount++; }
        public static void Warning(object message) { WarningCount++; }
        public static void Error(string message) { ErrorCount++; }
        public static void Error(object message) { ErrorCount++; }
    }
}
