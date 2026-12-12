using System;
using System.Collections.Generic;

namespace muse_dash_2_test
{
    /// <summary>
    /// Muse Dash 6.7.0 공식 기믹·퀴즈 노트(<c>0005xx</c>~<c>0011xx</c>) 정의.
    /// </summary>
    public readonly struct OfficialGimmickNoteInfo
    {
        public OfficialGimmickNoteInfo(string uid, int noteType, string ibmsId, string defaultPrefabName, bool isFlyingNote, double defaultDt)
        {
            Uid = uid;
            NoteType = noteType;
            IbmsId = ibmsId;
            DefaultPrefabName = defaultPrefabName;
            IsFlyingNote = isFlyingNote;
            DefaultDt = defaultDt;
        }

        public string Uid { get; }
        public int NoteType { get; }
        public string IbmsId { get; }
        public string DefaultPrefabName { get; }
        public bool IsFlyingNote { get; }
        public double DefaultDt { get; }
    }

    /// <summary>
    /// 게임 공식 <c>notedata</c> 번들에서 실측한 45개 기믹·퀴즈 노트 UID 테이블 및 판정 헬퍼.
    /// </summary>
    public static class BmsGimmickNotes
    {
        // museyao_map2 실측 dt (001102). 001101 및 나머지 연출 트리거는 dt=0.0.
        public const double QuizAnswerDefaultDt = 1.467;

        private static readonly Dictionary<string, OfficialGimmickNoteInfo> Registry = BuildRegistry();

        public static IReadOnlyDictionary<string, OfficialGimmickNoteInfo> All => Registry;

        public static bool TryLookup(string uid, out OfficialGimmickNoteInfo info)
        {
            if (string.IsNullOrEmpty(uid))
            {
                info = default;
                return false;
            }

            return Registry.TryGetValue(uid, out info);
        }

        public static bool IsTriggerUid(string uid) => TryLookup(uid, out var info) && !info.IsFlyingNote;

        /// <summary>물음표/퀴즈 기믹 노트(<c>001101</c>=50, <c>001102</c>=51)인지 판별합니다.</summary>
        public static bool IsQuizGimmickNote(int noteType, string uid)
            => noteType == 50
            || noteType == 51
            || string.Equals(uid, "001101", StringComparison.Ordinal)
            || string.Equals(uid, "001102", StringComparison.Ordinal);

        /// <summary>자동 타격 기믹 노트(<c>000501</c>=10, <c>000502</c>=11)인지 판별합니다.</summary>
        public static bool IsAutoPlayGimmickNote(int noteType, string uid)
            => noteType == 10
            || noteType == 11
            || string.Equals(uid, "000501", StringComparison.Ordinal)
            || string.Equals(uid, "000502", StringComparison.Ordinal);

        /// <summary>
        /// 공식 곡 차트에 퀴즈/물음표 기믹이나 자동 타격 기믹이 포함되어 <c>config.txt</c> 플레이 보조 설정을
        /// 무시하고 공식 기믹을 따라야 하는지 판별합니다. 커스텀 곡(<paramref name="isCustomSong"/>=true)은
        /// 공식 기믹 강제 우회를 적용하지 않고 해당 곡 폴더의 로직을 따릅니다.
        /// </summary>
        public static bool RequiresConfigOverride(bool isCustomSong, bool isFoolQaSong, bool hasQuizNotes, bool hasAutoPlayGimmickNotes)
            => !isCustomSong && (isFoolQaSong || hasQuizNotes || hasAutoPlayGimmickNotes);

        /// <summary>차트 기믹 우선 적용 시 로그에 표시할 사유 문자열을 만듭니다.</summary>
        public static string DescribeOverrideReason(bool isFoolQaSong, bool hasQuizNotes, bool hasAutoPlayGimmickNotes)
        {
            bool quiz = isFoolQaSong || hasQuizNotes;
            if (quiz && hasAutoPlayGimmickNotes) return "물음표/퀴즈 + 자동 타격 기믹";
            if (quiz) return "물음표/퀴즈 기믹";
            if (hasAutoPlayGimmickNotes) return "자동 타격(000501/000502) 기믹";
            return string.Empty;
        }

