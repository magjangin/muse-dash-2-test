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
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);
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
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);
            });
        }

        public static void WriteAllText_KeepsOldFileWhenWriteOrMoveFails()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "record.json");
                File.WriteAllText(path, "old", Encoding.UTF8);

                bool threw = false;
                if (OperatingSystem.IsWindows())
                {
                    // 대상 파일을 배타 잠금해 File.Move 단계가 실패하도록 유도합니다(고유 .tmp 사용 환경에서도 동작).
                    using (var lockStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        try
                        {
                            AtomicFile.WriteAllText(path, "new", Encoding.UTF8);
                        }
                        catch (Exception)
                        {
                            threw = true;
                        }
                    }
                    Assert.True(threw, "대상 교체가 실패하면 예외가 호출자에게 전달돼야 합니다.");
                }
                else
                {
                    // 비-Windows에서는 root 계정이 아닌 경우 디렉터리를 읽기 전용으로 잠가 임시 파일 생성을 차단합니다.
                    var prevMode = File.GetUnixFileMode(dir);
                    try
                    {
                        File.SetUnixFileMode(dir, UnixFileMode.UserRead | UnixFileMode.UserExecute);
                        try
                        {
                            AtomicFile.WriteAllText(path, "new", Encoding.UTF8);
                        }
                        catch (Exception)
                        {
                            threw = true;
                        }
                    }
                    finally
                    {
                        File.SetUnixFileMode(dir, prevMode);
                    }
                    if (!threw && Environment.UserName == "root")
                    {
                        return;
                    }
                    Assert.True(threw, "임시 쓰기가 실패하면 예외가 호출자에게 전달돼야 합니다.");
                }

                Assert.Equal("old", File.ReadAllText(path, Encoding.UTF8));
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);
            });
        }

        public static void ReadAllBytesShared_CanReadWhileFileIsOpenedWithReadWriteShare()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "shared_read.bin");
                byte[] expected = new byte[] { 0x01, 0x02, 0x03, 0x04 };
                File.WriteAllBytes(path, expected);

                // 외부 프로세스가 쓰기 가능한 공유 모드로 열고 있는 상황 시뮬레이션
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    byte[] read = AtomicFile.ReadAllBytesShared(path);
                    Assert.Equal(expected.Length, read.Length);
                    for (int i = 0; i < expected.Length; i++)
                    {
                        Assert.Equal(expected[i], read[i]);
                    }
                }
            });
        }

        public static void ReadAllTextShared_CanReadWhileFileIsOpenedWithReadWriteShare()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "shared_read.txt");
                string expected = "동시 접근 테스트 텍스트 1234";
                File.WriteAllText(path, expected, Encoding.UTF8);

                using (var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    string read = AtomicFile.ReadAllTextShared(path, Encoding.UTF8);
                    Assert.Equal(expected, read);
                }
            });
        }

        public static void ReadAllBytesShared_ReadsContentEvenWhenFileGrowsWhileOpen()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "growing.bin");
                using (var writer = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    byte[] part1 = new byte[16];
                    for (int i = 0; i < part1.Length; i++) part1[i] = (byte)(i + 1);
                    writer.Write(part1, 0, part1.Length);
                    writer.Flush();

                    byte[] part2 = new byte[20000];
                    for (int i = 0; i < part2.Length; i++) part2[i] = (byte)(i % 251);
                    writer.Write(part2, 0, part2.Length);
                    writer.Flush();

                    byte[] read = AtomicFile.ReadAllBytesShared(path);
                    Assert.Equal(part1.Length + part2.Length, read.Length);
                    Assert.Equal(part1[0], read[0]);
                    Assert.Equal(part2[^1], read[^1]);
                }
            });
        }

        public static void WriteAllBytes_CreatesAndReplacesWithoutTempLeftover()
        {
            WithTempDir(dir =>
            {
                string path = Path.Combine(dir, "binary.dat");
                byte[] first = new byte[] { 10, 20, 30, 40, 50 };
                AtomicFile.WriteAllBytes(path, first);

                Assert.Equal(first.Length, File.ReadAllBytes(path).Length);
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);

                byte[] second = new byte[] { 99, 88 };
                AtomicFile.WriteAllBytes(path, second);

                byte[] actual = File.ReadAllBytes(path);
                Assert.Equal(2, actual.Length);
                Assert.Equal((byte)99, actual[0]);
                Assert.Equal((byte)88, actual[1]);
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);
            });
        }

        public static void CopyAtomicShared_CopiesWhileSourceOpenedWithReadWriteShare()
        {
            WithTempDir(dir =>
            {
                string src = Path.Combine(dir, "src.json");
                string dst = Path.Combine(dir, "dst.json");
                File.WriteAllText(src, "{\"score\": 777}", Encoding.UTF8);

                using (var fs = new FileStream(src, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    AtomicFile.CopyAtomicShared(src, dst, overwrite: true);
                }

                Assert.Equal("{\"score\": 777}", File.ReadAllText(dst, Encoding.UTF8));
                Assert.Equal(0, Directory.GetFiles(dir, "*.tmp").Length);
            });
        }

        public static void CopyAtomicShared_RespectsOverwriteFalse()
        {
            WithTempDir(dir =>
            {
                string src = Path.Combine(dir, "src.json");
                string dst = Path.Combine(dir, "dst.json.bak");
                File.WriteAllText(src, "new-data", Encoding.UTF8);
                File.WriteAllText(dst, "original-backup", Encoding.UTF8);

                AtomicFile.CopyAtomicShared(src, dst, overwrite: false);

                Assert.Equal("original-backup", File.ReadAllText(dst, Encoding.UTF8));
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
