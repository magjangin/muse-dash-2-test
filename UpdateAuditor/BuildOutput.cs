using System.Text.RegularExpressions;

namespace UpdateAuditor
{
    /// <summary>MSBuild 콘솔 출력에서 센 경고·오류 수입니다.</summary>
    internal sealed record BuildCount(int Warnings, int Errors, int ExitCode)
    {
        public bool Succeeded => ExitCode == 0 && Errors == 0;
    }

    internal static class BuildOutput
    {
        // DOTNET_CLI_UI_LANGUAGE=en 으로 부르므로 영어 형식만 봅니다. 예: "x.cs(3,5): warning CS0168: ..."
        private static readonly Regex Diagnostic = new Regex(@"\b(warning|error) [A-Z]{2,}\d+", RegexOptions.Compiled);

        /// <summary>
        /// MSBuild는 같은 진단을 본문과 요약에 두 번 찍으므로, 같은 줄은 한 번만 셉니다.
        /// </summary>
        public static BuildCount Count(string output, int exitCode)
        {
            var warnings = new HashSet<string>(StringComparer.Ordinal);
            var errors = new HashSet<string>(StringComparer.Ordinal);

            foreach (string line in DiffParser.SplitLines(output))
            {
                var match = Diagnostic.Match(line);
                if (!match.Success) continue;
                string key = line.Trim();
                if (match.Groups[1].Value == "warning") warnings.Add(key);
                else errors.Add(key);
            }

            // 진단 줄 없이 실패한 경우(참조 경로 없음 등)도 오류로 남깁니다.
            int errorCount = errors.Count == 0 && exitCode != 0 ? 1 : errors.Count;
            return new BuildCount(warnings.Count, errorCount, exitCode);
        }
    }
}
