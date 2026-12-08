using System.Text;

namespace UpdateAuditor
{
    /// <summary>업데이트 하나(지시 하나 · 레포 하나 · 브랜치 하나)를 감사한 결과입니다.</summary>
    internal sealed class AuditReport
    {
        public RepoKind Kind { get; init; }
        public string Branch { get; init; }
        public string Instruction { get; init; }
        public string BaseCommit { get; init; }
        public string HeadCommit { get; init; }
        public DateTime Date { get; init; }
        public List<FileStat> Files { get; init; } = new();
        public int Commits { get; init; }

        /// <summary>--skip-prechecks로 건너뛰면 null입니다.</summary>
        public PreCheckResult PreCheck { get; init; }

        public List<AddedLine> ForbiddenHits { get; init; } = new();
        public List<string> SharedTouches { get; init; } = new();
        public List<AddedLine> LeftoverHints { get; init; } = new();
        public bool CodeWithoutDocs { get; init; }
        public List<(string Path, int Lines)> Oversized { get; init; } = new();

        public int AddedLines => Files.Where(f => f.Added > 0).Sum(f => f.Added);
        public int DeletedLines => Files.Where(f => f.Deleted > 0).Sum(f => f.Deleted);
        public bool BranchNameOk => Branch.StartsWith("update/", StringComparison.Ordinal);
        public bool Criterion6Passed => ForbiddenHits.Count == 0;
    }

    /// <summary>채점 기준표 6장 결과 양식에 자동으로 채울 수 있는 칸을 채운 초안을 씁니다.</summary>
    internal static class ReportWriter
    {
        private const int MaxListed = 20;
        private const string Pending = "(핑퐁 판정)";

