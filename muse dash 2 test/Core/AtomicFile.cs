using System;
using System.IO;
using System.Text;

namespace muse_dash_2_test
{
    /// <summary>
    /// 사용자 데이터 파일(기록, 설정, 플래그)을 안전하게 덮어씁니다.
    ///
    /// <para><c>File.WriteAllText</c>는 파일을 여는 순간 내용을 비우므로, 쓰는 도중 게임이 죽으면
    /// 파일이 빈 상태나 잘린 상태로 남습니다. 그래서 같은 폴더의 임시 파일에 먼저 다 쓰고,
    /// 끝난 뒤에 이름을 바꿔 덮어씁니다. 이름 바꾸기는 같은 볼륨 안에서 한 번에 끝나므로,
    /// 읽는 쪽은 옛 내용이나 새 내용 중 하나만 보게 됩니다.</para>
    /// </summary>
    public static class AtomicFile
    {
        public static void WriteAllText(string path, string contents, Encoding encoding)
        {
            string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(tempPath, contents, encoding);
                MoveReplace(tempPath, path);
            }
            finally
            {
                // 성공하면 임시 파일은 이미 이름이 바뀌어 없습니다. 실패했을 때만 남은 찌꺼기를 지웁니다.
                // 찌꺼기 삭제 실패(일시적 파일 잠금 등)가 원래의 예외를 덮어쓰지 않도록 격리합니다.
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                }
            }
        }

        public static void WriteAllBytes(string path, byte[] bytes)
        {
            string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllBytes(tempPath, bytes);
                MoveReplace(tempPath, path);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                }
            }
        }

        /// <summary>바꿔 끼우기가 잠깐 막혔을 때 다시 시도하는 횟수입니다(첫 시도 포함).</summary>
        private const int MoveAttempts = 3;
        private const int MoveRetryDelayMs = 20;

        /// <summary>
        /// 임시 파일로 대상을 덮어씁니다. 백신·클라우드 동기화·인덱서가 대상 파일을 삭제 공유 없이 잠깐 열고 있으면
        /// 이름 바꾸기가 공유 위반(<see cref="IOException"/>)이나 <see cref="UnauthorizedAccessException"/>으로 한 번 실패합니다.
        /// 짧게 두 번 더 시도하고, 그래도 안 되면 원래 예외를 그대로 던집니다(호출자가 기록 저장 실패를 로그로 남김).
        /// 대기는 최대 40ms라 결과 화면 저장 시점에도 체감 끊김이 없습니다.
        /// </summary>
        private static void MoveReplace(string tempPath, string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Move(tempPath, path, overwrite: true);
                    return;
                }
                catch (Exception ex) when (attempt < MoveAttempts && (ex is IOException || ex is UnauthorizedAccessException) && File.Exists(tempPath))
                {
                    System.Threading.Thread.Sleep(MoveRetryDelayMs);
                }
            }
        }

        /// <summary>
        /// 원본을 공유 읽기 모드(<see cref="SharedReadMode"/>)로 읽어 대상 경로에 원자적으로 복사합니다.
        /// 외부 에디터나 동기화 툴이 원본을 쓰기 공유로 열고 있어도 복사할 수 있고, 쓰기 도중 크래시가 나도 잘린 대상 파일이 남지 않습니다.
        /// </summary>
        public static void CopyAtomicShared(string sourcePath, string destinationPath, bool overwrite = true)
        {
            if (!overwrite && File.Exists(destinationPath)) return;
            byte[] bytes = ReadAllBytesShared(sourcePath);
            if (!overwrite && File.Exists(destinationPath)) return;
            WriteAllBytes(destinationPath, bytes);
        }

        private const FileShare SharedReadMode = FileShare.ReadWrite | FileShare.Delete;

        /// <summary>
        /// 다른 프로세스(에디터, 클라우드 동기화, 백업, 원자적 이름 변경 저장기)가 파일을 열고 있어도 공유 위반 없이 안전하게 바이트를 읽습니다.
        /// 읽는 도중 다른 프로세스가 파일 끝에 데이터를 덧붙이더라도 초기 길이에 잘리지 않고 EOF까지 읽습니다.
        /// </summary>
        public static byte[] ReadAllBytesShared(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, SharedReadMode))
            {
                long length = fs.Length;
                if (length > int.MaxValue) throw new IOException($"파일 크기가 너무 큽니다: {path} ({length} bytes)");
                byte[] bytes = new byte[(int)length];
                int totalRead = 0;
                while (totalRead < bytes.Length)
                {
                    int read = fs.Read(bytes, totalRead, bytes.Length - totalRead);
                    if (read == 0) break;
                    totalRead += read;
                }

                if (totalRead < bytes.Length)
                {
                    System.Array.Resize(ref bytes, totalRead);
                    return bytes;
                }

                // 읽는 사이에 파일이 커졌는지 1바이트만 더 확인합니다(일반적인 고정 크기 파일은 여기서 즉시 EOF = -1).
                int extra = fs.ReadByte();
                if (extra < 0) return bytes;

                using (var ms = new MemoryStream(bytes.Length + 4096))
                {
                    ms.Write(bytes, 0, bytes.Length);
                    ms.WriteByte((byte)extra);
                    fs.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        /// <summary>
        /// 다른 프로세스가 파일을 열고 있어도 공유 위반 없이 안전하게 텍스트를 읽습니다.
        /// </summary>
        public static string ReadAllTextShared(string path, Encoding encoding = null)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, SharedReadMode))
            using (var reader = new StreamReader(fs, encoding ?? Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
