[한국어](../docs/MD2_ANDROID_PORT_GUIDE.md) · [English](../docs-en/MD2_ANDROID_PORT_GUIDE.md) · [日本語](MD2_ANDROID_PORT_GUIDE.md) · [简体中文](../docs-zh-CN/MD2_ANDROID_PORT_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# Android 移植案内 (Frida Gadget)

> **このドキュメントは PC 版 MOD が完成し、インゲーム検証まで終わったあとに参照します。** ([AGENTS.md](../AGENTS.md)「PC MOD 優先原則」)
> 2 作目 Android 版はまだ確認できていることがありません。リリースの有無、エンジン、バックエンドのいずれも不明です。以下の手順は **1 作目 Android 6.8.0 で実機確認したもの**であり、2 作目に当てはまるかはリリース後に再確認します。

1 作目 Android MOD は PC 版 MOD (C#・Harmony) を **Frida Gadget + TypeScript (`frida-il2cpp-bridge`)** で書き直したものです。このドキュメントはその経験のうち 2 作目にも使えそうな内容だけをまとめたものです。1 作目のゲームに結び付いた RVA・フック表はあえて省きました。

## 1. 詳細ドキュメント（1 作目公開リポジトリ）

| ドキュメント | 内容 |
|---|---|
| [modder_guide_frida_gadget.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_guide_frida_gadget.md) | なぜ Gadget なのか、複製パッケージ、script モード・ホットリロード、bridge、Scoped Storage 対応 |
| [BUILD_CLONE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/BUILD_CLONE.md) | 複製 APK を手作業で作る手順（apktool → マニフェスト → smali → Gadget → 署名 → OBB） |
| [modder_cookbook_step_by_step.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_cookbook_step_by_step.md) | 実機接続から配置まで段階別、Harmony パターン 5 種を Frida に移すコード |
| [modder_study_roadmap_cs_to_ts.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/modder_study_roadmap_cs_to_ts.md) | C# モッダー向け：値/参照型、`dump.cs` の読み方、ARM64 呼出規約、Harmony↔Frida 1:1 対応表 |
| [ARCHITECTURE.md](https://github.com/magjangin/muse-dash-phone/blob/main/docs/ARCHITECTURE.md) | 1 作目 Android MOD のソース構成とフック箇所 |
| [install/install.ps1](https://github.com/magjangin/muse-dash-phone/blob/main/install/install.ps1) | 実機の正規品 APK から複製版を自動生成するスクリプト（2 作目ではパッケージ名・OBB 名を変えて使用） |

1 作目リポジトリの個人用原本 (`H:\source\repos\com.prpr.musedash_v6.8.0-unity-android`) の `AGENTS.md` 第5章 Dead Ends に日付別の試行錯誤がさらにあります。

## 2. リリース後にまず確認すること

1. **Android 版はあるか、アーキテクチャは何か**: `adb shell pm path <パッケージ>` で APK を抜き、`lib/arm64-v8a/` に `libil2cpp.so` があれば IL2CPP です。`libmono*.so`・`assets/bin/Data/Managed/*.dll` があれば Mono であり、このドキュメントの bridge 方式ではなく別の道を探します。
2. **メタデータダンプ**: `assets/bin/Data/Managed/Metadata/global-metadata.dat` + `libil2cpp.so` → Il2CppDumper → `dump.cs`・`script.json`。メタデータが暗号化されていればここで詰まります（1 作目は平文でした）。
3. **PC 版と名前が同じか**: ダンプの型・メソッド名を PC 2 作目ダンプ (`Decompiled/`) と照合します。1 作目は PC と Android の C# 名がほぼ同じで、PC フックをそのまま名前で探せました。ただし **Android 側だけストリッピングされて存在しないメソッド**がありました（例: `AudioSettings.get_outputSampleRate`、`Skeleton.get_Skin`）。その場合はフィールドを直接読みます。
4. **値型の確認**: 1 作目 Android では `MusicData` 等が struct でした。List 内の struct は配列に値として埋め込まれており、PC のようにオブジェクトを書き換える方法が効かず、配列を作り直して差し替える必要がありました。
5. **正規品アプリの保護機構**: `allowBackup`、自己署名チェック、アンチチートライブラリ、サーバー側チーターフラグ。1 作目はアプリ自体の署名チェックがなく、実質的なリスクはサーバーフラグでした。**本番アカウントで改変スコアを送信しないでください。**

## 3. 基本構造（1 作目で動作したもの）

- **複製パッケージ**: 正規品はそのまま残し、パッケージ名を `<元のパッケージ>.mod` に変えたコピーを別途インストールします。正規品を再署名して上書きするとデータが消えます。マニフェストの `package`、すべての `android:authorities`、アプリ固有 permission、`taskAffinity`、ディープリンク host を変更し、**クラス名はそのまま**残します。
- **Gadget ロード**: `UnityPlayerActivity.onCreate` の先頭に `System.loadLibrary("frida-gadget")`。`lib/arm64-v8a/libfrida-gadget.so` + `libfrida-gadget.config.so`。
- **script モード**: 設定は `interaction.type = "script"`、`path` は `files/mod.js`、`on_change: "reload"`。PC なしで起動でき、`adb push` するだけで即再読み込みされます。listen モードは PC セッション終了でフックも外れるため常時 MOD に不向きでした。
- **TS プロジェクト**: `frida-compile` + `frida-il2cpp-bridge`（1 作目は 0.14.0）。PC パッチクラス 1 つを TS モジュール 1 つへ移しました。
- **配布用**: Android 11+ ではユーザーが `Android/data` にファイルを置きにくいです。`mod.js` を `lib/arm64-v8a/libfrida-gadget.script.so` として APK に入れ、設定 path をその相対パス (`on_change: "ignore"`) にするとインストールだけで動作します。

## 4. PC (Harmony) → Frida 移植時の対応

| PC | Android |
|---|---|
| Postfix で戻り値を変える | `Interceptor.attach` の onLeave で `retval.replace` |
| Prefix `return false` | `Interceptor.replace`（オリジナルを呼ばない） |
| オリジナルが例外を投げ得る経路 | **attach 禁止**。オリジナル例外が Frida フレームを越えられずプロセスが abort します。`replace` でオリジナルを呼ばない側を使います |
| 毎フレームフック (`Update`) | ゲームの真のフレーム関数を探す必要があります。1 作目は `GameMusicScene.Run` がフレーム関数だと思ったら 1 回しか呼ばれませんでした |
| `new Color(...)` のような struct | `Class.alloc().unbox()` 後にフィールド代入。引数なし `.new()` は例外 |
| enum 戻り値 | bridge が数値ではなく ValueType で返す → `.field("value__").value` |
| リフレクションで private フィールド | ダンプのフィールドオフセットで直接読み書き |
| `File.*` (`System.IO`) | Frida `File`、または libc `open/stat` を `NativeFunction` で |

## 5. 二度と踏まないこと（1 作目実測）

- `Process.attachModuleObserver` 禁止: UnityMain で linker CHECK により SIGABRT が発生。`libil2cpp.so` が見えるまで 5ms `setInterval` でポーリングします。bridge 0.14 の `Il2Cpp.initialize` もモジュールがないとこの API を使うため、モジュールが見えてから `Il2Cpp.perform` を呼びます。
- `il2cpp_get_corlib() != NULL` を init 完了とみなさない: init 途中で埋まります。その時点で付くと null アクセスとデッドロックが起きました。
- `Il2Cpp.perform(..., "free")`: フック設置後にスクリプトスレッドを IL2CPP から切り離します。繋がったままだと GC・ロックと絡んでローディング画面で止まると疑われました（確定はできず）。
- フック onEnter/onLeave 内で呼んだ関数には他の `Interceptor.replace` が掛かりません。差し替えた計算は JS 関数で直接呼びます。
- `il2cpp_runtime_invoke` に bool・float 値引数を渡すと値が壊れました（true が false に、scale が 0 に）。値引数の呼出は bridge で直接呼びます。
- `System.Decimal` フラグは `>>> 0` で unsigned にします。そうしないと負数で `writeU32` が例外を出しフックが静かに失敗します。
- Frida 17.24.3 の `File.seek(n, SEEK_CUR)` はバッファ位置基準で動きます → `seek(tell()+n, SEEK_SET)`。
- スクリプトから libc `system()` 禁止: fork 子プロセスが exec 前に停止しました。
- `/proc/self/cmdline` は `readAllText` が末尾 NUL で例外 → `readAllBytes`。
- Gadget は `Process.findModuleByName("libfrida-gadget.so")` に引っかかりません。同じフォルダの `libil2cpp.so` のパスから lib フォルダを探します。
- アプリが Frida で作ったファイルは 0600 なので adb が読めません。ログファイルは adb で先に作っておき (666)、アプリに追記させます。script モードでは `console.log` が logcat に出ません。
- Unity `UI.Text` は font が null だと何も描画しません → シーンからフォントを探して `set_font`。
- `Resources.FindObjectsOfTypeAll` の結果（1 万件以上）を bridge で 1 つずつ読むと数百 ms かかります。コンポーネント型で絞って探します。
- adb: クライアントバージョンの異なる adb 2 つを混ぜると端末が offline になります。Git Bash では `MSYS_NO_PATHCONV=1`。`adb push` 先フォルダは先に `mkdir -p` します。
- Android 11+: `Android/obb/<他パッケージ>/` は「提供元不明のアプリのインストール」を許可されたアプリしか作れません。`.apk` を開くとパッケージ名がシステムインストーラに紐づきます。

## 6. 公開リポジトリ規則

このリポジトリは公開です。1 作目と同様に **有料 DLC・Muse Plus 解禁コードと説明は公開版に含めません**（1 作目は個人版のみに置き、公開版からは除外する同期スクリプトを使っていました）。ゲームの APK・OBB・ライブラリ・ダンプも上げません。
