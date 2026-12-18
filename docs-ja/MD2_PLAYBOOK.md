[한국어](../docs/MD2_PLAYBOOK.md) · [English](../docs-en/MD2_PLAYBOOK.md) · [日本語](MD2_PLAYBOOK.md) · [简体中文](../docs-zh-CN/MD2_PLAYBOOK.md)

> このドキュメントは韓国語版の翻訳です。

# Muse Dash 2 探索・実装プレイブック

[チェックリスト](MD2_LAUNCH_CHECKLIST.md) が「何を漏らさないようにするか」だとすれば、このドキュメントは「**どう素早く判断し、素早く作り、素早く確認するか**」です。
> **2026-12-08 構造変更**: 本リポは MOD DLL を作りません。MOD ビルドと実機検証はリポ A (`muse dash 2 wrapper`)・B (`muse dash 2 detour`) で行います。以下の `CallProbe`・`PatchInstaller`・`PatchHealthCheck` は削除した MOD 骨組み（コミット `8ce112a`）にあったものであり、課題リポへ移したときにのみそのまま使えます（Harmony ベースのためリポ B 方式には合いません）。

核心は 3 つです。

1. **レポートで仕事を切り分けます。** ダンプを手作業で漁る前に、`RetargetScanner check` で 1 作目フック 198 件・ゲーム API 参照 482 件の状態を一度に見ます。
2. **再ビルドなしで観察します。** 候補メソッドは `UserData/CallProbe.txt` に書いてゲームを再起動するだけで、呼出順と引数が見られます。
3. **機能ごとに「確認シグナル」をあらかじめ決めておきます。** 何が見えたら終わりかを決めておかないと、同じ機能を何度も見直すことになります。

> [!IMPORTANT]
> **作業優先順位の鉄則（PC MOD 完成優先）**: Android Frida Gadget 適用は **PC MOD（MelonLoader ベース）が先に完成し実機検証されたあとに** 試みます。開発途中でモバイル移植へ流れを切らず PC MOD 動作に全力を注ぎます。コミット・プッシュ・マージ・ブランチ清掃はこの鉄則に縛られずユーザーが要求したときに行います (2026-11-15 変更)。

---

## 1. 初日の流れと時間上限

| 段階 | 上限 | 終了基準 | 超えたら |
|---|---|---|---|
| コピー・バージョン記録・偵察 | 20分 | チェックリスト第 2・3 章の欄がすべて埋まる | — |
| MelonLoader 導入・初回起動 | 30分 | `Il2CppAssemblies` 生成、ログに `Game Name` | 第 3 章決定表 `"MelonLoader"` |
| ダンプ + リターゲティングレポート | 15分 | `scratch/retarget-report.md` 生成 | — |
| 骨組み初回起動 | 15分 | ログ 3 行（チェックリスト第 5 章） | csproj ランタイムフォルダ・`MelonGame` 確認 |
| レポート分類 | 30分 | 機能別に「そのまま / 名前のみ / 再分析」へ仕分け（第 2 章） | — |
| 安全装置（セーブ・サーバー遮断） | 2時間 | 第 6 章確認シグナル | **カスタム曲プレイ禁止を維持** |
| 曲 DB → 譜面注入 → 仮想曲 | 機能あたり 2時間 | 第 6 章確認シグナル | その機能は保留し次の機能へ |

1 つの機能が上限を超えたら抱え込まず保留リストに書いて次へ進みます。1 作目の行き止まりの大半は「もう少しだけ」と粘って原因より遅い箇所を直したケースでした（1 作目 `AGENTS.md` 第 5 章）。

---

## 2. リターゲティングレポートの読み方

```bash
"RetargetScanner/bin/Debug/net8.0/RetargetScanner.exe" check docs/md1-retarget "H:\muse dash 2 hwa\MelonLoader\Il2CppAssemblies" scratch/retarget-report.md
```

