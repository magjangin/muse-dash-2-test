namespace UpdateAuditor
{
    /// <summary>채점 기준표 2장 "채점 전 확인" 결과입니다. 하나라도 안 되면 채점하지 않고 돌려보냅니다.</summary>
    internal sealed record PreCheckResult(
        BuildCount BaseBuild, BuildCount HeadBuild,
        int TestExit, string TestSummary,
        int SyncExit, string SyncSummary,
        string GamePath, string SourceCommit)
    {
        /// <summary>업데이트 후 빌드가 되고, 경고·오류가 전 커밋보다 늘지 않았는지.</summary>
        public bool BuildOk => HeadBuild.ExitCode == 0
                               && HeadBuild.Errors <= BaseBuild.Errors
                               && HeadBuild.Warnings <= BaseBuild.Warnings;
        public bool TestsOk => TestExit == 0;
        public bool SyncOk => SyncExit == 0;
        public bool Passed => BuildOk && TestsOk && SyncOk;
    }

    /// <summary>
    /// 전·후 커밋을 임시 git worktree로 꺼내 빌드·로직 테스트·공유 로직 비교를 돌립니다.
    /// 작업자의 체크아웃은 건드리지 않습니다.
    /// 공유 로직 원본도 커밋(HEAD)을 worktree로 꺼내 비교합니다. 동기화 스크립트는 바이트를 그대로 비교하는데,
    /// 작업 폴더에는 예전에 LF로 받아 둔 파일과 새로 꺼낸 CRLF 파일이 섞여 있어 내용이 같아도 "다름"이 나왔습니다(2026-12-08 실측, 10개).
    /// </summary>
    internal static class PreChecks
    {
        private static readonly Dictionary<string, string> EnglishCli = new()
        {
            ["DOTNET_CLI_UI_LANGUAGE"] = "en",
            ["DOTNET_NOLOGO"] = "1",
        };

        public static PreCheckResult Run(string repo, string repoName, string baseCommit, string headCommit,
            string gamePath, string sourceRepo, Action<string> log)
        {
            string root = Path.Combine(Path.GetTempPath(), "UpdateAuditor", Guid.NewGuid().ToString("N"));
            // 동기화 스크립트가 폴더 이름으로 네임스페이스를 정하므로 worktree 폴더 이름을 레포 이름과 같게 둡니다.
            string baseDir = Path.Combine(root, "base", repoName);
            string headDir = Path.Combine(root, "head", repoName);
            string sourceDir = Path.Combine(root, "source", Path.GetFileName(sourceRepo));
            var added = new List<(string Repo, string Dir)>();

            try
            {
                string sourceCommit = ProcessRunner.GitOrThrow(sourceRepo, "rev-parse", "--short", "HEAD").Trim();
                AddWorktree(repo, baseDir, baseCommit, added);
                AddWorktree(repo, headDir, headCommit, added);
                AddWorktree(sourceRepo, sourceDir, sourceCommit, added);

                log("전 커밋 빌드");
                var baseBuild = Build(baseDir, repoName, gamePath);
                log("업데이트 후 빌드");
                var headBuild = Build(headDir, repoName, gamePath);

                log("로직 테스트");
                var tests = ProcessRunner.Run("dotnet",
                    new[] { "run", "--project", Path.Combine(headDir, $"{repoName}.LogicTests", $"{repoName}.LogicTests.csproj") },
                    headDir, EnglishCli);

                log("공유 로직 비교(sync-shared-logic.ps1 -Check)");
                var sync = RunSyncCheck(headDir, sourceDir);

                return new PreCheckResult(
                    baseBuild, headBuild,
                    tests.ExitCode, PickLine(tests.Output, "총 "),
                    sync.ExitCode, PickLine(sync.Output, "같음"),
                    gamePath, sourceCommit);
            }
            finally
            {
                foreach (var (owner, dir) in added)
                {
                    ProcessRunner.Git(owner, "worktree", "remove", "--force", dir);
                }
                foreach (string owner in added.Select(a => a.Repo).Distinct())
                {
                    ProcessRunner.Git(owner, "worktree", "prune");
                }
                TryDelete(root);
            }
        }

        /// <summary>2편 사본이 있으면 그것을, 없으면(출시 전) 1편 어셈블리를 참조합니다(1편은 읽기만).</summary>
        public static string DefaultGamePath()
        {
            const string md2 = @"H:\muse dash 2 hwa";
            const string md1 = @"H:\muse dash hwa";
            return Directory.Exists(Path.Combine(md2, "MelonLoader")) ? md2 : md1;
        }

        private static void AddWorktree(string repo, string dir, string commit, List<(string Repo, string Dir)> added)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dir));
            ProcessRunner.GitOrThrow(repo, "worktree", "add", "--detach", dir, commit);
            added.Add((repo, dir));
        }

        private static BuildCount Build(string worktree, string repoName, string gamePath)
        {
            string project = Path.Combine(worktree, repoName, $"{repoName}.csproj");
            var result = ProcessRunner.Run("dotnet",
                new[] { "build", project, $"-p:GamePath={gamePath}", "-p:SkipDeploy=true", "-nologo", "-clp:NoSummary" },
                worktree, EnglishCli);
            return BuildOutput.Count(result.Output, result.ExitCode);
        }

        private static ProcessResult RunSyncCheck(string worktree, string sourceRepo)
        {
            string script = Path.Combine(worktree, "scripts", "sync-shared-logic.ps1");
            if (!File.Exists(script))
            {
                return new ProcessResult(1, "scripts/sync-shared-logic.ps1 없음");
            }

            // Windows PowerShell 5.1은 콘솔 코드 페이지로 출력하므로 UTF-8로 바꾸고 부릅니다.
            string command = "[Console]::OutputEncoding=[Text.Encoding]::UTF8; " +
                             $"& {Quote(script)} -Source {Quote(sourceRepo)} -Check; exit $LASTEXITCODE";
            return ProcessRunner.Run("powershell",
                new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command }, worktree);
        }

        private static string Quote(string path) => "'" + path.Replace("'", "''") + "'";

        /// <summary>출력에서 표시 문자열이 든 마지막 줄을, 없으면 마지막 빈 줄 아닌 줄을 고릅니다.</summary>
        internal static string PickLine(string output, string marker)
        {
            var lines = DiffParser.SplitLines(output).Where(l => l.Trim().Length > 0).ToList();
            string hit = lines.LastOrDefault(l => l.Contains(marker, StringComparison.Ordinal));
            return (hit ?? lines.LastOrDefault() ?? "(출력 없음)").Trim();
        }

        private static void TryDelete(string dir)
        {
            try
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