        public static string Render(AuditReport r)
        {
            var sb = new StringBuilder();
            string instruction = string.IsNullOrWhiteSpace(r.Instruction) ? "<지시 이름>" : r.Instruction;

            sb.AppendLine($"### 레포 {r.Kind.Letter} · {instruction} — {r.Date:yyyy-MM-dd}");
            sb.AppendLine($"- 지시: {instruction}");
            sb.AppendLine($"- 브랜치: {r.Branch} ({r.BaseCommit} → {r.HeadCommit}, 추가 {r.AddedLines}줄 / 삭제 {r.DeletedLines}줄, 파일 {r.Files.Count}개, 커밋 {r.Commits}개)");
            sb.AppendLine($"- 결과: {ResultLine(r)}");
            sb.AppendLine("- 채점 도구: Orca Duo · 핑퐁 N회 · Claude <모델·노력> ⇄ Antigravity <모델·노력>");
            sb.AppendLine("- 덤프 대조: (기준표 1.1 절차로 채움)");
            sb.AppendLine();
            sb.AppendLine("| # | 판정 | 근거(파일:줄) | 줄일 방법 |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine($"| 1 | {Pending} | | |");
            sb.AppendLine($"| 2 | {Pending} | {Hint("공유 로직을 손으로 고친 파일", r.SharedTouches.Select(Code))} | |");
            sb.AppendLine($"| 3 | {Pending} | | |");
            sb.AppendLine($"| 4 | {Pending} | {Hint("주석 처리한 코드·디버그 흔적으로 보이는 줄", r.LeftoverHints.Select(Where))} | |");
            sb.AppendLine($"| 5 | {Pending} | | |");
            sb.AppendLine(Criterion6Row(r));
            sb.AppendLine($"| 7 | {Pending} | {(r.CodeWithoutDocs ? "참고: 코드는 바뀌었는데 문서(.md) 변경이 없음" : "")} | |");
            sb.AppendLine();
            sb.AppendLine("- 리뷰 의견(판정 밖, 적기만 함): ");
            sb.AppendLine("- 마무리: 병합 커밋 <해시>, 푸시 local·origin, 지운 브랜치");
            sb.AppendLine();
            AppendAutoChecks(sb, r);
            return sb.ToString();
        }

        private static string ResultLine(AuditReport r)
        {
            if (r.PreCheck != null && !r.PreCheck.Passed)
            {
                return "채점 전 확인 불통과 — 채점하지 않고 돌려보냄(아래 자동 확인 표)";
            }
            string pre = r.PreCheck == null ? "채점 전 확인 건너뜀" : "채점 전 확인 통과";
            string c6 = r.Criterion6Passed ? "기준 6 통과" : "기준 6 불통과";
            return $"{pre}, {c6}(자동). 나머지 기준은 핑퐁 판정 후 적음";
        }

        private static string Criterion6Row(AuditReport r)
        {
            string note = r.Kind == RepoKind.Detour ? " README \"방식 선언\"과 다른 데이터 접근은 핑퐁에서 확인." : "";
            if (r.Criterion6Passed)
            {
                return $"| 6 | 통과(자동) | 추가된 C# 줄에 {r.Kind.ForbiddenLabel} 없음.{note} | |";
            }
            string where = List(r.Kind.ForbiddenLabel, r.ForbiddenHits.Select(Where));
            return $"| 6 | 불통과(자동) | {where}{note} | 그 줄을 레포 {r.Kind.Letter} 방식({r.Kind.Method})으로 바꿈 |";
        }

        private static void AppendAutoChecks(StringBuilder sb, AuditReport r)
        {
            sb.AppendLine("#### UpdateAuditor 자동 확인");
            sb.AppendLine();
            sb.AppendLine("| 항목 | 결과 | 내용 |");
            sb.AppendLine("|---|---|---|");
            if (r.PreCheck == null)
            {
                sb.AppendLine("| 채점 전 확인(2장) | 건너뜀 | `--skip-prechecks` |");
            }
            else
            {
                var p = r.PreCheck;
                sb.AppendLine($"| 빌드 경고·오류 | {Mark(p.BuildOk)} | 전 경고 {p.BaseBuild.Warnings}·오류 {p.BaseBuild.Errors} → 후 경고 {p.HeadBuild.Warnings}·오류 {p.HeadBuild.Errors} (GamePath `{p.GamePath}`, 배포 안 함) |");
                sb.AppendLine($"| 로직 테스트 | {Mark(p.TestsOk)} | {Cell(p.TestSummary)} |");
                sb.AppendLine($"| 공유 로직 비교 | {Mark(p.SyncOk)} | 원본 `{p.SourceCommit}` 기준 · {Cell(p.SyncSummary)} |");
            }
            sb.AppendLine($"| 브랜치 이름 `update/…` | {Mark(r.BranchNameOk)} | `{r.Branch}` |");
            string oversized = r.Oversized.Count == 0
                ? "없음"
                : string.Join(", ", r.Oversized.Select(o => $"`{o.Path}` {o.Lines}줄"));
            sb.AppendLine($"| {Signals.LineLimit}줄 넘는 바뀐 파일 | {Mark(r.Oversized.Count == 0)} | {Cell(oversized)} |");
            sb.AppendLine();
            sb.AppendLine("기준 6만 자동 판정입니다. 2·4·7 칸의 \"참고\"는 기계적으로 찾은 후보일 뿐이고, 판정은 Orca 핑퐁에서 합니다.");
        }

        /// <summary>판정이 아닌 후보 목록(기준 2·4)입니다.</summary>
        private static string Hint(string label, IEnumerable<string> items)
        {
            string list = List(label, items);
            return list.Length == 0 ? "" : "참고: " + list;
        }

        private static string List(string label, IEnumerable<string> items)
        {
            var list = items.ToList();
            if (list.Count == 0) return "";
            string shown = string.Join(", ", list.Take(MaxListed));
            string more = list.Count > MaxListed ? $" 외 {list.Count - MaxListed}개" : "";
            return Cell($"{label} {list.Count}개 — {shown}{more}");
        }

        private static string Where(AddedLine line) => $"`{line.Path}:{line.LineNumber}`";
        private static string Code(string path) => $"`{path}`";
        private static string Mark(bool ok) => ok ? "통과" : "불통과";

        /// <summary>표 칸 안에서 줄바꿈과 세로 막대가 표를 깨지 않게 합니다.</summary>
        private static string Cell(string text) => (text ?? "").Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
    }
}
