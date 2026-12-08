using System.Text.RegularExpressions;

namespace UpdateAuditor
{
    /// <summary>과제 레포 종류와 그 레포가 지켜야 하는 방식(채점 기준 6)입니다.</summary>
    internal sealed class RepoKind
    {
        public static readonly RepoKind Wrapper = new RepoKind(
            "A", "muse dash 2 wrapper", "캐스트/이중 래퍼",
            new Regex(@"NativeHook|Marshal\.(Read|Write)|il2cpp_", RegexOptions.Compiled),
            "수동 네이티브 훅·원시 메모리 접근");

        public static readonly RepoKind Detour = new RepoKind(
            "B", "muse dash 2 detour", "디투어/트램펄린",
            new Regex(@"\[HarmonyPatch|\.Patch\(|\.PatchAll\(", RegexOptions.Compiled),
            "Harmony 패치");

        private RepoKind(string letter, string folderName, string method, Regex forbidden, string forbiddenLabel)
        {
            Letter = letter;
            FolderName = folderName;
            Method = method;
            Forbidden = forbidden;
            ForbiddenLabel = forbiddenLabel;
        }

        public string Letter { get; }
        public string FolderName { get; }
        public string Method { get; }

        /// <summary>채점 기준표 3장 기준 6의 grep 식 그대로입니다.</summary>
        public Regex Forbidden { get; }
        public string ForbiddenLabel { get; }

        /// <summary>레포 폴더 이름으로 종류를 정합니다. 과제 레포가 아니면 null입니다.</summary>
        public static RepoKind FromFolderName(string folderName)
        {
            if (string.Equals(folderName, Wrapper.FolderName, StringComparison.OrdinalIgnoreCase)) return Wrapper;
            if (string.Equals(folderName, Detour.FolderName, StringComparison.OrdinalIgnoreCase)) return Detour;
            return null;
        }
    }
}