`docs/md1-retarget/` には 1 作目最新 `v0.17.11` 配布 DLL から抽出した一覧が入っています（2026-12-03、1 作目 6.7.0 で自己テストし静的フック 196/196・API 482/482 「そのまま」、ランタイム対象 2 件）。`v0.17.x` のオフラインネットワーク再試行遮断 (`Private_SendRequest`)、購入時刻バイパス (`GetEarliestPurchaseUnixTime`)、Ready-Go 省略同期 (`OnStageStart`)、セーブ浄化 (`DataManager.Save`)、`Bad Apple!!` マテリアルオーバーライド (`ReplaceBadApple`) などがすべて含まれています。1 作目 MOD をさらに直した場合は第 7 章のコマンドで再抽出してください。

| レポート状態 | 意味 | やること | 想定時間 |
|---|---|---|---|
| そのまま (`그대로`) | 同じ型に同じメソッド、シグネチャも同じ | 1 作目パッチファイルをそのまま移す。ただし**動作が変わっている可能性はある**ため第 6 章確認シグナルで確認 | 分単位 |
| シグネチャ変更 (`시그니처 변경`) | メソッドはあるが戻り値・引数・static 有無が変わった | パッチの引数 (`__0`、名前注入、`__instance`、`__result`) を新シグネチャに合わせる | 10~30分 |
| オーバーロード不一致 (`오버로드 불일치`) | 引数型を指定したがそのオーバーロードがない | 手がかり欄の実際のオーバーロードで `new Type[]` を直す | 10分 |
| 曖昧 (`모호`) | 引数未指定なのに同名メソッドが複数 | 手がかり欄から 1 作目シグネチャと同じものを選んで引数を明示 | 10分 |
| 親クラスへ移動 (`부모 클래스로 이동`) | 親型にのみ存在。**Harmony は子型では掛けられない** | 親型に掛けて `__instance` 型で弾く（他の子も全部掛かるため） | 30分 |
| メソッドなし + 似た名前 (`메서드 없음 + 비슷한 이름`) | 名前だけ変わった可能性 | 候補を `CallProbe.txt` に入れ 1 作目と同じタイミングで呼ばれるか確認 | 30分 |
| 型なし + 同名型 (`타입 없음 + 같은 이름 타입`) | 名前空間のみ移動 | `using` だけ直し、メンバー行を再実行 | 分単位 |
| 手がかりなし (`단서 없음`) | 構造が変わった | **再分析対象。** 第 4 章ループで最初から | 機能あたり上限 2時間 |
| ランタイム対象パッチ (`런타임 대상 패치`) | `TargetMethods` のため静的検査不可（2 件: 1 作目 `PnlVictoryLoggingPatch`, `PnlBattle_MusicProgressSetter_Patch`） | 移したあとログで確認 | — |

**レポートが見られないもの**（そのため「そのまま」でも油断できない点）:
- 1 作目 `ModReflection`・ラッパーに**文字列で書いたメンバー名**（1 作目 6.7.0 照合時約 50 個）。コンパイル参照ではないためメタデータに残りません。
- GameObject・プレハブ・アニメーション名、シーン階層 (`"BGM"`, `"TxtArtist"`, `"SldHp"` 等)。ログや UnityExplorer でのみ見えます。
- 名前は同じで**意味が変わった**メンバー。1 作目 `musicIndex` vs `listIndex` のように値が偶然一致したあと食い違うケース。

**規模感の判断**: レポート要約で 🔴 UI 階層（1 作目フック一覧表の危険度）のフック大半が「型なし / 手がかりなし」なら 2 作目 UI は再設計されています。その週は UI 機能（タグアイコン、選曲画面テキスト、リザルトバナー）を丸ごと先送りし、データ層（曲 DB、譜面、精度）だけを移します。

1 作目パッチクラスがどのファイルにあるかは `docs/md1-retarget/patch-files.tsv`（1 作目 `v0.17.11` 基準 139 件）に載っています。

