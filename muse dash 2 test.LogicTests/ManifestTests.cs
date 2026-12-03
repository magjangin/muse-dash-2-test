
namespace muse_dash_2_test.LogicTests
{
    internal static class ManifestTests
    {
        public static void FirstSeparatorPreservesAllRemainingSeparators()
        {
            foreach (string separator in new[] { "=", ":", "：" })
            {
                Assert.True(HwaManifestLoader.TryParseManifestLine($"곡제목 {separator} Re:Zero：A=B // 주석", out var key, out var value));
                Assert.Equal("곡제목", key);
                Assert.Equal("Re:Zero：A=B", value);
            }
        }

        public static void CustomTitleAliasesPreserveHostSong()
        {
            foreach (string alias in new[] { "커스텀 곡 이름", "커스텀 곡명", "custom song name", "커스텀 곡제목", "custom title" })
            {
                var manifest = new HwaManifest();
                HwaManifestLoader.ApplyManifestValue(manifest, "가져올곡", "원본");
                Assert.True(HwaManifestLoader.TryParseManifestLine($"{alias} = Re:Zero", out var key, out var value));
                HwaManifestLoader.ApplyManifestValue(manifest, key, value);
                Assert.Equal("원본", manifest.Title);
                Assert.Equal("Re:Zero", manifest.CustomTitle);
            }
        }

        public static void CustomArtistAliasesPreserveHostArtist()
        {
            foreach (string alias in new[] { "커스텀 곡 아티스트", "커스텀 아티스트", "custom artist", "custom song artist" })
            {
                var manifest = new HwaManifest();
                HwaManifestLoader.ApplyManifestValue(manifest, "아티스트", "원본 아티스트");
                Assert.True(HwaManifestLoader.TryParseManifestLine($"{alias} = 커스텀 작곡가", out var key, out var value));
                HwaManifestLoader.ApplyManifestValue(manifest, key, value);
                Assert.Equal("원본 아티스트", manifest.Artist);
                Assert.Equal("커스텀 작곡가", manifest.CustomArtist);
            }
        }

        public static void ChristmasSceneOptionParsesWithoutStealingOtherKeys()
        {
            foreach (string alias in new[] { "크리스마스 배경", "크리스마스", "크리스마스 활성화", "christmas scene", "xmas" })
            {
                var manifest = new HwaManifest();
                Assert.True(HwaManifestLoader.TryParseManifestLine($"{alias} = 활성화", out var key, out var value));
                HwaManifestLoader.ApplyManifestValue(manifest, key, value);
                Assert.Equal(true, manifest.ChristmasScene);
                Assert.Equal(null, manifest.Scene);
            }

            // 실제 사용 중인 info.txt 줄(2026-11-11): 값이 true여도 켜집니다. 노트 스킨도 이 값으로 곡을 고릅니다.
            var userLine = new HwaManifest();
            Assert.True(HwaManifestLoader.TryParseManifestLine("크리스마스 활성화 = true", out var userKey, out var userValue));
            HwaManifestLoader.ApplyManifestValue(userLine, userKey, userValue);
            Assert.Equal(true, userLine.ChristmasScene);

            var off = new HwaManifest();
            HwaManifestLoader.ApplyManifestValue(off, "크리스마스 배경", "비활성화");
            Assert.Equal(false, off.ChristmasScene);

            var other = new HwaManifest();
            HwaManifestLoader.ApplyManifestValue(other, "씬번호", "5");
            HwaManifestLoader.ApplyManifestValue(other, "커스텀 곡 고스트 노트 보이기", "활성화");
            Assert.Equal(null, other.ChristmasScene);
            Assert.Equal(5, other.Scene);
        }

        public static void CommentsAndInvalidLinesRemainIgnored()
        {
            foreach (string line in new[] { "", "// offset: 1", "제목", "= 값", "offset=" })
                Assert.False(HwaManifestLoader.TryParseManifestLine(line, out _, out _));
            Assert.True(HwaManifestLoader.TryParseManifestLine("곡제목 = https://example.com/a:b", out _, out var value));
            Assert.Equal("https://example.com/a:b", value);
        }

        public static void LoadHwaManifest_PrefersInfoTxtAndRequiresHostIdentity()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "md2_manifest_test_" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tempDir);
            try
            {
                // 핵심 숙주 키(가져올곡/곡제목/아티스트)가 모두 비어 있으면 null
                string infoPath = System.IO.Path.Combine(tempDir, "info.txt");
                System.IO.File.WriteAllText(infoPath, "커스텀곡제목 = 테스트\n씬번호 = 5\n");
                Assert.Null(HwaManifestLoader.LoadHwaManifest(tempDir));

                // info.txt가 info1.txt(및 하위 폴더 txt)보다 우선이며, uid와 가져올곡(Title) 매핑 확인
                string info1Path = System.IO.Path.Combine(tempDir, "info1.txt");
                System.IO.File.WriteAllText(info1Path, "uid = 0-1\n가져올곡 = 차순위숙주\n커스텀곡제목 = 차순위\n");
                System.IO.File.WriteAllText(infoPath, "uid = 0-0\n가져올곡 = 최우선숙주\n커스텀곡제목 = 최우선\n");

                var loaded = HwaManifestLoader.LoadHwaManifest(tempDir);
                Assert.NotNull(loaded);
                Assert.Equal("0-0", loaded.Uid);
                Assert.Equal("최우선숙주", loaded.Title);
                Assert.Equal("최우선", loaded.CustomTitle);
            }
            finally
            {
                try { if (System.IO.Directory.Exists(tempDir)) System.IO.Directory.Delete(tempDir, true); }
                catch (System.IO.IOException) { }
            }
        }

        public static void LoadHwaManifest_PrefersRootOverAlphabeticallyEarlierSubfolderAndParsesCustomArtistAndRejectsNonFinite()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "md2_manifest_depth_" + System.Guid.NewGuid().ToString("N"));
            string subDir = System.IO.Path.Combine(tempDir, "a_backup");
            System.IO.Directory.CreateDirectory(subDir);
            try
            {
                // 하위 폴더(a_backup/info.txt)가 알파벳순으로 앞서도 루트 info.txt가 우선 선택돼야 합니다.
                System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "info.txt"), "uid = 0-1\n가져올곡 = 백업곡\n");
                System.IO.File.WriteAllText(System.IO.Path.Combine(tempDir, "info.txt"),
                    "uid = 0-2\n가져올곡 = 루트곡\n커스텀 곡 아티스트 = 테스트아티스트\ndelay = NaN\noffset = Infinity\n");

                var loaded = HwaManifestLoader.LoadHwaManifest(tempDir);
                Assert.NotNull(loaded);
                Assert.Equal("0-2", loaded.Uid);
                Assert.Equal("루트곡", loaded.Title);
                Assert.Equal("테스트아티스트", loaded.CustomArtist);
                Assert.Null(loaded.Delay);
                Assert.Null(loaded.Offset);
            }
            finally
            {
                try { if (System.IO.Directory.Exists(tempDir)) System.IO.Directory.Delete(tempDir, true); }
                catch (System.IO.IOException) { }
            }
        }
    }
}