        /// <summary>
        /// <c>00</c> 씬 접두사 중 끝 2자리(<c>yy</c>)가 레인·속도 코드가 아닌 UID인지 판단합니다.
        /// (<c>0004yy</c> 씬 전환 및 <c>0005xx</c>~<c>0011xx</c> 공식 기믹/퀴즈 노트만 해당, <c>0002</c>/<c>0003</c> 제외)
        /// </summary>
        public static bool IsNoLaneSpeedZeroPrefixUid(string uid)
        {
            if (uid == null || uid.Length < 6)
            {
                return false;
            }

            if (uid[0] != '0' || uid[1] != '0')
            {
                return false;
            }

            uint x0 = (uint)(uid[2] - '0');
            uint x1 = (uint)(uid[3] - '0');
            if (x0 > 9 || x1 > 9)
            {
                return false;
            }

            int xx = (int)(x0 * 10 + x1);
            return xx >= 4 && xx <= 11;
        }

        private static Dictionary<string, OfficialGimmickNoteInfo> BuildRegistry()
        {
            var dict = new Dictionary<string, OfficialGimmickNoteInfo>(45, StringComparer.Ordinal);

            void AddTrigger(string uid, int noteType, string ibmsId)
                => dict.Add(uid, new OfficialGimmickNoteInfo(uid, noteType, ibmsId, uid, isFlyingNote: false, defaultDt: 0.0));

            // 자동 타격 on/off
            AddTrigger("000501", 10, "2Y");
            AddTrigger("000502", 11, "2Z");

            // 노트·보스 숨김/복현
            AddTrigger("000601", 12, "1J");
            AddTrigger("000602", 13, "1K");
            AddTrigger("000603", 14, "1L");
            AddTrigger("000604", 15, "1M");

            // 배경(게임 씬) 숨김/복현
            AddTrigger("000701", 16, "25");
            AddTrigger("000702", 17, "26");

            // 화면 이펙트 (000800~000813)
            AddTrigger("000800", 18, "27");
            AddTrigger("000801", 19, "28");
            AddTrigger("000802", 20, "29");
            AddTrigger("000803", 21, "2A");
            AddTrigger("000804", 22, "2B");
            AddTrigger("000805", 23, "2C");
            AddTrigger("000806", 24, "2D");
            AddTrigger("000807", 25, "2E");
            AddTrigger("000808", 26, "2F");
            AddTrigger("000809", 27, "2G");
            AddTrigger("000810", 28, "2H");
            AddTrigger("000811", 29, "2I");
            AddTrigger("000812", 30, "2J");
            AddTrigger("000813", 31, "2K");

            // 정지(Note/배경 Stasis, 000901~000904 모두 type=32)
            AddTrigger("000901", 32, "2L");
            AddTrigger("000902", 32, "2M");
            AddTrigger("000903", 32, "2N");
            AddTrigger("000904", 32, "2O");

            // 필터·스피드라인·플래시 컬러 (001001~001017)
            AddTrigger("001001", 33, "2P");
            AddTrigger("001002", 34, "2Q");
            AddTrigger("001003", 35, "2R");
            AddTrigger("001004", 36, "2S");
            AddTrigger("001005", 37, "2T");
            AddTrigger("001006", 38, "2U");
            AddTrigger("001007", 39, "2V");
            AddTrigger("001008", 40, "CM");
            AddTrigger("001009", 41, "CN");
            AddTrigger("001010", 42, "CO");
            AddTrigger("001011", 43, "CP");
            AddTrigger("001012", 44, "CQ");
            AddTrigger("001013", 45, "CR");
            AddTrigger("001014", 46, "CS");
            AddTrigger("001015", 47, "CT");
            AddTrigger("001016", 48, "2W");
            AddTrigger("001017", 49, "2X");

            // 2025 만우절 퀴즈 배틀 (001101 시작 트리거, 001102 비행 답변 노트)
            AddTrigger("001101", 50, "40");
            dict.Add("001102", new OfficialGimmickNoteInfo("001102", 51, "41", "001102_double_nor_1", isFlyingNote: true, defaultDt: QuizAnswerDefaultDt));

            return dict;
        }
    }
}
