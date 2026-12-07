using System;
using System.Collections.Generic;
using System.IO;

namespace muse_dash_2_test.LogicTests
{
    public static class FoolQuizAndGimmickTests
    {
        public static void BmsGimmickNotes_ContainsAll45OfficialEntries()
        {
            Assert.Equal(45, BmsGimmickNotes.All.Count);

            Assert.True(BmsGimmickNotes.TryLookup("000601", out var hideNote));
            Assert.Equal(12, hideNote.NoteType);
            Assert.Equal("1J", hideNote.IbmsId);
            Assert.Equal("000601", hideNote.DefaultPrefabName);
            Assert.False(hideNote.IsFlyingNote);
            Assert.Equal(0.0, hideNote.DefaultDt);

            Assert.True(BmsGimmickNotes.TryLookup("000602", out var showNote));
            Assert.Equal(13, showNote.NoteType);
            Assert.Equal("1K", showNote.IbmsId);

            Assert.True(BmsGimmickNotes.TryLookup("000701", out var hideScene));
            Assert.Equal(16, hideScene.NoteType);
            Assert.Equal("25", hideScene.IbmsId);

            Assert.True(BmsGimmickNotes.TryLookup("000702", out var showScene));
            Assert.Equal(17, showScene.NoteType);
            Assert.Equal("26", showScene.IbmsId);

            Assert.True(BmsGimmickNotes.TryLookup("001101", out var quizStart));
            Assert.Equal(50, quizStart.NoteType);
            Assert.Equal("40", quizStart.IbmsId);
            Assert.Equal("001101", quizStart.DefaultPrefabName);
            Assert.False(quizStart.IsFlyingNote);
            Assert.Equal(0.0, quizStart.DefaultDt);

            Assert.True(BmsGimmickNotes.TryLookup("001102", out var quizEnd));
            Assert.Equal(51, quizEnd.NoteType);
            Assert.Equal("41", quizEnd.IbmsId);
            Assert.Equal("001102_double_nor_1", quizEnd.DefaultPrefabName);
            Assert.True(quizEnd.IsFlyingNote);
            Assert.Equal(1.467, quizEnd.DefaultDt);
        }

        public static void BmsWavParser_ParsesGimmickTriggersWithoutBossCollision()
        {
            var hideNotes = BmsWavParser.ParseWavName(@"gimmick\000601_노트숨김.wav");
            Assert.NotNull(hideNotes);
            Assert.Equal(12, hideNotes.NoteType);
            Assert.Equal("000601", hideNotes.PrefabName);
            Assert.Equal(0.0, hideNotes.Dt);
            Assert.Equal("0", hideNotes.KeyAudio);
            Assert.True(string.IsNullOrEmpty(hideNotes.BossAction));

            var bossShow = BmsWavParser.ParseWavName("000604_boss_show.wav");
            Assert.NotNull(bossShow);
            Assert.Equal(15, bossShow.NoteType);
            Assert.Equal("000604", bossShow.PrefabName);
            Assert.Equal(0.0, bossShow.Dt);
            Assert.True(string.IsNullOrEmpty(bossShow.BossAction));

            var hideScene = BmsWavParser.ParseWavName("000701_hide.wav");
            Assert.NotNull(hideScene);
            Assert.Equal(16, hideScene.NoteType);
            Assert.Equal("000701", hideScene.PrefabName);
            Assert.Equal(0.0, hideScene.Dt);
            Assert.True(string.IsNullOrEmpty(hideScene.BossAction));

            var quizStart = BmsWavParser.ParseWavName("001101.wav");
            Assert.NotNull(quizStart);
            Assert.Equal(50, quizStart.NoteType);
            Assert.Equal("001101", quizStart.PrefabName);
            Assert.Equal(0.0, quizStart.Dt);
            Assert.Equal("0", quizStart.KeyAudio);
        }