---

## 3. 決定表

| 状況 | 決定 | 理由 |
|---|---|---|
| `GameAssembly.dll` あり | Il2Cpp ルート: SignatureDumper → RetargetScanner → 本体は Cpp2IL ISIL | 1 作目と同じ |
| `Managed/Assembly-CSharp.dll` のみあり | Mono ルート: `ilspycmd -p -o Decompiled "<…>/Managed/Assembly-CSharp.dll"` で本体まで確認。RetargetScanner は `Il2Cpp…` 接頭辞前提のためそのままでは使えず → ダンプを `rg` で照合 | 本体が見えればログ逆追跡より速い |
| MelonLoader が起動しない (Il2Cpp) | 最新安定版 → 最新 nightly の順。Unity 6 系なら 0.7.3 は最初からスキップ | In Falsus Demo 前例（0.8.0 CI が Unity 6000.3 API 変更に未対応） |
| MelonLoader が起動しない (Mono, `TypeLoadException`/`MissingMethodException`) | ストリッピング済み BCL → 同 Unity LTS 系ドナーから移植 | グローバルメモリ「ストリッピングされた Mono ゲームクラッシュ」 |
| アンチチートあり / 記録がサーバー検証型 | オフライン専用コピーでのみ作業、サーバー送信遮断を機能第1優先に | 他プレイヤー・アカウントへ影響が及ぶ唯一の経路 |
| 独立コピーが Steam なしで起動しない / Steam クライアント強制起動 | **Goldberg Emulator → Steamless → ローカル Steam API フック** の順で適用（元は `.bak` バックアップ、純正 Steam 本体は編集禁止） | 1 次は `steam_api64.dll` 差し替え + `steam_settings/` だけで解決することが多く、SteamStub 梱包時のみ Steamless アンパック要 |
| Goldberg・Steamless 後もゲーム内 DLC・所有権検証ループ/ロック | 1 作目 `OfflineCustomSandbox` パターン (`SteamApps.BIsDlcInstalled`, `SteamManager.DLCVerify`) をダンプから探し MOD ローカルフックで補完 | Steam API レベルのエミュレーションだけでは解けないゲーム内部独自フラグへの対応。必ずオンラインランキング・クラウド遮断でテスト |
| パッチ 1 つがゲームを止める | そのクラスだけ外して再起動。`PatchInstaller` ログに残った名前から疑う | 1 作目: JIT 失敗 Prefix はオリジナルまで止める |
| バージョン変更でパッチ一部メンバー欠落 | `PatchInstaller` 多重パッチ部分適用を活用。パッチ本文からのゲームメンバー呼出はヘルパーへ分離して `try/catch`（Prefix catch は必ず `return true`） | `PatchInstaller` はパッチ自体のみ事前検査し内部ヘルパー/ラムダの JIT は拾えない |
| ホストにない難易度でプレイすると NRE/停止 | `StageBattleComponent.GetMusicDataFromStageInfo` でホスト譜面アセット名のみ存在する難易度へ置換 | 1 作目: 0-4 Master 開始時に譜面アセットなしで紫画面停止 |
| コンパイラ生成ラムダ (`_b__...`) 消失 | 動的ターゲット (`TargetMethods`) 探索 + 静的ターゲットフォールバック構造で実装 | ビルド/コンパイラごとにラムダ番号が変わる |
| ログなしでゲームが落ちる | 最後に追加したパッチが virtual / private+out / 1 行セッターかまず疑う | 1 作目 CHECKLIST の IL2CPP 罠 |
| 候補メソッドが複数 | 選ばず全部 `CallProbe.txt` に入れて一括観察 | ダンプ読みより 1 回起動する方が速い |
| タイトル・テキストが画面に合わない | 表示コンポーネントではなく**照会関数**から探す | 1 作目: `LongSongNameController.Refresh` で直したのは原因より遅い場所だった |

---

