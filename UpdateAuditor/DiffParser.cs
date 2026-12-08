using System.Text.RegularExpressions;

namespace UpdateAuditor
{
    /// <summary>diff에 추가된 한 줄입니다. 줄 번호는 업데이트 후(브랜치 끝) 파일 기준입니다.</summary>
    internal sealed record AddedLine(string Path, int LineNumber, string Text);

    /// <summary><c>git diff --numstat</c> 한 줄입니다. 바이너리 파일은 줄 수가 -1입니다.</summary>
    internal sealed record FileStat(string Path, int Added, int Deleted);

    internal static class DiffParser
    {
        private static readonly Regex HunkHeader = new Regex(@"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@", RegexOptions.Compiled);

        /// <summary><c>git diff -U0</c> 출력에서 추가된 줄만 뽑습니다.</summary>
        public static List<AddedLine> ParseAddedLines(string unifiedDiff)
        {
            var result = new List<AddedLine>();
            string path = null;
            int next = 0;

            foreach (string raw in SplitLines(unifiedDiff))
            {
                if (raw.StartsWith("+++ ", StringComparison.Ordinal))
                {
                    path = ParseNewPath(raw.Substring(4));
                    continue;
                }
                if (raw.StartsWith("--- ", StringComparison.Ordinal) || raw.StartsWith("diff --git ", StringComparison.Ordinal))
                {
                    continue;
                }

                var hunk = HunkHeader.Match(raw);
                if (hunk.Success)
                {
                    next = int.Parse(hunk.Groups[1].Value);
                    continue;
                }

                if (path != null && raw.Length > 0 && raw[0] == '+')
                {
                    result.Add(new AddedLine(path, next, raw.Substring(1)));
                    next++;
                }
            }

            return result;
        }

        /// <summary><c>git diff --numstat</c> 출력을 읽습니다(이름 바꾸기는 새 이름으로 셉니다).</summary>
        public static List<FileStat> ParseNumstat(string numstat)
        {
            var result = new List<FileStat>();
            foreach (string line in SplitLines(numstat))
            {
                string[] parts = line.Split('\t', 3);
                if (parts.Length < 3) continue;
                int added = parts[0] == "-" ? -1 : int.Parse(parts[0]);
                int deleted = parts[1] == "-" ? -1 : int.Parse(parts[1]);
                result.Add(new FileStat(RenamedTarget(Unquote(parts[2])), added, deleted));
            }
            return result;
        }

        private static string ParseNewPath(string header)
        {
            header = Unquote(header.TrimEnd('\t'));
            if (header == "/dev/null") return null;
            return header.StartsWith("b/", StringComparison.Ordinal) ? header.Substring(2) : header;
        }

        /// <summary><c>a/{old =&gt; new}/x.cs</c>·<c>old =&gt; new</c> 꼴을 새 경로로 바꿉니다.</summary>
        private static string RenamedTarget(string path)
        {
            int arrow = path.IndexOf(" => ", StringComparison.Ordinal);
            if (arrow < 0) return path;

            int open = path.LastIndexOf('{', arrow);
            int close = path.IndexOf('}', arrow);
            if (open >= 0 && close > arrow)
            {
                string inner = path.Substring(arrow + 4, close - arrow - 4);
                string joined = path.Substring(0, open) + inner + path.Substring(close + 1);
                return joined.Replace("//", "/");
            }
            return path.Substring(arrow + 4);
        }

        /// <summary>git이 특수 문자 경로를 큰따옴표로 감쌌으면 벗깁니다(core.quotepath=off로 부르므로 드뭅니다).</summary>
        private static string Unquote(string path)
        {
            if (path.Length >= 2 && path[0] == '"' && path[^1] == '"')
            {
                return path.Substring(1, path.Length - 2).Replace("\\\"", "\"").Replace("\\\\", "\\");
            }
            return path;
        }

        internal static IEnumerable<string> SplitLines(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            foreach (string line in text.Split('\n'))
            {
                yield return line.TrimEnd('\r');
            }
        }
    }
}
