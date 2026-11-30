using System.Text;

namespace muse_dash_2_test.LogicTests
{
    // AtomicFile 검증. 저장이 끝나면 새 내용만 남고 임시 파일이 없어야 하며,
    // 임시 쓰기가 실패하면 옛 파일이 그대로 남아야 합니다(기록 파일이 잘리지 않게 하려고 넣은 헬퍼입니다).
    public static class AtomicFileTests
    {
        public static void WriteAllText_CreatesNewFileWithoutTempLeftover()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "record.json");

                AtomicFile.WriteAllText(path, "{\"score\": 1}", Encoding.UTF8);

                Assert.Equal("{\"score\": 1}", File.ReadAllText(path, Encoding.UTF8));
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length, "임시 파일이 남으면 안 됩니다.");
            });
        }

        public static void WriteAllText_ReplacesLongerExistingContent()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "record.json");
                File.WriteAllText(path, "old contents that are much longer than the new one", Encoding.UTF8);

                AtomicFile.WriteAllText(path, "new", Encoding.UTF8);

                Assert.Equal("new", File.ReadAllText(path, Encoding.UTF8));
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length, "임시 파일이 남으면 안 됩니다.");
            });
        }

        public static void WriteAllText_KeepsOldFileWhenTempWriteFails()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "record.json");
                File.WriteAllText(path, "old", Encoding.UTF8);
                // 대상 파일을 읽기 전용으로 만들어 교체 단계가 실패하게 합니다. 원본은 건드려지면 안 됩니다.
                File.SetAttributes(path, FileAttributes.ReadOnly);

                bool threw = false;
                try
                {
                    AtomicFile.WriteAllText(path, "new", Encoding.UTF8);
                }
                catch (Exception)
                {
                    threw = true;
                }
                finally
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }

                Assert.True(threw, "임시 쓰기/교체가 실패하면 예외가 호출자에게 전달돼야 합니다.");
                Assert.Equal("old", File.ReadAllText(path, Encoding.UTF8));
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length, "실패 후에도 임시 파일이 남으면 안 됩니다.");
            });
        }

        public static void WriteAllText_ConcurrentWritesLeaveValidContentAndNoTempLeftover()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "concurrent.json");
                var expectedSet = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < 16; i++)
                {
                    expectedSet.Add($"{{\"seq\":{i},\"payload\":\"{new string((char)('a' + (i % 26)), 64)}\"}}");
                }

                Parallel.For(0, 16, i =>
                {
                    string payload = $"{{\"seq\":{i},\"payload\":\"{new string((char)('a' + (i % 26)), 64)}\"}}";
                    for (int attempt = 0; attempt < 15; attempt++)
                    {
                        try
                        {
                            AtomicFile.WriteAllText(path, payload, Encoding.UTF8);
                            break;
                        }
                        catch (Exception ex) when (attempt < 14 && (ex is IOException || ex is UnauthorizedAccessException))
                        {
                            Thread.Sleep(5);
                        }
                    }
                });

                string actual = File.ReadAllText(path, Encoding.UTF8);
                Assert.True(expectedSet.Contains(actual), $"잘리거나 섞인 내용이 남았습니다: {actual}");
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length, "동시 쓰기 후 임시 파일이 남으면 안 됩니다.");
            });
        }

        private static void WithTempDir(Action<string> body)
        {
            string dir = Path.Combine(Path.GetTempPath(), "atomicfile-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                body(dir);
            }
            finally
            {
                try
                {
                    Directory.Delete(dir, recursive: true);
                }
                catch (IOException)
                {
                    // 테스트 임시 폴더 정리 실패는 결과에 영향을 주지 않습니다.
                }
            }
        }
    }
}