## 4. 機能 1 つを移植するループ

**探す → 観察 → 実装 → 確認** を機能ごとに 1 周ずつ回します。1 周終わったらコミットします。

### 探す（ダンプ）

```bash
rg -l "SetRuntimeMusicData" Decompiled
```
```bash
rg -n "class .*Stage.*Info" Decompiled
```

1 作目ガイドのキーワード系（登録 `Add/Register/Init`、照会 `Get…By…/Find`、保存/浄化 `Save/Write/Serialize`）で絞り込みます。名前そのままならレポートがすでに見つけているはずなので、ここに来るのは名前が変わったケースです。**同じ仕事をする 1 作目メソッドの引数型**で探す方が名前検索より当たります（例: `List<MusicData>` を受けるメソッド）。

### 観察（CallProbe、再ビルドなし）

`H:\muse dash 2 hwa\UserData\CallProbe.txt`（初回起動時に見本生成）に候補を書いてゲームだけ再起動します。

```text
limit=5
Il2CppAssets.Scripts.Database.DBStageInfo::SetRuntimeMusicData
Il2CppAssets.Scripts.UI.Panels.PnlStage::*
```

```bash
grep -E "\[CallProbe\]|\[Scene\]" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

- `#番号` はグローバル呼出順、`f番号` は Unity フレームです。「選曲後バトルシーンロード前」のような時点は `[Scene] 로드` 行と番号で切り分けます。
- シーンが変わるたびに `[CallProbe] 요약(…)` 行がその間に呼ばれた対象と回数を残します。ワイルドカードで掛けてこの行だけ見れば「この画面で実際に使われているメソッド」が絞れます。
- 文字列・数値・enum 引数は値で、ゲームオブジェクトは型名のみで出力されます。オブジェクト内部を見たければその機能専用 Postfix を別途書きますが、個数・要約までにとどめます。
- `Type::*` は virtual・ref/out・ジェネリックを省きます。それらが必要なら名前を直書きします（警告が残る）。
- 1 作目 6.7.0 で 1 作目 MOD（パッチ 126 個）と一緒に動かして確認済み (2026-10-27): `WelcomeSelect::*` で 26 対象が掛かり、呼出順 `AdjustWelcomeUI → OnEnable → Start → OnDisable` と `Loading` シーン前の要約行が出力され、メニュー (`UISystem_PC`) までクラッシュなしでした。**引数値記録はその試験で引数付きメソッドが呼ばれなかったためまだ未確認です。** 初回使用時に引数付き対象 1 つで先に見てください。

### 実装

1. `patch-files.tsv` から 1 作目ファイルを探し `muse dash 2 test/Patches/…` へコピーして namespace を `muse_dash_2_test` に変えます。
2. レポートの手がかりどおり対象・引数を直します。
3. ゲームメンバーに触るコードは別ヘルパーメソッドに抜き出し、パッチ本文から `try/catch`（Prefix の catch は `return true`）で包みます。`PatchInstaller` はパッチメソッド自体の JIT のみ事前検査します。
4. 文字列で書いたメンバー名があればダンプと照合します。

### 確認

```bash
dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"
```

（リポ B なら `muse dash 2 detour/muse dash 2 detour.csproj`、各リポフォルダで実行）

1. `[AutoDeploy] Successfully deployed` 行
2. ゲームログ `[PatchInstaller] 패치 클래스 N개를 적용했습니다.` — N が増えたか、「`제외`」一覧が空か
3. `[PatchHealth] … 전부 정상`
4. 下の第 6 章の該当機能確認シグナル
5. **フォールバック経路**: BMS・アルバムのない曲でもバトルまで入ってみる（1 作目 CHECKLIST 最上段項目）

---

## 5. ログの素早い読み方

```bash
grep -E "PatchInstaller|PatchHealth|\[Scene\]|trampoline|Exception|Error" "H:/muse dash 2 hwa/MelonLoader/Latest.log"
```

