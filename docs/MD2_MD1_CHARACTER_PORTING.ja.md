[한국어](MD2_MD1_CHARACTER_PORTING.md) · [English](MD2_MD1_CHARACTER_PORTING.en.md) · [日本語](MD2_MD1_CHARACTER_PORTING.ja.md) · [简体中文](MD2_MD1_CHARACTER_PORTING.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# Muse Dash 1 作目キャラクター → 2 作目移植可能性分析および実装ガイド

> **作成日**: 2026-12-07（リリース前事前検討）  
> **関連ドキュメント**: [MD2_LAUNCH_CHECKLIST.ja.md](MD2_LAUNCH_CHECKLIST.ja.md), [MD2_PLAYBOOK.ja.md](MD2_PLAYBOOK.ja.md), [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs)  
> **2026-12-08**: 下記で使用する `CallProbe` は本リポから削除しました（コミット `8ce112a`）。観察は課題リポへ移したプローブで行います。

---

## 1. 結論の要約

**可能性は非常に高いです。**

- **最大の根拠**: AGF 2026 現地試遊確認の結果、2 作目は **Live2D を使わず Spine のみを使用**しています（[MD2_LAUNCH_CHECKLIST.ja.md](MD2_LAUNCH_CHECKLIST.ja.md#1-リリース前現在--d-1)）。1 作目も Spine (`SkeletonAnimation` / `SkeletonGraphic`, `.png` + `.atlas` + `.json`) ベースなので、レンダリングパイプラインが同じエコシステム上にあります。
- **ローカル状態原則**: キャラクターの描画・アニメーション・ボイス・パッシブ処理はすべてシングルプレイクライアント内部で完結するため、2 作目発売後にダンプと `CallProbe` で名前・バージョンさえ実測すれば段階的に移植できます。
- **すでに整っている基盤**: 2 作目リポジトリに [SkinFolderRules.cs](../muse%20dash%202%20test/Spine/SkinFolderRules.cs) (`skin test/character/{セット}/`、本体 `main` / 同時押し分身 `ghost` 役割分離、シェーダー回収検知 `IsBrokenShaderName`) がすでに先行移植されています。

---

## 2. 段階別移植戦略（難易度・安定性順）

### Phase 1 — 既存 2 作目キャラクターの上に 1 作目外観を上書き（スキン注入）
- **難易度**: 低~中（第1優先目標）
- **方式**: 1 作目 MOD の `CustomSkinInjector` パターンをそのまま移植し、2 作目バトルシーンにスポーンしたキャラクターの `SkeletonDataAsset` を `skin test/character/{セット}/{セット}.png·.atlas·.json` に差し替えます。
- **利点**: 2 作目キャラ DB・選択 UI・スキルロジックに触れずに 1 作目キャラの外見で即プレイできます。
- **考慮事項**: 同時押し分身 (`_ghost`) のように専用シェーダーを使うオブジェクトは 1 作目と同様に `main` / `ghost` キャッシュを分離しマテリアルを複製します。

### Phase 2 — アニメーション名マッピング & ボイス/効果音移植
- **難易度**: 中
- **アニメーションマッピング**:
  - 2 作目バトル中に `AnimationState.SetAnimation` を `CallProbe` で観察し、2 作目が要求するアニメーション名一覧 (`run`, `jump`, `attack_up`, `attack_down`, `hurt`, `fever`, `victory` 等) を収集します。
  - 1 作目 `.json` のアニメーション名が 2 作目と異なる場合は、① オフライン JSON 前処理段階で名前を置換するか、② ランタイム `SetAnimation` Prefix でエイリアス表によりマッピングします。
  - 2 作目で新規追加された動作（新ギミック・ダッシュ・特殊モーション等）は 1 作目の最も近い動作 (`attack` / `jump` / `press` 等) へフォールバックマッピングします。
- **ボイス/SE**: 1 作目から抽出したキャラクター音声 (`.wav`/`.ogg`) を、2 作目のオーディオ再生メソッドフックで選択キャラ基準に置換します。

### Phase 3 — 独立キャラスロット登録 + 1 作目スキル/パッシブ再現
- **難易度**: 高（カスタム曲・タグ移植完了後に検討）
- **キャラスロット追加**: 2 作目キャラ DB（1 作目の `DBConfigCharacter` 相当）へ仮想キャラエントリを注入し、ロビー選択画面イラスト・立ち絵 Spine・名前/説明テキストをあわせて繋ぎます（仮想曲/仮想タグ注入と同構造）。
- **スキル・体力体系連携**: 2 作目は左上 6 ハート制と知られているため、1 作目の HP ベースキャラパッシブ（例: 最大体力 200/250/300、被ダメ軽減、回復量増加など）は [MD2_PLAYBOOK.ja.md 第8章](MD2_PLAYBOOK.ja.md#8-2作目専用アイデア追加機能候補) の **1 作目式 `250` 体力バー復元機能** と連携させるか 6 ハートルールへ換算します。

---

## 3. 主要技術変数および対策（リスクマトリクス）

| 変数 | リスク内容 | 対策 |
|---|---|---|
| **Spine ランタイムバージョン差** | 1 作目 (Unity 2019.4 · Spine 3.8 系) と 2 作目 (Spine 4.0 / 4.1 / 4.2 の可能性) の `.json` / `.atlas` スキーマが互換しない恐れ (`curve` 配列形式、`bones`/`skins` フィールド構造等) | 発売後に `Il2Cppspine-unity.dll` から Spine バージョンを確認し、バージョンが異なれば 1 作目 `.json`/`.atlas` を 2 作目 Spine 形式へ自動変換するオフラインコンバータースクリプトを作成 |
| **シェーダー · PMA (Premultiplied Alpha) 差** | 2 作目が URP や新 Spine シェーダーを使う場合、1 作目シェーダー名をハードコードするとピンク色 (`Hidden/InternalErrorShader`) や縁の崩れが発生 | シェーダー名をハードコードせず 2 作目元キャラの `Material` を複製 (`new Material(origMat)`) し `mainTexture` だけを差し替え。PMA 有無も設定で切り替え可能に設計 |
| **スケール · ピボット · レーン高さ差** | 1 作目キャラが 2 作目画面で大きすぎ・小さすぎたり、足位置が地面とズレたりする恐れ | セットフォルダごとの補正設定 (`scale`, `offsetX`, `offsetY`) を読み取り `Transform` に反映 |
| **ロビー / リザルト画面プレハブ分離** | バトルシーンは Spine でもロビー・リザルト画面は静的イラストや別 UI Spine (`SkeletonGraphic`) を使う可能性 | Phase 1 はバトルシーン優先で適用し、ロビー・リザルト画面は別パッチに分離 |
| **著作権 · 再配布禁止** | 1 作目ゲームから抽出した Spine アセット・ボイスは原著作物 | **リポジトリ・リリースに 1 作目アセットファイルを絶対に含めない。** ユーザーが所有する 1 作目インストールからローカル抽出・変換して `skin test/character/` へ配置するツール/ガイドのみ提供 |

---

## 4. リリース当日実測チェックリスト（5分確認）

2 作目コピーのダンプと初回起動が終わったら、まず以下の 4 点だけ確認してこのドキュメントに記録します。

- [ ] **Spine バージョン**: `Il2Cppspine-unity.dll` ダンプで `SkeletonJson` / `SkeletonBinary` / `SpineVersion` を確認（例: `3.8` vs `4.1` vs `4.2`）
- [ ] **バトルキャラコンポーネント**: キャラプレハブが `SkeletonAnimation` か、`MeshRenderer` マテリアルシェーダー名および PMA 使用有無を確認
- [ ] **アニメーション一覧**: `CallProbe.txt` に `AnimationState::SetAnimation` を登録し、1 曲プレイ中に呼ばれる全アニメーションクリップ名を収集
- [ ] **キャラ DB 構造**: キャラ一覧・選択インデックス・スキル定義クラス名（1 作目 `DBConfigCharacter` 相当）を確認
