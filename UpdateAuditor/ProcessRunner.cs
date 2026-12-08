using System.Diagnostics;
using System.Text;

namespace UpdateAuditor
{
    internal sealed record ProcessResult(int ExitCode, string Output);

    internal static class ProcessRunner
    {
        /// <summary>프로세스를 돌려 표준 출력과 표준 오류를 합쳐 돌려줍니다.</summary>
        public static ProcessResult Run(string fileName, IEnumerable<string> args, string workingDirectory,
            IDictionary<string, string> environment = null)
        {
            var info = new ProcessStartInfo(fileName)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (string arg in args) info.ArgumentList.Add(arg);
            if (environment != null)
            {
                foreach (var pair in environment) info.Environment[pair.Key] = pair.Value;
            }

            var output = new StringBuilder();
            var gate = new object();
            using var process = new Process { StartInfo = info };
            process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (gate) output.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (gate) output.AppendLine(e.Data); };

            process.Start();
            // 자식이 입력을 기다리며 멈추지 않게 바로 닫습니다.
            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();

            return new ProcessResult(process.ExitCode, output.ToString());
        }

        public static ProcessResult Git(string repo, params string[] args)
        {
            var all = new List<string> { "-c", "core.quotepath=off", "-C", repo };
            all.AddRange(args);
            return Run("git", all, repo);
        }

        /// <summary>실패하면 예외를 던지는 git 호출입니다.</summary>
        public static string GitOrThrow(string repo, params string[] args)
        {
            var result = Git(repo, args);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException($"git {string.Join(' ', args)} 실패({result.ExitCode}): {result.Output.Trim()}");
            }
            return result.Output;
        }
    }
}