| ログに見えるもの | 意味 |
|---|---|
| `During invoking native->managed trampoline` 反復 | パッチメソッドが例外を投げている。そのパッチの Prefix はオリジナルも止めている |
| `[PatchInstaller] … 제외: X` | X のパッチメソッドが現行ビルドでコンパイル不可（参照メンバー消失） |
| `[PatchHealth] … 해석되지 않았습니다` | 対象メソッドがない。レポートと同じ結論になるはず |
| 最終行が突然途切れる | ネイティブクラッシュ。最後に追加したパッチ・プローブから疑う |
| `[CallProbe] 타입을 찾지 못했습니다` | 型フルネームの誤記か `Il2Cpp` 接頭辞漏れ（ダンプフォルダのパスをそのまま使えば一致） |

---

## 6. 機能別確認シグナル

1 作目で実際に使った判定基準です。「できた」をこの表だけで判断します。

| 機能（1 作目対象） | 確認シグナル | よくある失敗 → 1 作目で見つけた原因 |
|---|---|---|
| オフライン保存・DRM 回避 (Goldberg / Steamless / ローカル Steam API フック) | Steam クライアント完全終了状態でコピーが独立起動 → タイトル・メニュー突入・ローカルプレイ正常、オンラインランキング・クラウド要求未発生 | `steam_api64.dll` パス誤認 (`Plugins/x86_64/` 漏れ)、`steam_appid.txt` 漏れ、SteamStub 未アンパック、ゲーム内独自 DLC 検証フラグ残存 |
| セーブ浄化 (`DataManager.Save`) | カスタム曲プレイ後にセーブファイルに偽 UID（1 作目 `1999-`）が**ない**。プレイ前後セーブをファイル比較 | 保存経路が 2 つ（ファイル + レジストリ）で片方だけ塞いだ |
| サーバー送信遮断 (`StandardNetworkRequest.SendRequest`, `PnlRank.*`) | カスタム曲リザルト画面でランキング要求ログが遮断メッセージで終わる | — |
| 曲 DB 注入 (`dbMusicTag.m_AllMusicInfo`) | `GetMusicInfoFromAll("<仮想 UID>")` が null でない（1 作目 `[대성공]` ログ） | 照会関数が UID ではなくインデックスで引く (`…ByIndex`) |
| 譜面注入 (`DBStageInfo.SetRuntimeMusicData` Postfix) | 注入ノーツ数 = BMS ノーツ数、初ノーツが BMS 時刻に合致 | 値型フィールド書き込み消失 (`a.b.c = x`)、リスト要素書き戻し漏れ |
| 難易度別譜面 (`BmsChartSet`, `info.txt`) | 難易度タブ切替時に指定 BMS 譜面と記録が分離ロードされる。ホストにない難易度 (0-4 Master) 選択時もクラッシュせず正常突入 | メニューで `DBBattleStage.selectedDifficulty` を読んだ（`DBMusicTag.selectedDiffTglIndex` に差し替え必須）。ホストマップアセット欠落時の `GetMusicDataFromStageInfo` 置換漏れ |
| テキスト正規化 (`TextNormalizer`) | 英語短縮形 (`you're`, `don't`, `it's`, `I'm`) に空白分離崩れなし | パース段階漏れ |
| ノーツ速度・見た目 | 速度 2・3 ノーツが見えて判定線通りに到着 | プレハブ末尾桁（1 作目 `_2`/`_3`）、dt だけ変えると描画が壊れる |
| 曲タイトル | 一覧・下部タイトルがカスタムタイトル、**曲を送る瞬間にも**合う | セッション選択曲が照会より遅く更新（1 作目 `DrawingUid`） |
| BGM 差し替え | バトル中カスタム音源、進行バー長がカスタム曲基準 | アップデートで新 AudioSource フィールド出現（1 作目 6.7.0 `m_BgmOneShotSource`）。BGM 逆シーク試行（デコーダ引っ掛かり） |
| 精度・リザルト画面 | オールパーフェクトプレイが 100% 表示 | ハート・音符集計が分母・分子から欠落 |
| 強制パーフェクト | 判定が全部パーフェクトかつ**ホールドが尻尾まで維持** | `isPerfectNode` を立てるとホールドが尻尾の最初の枠で切れる（結果コードだけ昇格すべき） |
| タグタブ・アイコン | カスタムタブが見えて押すと曲リストが出る | 2 作目 UI 再設計の可能性が最も高い箇所。アイコンが出なくても曲は動くため最後 |

