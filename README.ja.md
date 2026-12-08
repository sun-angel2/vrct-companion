<div align="center">

<img src="docs/img/icon.png" alt="VRCT Companion Icon" width="160">

[![Release](https://img.shields.io/github/v/release/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/releases)
[![Downloads](https://img.shields.io/github/downloads/sun-angel2/vrct-companion/total)](https://github.com/sun-angel2/vrct-companion/releases)
[![License](https://img.shields.io/github/license/sun-angel2/vrct-companion)](LICENSE)
[![Stars](https://img.shields.io/github/stars/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-ミラー-c71d23?logo=gitee)](https://gitee.com/he-yang-Arashi/vrct-companion)

[简体中文](README.md) | [English](README.en.md) | **日本語**

### 別の PC で動く VRCT の文字起こしと翻訳を、VRChat を動かしている PC にリアルタイム表示します。

</div>

## 解決する課題

**VRCT のローカルモデルは VRChat と同じ VRAM を取り合うため、1 台で両方動かすと必ずフレームが落ちます。本ツールは認識と翻訳を別の PC に移し、メイン機は描画に専念させます。**

こんな場面に向いています：VRCT でリアルタイム翻訳をしているが、モデルを読み込んだ途端にフレームが落ちる。あるいは手元に遊んでいる／低スペックのマシンがあり、認識と翻訳を裏で専任させたい。

- **役割分担**：サブ機は VRCT とモデルを担当し、メイン機は SteamVR + VRChat を動かす
- **VRAM 負担ゼロ**：ネイティブ WinForms + SteamVR オーバーレイ。ブラウザ不要で、デスクトップ側の VRAM 消費はほぼゼロ
- **手首に字幕**：手首を返すと即座に表示され、手首の回転に追従。原文は紫、訳文は白でひと目で区別
- **VRChat を邪魔しない**：表示は手元とヘッドセット内だけ。チャットボックスには一切送信しません
- **そのまま中継**：WebSocket のメッセージはフィルタせず全量転送。VRCT の出力をそのまま表示します
- **導入は簡単**：単一 exe でインストール不要。UI は 简体中文／日本語／English に対応

## 画面

<img src="docs/img/main_window.png" alt="メイン画面" width="80%">

*デスクトップ画面：左が送受信メッセージの一覧、右が接続と表示の設定です。`VRCTOverlay.exe --demo` を実行すれば、VRCT なしで UI を確認できます。*

## 2 台構成と音声ストリーム

- **メイン機（高性能 PC）**：VRChat と VRCT Companion を実行し、描画と字幕表示を担当します。
- **サブ機（基本スペックで可）**：VRCT とローカル言語モデルの重みのみを実行。常時スリープでも使うときだけ起動してもよく、LAN でも WAN でも接続できます。
- **音声ストリーム**：サブ機の VRCT はメイン機の VRChat の音を「聴く」必要があります。音声は LAN 内だけで転送され、外部には出ません。

  ```
  VRChat → OBS(distroAV) → NDI ストリーム → サブ機の OBS(obs-audio-monitor) → 仮想サウンドデバイス → VRCT → WS → メイン機の字幕
  ```

  1. **メイン機**：OBS を入れ、NDI プラグイン [distroAV](https://github.com/DistroAV/DistroAV)（旧 obs-ndi）を追加。VRChat の音声を OBS で取り込み、NDI 出力をオンにします。
  2. **サブ機**：OBS の NDI Source でそのストリームを受け、[Exeldro/obs-audio-monitor](https://github.com/exeldro/obs-audio-monitor) でモニター出力を仮想サウンドデバイス（VB-CABLE、Voicemeeter など。仮想マイクでも仮想スピーカーでも可）へ送ります。
  3. **VRCT**：入力デバイスにその仮想デバイスを選択。認識と翻訳の結果はこれまで通り WebSocket でメイン機に戻り、字幕として表示されます。

  配線の詳細は割愛します。各アプリのデバイス一覧で名前を合わせるだけです。

- **WAN を使う場合（任意）**：[EasyTier](https://github.com/EasyTier/EasyTier) で 2 台を同一の仮想 LAN に収めれば、NDI も WebSocket も LAN と同様に動作します。使い方は [EasyTier 公式ドキュメント](https://easytier.cn/) を参照してください（本記事では詳述しません）。

## はじめかた

**準備**

- **サブ機**：VRCT 本体を入れ、付属のモデルで文字起こしと翻訳の両方が動く状態にしておきます。
- **メイン機**：Windows 10/11 に SteamVR と VRChat を導入。本ツールはインストール不要で、解凍するだけ。メイン機に VRCT を入れる必要はありません。
- **まず UI だけ見たい**：`VRCTOverlay.exe --demo` を実行すれば、バックエンドなしで確認できます。

**3 ステップで接続**

1. **サブ機**：VRCT を起動 → 設定 → WebSocket サーバー。ホストには**サブ機自身が到達可能な IP**（例 `192.168.10.102`）を入力し、ポート `2231`、トークンをコピー。文字起こしの送信／受信をオンにします。
2. **メイン機**：[Release](https://github.com/sun-angel2/vrct-companion/releases) をダウンロードして解凍し、`VRCTOverlay.exe` を実行 → 設定 → 接続 で、上記の IP・ポート・トークンを入力します。
3. サブ機で話すと、メイン機のデスクトップに原文と訳文が即座に表示されます。SteamVR を起動すれば VR 内にも同期表示されます。

## VR 内での使い方

- **1 行字幕**は視界の下に表示され、1 通ずつ表示します。原文は小さめ、訳文は通常サイズで、テキスト量に応じて自動的に高さが伸びるため、長文でも枠からあふれません。
- **複数行パネル**は腕時計のように左手首に固定されます（実測の既定位置 `-9.2 / -6.5 / 30.9 cm`、回転 `111.5° / 15° / -64.7°`、スケール `88%`）。手首の回転に追従し、フレームレートを保ったまま最新 6 件を表示します。
- **表示／非表示**：手首を返す（スティック下・グリップ根部が上）と瞬時に表示され、通常の握り（スティック上）に戻すと瞬時に消えます。フェード遷移はなく、デバウンスでちらつきを防ぎます。ハンドトラッキングにも対応（手のひら上で表示、下で非表示）。
- **配色**：原文は紫、訳文は白。はっきり見分けられ、デスクトップのログも同じ配色です。
- **フォント**：Yu Gothic UI に統一（VRCT と同一）。テクスチャは 2 倍スーパーサンプリングで、文字の輪郭がにじみません。
- **調整**：位置・回転スライダーは既定姿勢を 0 基準とした相対オフセットで表示します。ノブは滑らかに動き、5 の倍数でスナップ。ホイール、方向キー、右側の数値入力にも対応し、各リセットボタンはまとめて 0 に戻ります。
- **サンプルテキストのスイッチ**：オンにすると 1 秒間隔でサンプルテキストをヘッドセットへ送信します（原文と訳文は同一、UI 言語に追従）。表示の確認に便利です。オフにすると送信を停止し、既存のメッセージは既定の表示時間で自然にフェードアウトします。
- **その他**：WebSocket のメッセージはフィルタせず全量通過。UI 言語は 简体中文／日本語／English の 3 段階。複数行の表示時間を 0 にすると常時表示、スライダーの上限は 60 秒です。
- レーザーを未ロックのパネルに向け、トリガーまたはサイドボタンを押したままドラッグすると位置を移動できます。設定画面ではロック、リセット、不透明度、スケール、表示時間、フェード時間を調整できます。
- デスクトップウィンドウはサイズ変更でき、手動で最前面に固定できます。Desktop+ でのクロップにも便利です。

<img src="docs/img/vr_wrist.png" alt="手首字幕のイメージ（コンセプト）" width="70%">

*手首オーバーレイのコンセプトイメージです。実機のキャプチャではありません。*

## よくある質問

- **接続できない**：VRCT の WS ホストに `127.0.0.1` や `0.0.0.0` は指定できません。サブ機自身が到達可能な IP を入力し、ファイアウォールの受信規則も確認してください。
- **接続はできるがメッセージが来ない**：VRCT 側の該当する文字起こしスイッチがオフです。チャット入力欄の内容は WebSocket に流れないため、音声で試してください。
- **フォントやサイズを変えたい**：メイン画面右上の「フォント・サイズ」から、任意のシステムフォントと 60%〜200% のサイズを選べます。設定は自動保存されます。

## 詳細

設定項目の一覧、2 台構成、性能の方針、ビルド方法、設定ファイルの形式は [docs/advanced.md](docs/advanced.md) を参照してください。

## 関連プロジェクト

- 上流本体：[misyaguziya/VRCT](https://github.com/misyaguziya/VRCT)（本ツールは WebSocket メッセージプロトコルと Overlay(VR) の操作設計を再利用しています）
- [VRCT 公式ドキュメント](https://misyaguziya.github.io/VRCT-Docs/)

## ライセンス

[MIT](LICENSE)。本プロジェクトは独立したサードパーティ製の付属ツールであり、VRCT 公式とは関係ありません。VRChat および関連する標識は VRChat Inc. の商標であり、本プロジェクトは同社の承認を受けていません。