[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。リンク先のドキュメントは韓国語で書かれています。

# muse dash 2 test

Muse Dash 2（2027年夏リリース予定 — G-STAR 2026 会場での情報、Steam には未掲載）カスタム譜面 MOD 課題の **監査ツール・共有ロジックの原本リポジトリ**です。
**このリポジトリは MOD DLL をビルドしません**（2026-12-08）。MOD 本体は、2つの課題リポジトリが同じ機能をそれぞれ異なる方式で作ります。

| リポジトリ | 方式 | MOD DLL |
|---|---|---|
| A [`muse dash 2 wrapper`](../muse%20dash%202%20wrapper) | キャスト / 二重ラッパー（Harmony + インターロップラッパー） | `muse dash 2 test.dll` |
| B [`muse dash 2 detour`](../muse%20dash%202%20detour) | デトゥール / トランポリン（ゲーム関数に Harmony を使わない） | `muse dash 2 detour.dll` |

このリポジトリには、それらのアップデートを監査する `UpdateAuditor`、2つのリポジトリが共通で使うゲーム非依存の純粋ロジックとロジックテスト、2作目の調査ツール、リリース日のチェックリスト・プレイブック・採点基準表があります。

**現在の状態（2026-12-08）**
- MOD の骨組み（`MainMod`、`PatchInstaller`・`PatchHealthCheck`・`CallProbe`、MOD `v0.0.2` の csproj）は削除しました。最後に残っているのはコミット `8ce112a` です。
- リリース・タグ：なし。リリースする MOD は2つの課題リポジトリにあります。
- 1作目のゲーム非依存の純粋ロジック（BMS パーサー・info.txt パーサー・テキスト正規化・記録マージ規則など）とロジックテスト 293 個は、先行移植と監査による補強が完了しています（下記「構成」）。2つの課題リポジトリが `scripts/sync-shared-logic.ps1` でそのまま取り込みます。
- 1作目のフック・API 一覧（`docs/md1-retarget/`）は、1作目の最新 v0.12.1+ 配布 DLL を基準に再抽出済みです（静的フック 167 件、ランタイム動的ターゲット 2 件、ゲーム API 参照 428 件、パッチクラス 126 個）。1作目 6.7.0 のアセンブリとの照合で 100%「変更なし」を確認しました。

**リリース日にやることは、[docs/MD2_LAUNCH_CHECKLIST.md](docs/MD2_LAUNCH_CHECKLIST.md) を上から順に進めるだけです。**
素早く判断して実装・確認する方法（レポートの読み方、判断表、機能ごとの確認シグナル）は [docs/MD2_PLAYBOOK.md](docs/MD2_PLAYBOOK.md) にあります。

## 構成

| パス | 内容 |
|---|---|
| `SignatureDumper/` | 1作目から移した Il2Cpp シグネチャダンパー（独立コンソール、System.Reflection、net472;net8.0）。デフォルトの入力パスだけを2作目用に変更 |
| `RetargetScanner/` | 1作目の MOD DLL からフック対象・ゲーム API 参照を抽出し（`extract`）、別のビルドと照合する（`check`）独立コンソール。状態別のレポートと「どこへ移ったか」の候補を出力 |
| `UpdateAuditor/` | 課題リポジトリのアップデートブランチを、採点基準表の機械的な部分（採点前確認、基準 6、3つの数値、基準 2・4・7 の参考シグナル）で監査し、結果フォームの下書きを書く独立コンソール。テストは `UpdateAuditor.Tests/`（16 個） |
| `scripts/` | 1作目から移した PowerShell 調査スクリプト + 新たに作った `compare_dumps.ps1` |
| `muse dash 2 test/Bms/`、`Hwa/`、`Spine/`、`Core/` | 2つの課題リポジトリが取り込む共有ロジックの原本（このリポジトリでは csproj なしでソースのみを置く）。1作目から移したゲーム非依存の純粋ロジックと、`ModLogger`・`ModConfig` のようなゲーム依存の共通ファイル。BMS・WAV パーサー、難易度別譜面（`BmsChartSet`）、ホールド・連打のペアリング、info.txt パーサー（`HwaManifestLoader`）、スキンフォルダ規則、`TextNormalizer`、`PlayRecordMerge`、`ChartFingerprint`（ファイル指紋のみ）、`GameVersionCheck`（検証バージョン未定 `0.0.0`）など |
| `muse dash 2 test.LogicTests/` | 上記の純粋ロジックのテスト（293 個）。ゲームなしで実行できます |
| `docs/` | リリースに備えたチェックリスト、プレイブック、PC 版 MOD の完成後に読む Android 移植ガイド（`MD2_ANDROID_PORT_GUIDE.md`） |
| `docs/md1-retarget/` | 1作目の最新 v0.12.1+ から抽出した `hooks.tsv`（169 件）・`api-refs.tsv`（428 件）・`patch-files.tsv`（パッチクラス→1作目のファイル 126 個） |
| `reference/md1-6.7.0-signatures/` | 1作目 6.7.0 のシグネチャ固定スナップショット（ローカル専用、git 対象外）。2作目のダンプと比較する基準 |
| `Decompiled/`、`scratch/` | 2作目のダンプ・一時出力（ローカル専用、git 対象外） |

## 調査スクリプト

デフォルトのパスはすべて `H:\muse dash 2 hwa`（リリース後に確定する作業用コピー）です。パスが異なる場合は、`param` のデフォルト値か先頭の変数だけを直してください。

| スクリプト | 役割 | 2作目での注意 |
|---|---|---|
| `compare_dumps.ps1` | 2つのダンプフォルダを型ファイル単位で比較（消えた / 新しい / 共通、`-Detail` を付けるとシグネチャ行の差分） | デフォルトの比較基準は `reference/md1-6.7.0-signatures`。アセンブリ名が変わった場合は `-IgnoreAssembly` |
| `list_il2cpp_assemblies.ps1` | `Il2CppAssemblies` フォルダの DLL 一覧 | そのまま使用 |
| `test_types.ps1` | `Assembly-CSharp.dll` の `GetTypes()` が通るかを確認し、失敗したら LoaderExceptions を出力 | そのまま使用 |
| `extract_names_from_dll.ps1` | DLL のバイト列から `Il2Cpp*`/`UnityEngine.*` の名前文字列を抽出 | そのまま使用 |
| `find_account_save_types.ps1`、`find_record_types.ps1`、`find_progress_types.ps1`、`inspect_datamanager.ps1`、`inspect_record_saving.ps1`、`inspect_ivariable.ps1` | セーブ・記録・進行度に関係する型をリフレクションで探し、メンバーを出力 | **1作目の型名が埋め込まれた見本**です（`AccountGameDatas`、`SavedSongResult` など）。2作目のダンプを見て検索語を変えて使ってください |
| `filter_dump.ps1`、`list_all_types.ps1`、`search_members.ps1`、`list_matched_types.ps1` | 現在のフォルダの `HwaTypesDump.txt`（`[Type]`/`[Field]` 行形式のテキスト）を絞り込んで表示（`list_matched_types.ps1` は `search_members_output.txt` の `Type:` 行をフィルタリング） | そのテキストを作っていた1作目のランタイムダンパーはもうありません。同じ形式のテキストがある場合にのみ使えます |

## RetargetScanner と CallProbe

```bash
dotnet build RetargetScanner/RetargetScanner.csproj
```
```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

- 状態：変更なし / シグネチャ変更 / オーバーロード不一致 / 曖昧 / 親クラスへ移動 / メソッドなし / 型なし。判定規則は Harmony と同じです（その型に直接宣言されたメンバーのみ）。
- 検出できないもの：文字列で書かれたメンバー名（1作目の `ModReflection`）、GameObject・アセット名、名前は同じでも意味が変わったメンバー。
- CallProbe（削除済み、コミット `8ce112a` にあり — 課題リポジトリへ移して使う場合の説明）：ゲームフォルダの `UserData/CallProbe.txt` に `FullTypeName::Method`（または `::*`）を書いてゲームを再起動すると、`[CallProbe]` ログに呼び出し順・引数と、シーンごとの呼び出し回数の要約が残ります。MOD の再ビルドは不要です。ファイルがなければ初回起動時に見本を作り、何もフックしません。

## 移植していないもの

- ゲームの型を使う機能コード（`Patches/`、`HwaResourceManager`、`CustomRecordStore` など）：2作目の型を確認してから機能単位で移します。純粋ロジックの中でもゲームに結び付いた部分は外しました：`ChartFingerprint.ForUid`（`HwaResourceManager` に依存）、`CustomRecordStore.Serialization`（本体がゲームに依存する partial）、`CustomContentIds`（1作目の UID 形式 `1999-N` が前提）、`EmbeddedResource`（埋め込みリソースが必要）、オフセットフックのテスト（`OffsetHookPatches` に依存）。
- `reset_progress.bat`：1作目のセーブ・レジストリ専用のため、2作目のセーブ場所が分かるまでは危険です。
- `_complexity_analyze.py`：ゲーム調査ではなく MOD コードの品質ツールです（1作目のパスが固定）。
- 1作目の `docs/`：リンクでのみ参照します（ドキュメント内のリンクが1作目のソースファイルを指しているため）。

## ビルド

このリポジトリには MOD のビルドはありません（2つの課題リポジトリの `AGENTS.md` 第2章）。監査ツール：

```bash
dotnet build UpdateAuditor/UpdateAuditor.csproj
```
```bash
"UpdateAuditor/bin/Debug/net8.0/UpdateAuditor.exe" audit "H:\source\repos\muse dash 2 wrapper" update/<名前> --instruction "<指示>" --out scratch/audit-A.md
```

終了コードは 0 合格（自動確認の範囲）・1 エラー・2 採点前確認で不合格・3 基準 6 で不合格です。詳しい動作は [docs/handover/build-tools-and-scripts.md](docs/handover/build-tools-and-scripts.md) の第4章、採点手順は [docs/MD2_ASSIGNMENT_RUBRIC.md](docs/MD2_ASSIGNMENT_RUBRIC.md) を参照してください。

監査ツールのテスト：

```bash
dotnet run --project UpdateAuditor.Tests/UpdateAuditor.Tests.csproj
```

ロジックテスト（ゲームのパス不要、引数に名前の一部を渡すとそのテストだけを実行）：

```bash
dotnet run --project "muse dash 2 test.LogicTests/muse dash 2 test.LogicTests.csproj"
```