        public static void BmsWavParser_ParsesQuizEndNoteAndKeepsExplicitDoublePrefab()
        {
            var defaultEnd = BmsWavParser.ParseWavName("001102.wav");
            Assert.NotNull(defaultEnd);
            Assert.Equal(51, defaultEnd.NoteType);
            Assert.Equal("001102_double_nor_1", defaultEnd.PrefabName);
            Assert.Equal(1.467, defaultEnd.Dt);
            Assert.Equal("0", defaultEnd.KeyAudio);

            var speed2End = BmsWavParser.ParseWavName("001102_double_nor_2_dt1.28.wav");
            Assert.NotNull(speed2End);
            Assert.Equal(51, speed2End.NoteType);
            Assert.Equal("001102_double_nor_2", speed2End.PrefabName);
            Assert.Equal(1.28, speed2End.Dt);
        }

        public static void BmsWavParser_PreservesBossProjectilesAndItemNotes()
        {
            var bossProj = BmsWavParser.ParseWavName("050601_boss.wav");
            Assert.NotNull(bossProj);
            Assert.Equal(1, bossProj.NoteType);
            Assert.Equal("boss_far_atk_1_R", bossProj.BossAction);

            var scene04Proj = BmsWavParser.ParseWavName("040701_boss.wav");
            Assert.NotNull(scene04Proj);
            Assert.Equal("boss_far_atk_2", scene04Proj.BossAction);

            var heart = BmsWavParser.ParseWavName("000201.wav");
            Assert.NotNull(heart);
            Assert.Equal(6, heart.NoteType);
            Assert.Equal(1, BmsDtTable.Speed(heart.Uid));

            var blue = BmsWavParser.ParseWavName("000302.wav");
            Assert.NotNull(blue);
            Assert.Equal(7, blue.NoteType);
            Assert.Equal(2, BmsDtTable.Speed(blue.Uid));
        }

        public static void BmsDtTableAndUidCode_HandleGimmicksSafely()
        {
            Assert.Equal(DtFamily.FixedEvent, BmsDtTable.Classify("000601", 12, null));
            Assert.Equal(DtFamily.FixedEvent, BmsDtTable.Classify("000701", 16, null));
            Assert.Equal(DtFamily.FixedEvent, BmsDtTable.Classify("001101", 50, null));
            Assert.Equal(DtFamily.None, BmsDtTable.Classify("001102", 51, null));

            Assert.Equal(0, BmsDtTable.Speed("000604"));
            Assert.Equal(0, BmsDtTable.Speed("001102"));
        }

        public static void CustomQuizQuestionParser_HostMatchingAndLineParsing()
        {
            Assert.True(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-1", "84-0", null));
            Assert.True(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-2", null, " 84-0 "));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-0", "84-0", null));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-1", "0-0", "0-0"));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("84-0", "84-0", "84-0"));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost(null, "84-0", "84-0"));

            string sample = @"
# 주석 줄
// 또 다른 주석

1 + 1은? | 2 | 3
  뮤즈대시 기본 캐릭터는?  |  린  |  브로  
형식오류줄
빈항목 | | 오답
";
            List<CustomQuizQuestion> parsed = CustomQuizQuestionParser.ParseLines(sample);
            Assert.Equal(2, parsed.Count);
            Assert.Equal("custom_1", parsed[0].Id);
            Assert.Equal("1 + 1은?", parsed[0].Question);
            Assert.Equal("2", parsed[0].RightAnswer);
            Assert.Equal("3", parsed[0].WrongAnswer);
            Assert.Equal("custom_2", parsed[1].Id);
            Assert.Equal("린", parsed[1].RightAnswer);
            Assert.Equal("브로", parsed[1].WrongAnswer);
        }

        public static void CustomQuizQuestionParser_TryLoadFromSongDirectory()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "md_quiz_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                Assert.False(CustomQuizQuestionParser.TryLoadFromSongDirectory(tempDir, out _, out _));

                string quizPath = Path.Combine(tempDir, "quiz.txt");
                File.WriteAllText(quizPath, "테스트 질문 | 정답A | 오답B");
                Assert.True(CustomQuizQuestionParser.TryLoadFromSongDirectory(tempDir, out var loaded, out string foundPath));
                Assert.Equal(1, loaded.Count);
                Assert.Equal(quizPath, foundPath);

