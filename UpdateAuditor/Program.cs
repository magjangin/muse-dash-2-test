using System.Text;

namespace UpdateAuditor
{
    internal static class Program
    {
        private const int ExitOk = 0;
        private const int ExitError = 1;
        private const int ExitPreCheckFailed = 2;
        private const int ExitCriterion6Failed = 3;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length < 3 || args[0] != "audit")
            {
                PrintUsage();
                return ExitError;
            }

            try
            {
                var options = Options.Parse(args.Skip(1).ToArray());
                var report = Audit(options);
                string markdown = ReportWriter.Render(report);

                if (options.OutFile != null)
                {
                    File.WriteAllText(options.OutFile, markdown, new UTF8Encoding(false));
                    Console.Error.WriteLine($"[UpdateAuditor] 보고서: {Path.GetFullPath(options.OutFile)}");
                }
                else
                {
                    Console.Write(markdown);
                }

                if (report.PreCheck != null && !report.PreCheck.Passed) return ExitPreCheckFailed;
                return report.Criterion6Passed ? ExitOk : ExitCriterion6Failed;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException)
            {
                Console.Error.WriteLine($"[UpdateAuditor] 오류: {ex.Message}");
                return ExitError;
            }
        }

        private static AuditReport Audit(Options o)
        {
            string repo = Path.GetFullPath(o.RepoPath).TrimEnd('\\', '/');
            string repoName = Path.GetFileName(repo);
            var kind = RepoKind.FromFolderName(repoName)
                ?? throw new ArgumentException($"과제 레포가 아닙니다: '{repoName}' (muse dash 2 wrapper 또는 muse dash 2 detour)");

            string head = ProcessRunner.GitOrThrow(repo, "rev-parse", "--verify", o.Branch + "^{commit}").Trim();
            string mergeBase = ProcessRunner.GitOrThrow(repo, "merge-base", o.BaseBranch, head).Trim();
            if (mergeBase == head)
            {
                throw new InvalidOperationException($"'{o.Branch}'에 '{o.BaseBranch}' 이후 커밋이 없습니다.");
            }

            Log($"레포 {kind.Letter}({kind.Method}) · {o.Branch} · {Short(repo, mergeBase)} → {Short(repo, head)}");

            var files = DiffParser.ParseNumstat(ProcessRunner.GitOrThrow(repo, "diff", "--numstat", "-M", mergeBase, head));
            var added = DiffParser.ParseAddedLines(
                ProcessRunner.GitOrThrow(repo, "diff", "-U0", "--no-color", "--no-ext-diff", "-M", mergeBase, head));
            int commits = int.Parse(ProcessRunner.GitOrThrow(repo, "rev-list", "--count", $"{mergeBase}..{head}").Trim());

            PreCheckResult preCheck = null;
            if (!o.SkipPreChecks)
            {
                string source = o.SourceRepo ?? Path.Combine(Path.GetDirectoryName(repo), "muse dash 2 test");
                preCheck = PreChecks.Run(repo, repoName, mergeBase, head, o.GamePath ?? PreChecks.DefaultGamePath(),
                    Path.GetFullPath(source), step => Log(step));
            }

            var paths = files.Select(f => f.Path).ToList();
            return new AuditReport
            {
                Kind = kind,
                Branch = o.Branch,
                Instruction = o.Instruction,
                BaseCommit = Short(repo, mergeBase),
                HeadCommit = Short(repo, head),
                Date = DateTime.Now,
                Files = files,
                Commits = commits,
                PreCheck = preCheck,
                ForbiddenHits = Signals.ForbiddenHits(kind, added),
                SharedTouches = Signals.SharedLogicTouches(repoName, paths),
                LeftoverHints = Signals.LeftoverHints(added),
                CodeWithoutDocs = Signals.CodeChangedWithoutDocs(paths),
                Oversized = Signals.Oversized(CountHeadLines(repo, head, paths)),
            };
        }

        /// <summary>바뀐 C# 파일의 업데이트 후 줄 수입니다(지운 파일은 뺍니다).</summary>
        private static Dictionary<string, int> CountHeadLines(string repo, string head, IEnumerable<string> paths)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string path in paths.Where(Signals.IsCSharp))
            {
                var show = ProcessRunner.Git(repo, "show", $"{head}:{path}");
                if (show.ExitCode == 0) counts[path] = Signals.CountLines(show.Output);
            }
            return counts;
        }

        private static string Short(string repo, string commit) =>
            ProcessRunner.GitOrThrow(repo, "rev-parse", "--short", commit).Trim();

        private static void Log(string message) => Console.Error.WriteLine($"[UpdateAuditor] {message}");

        private static void PrintUsage()
        {
            Console.WriteLine("사용법:");
            Console.WriteLine("  UpdateAuditor audit <과제 레포 경로> <브랜치> [옵션]");
            Console.WriteLine();
            Console.WriteLine("옵션:");
            Console.WriteLine("  --base <브랜치>       전 커밋을 딸 기준 브랜치 (기본 main, merge-base 사용)");
            Console.WriteLine("  --instruction <지시>  보고서 제목에 넣을 지시 이름");
            Console.WriteLine("  --game-path <경로>    빌드 때 참조할 게임 폴더 (기본: 2편 사본, 없으면 1편 읽기 전용)");
            Console.WriteLine("  --source <경로>       공유 로직 원본 레포 (기본: 과제 레포 옆 'muse dash 2 test')");
            Console.WriteLine("  --skip-prechecks      빌드·로직 테스트·공유 로직 비교를 건너뜀");
            Console.WriteLine("  --out <파일>          보고서를 파일로 씀 (기본: 표준 출력)");
            Console.WriteLine();
            Console.WriteLine("종료 코드: 0 통과(자동 확인 범위) · 1 사용법/오류 · 2 채점 전 확인 불통과 · 3 기준 6 불통과");
            Console.WriteLine("예:");
            Console.WriteLine("  UpdateAuditor audit \"H:\\source\\repos\\muse dash 2 wrapper\" update/scene-bg --instruction \"씬 배경 스왑\"");
        }

        private sealed class Options
        {
            public string RepoPath { get; private set; }
            public string Branch { get; private set; }
            public string BaseBranch { get; private set; } = "main";
            public string Instruction { get; private set; }
            public string GamePath { get; private set; }
            public string SourceRepo { get; private set; }
            public bool SkipPreChecks { get; private set; }
            public string OutFile { get; private set; }

            public static Options Parse(string[] args)
            {
                var o = new Options();
                var positional = new List<string>();
                for (int i = 0; i < args.Length; i++)
                {
                    switch (args[i])
                    {
                        case "--base": o.BaseBranch = Value(args, ref i); break;
                        case "--instruction": o.Instruction = Value(args, ref i); break;
                        case "--game-path": o.GamePath = Value(args, ref i); break;
                        case "--source": o.SourceRepo = Value(args, ref i); break;
                        case "--out": o.OutFile = Value(args, ref i); break;
                        case "--skip-prechecks": o.SkipPreChecks = true; break;
                        default:
                            if (args[i].StartsWith("--", StringComparison.Ordinal))
                                throw new ArgumentException($"모르는 옵션: {args[i]}");
                            positional.Add(args[i]);
                            break;
                    }
                }
                if (positional.Count != 2) throw new ArgumentException("레포 경로와 브랜치를 주십시오.");
                o.RepoPath = positional[0];
                o.Branch = positional[1];
                return o;
            }

            private static string Value(string[] args, ref int i)
            {
                if (i + 1 >= args.Length) throw new ArgumentException($"{args[i]} 뒤에 값이 없습니다.");
                return args[++i];
            }
        }
    }
}