---

## 7. クイックコマンド集

| やりたいこと | コマンド |
|---|---|
| ダンパービルド | `dotnet build SignatureDumper/SignatureDumper.csproj -f net8.0` |
| ダンプ | チェックリスト第 4 章 |
| 1 作目と型比較 | PowerShell で `& .\scripts\compare_dumps.ps1 -Detail` |
| リターゲティングレポート | 第 2 章最上部 |
| 1 作目一覧の再抽出（1 作目 MOD 修正時） | `RetargetScanner extract "H:\muse dash hwa\Mods\muse-dash-custom-chart.dll" "H:\muse dash hwa\MelonLoader\Il2CppAssemblies" docs/md1-retarget` |
| MOD ビルド・配置 | 課題リポで `dotnet build "muse dash 2 wrapper/muse dash 2 wrapper.csproj"` または `"muse dash 2 detour/muse dash 2 detour.csproj"` |
| アップデート監査 | `UpdateAuditor audit "<課題リポ>" update/<名前>` ([採点基準表](MD2_ASSIGNMENT_RUBRIC.md) 第 1 章) |
| 2 作目なしでコンパイルのみ | `-p:GamePath="H:\muse dash hwa" -p:SkipDeploy=true` を追加 |
| 本体 (ISIL) | チェックリスト第 4 章 Cpp2IL |
| 関数 1 つ疑似コード | `H:\source\repos\rea-hwa\tools\pe_slice.py --dll "<GameAssembly.dll>" --rva <RVA> --out <断片.dll>` → REA `open_binary` (ghidra) → `procedure_pseudo_code`。RVA は `ilspycmd -t <型>` で `cpp2il_out` から |

---

## 8. 2作目専用アイデア・追加機能候補

発売後にコアのカスタム譜面・保存機能が安定してから検討する 2 作目専用アイデアです (2026-12-07 記録)。

- **左上 6 ハート HUD 非表示 + 1 作目式 `250` 体力バー復元**: 2 作目バトル HUD の左上ハート 6 個コンテナを無効化 (`SetActive(false)` または `CanvasGroup.alpha = 0`) し、キャラ頭上に 1 作目風の緑体力バー + `250` 数字オーバーレイを表示。
  - 内部ロジック選択肢: (A) 被弾・回復・死亡判定を Harmony で横取りし実 `HP = 250` 体系（キャラ別最大ハート数に比例した `200/250/300` 拡張オプション含む）として動作、(B) ゲーム内部のハート判定は維持し残りハート比率のみ `0~250` に換算表示。
- **隠した上部ハート位置に `made in 화영왕` シグネチャバッジ表示**: ハート 6 個コンテナの `RectTransform` 位置・アンカーをそのまま再利用し、`made in 화영왕` テキスト（ゲーム内ハングルフォント）または透過 PNG バッジ（`tag_icon.png` と同様の内蔵リソース + 外部差し替え構造）を配置。
- **1 作目キャラ移植**: Spine ベース外見上書き → アニメーションマッピング・ボイス → 独立スロット/スキル再現の 3 段階戦略。詳細分析は [MD2_MD1_CHARACTER_PORTING.md](MD2_MD1_CHARACTER_PORTING.md) 参照。
- 上記 HUD・カスタマイズ機能は `ModConfig` で個別に ON/OFF できるよう設計。
