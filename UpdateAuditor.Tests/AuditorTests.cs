namespace UpdateAuditor.Tests
{
    internal static class DiffTests
    {
        public static void AddedLinesCarryNewLineNumbers()
        {
            const string diff =
                "diff --git a/muse dash 2 wrapper/Game/A.cs b/muse dash 2 wrapper/Game/A.cs\n" +
                "--- a/muse dash 2 wrapper/Game/A.cs\n" +
                "+++ b/muse dash 2 wrapper/Game/A.cs\n" +
                "@@ -3,0 +4,2 @@ class A\n" +
                "+int x;\n" +
                "+int y;\n" +
                "@@ -10 +12 @@\n" +
                "-old\n" +
                "+new\n";
            var lines = DiffParser.ParseAddedLines(diff);
            Check.Equal(3, lines.Count, "추가 줄 수");
            Check.Equal("muse dash 2 wrapper/Game/A.cs", lines[0].Path, "경로(공백 포함)");
            Check.Equal(4, lines[0].LineNumber, "첫 줄 번호");
            Check.Equal(5, lines[1].LineNumber, "둘째 줄 번호");
            Check.Equal(12, lines[2].LineNumber, "다음 덩어리 줄 번호");
            Check.Equal("new", lines[2].Text, "내용");
        }

        public static void DeletedFileHasNoAddedLines()
        {
            const string diff =
                "--- a/x.cs\n" +
                "+++ /dev/null\n" +
                "@@ -1,2 +0,0 @@\n" +
                "-a\n" +
                "-b\n";
            Check.Equal(0, DiffParser.ParseAddedLines(diff).Count, "추가 줄 수");
        }

        public static void NumstatHandlesBinaryAndRename()
        {
            const string numstat =
                "3\t1\tREADME.md\r\n" +
                "-\t-\timg/cover.png\r\n" +
                "5\t0\tsrc/{Old => New}/A.cs\r\n";
            var stats = DiffParser.ParseNumstat(numstat);
            Check.Equal(3, stats.Count, "파일 수");
            Check.Equal(-1, stats[1].Added, "바이너리 추가 줄");
            Check.Equal("src/New/A.cs", stats[2].Path, "이름 바꾼 경로");
        }
    }

    internal static class BuildTests
    {
        public static void DuplicateDiagnosticsCountOnce()
        {
            const string output =
                "A.cs(3,5): warning CS0168: The variable 'e' is declared but never used [x.csproj]\n" +
                "A.cs(3,5): warning CS0168: The variable 'e' is declared but never used [x.csproj]\n" +
                "B.cs(1,1): error CS1002: ; expected [x.csproj]\n";
            var count = BuildOutput.Count(output, 1);
            Check.Equal(1, count.Warnings, "경고 수");
            Check.Equal(1, count.Errors, "오류 수");
            Check.True(!count.Succeeded, "실패여야 함");
        }

        public static void FailureWithoutDiagnosticIsError()
        {
            var count = BuildOutput.Count("Build FAILED.\n", 1);
            Check.Equal(1, count.Errors, "오류 수");
            Check.True(BuildOutput.Count("Build succeeded.\n", 0).Succeeded, "성공이어야 함");
        }
    }

    internal static class SignalTests
    {
        private static AddedLine Cs(string text, int line = 1) => new AddedLine("muse dash 2 x/Game/A.cs", line, text);

        public static void RepoKindFromFolder()
        {
            Check.True(RepoKind.FromFolderName("muse dash 2 wrapper") == RepoKind.Wrapper, "A");
            Check.True(RepoKind.FromFolderName("Muse Dash 2 Detour") == RepoKind.Detour, "B(대소문자 무시)");
            Check.True(RepoKind.FromFolderName("muse dash 2 test") == null, "원본은 과제 레포 아님");
        }

        public static void WrapperForbidsNativeHookAndRawMemory()
        {
            var added = new[]
            {
                Cs("var hook = new NativeHook<D>(ptr, detour);"),
                Cs("IntPtr p = Marshal.ReadIntPtr(obj, 0x18);"),
                Cs("var ok = obj.TryCast<PnlStage>();"),
                Cs("il2cpp_gchandle_new(ptr, false);"),
            };
            Check.Equal(3, Signals.ForbiddenHits(RepoKind.Wrapper, added).Count, "A 금지 줄 수");
        }

        public static void DetourForbidsHarmonyPatches()
        {
            var added = new[]
            {
                Cs("[HarmonyPatch(typeof(PnlStage), \"Awake\")]"),
                Cs("harmony.Patch(original, prefix: p);"),
                Cs("HarmonyInstance.PatchAll(asm);"),
                Cs("var hook = new NativeHook<D>(ptr, detour);"),
            };
            Check.Equal(3, Signals.ForbiddenHits(RepoKind.Detour, added).Count, "B 금지 줄 수");
        }

        public static void ForbiddenIgnoresDocs()
        {
            var added = new[] { new AddedLine("README.md", 1, "수동 훅(`NativeHook<T>`)은 쓰지 않습니다.") };
            Check.Equal(0, Signals.ForbiddenHits(RepoKind.Wrapper, added).Count, "문서 줄은 기준 6 대상 아님");
        }

        public static void SharedLogicTouchesSkipModInfoAndLocalTests()
        {
            const string r = "muse dash 2 wrapper";
            var paths = new[]
            {
                $"{r}/Bms/BmsParser.cs",
                $"{r}/Core/ModInfo.cs",
                $"{r}/Core/ModConfig.cs",
                $"{r}/Game/StageWrapper.cs",
                $"{r}.LogicTests/BmsParserTests.cs",
                $"{r}.LogicTests/Local/WrapperTests.cs",
            };
            var touched = Signals.SharedLogicTouches(r, paths);
            Check.Equal(3, touched.Count, "공유 로직 수정 수");
            Check.True(!touched.Contains($"{r}/Core/ModInfo.cs"), "ModInfo는 레포 소유");
            Check.True(!touched.Contains($"{r}.LogicTests/Local/WrapperTests.cs"), "Local 테스트는 레포 소유");
        }

        public static void LeftoverHintsFindCommentedCodeAndDebug()
        {
            var added = new[]
            {
                Cs("// PatchOld(stage);"),
                Cs("/// <summary>문서 주석입니다.</summary>"),
                Cs("// 원인 자리에서 막습니다"),
                Cs("Console.WriteLine(\"debug\");"),
                Cs("// TODO 나중에"),
                Cs("return true;"),
            };
            Check.Equal(3, Signals.LeftoverHints(added).Count, "흔적 후보 수");
        }

        public static void CodeWithoutDocs()
        {
            Check.True(Signals.CodeChangedWithoutDocs(new[] { "a/A.cs" }), "코드만");
            Check.True(!Signals.CodeChangedWithoutDocs(new[] { "a/A.cs", "README.md" }), "문서 함께");
            Check.True(!Signals.CodeChangedWithoutDocs(new[] { "README.md" }), "문서만");
        }

        public static void OversizedAndLineCount()
        {
            Check.Equal(2, Signals.CountLines("a\nb\n"), "끝 줄바꿈");
            Check.Equal(2, Signals.CountLines("a\nb"), "끝 줄바꿈 없음");
            Check.Equal(0, Signals.CountLines(""), "빈 파일");
            var big = Signals.Oversized(new Dictionary<string, int> { ["A.cs"] = 600, ["B.cs"] = 601 });
            Check.Equal(1, big.Count, "600줄 초과 수");
            Check.Equal("B.cs", big[0].Path, "초과 파일");
        }
    }

    internal static class ReportTests
    {
        private static PreCheckResult Pre(int baseWarnings, int headWarnings, int testExit = 0, int syncExit = 0) =>
            new PreCheckResult(
                new BuildCount(baseWarnings, 0, 0), new BuildCount(headWarnings, 0, 0),
                testExit, "총 293개 테스트, 실패 0개", syncExit, "같음 80개, 다름 0개", @"H:\muse dash hwa", "ccccccc");

        private static AuditReport Report(PreCheckResult pre, List<AddedLine> forbidden = null) => new AuditReport
        {
            Kind = RepoKind.Wrapper,
            Branch = "update/scene-bg",
            Instruction = "씬 배경 스왑",
            BaseCommit = "aaaaaaa",
            HeadCommit = "bbbbbbb",
            Date = new DateTime(2026, 12, 8),
            Files = new List<FileStat> { new("muse dash 2 wrapper/Game/A.cs", 10, 2), new("README.md", 1, 0) },
            Commits = 1,
            PreCheck = pre,
            ForbiddenHits = forbidden ?? new List<AddedLine>(),
        };

        public static void PassingDraft()
        {
            string md = ReportWriter.Render(Report(Pre(0, 0)));
            Check.True(md.Contains("### 레포 A · 씬 배경 스왑 — 2026-12-08"), "제목");
            Check.True(md.Contains("추가 11줄 / 삭제 2줄, 파일 2개, 커밋 1개"), "숫자 세 개");
            Check.True(md.Contains("| 6 | 통과(자동) |"), "기준 6 자동 통과");
            Check.True(md.Contains("| 1 | (핑퐁 판정) |"), "기준 1은 핑퐁");
        }

        public static void PreCheckFailureReturnsUpdate()
        {
            var forbidden = new List<AddedLine> { new("muse dash 2 wrapper/Game/A.cs", 7, "new NativeHook<D>()") };
            string md = ReportWriter.Render(Report(Pre(0, 0, syncExit: 1), forbidden));
            Check.True(md.Contains("채점하지 않고 돌려보냄"), "돌려보냄 문구");
            Check.True(md.Contains("| 공유 로직 비교 | 불통과 |"), "공유 로직 불통과");
            Check.True(md.Contains("| 6 | 불통과(자동) | 수동 네이티브 훅·원시 메모리 접근 1개 — `muse dash 2 wrapper/Game/A.cs:7`"), "기준 6 근거 파일:줄(참고 아님)");
        }

        public static void MoreWarningsFailBuildCheck()
        {
            Check.True(Pre(1, 1).BuildOk, "같으면 통과");
            Check.True(!Pre(0, 1).BuildOk, "늘면 불통과");
            Check.True(Pre(2, 1).BuildOk, "줄면 통과");
        }
    }
}
