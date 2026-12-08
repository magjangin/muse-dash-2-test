namespace UpdateAuditor.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            var tests = new (string Name, Action Run)[]
            {
                ("DiffParser: 추가 줄과 후 파일 줄 번호", DiffTests.AddedLinesCarryNewLineNumbers),
                ("DiffParser: 지운 파일은 추가 줄 없음", DiffTests.DeletedFileHasNoAddedLines),
                ("DiffParser: numstat 바이너리·이름 바꾸기", DiffTests.NumstatHandlesBinaryAndRename),
                ("BuildOutput: 같은 진단은 한 번만", BuildTests.DuplicateDiagnosticsCountOnce),
                ("BuildOutput: 진단 없이 실패해도 오류", BuildTests.FailureWithoutDiagnosticIsError),
                ("RepoKind: 폴더 이름으로 종류", SignalTests.RepoKindFromFolder),
                ("Signals: 레포 A 금지 줄(기준 6)", SignalTests.WrapperForbidsNativeHookAndRawMemory),
                ("Signals: 레포 B 금지 줄(기준 6)", SignalTests.DetourForbidsHarmonyPatches),
                ("Signals: 기준 6은 C# 줄만", SignalTests.ForbiddenIgnoresDocs),
                ("Signals: 공유 로직 직접 수정", SignalTests.SharedLogicTouchesSkipModInfoAndLocalTests),
                ("Signals: 주석 코드·디버그 흔적", SignalTests.LeftoverHintsFindCommentedCodeAndDebug),
                ("Signals: 문서 없이 코드만", SignalTests.CodeWithoutDocs),
                ("Signals: 600줄 초과·줄 수 세기", SignalTests.OversizedAndLineCount),
                ("ReportWriter: 통과 초안", ReportTests.PassingDraft),
                ("ReportWriter: 사전 확인 불통과면 돌려보냄", ReportTests.PreCheckFailureReturnsUpdate),
                ("PreCheckResult: 경고가 늘면 불통과", ReportTests.MoreWarningsFailBuildCheck),
            };

            int failed = 0;
            foreach (var (name, run) in tests)
            {
                try
                {
                    run();
                    Console.WriteLine($"[PASS] {name}");
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name} - {ex.Message}");
                }
            }

            Console.WriteLine();
            Console.WriteLine($"총 {tests.Length}개 테스트, 실패 {failed}개");
            return failed == 0 ? 0 : 1;
        }
    }

    internal static class Check
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"{what}: 기대 {expected}, 실제 {actual}");
        }
    }
}
