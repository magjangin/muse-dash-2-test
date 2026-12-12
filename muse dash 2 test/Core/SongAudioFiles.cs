using System;
using System.IO;

namespace muse_dash_2_test
{
    /// <summary>
    /// 곡 폴더에서 BGM으로 쓸 .ogg 하나를 고르는 규칙입니다.
    /// 곡 선택 화면 미리듣기(<c>HwaMenuBgmController</c>)와 배틀 BGM(<c>HwaBattleMediaController</c>)이
    /// 이 한 곳에서만 고르므로, 두 화면은 항상 같은 파일을 틉니다.
    ///
    /// <para>예전에는 두 곳에 규칙이 따로 있었습니다. 메뉴 쪽만 <c>demo</c>를 키워드로 보고
    /// 설정 txt와의 이름 일치는 보지 않아서, 곡 폴더에 ogg가 여러 개면 미리듣기와 배틀이
    /// 서로 다른 파일을 틀 수 있었습니다.</para>
    ///
    /// <para>우선순위(이름 비교는 대소문자 무시):
    /// 1) 설정 txt와 이름(확장자 제외)이 같은 ogg,
    /// 2) 이름에 bgm/battle/music/song이 들어간 ogg,
    /// 3) 이름순 첫 ogg.</para>
    /// </summary>
    public static class SongAudioFiles
    {
        private static readonly string[] BgmKeywords = { "bgm", "battle", "music", "song" };
        private static readonly char[] PathSeparators = { '\\', '/' };

        /// <summary>
        /// 같은 곡 폴더를 다시 탐색하지 않는 유예 시간(ms). 곡 선택 휠을 오가거나 미리듣기→배틀로 넘어갈 때마다
        /// <c>.ogg</c>/<c>.txt</c> 재귀 스캔 2번이 반복되던 것을 줄입니다. 캐시된 경로는 쓰기 전에 파일이 아직
        /// 있는지 확인하고, 유예가 지나면 다시 스캔하므로 폴더를 고쳐도 곧 반영됩니다.
        /// </summary>
        internal const long CacheTtlMs = 30_000;

        private static readonly System.Collections.Generic.Dictionary<string, (string path, long tickMs, long dirWriteTicks)> ResolveCache =
            new System.Collections.Generic.Dictionary<string, (string path, long tickMs, long dirWriteTicks)>(StringComparer.OrdinalIgnoreCase);

        /// <summary>캐시를 비웁니다(차트 폴더 재로드 등에서 즉시 반영하고 싶을 때).</summary>
        public static void ClearCache()
        {
            lock (ResolveCache) ResolveCache.Clear();
        }

        /// <summary>곡 폴더에서 BGM ogg 경로를 찾습니다. 없거나 읽지 못하면 null입니다.</summary>
        public static string ResolveBgmOggPath(string songDir, bool includeSubdirectories = true)
        {
            try
            {
                if (string.IsNullOrEmpty(songDir))
                {
                    return null;
                }

                string cacheKey = includeSubdirectories ? songDir : songDir + "|top";
                long now = Environment.TickCount64;
                bool hasFreshHit = false;
                (string path, long tickMs, long dirWriteTicks) hit;
                lock (ResolveCache)
                {
                    hasFreshHit = ResolveCache.TryGetValue(cacheKey, out hit)
                        && now - hit.tickMs < CacheTtlMs;
                }

                // 양수 캐시 히트는 락 밖에서 File.Exists 1회만 확인하고 즉시 반환합니다(Directory.Exists/GetLastWriteTimeUtc 생략).
                if (hasFreshHit && hit.path != null)
                {
                    if (File.Exists(hit.path)) return hit.path;
                }

                if (!Directory.Exists(songDir))
                {
                    lock (ResolveCache) ResolveCache.Remove(cacheKey);
                    return null;
                }

                long dirWriteTicks = Directory.GetLastWriteTimeUtc(songDir).Ticks;
                if (hasFreshHit && hit.path == null && hit.dirWriteTicks == dirWriteTicks)
                {
                    return null;
                }

                SearchOption searchOption = includeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                string[] oggFiles = Directory.GetFiles(songDir, "*.ogg", searchOption);
                if (oggFiles.Length == 0)
                {
                    lock (ResolveCache) ResolveCache[cacheKey] = (null, now, dirWriteTicks);
                    return null;
                }

                string[] txtFiles = Directory.GetFiles(songDir, "*.txt", searchOption);
                string picked = PickBgmOgg(oggFiles, txtFiles);
                lock (ResolveCache) ResolveCache[cacheKey] = (picked, now, dirWriteTicks);
                return picked;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[SongAudioFiles] ogg 탐색 실패: folder={songDir}, {ex}");
                return null;
            }
        }

        /// <summary>
        /// 후보 목록에서 BGM ogg를 고릅니다(파일 시스템을 건드리지 않는 순수 규칙).
        /// 넘겨받은 배열은 수정하지 않습니다.
        /// </summary>
        public static string PickBgmOgg(string[] oggFiles, string[] txtFiles)
        {
            if (oggFiles == null || oggFiles.Length == 0)
            {
                return null;
            }

            string[] sortedOgg = SortedCopy(oggFiles);
            string[] oggStems = new string[sortedOgg.Length];
            for (int i = 0; i < sortedOgg.Length; i++)
            {
                oggStems[i] = FileNameWithoutExt(sortedOgg[i]);
            }

            if (txtFiles != null && txtFiles.Length > 0)
            {
                foreach (string txtFile in SortedCopy(txtFiles))
                {
                    string stem = FileNameWithoutExt(txtFile);
                    for (int i = 0; i < sortedOgg.Length; i++)
                    {
                        if (string.Equals(oggStems[i], stem, StringComparison.OrdinalIgnoreCase))
                        {
                            return sortedOgg[i];
                        }
                    }
                }
            }

            for (int i = 0; i < sortedOgg.Length; i++)
            {
                string stem = oggStems[i];
                foreach (string keyword in BgmKeywords)
                {
                    if (stem.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return sortedOgg[i];
                    }
                }
            }

            return sortedOgg[0];
        }

        private static string FileNameWithoutExt(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            int sep = path.LastIndexOfAny(PathSeparators);
            string fileName = sep >= 0 ? path.Substring(sep + 1) : path;
            return Path.GetFileNameWithoutExtension(fileName);
        }

        private static string[] SortedCopy(string[] source)
        {
            var copy = (string[])source.Clone();
            Array.Sort(copy, StringComparer.OrdinalIgnoreCase);
            return copy;
        }
    }
}
