using System.Text.RegularExpressions;

namespace UpdateAuditor
{
    /// <summary>
    /// diff에서 기계적으로 찾을 수 있는 것들입니다. 기준 6만 판정까지 하고,
    /// 나머지는 Orca 핑퐁 리뷰에 넘기는 "참고 신호"입니다(판정은 사람·에이전트가 함).
    /// </summary>
    internal static class Signals
    {
        public const int LineLimit = 600;

        private static readonly string[] SharedDirs = { "Bms", "Core", "Hwa", "Spine" };

        // "// foo();" 처럼 주석 처리한 코드로 보이는 줄. 문서 주석(///)은 뺍니다.
        private static readonly Regex CommentedCode = new Regex(@"^\s*//(?!/)\s*\S.*[;{})]\s*$", RegexOptions.Compiled);
        private static readonly Regex DebugLeftover = new Regex(@"Console\.Write|Debug\.Log\(|\bTODO\b|\bFIXME\b|\bHACK\b", RegexOptions.Compiled);

        /// <summary>기준 6: 추가된 C# 줄 중 레포 방식에 어긋나는 줄입니다.</summary>
        public static List<AddedLine> ForbiddenHits(RepoKind kind, IEnumerable<AddedLine> added)
        {
            return added.Where(l => IsCSharp(l.Path) && kind.Forbidden.IsMatch(l.Text)).ToList();
        }

        /// <summary>
        /// 공유 로직(동기화 스크립트로만 바꾸는 파일)을 건드린 경로입니다. 레포마다 따로 두는 Core/ModInfo.cs는 뺍니다.
        /// </summary>
        public static List<string> SharedLogicTouches(string repoName, IEnumerable<string> paths)
        {
            var result = new List<string>();
            foreach (string path in paths)
            {
                if (path.Equals($"{repoName}/Core/ModInfo.cs", StringComparison.OrdinalIgnoreCase)) continue;

                bool shared = SharedDirs.Any(dir => IsDirectChild(path, $"{repoName}/{dir}/"))
                              || IsDirectChild(path, $"{repoName}.LogicTests/");
                if (shared) result.Add(path);
            }
            return result;
        }

        /// <summary>기준 4 참고: 주석 처리한 코드, 디버그 출력, 할 일 표시로 보이는 추가 줄입니다.</summary>
        public static List<AddedLine> LeftoverHints(IEnumerable<AddedLine> added)
        {
            return added
                .Where(l => IsCSharp(l.Path) && (CommentedCode.IsMatch(l.Text) || DebugLeftover.IsMatch(l.Text)))
                .ToList();
        }

        /// <summary>기준 7 참고: 코드는 바뀌었는데 문서(.md)는 하나도 안 바뀌었는지.</summary>
        public static bool CodeChangedWithoutDocs(IEnumerable<string> paths)
        {
            var list = paths.ToList();
            bool code = list.Any(p => IsCSharp(p) || p.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
            bool docs = list.Any(p => p.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
            return code && !docs;
        }

        /// <summary>바뀐 C# 파일 중 업데이트 후 600줄을 넘는 것입니다(레포 규칙).</summary>
        public static List<(string Path, int Lines)> Oversized(IDictionary<string, int> lineCounts)
        {
            return lineCounts
                .Where(pair => pair.Value > LineLimit)
                .Select(pair => (pair.Key, pair.Value))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToList();
        }

        public static bool IsCSharp(string path) => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

        private static bool IsDirectChild(string path, string prefix)
        {
            return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                   && path.IndexOf('/', prefix.Length) < 0;
        }

        /// <summary>파일 내용의 줄 수(마지막 줄바꿈 뒤 빈 줄은 세지 않음)입니다.</summary>
        public static int CountLines(string content)
        {
            if (string.IsNullOrEmpty(content)) return 0;
            int count = content.Count(c => c == '\n');
            return content.EndsWith('\n') ? count : count + 1;
        }
    }
}
