using System.Collections.Generic;
using System.IO;

namespace muse_dash_2_test.LogicTests
{
    // SkinFolderRules 검증.
    // 폴더를 잘못 고르면 스킨이 조용히 원본으로 돌아가거나(새 배치를 못 찾음), 옛 배치로 만든 스킨이 업데이트 뒤 사라집니다.
    public static class SkinFolderRulesTests
    {
        private static readonly string Root = Path.Combine("game", "skin test");

        public static void KindFolders_AreCharacterAndNote()
        {
            Assert.Equal(Path.Combine(Root, "character"), SkinFolderRules.KindDirectory(Root, SkinKind.Character));
            Assert.Equal(Path.Combine(Root, "note"), SkinFolderRules.KindDirectory(Root, SkinKind.Note));
        }

        public static void Resolve_PrefersNewLayoutWhenSetExists()
        {
            var files = new HashSet<string>
            {
                Path.Combine(Root, "note", "0411_road", "0411_road.json"),
                Path.Combine(Root, "0411_road", "0411_road.json"),
            };

            string dir = SkinFolderRules.ResolveSetDirectory(Root, SkinKind.Note, "0411_road", files.Contains, out bool legacy);

            Assert.Equal(Path.Combine(Root, "note", "0411_road"), dir);
            Assert.False(legacy);
        }

        public static void Resolve_FallsBackToLegacyFlatLayout()
        {
            var files = new HashSet<string> { Path.Combine(Root, "char_3_black", "char_3_black.json") };

            string dir = SkinFolderRules.ResolveSetDirectory(Root, SkinKind.Character, "char_3_black", files.Contains, out bool legacy);

            Assert.Equal(Path.Combine(Root, "char_3_black"), dir);
            Assert.True(legacy);
        }

        public static void Resolve_PointsAtNewLayoutWhenNothingExists()
        {
            string dir = SkinFolderRules.ResolveSetDirectory(Root, SkinKind.Character, "char_1_rock", _ => false, out bool legacy);

            Assert.Equal(Path.Combine(Root, "character", "char_1_rock"), dir);
            Assert.False(legacy);
        }

        public static void Resolve_DoesNotCrossKinds()
        {
            // 노트 세트가 character/에 잘못 들어가 있어도 노트로 읽지 않습니다.
            var files = new HashSet<string> { Path.Combine(Root, "character", "0411_road", "0411_road.json") };

            string dir = SkinFolderRules.ResolveSetDirectory(Root, SkinKind.Note, "0411_road", files.Contains, out bool legacy);

            Assert.Equal(Path.Combine(Root, "note", "0411_road"), dir);
            Assert.False(legacy);
        }

        public static void CharacterRole_SeparatesGhostFromMain()
        {
            // 분신은 전용 셰이더 머티리얼로 그려집니다. 본체와 같은 캐시 키를 쓰면 한쪽 머티리얼로 두 오브젝트가 그려집니다
            // (2026-11-20: 분신이 본체처럼 불투명하게 나옴).
            Assert.Equal(SkinFolderRules.GhostRole, SkinFolderRules.CharacterRole("black_girl_battle_ghost(Clone)"));
            Assert.Equal(SkinFolderRules.MainRole, SkinFolderRules.CharacterRole("black_girl_battle(Clone)"));
            Assert.Equal(SkinFolderRules.MainRole, SkinFolderRules.CharacterRole("rampage_girl_battle_shadow(Clone)"));
            Assert.Equal(SkinFolderRules.MainRole, SkinFolderRules.CharacterRole(null));
        }

        public static void CharacterCacheKey_WithoutVariant_UsesBaseAndRole()
        {
            Assert.Equal("char_1_rampage|main", SkinFolderRules.CharacterCacheKey("char_1_rampage", "main"));
            Assert.Equal("char_1_rampage|main", SkinFolderRules.CharacterCacheKey("char_1_rampage", "main", null));
            Assert.Equal("char_1_rampage|ghost", SkinFolderRules.CharacterCacheKey("char_1_rampage", "ghost", ""));
            Assert.Equal("char_1_rampage|ghost", SkinFolderRules.CharacterCacheKey("char_1_rampage", "ghost", "   "));
        }

        public static void CharacterCacheKey_WithVariant_SeparatesTouhouBlackFromNormal()
        {
            string normal = SkinFolderRules.CharacterCacheKey("char_1_rampage", "ghost");
            string touhouBlack = SkinFolderRules.CharacterCacheKey(
                "char_1_rampage",
                "ghost",
                "  char_1_rampage_ghost_Material_touhou_black  ");

            Assert.Equal("char_1_rampage|ghost|char_1_rampage_ghost_Material_touhou_black", touhouBlack);
            Assert.True(normal != touhouBlack, "동방 블랙 변형 캐시 키는 일반 키와 분리되어야 합니다.");
        }

        public static void CharacterBuildLabel_FormatsWithAndWithoutVariant()
        {
            Assert.Equal("char_1_rampage:ghost", SkinFolderRules.CharacterBuildLabel("char_1_rampage", "ghost"));
            Assert.Equal("char_1_rampage:ghost", SkinFolderRules.CharacterBuildLabel("char_1_rampage", "ghost", " "));
            Assert.Equal(
                "char_1_rampage:ghost[char_1_rampage_ghost_Material_touhou_black]",
                SkinFolderRules.CharacterBuildLabel("char_1_rampage", "ghost", "char_1_rampage_ghost_Material_touhou_black"));
        }

        public static void IsBrokenShaderName_DetectsNullBlankAndUnityErrorShader()
        {
            Assert.True(SkinFolderRules.IsBrokenShaderName(null));
            Assert.True(SkinFolderRules.IsBrokenShaderName(""));
            Assert.True(SkinFolderRules.IsBrokenShaderName("   "));
            Assert.True(SkinFolderRules.IsBrokenShaderName("Hidden/InternalErrorShader"));
            Assert.True(SkinFolderRules.IsBrokenShaderName("hidden/internalerrorshader"));

            Assert.False(SkinFolderRules.IsBrokenShaderName("Spine/Skeleton Tint"));
            Assert.False(SkinFolderRules.IsBrokenShaderName("Unlit/Ghost"));
        }
    }
}