                // questions.txt가 quiz.txt보다 우선
                string primaryPath = Path.Combine(tempDir, "questions.txt");
                File.WriteAllText(primaryPath, "우선 질문 | 맞음 | 틀림");
                Assert.True(CustomQuizQuestionParser.TryLoadFromSongDirectory(tempDir, out loaded, out foundPath));
                Assert.Equal(primaryPath, foundPath);
                Assert.Equal("우선 질문", loaded[0].Question);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir))
                    {
                        Directory.Delete(tempDir, recursive: true);
                    }
                }
                catch (IOException)
                {
                }
            }
        }

        public static void BmsGimmickNotes_TryLookup_HandlesNullBlankAndValidatesAllEntries()
        {
            Assert.False(BmsGimmickNotes.TryLookup(null, out _));
            Assert.False(BmsGimmickNotes.TryLookup("   ", out _));
            Assert.False(BmsGimmickNotes.TryLookup("999999", out _));

            Assert.True(BmsGimmickNotes.TryLookup("000501", out var autoEnable));
            Assert.Equal("2Y", autoEnable.IbmsId);

            foreach (var kv in BmsGimmickNotes.All)
            {
                var entry = kv.Value;
                Assert.Equal(kv.Key, entry.Uid);
                Assert.False(string.IsNullOrWhiteSpace(entry.Uid));
                Assert.True(entry.NoteType > 0, $"기믹 노트 '{entry.Uid}' NoteType invalid");
                Assert.False(string.IsNullOrWhiteSpace(entry.DefaultPrefabName));
            }
        }

        public static void BmsGimmickNotes_AllEntriesHavePositiveTypeAndUniqueIbmsId()
        {
            var seenIbms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in BmsGimmickNotes.All)
            {
                Assert.True(seenIbms.Add(kv.Value.IbmsId), $"중복 IbmsId: {kv.Value.IbmsId}");
            }
            Assert.Equal(45, seenIbms.Count);
        }

        public static void CustomQuizQuestionParser_HostMatchingRejectsInvalidOrMissingHost()
        {
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost(null, "84-0", "84-0"));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-1", "", ""));
            Assert.False(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-1", "83-0", "85-0"));
            Assert.True(CustomQuizQuestionParser.ShouldEnableFoolQaActForHost("1999-5", "84-0", "0-0"));
        }

        public static void CustomQuizQuestionParser_ParseLines_HandlesNullAndCommentOnlyInputs()
        {
            Assert.Equal(0, CustomQuizQuestionParser.ParseLines(null, out int nullSkipped).Count);
            Assert.Equal(0, nullSkipped);

            Assert.Equal(0, CustomQuizQuestionParser.ParseLines("# 주석\n// C-style\n   \n", out int commentSkipped).Count);
            Assert.Equal(0, commentSkipped);
        }

        public static void CustomQuizQuestionParser_ParseLines_CountsSkippedAndFallsBackOnEmptyQuestionsFile()
        {
            string mixed = "# comment\n\n질문1 | 답1 | 오답1\n파이프없음줄\n빈칸 | | 오답\n질문2 | 답2 | 오답2 | 추가설명\n";
            List<CustomQuizQuestion> parsed = CustomQuizQuestionParser.ParseLines(mixed, out int skipped);
            Assert.Equal(1, parsed.Count);
            Assert.Equal(3, skipped);
            Assert.Equal("질문1", parsed[0].Question);

            string tempDir = Path.Combine(Path.GetTempPath(), "md_quiz_fallback_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                // questions.txt에 유효 문항이 없으면 quiz.txt로 폴백해야 합니다.
                File.WriteAllText(Path.Combine(tempDir, "questions.txt"), "# 주석만 있고 유효 문항 없음\n잘못된형식\n");
                string quizPath = Path.Combine(tempDir, "quiz.txt");
                File.WriteAllText(quizPath, "폴백 질문 | 맞음 | 틀림\n");

                Assert.True(CustomQuizQuestionParser.TryLoadFromSongDirectory(tempDir, out var loaded, out string foundPath));
                Assert.Equal(quizPath, foundPath);
                Assert.Equal(1, loaded.Count);
                Assert.Equal("폴백 질문", loaded[0].Question);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
                catch (IOException) { }
            }
        }
    }
}
