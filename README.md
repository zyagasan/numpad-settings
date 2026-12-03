<div align="center">

<img src="docs/logo.png" width="96" alt="NumberPad Settings">

# NumberPad Settings

**日本語** | [English](README.en.md)

**Microsoft Number Pad を、マクロパッドとして使うための常駐アプリ**

キーごとにアプリ起動やショートカットを割り当てられます。0 を押しながらのもう 1 段と、アプリごとの切り替えにも対応しています。<br>
ドライバも追加のランタイムもいりません。

[![License](https://img.shields.io/github/license/zyagasan/numpad-settings)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white)](#動作環境)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?logo=dotnet&logoColor=white)](#ビルド)
[![C#](https://img.shields.io/badge/C%23-5-239120?logo=csharp&logoColor=white)](#ビルド)
[![Dependencies](https://img.shields.io/badge/dependencies-none-brightgreen)](#ビルド)
[![Last commit](https://img.shields.io/github/last-commit/zyagasan/numpad-settings)](https://github.com/zyagasan/numpad-settings/commits/main)
[![Release](https://img.shields.io/github/v/release/zyagasan/numpad-settings)](https://github.com/zyagasan/numpad-settings/releases/latest)

<img src="docs/demo.gif" width="820" alt="起動アニメーションと割り当て画面のデモ">

<sub>デモは <code>--demo</code> で再生した画面です（<a href="docs/demo.mp4">MP4 版</a>）</sub>

</div>

---

## 目次

- [特徴](#特徴)
- [スクリーンショット](#スクリーンショット)
- [動作環境](#動作環境)
- [インストール](#インストール)
- [使い方](#使い方)
- [設定ファイル](#設定ファイル)
- [しくみ](#しくみ)
- [ビルド](#ビルド)
- [既知の制限](#既知の制限)
- [ライセンス](#ライセンス)

## 特徴

| 機能 | 内容 |
|---|---|
| **キーの割り当て** | どのキーにも「アプリ・ファイル・URL を開く」か「キーの組み合わせを送る」を割り当てられます |
| **0 を押しながら** | 0 を押したまま別のキーを押すと、もう 1 段の割り当てが使えます。0 を普通に打ったときは、そのまま 0 が入力されます |
| **アプリごとの割り当て** | 前面のアプリに合わせて割り当てを切り替えます。設定のないキーは共通の割り当てを使います |
| **早見表** | 0 を長押しすると、0 + キーの一覧が画面の右下に出ます |
| **電池と接続状態** | トレイのアイコンが残量のリングになります。20% 以下で通知します |
| **ほかのキーボードはそのまま** | 割り当ての対象はこのパッドからの入力だけです。本体キーボードのテンキーや Backspace には影響しません |
| **自動起動** | サインイン時にトレイに常駐します（トレイのメニューでオン・オフ） |

## スクリーンショット

<table>
  <tr>
    <td width="50%"><img src="docs/screen-main.png" alt="割り当て画面"></td>
    <td width="50%"><img src="docs/screen-chord.png" alt="0 を押しながらの割り当て"></td>
  </tr>
  <tr>
    <td><b>割り当て画面</b><br>図のキーをクリックして編集します。実機で押したキーは図の中でも黒く光ります。</td>
    <td><b>0 を押しながら</b><br>0 + 3 に「Win+Shift+S（範囲スクリーンショット）」を割り当てた例です。</td>
  </tr>
  <tr>
    <td><img src="docs/screen-app.png" alt="アプリごとの割り当て"></td>
    <td><img src="docs/screen-device.png" alt="デバイスの詳細"></td>
  </tr>
  <tr>
    <td><b>アプリごとの割り当て</b><br>Premiere Pro が前面のときだけ、0 + 4 を Ctrl+Z にした例です。点線のキーは共通の割り当てを使っています。</td>
    <td><b>デバイスの詳細</b><br>左のバーの電池アイコンから開きます。接続状態、残量、Bluetooth アドレスなどを表示します（画像では固有の ID をぼかしています）。</td>
  </tr>
</table>

<p align="center"><img src="docs/tray.png" width="312" alt="トレイのアイコン"><br><sub>トレイのアイコン（左から 100%・55%・15%・未接続。上が暗いタスクバー、下が明るいタスクバー）</sub></p>

## 動作環境

- Windows 10 / 11
- Microsoft Number Pad（Bluetooth、`VID 045E` / `PID 0836`）
- .NET Framework 4.x（Windows に標準で入っています）

## インストール

### ビルド済みの exe を使う

1. [Releases](https://github.com/zyagasan/numpad-settings/releases/latest) から `numpad-settings-<バージョン>.zip` をダウンロードします。
2. 好きなフォルダに展開して、`numpad.exe` を起動します。設定はこのフォルダの `config.ini` に保存されます。

> [!NOTE]
> exe にはコード署名をしていないので、初回は Windows SmartScreen の警告が出ることがあります。**詳細情報** → **実行** で起動できます。気になる場合は、次のようにソースからビルドしてください。

### ソースからビルドする

```powershell
git clone https://github.com/zyagasan/numpad-settings.git
cd numpad-settings
.\build.ps1
.\numpad.exe
```

どちらの場合も、初回起動時に [`config.example.ini`](config.example.ini) から `config.ini` が作られます。

> [!TIP]
> サインイン時に自動で起動させるには、トレイのアイコンを右クリックして **Windows 起動時に開始** にチェックを入れます。

## 使い方

1. トレイのアイコンをダブルクリックして、設定画面を開きます。
2. 左の図で、割り当てたいキーをクリックします（0 との組み合わせは、上の **0 を押しながら** に切り替えます）。
3. **動作** を選んで、内容と表示名を入れます。
4. 左のバーの **保存** を押します。すぐに反映されます。

### コマンドライン引数

| 引数 | 動作 |
|---|---|
| （なし） | 起動して設定画面を開く。起動中なら、すでにある画面を前に出す |
| `--tray` | 設定画面を開かずにトレイに常駐する |
| `--log` | `numpad.log` に判定の様子を書き出す（不具合の調査用） |
| `--test` | 判定ロジックのテストを実行し、結果を `test-result.txt` に書く |
| `--demo` | 台本どおりに画面を動かす（[`record-demo.ps1`](record-demo.ps1) で録画用） |

## 設定ファイル

設定画面で編集できますが、`config.ini` を直接書いてもかまいません。

```ini
[default]
calc = run notepad.exe | メモ帳
0+1  = run explorer.exe | エクスプローラー
0+2  = run https://github.com | GitHub
0+3  = keys win+shift+s | 範囲スクリーンショット

# アプリごとの上書きは [実行ファイル名]
[Adobe Premiere Pro.exe]
0+4  = keys ctrl+z | 元に戻す
```

| 項目 | 書き方 |
|---|---|
| キー | `calc` `bs` `/` `*` `-` `+` `enter` `.` `0`〜`9`。`0+キー` で 0 を押しながら |
| `run` | アプリ・ファイル・フォルダ・URL を開く。パスに空白があれば `"…"` で囲み、後ろに引数を書けます |
| `keys` | `ctrl` `shift` `alt` `win` とキー名を `+` でつなぐ。キー名は [.NET の `Keys`](https://learn.microsoft.com/dotnet/api/system.windows.forms.keys) の名前（`F5`、`VolumeUp`、`MediaPlayPause` など） |
| `\| 名前` | 早見表と設定画面に出る表示名（省略可） |

書き間違いのある行は読み飛ばし、トレイの通知で知らせます。

## しくみ

```mermaid
flowchart LR
    pad["Number Pad"] -- "通常のキー入力" --> hook["低レベルフック<br/>WH_KEYBOARD_LL"]
    pad -- "専用コレクション<br/>04 キー 押下/解放" --> raw["Raw Input<br/>0xFF00 / 0xFF37"]
    kbd["ほかのキーボード"] --> hook
    hook -- "割り当てのあるキーだけ<br/>最大 60ms 保留" --> engine{"Engine<br/>突き合わせ"}
    raw --> engine
    engine -- "パッドから" --> action["割り当てを実行<br/>アプリ起動 / キー送信"]
    engine -- "それ以外" --> replay["元の順番で<br/>入力し直す"]
```

Windows には、どのキーボードから来たキー入力かを判別したうえで止める API がありません。そこで 2 つの経路を組み合わせています。

- **Raw Input**：このパッドだけが出すベンダー定義の HID レポート（`04 <キー> <1|0>`）を受け取ります。どのキーボードから来たかは、こちらで判別します。
- **低レベルフック**：キー入力を止めたり入力し直したりは、こちらで行います。割り当てのあるキーだけを一度止め、60ms 以内に Raw Input 側で同じキーが確認できれば、パッドからの入力として割り当てを実行します。確認できなければ、元の順番のまま入力し直します。

0 の扱いは時間で判定します。0 を 150ms 以上押したまま次のキーを押すと **0 + キー**、それより速ければ普通に「0」と打ったものとみなします。600ms 押し続けると早見表を表示します。判定ロジックは Windows API に依存しない [`Engine.cs`](Engine.cs) にまとめてあり、`--test` で 15 のシナリオを検証しています。

電池残量と接続状態は、Windows がデバイスに持っているプロパティ（`DEVPKEY`）を読んでいます。

> [!NOTE]
> **プライバシー**：キーボードフックを使いますが、キー入力を保存したり送信したりはしません。ネットワーク通信もしません。`--log` を付けたときだけ、パッドのキー名と実行した割り当てを手元の `numpad.log` に書きます。

## ビルド

Windows に付属の C# コンパイラ（`csc.exe`、C# 5）でビルドします。Visual Studio や .NET SDK はいりません。

```powershell
.\build.ps1    # アイコン生成 → コンパイル → テスト
```

### ファイル構成

```
.
├── App.cs              Raw Input・フック・トレイ・電池・アクション実行
├── Engine.cs           判定ロジック（Windows API に依存しない）と設定ファイルの読み書き
├── Settings.cs         設定画面、起動アニメーション、ダイアログ
├── Test.cs             Engine のテスト（numpad.exe --test）
├── build.ps1           ビルドとテスト
├── make-icon.ps1       app.ico の生成
├── probe.ps1           パッドの HID レポートを記録する調査用スクリプト
├── record-demo.ps1     デモ動画の録画（ffmpeg が必要）
├── config.example.ini  設定のサンプル
└── docs/               画像、デモ、設計メモ
```

## 既知の制限

- `/` と `*` は、実機の信号を確認していません（ほかのキーの並びから推定しています）。違っていた場合は `--log` を付けて起動し、出てきた `unknown pad code` を Issue で教えてください。
- ファイル選択の画面と通知は Windows の部品なので、アプリのデザインに合わせられません。
- 対応機種は Microsoft Number Pad だけです。

## ライセンス

[MIT](LICENSE)

<sub>このプロジェクトは個人が作ったもので、Microsoft とは関係ありません。Microsoft および Microsoft Number Pad は Microsoft Corporation の商標です。</sub>
