using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace muse_dash_2_test
{
    public sealed class CustomQuizQuestion
    {
        public string Id { get; set; }
        public string Question { get; set; }
        public string RightAnswer { get; set; }
        public string WrongAnswer { get; set; }
    }

    /// <summary>
    /// 2025 만우절 퀴즈 배틀(<c>84-0</c> 숙주) 활성화 판정 및 곡 폴더 내 커스텀 문항 파일(<c>questions.txt</c>/<c>quiz.txt</c>) 파서.
    /// </summary>
    public static class CustomQuizQuestionParser
    {
        public const string FoolQaActHostUid = "84-0";

        public static readonly string[] QuestionFileNames = { "questions.txt", "quiz.txt" };

        /// <summary>
        /// 현재 곡이 가상 곡(<c>1999-N</c>)이고 실제 복제 숙주 또는 manifest 지정 숙주가 <c>84-0</c>이면 true를 반환합니다.
        /// </summary>
        public static bool ShouldEnableFoolQaActForHost(string activeUid, string resolvedHostUid, string manifestHostUid)
        {
            if (!CustomContentIds.IsVirtualSong(activeUid))
            {
                return false;
            }

            return string.Equals(resolvedHostUid?.Trim(), FoolQaActHostUid, StringComparison.Ordinal)
                || string.Equals(manifestHostUid?.Trim(), FoolQaActHostUid, StringComparison.Ordinal);
        }

        /// <summary>
        /// <c>질문 | 정답 | 오답</c> 형식의 텍스트를 파싱해 유효한 커스텀 퀴즈 목록을 반환합니다.
        /// 빈 줄과 <c>#</c> 또는 <c>//</c>로 시작하는 주석 줄은 무시합니다.
        /// </summary>
        public static List<CustomQuizQuestion> ParseLines(string content)
            => ParseLines(content, out _);

        /// <summary>
        /// <c>질문 | 정답 | 오답</c> 형식의 텍스트를 파싱하고 형식 오류로 건너뛴 줄 수를 함께 보고합니다.
        /// </summary>
        public static List<CustomQuizQuestion> ParseLines(string content, out int skippedLineCount)
        {
            skippedLineCount = 0;
            var result = new List<CustomQuizQuestion>();
            if (string.IsNullOrWhiteSpace(content))
            {
                return result;
            }

            string[] lines = content.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            int questionIndex = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                if (string.IsNullOrWhiteSpace(rawLine))
                {
                    continue;
                }

                string trimmed = rawLine.Trim();
                if (trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = trimmed.Split('|');
                if (parts.Length != 3)
                {
                    skippedLineCount++;
                    continue;
                }

                string question = parts[0].Trim();
                string rightAnswer = parts[1].Trim();
                string wrongAnswer = parts[2].Trim();
                if (question.Length == 0 || rightAnswer.Length == 0 || wrongAnswer.Length == 0)
                {
                    skippedLineCount++;
                    continue;
                }

                questionIndex++;
                result.Add(new CustomQuizQuestion
                {
                    Id = "custom_" + questionIndex.ToString(CultureInfo.InvariantCulture),
                    Question = question,
                    RightAnswer = rightAnswer,
                    WrongAnswer = wrongAnswer
                });
            }

            return result;
        }

        public static bool TryLoadFromSongDirectory(string songRootDirectory, out List<CustomQuizQuestion> questions, out string loadedPath)
            => TryLoadFromSongDirectory(songRootDirectory, out questions, out loadedPath, out _);

        public static bool TryLoadFromSongDirectory(
            string songRootDirectory,
            out List<CustomQuizQuestion> questions,
            out string loadedPath,
            out int skippedLineCount)
        {
            questions = null;
            loadedPath = null;
            skippedLineCount = 0;

            if (string.IsNullOrWhiteSpace(songRootDirectory) || !Directory.Exists(songRootDirectory))
            {
                return false;
            }

            for (int i = 0; i < QuestionFileNames.Length; i++)
            {
                string candidate = Path.Combine(songRootDirectory, QuestionFileNames[i]);
                if (!File.Exists(candidate))
                {
                    continue;
                }

                string text;
                try
                {
                    text = TextFileDecoder.ReadAllText(candidate, out _);
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[FoolQuiz] 커스텀 퀴즈 파일 읽기 실패({Path.GetFileName(candidate)}): {ex.Message}");
                    continue;
                }

                var parsed = ParseLines(text, out int skipped);
                if (parsed.Count > 0)
                {
                    questions = parsed;
                    loadedPath = candidate;
                    skippedLineCount = skipped;
                    return true;
                }

                if (loadedPath == null)
                {
                    loadedPath = candidate;
                    skippedLineCount = skipped;
                }
            }

            return false;
        }
    }
}
