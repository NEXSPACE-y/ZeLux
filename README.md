# ZeLux

Modern Standby（S0）環境でも裏の作業を止めずに画面OFF＆消音できる超軽量Windowsユーティリティ

> **English Summary**: ZeLux is a lightweight, zero-dependency Windows utility that turns off your screen (or blacks out all monitors with brightness lowered to 0% on Modern Standby / S0 PCs so background tasks and network connections never stop) and toggles system audio mute in one click, with system tray residency and global hotkeys. Built as a single C# source file (`Program.cs`) using only the built-in Windows .NET Framework compiler (`csc.exe`).

---

## 解決したい課題

近年の Windows 11 ノート PC（Modern Standby / S0 対応機）では、アプリから通常の「ディスプレイ電源 OFF」を実行すると **OS 側の仕様によりシステム全体がスリープ状態へ移行し、裏で動かしているダウンロード・ビルド・リモート接続などの通信や作業が止まってしまう** ことがあります。

**ZeLux** は PC の電源方式を自動判別し、以下の 2 つのモードを状況に応じて使い分けられる超軽量常駐ツールです。

## スクリーンショット

| 日本語 UI | English UI |
| :---: | :---: |
| ![ZeLux 日本語 UI](docs/screenshot-main-ja.png) | ![ZeLux English UI](docs/screenshot-main-en.png) |

<details>
<summary>すべての画面・機能ギャラリーを見る（消音状態 / モード切替 / トレイメニュー / 通知）</summary>

| 状態・機能 | スクリーンショット |
| :--- | :---: |
| 消音中（ミュート状態） | ![ZeLux 消音中](docs/screenshot-muted-ja.png) |
| 画面を完全に消す（警告表示） | ![ZeLux 画面を完全に消す](docs/screenshot-poweroff-ja.png) |
| タスクトレイアイコン | ![ZeLux トレイアイコン](docs/screenshot-tray-icon.png) |
| トレイメニュー（日本語） | ![ZeLux トレイメニュー 日本語](docs/screenshot-tray-menu-ja.png) |
| トレイメニュー（English） | ![ZeLux トレイメニュー English](docs/screenshot-tray-menu-en.png) |
| トレイ格納通知（日本語） | ![ZeLux 通知 日本語](docs/screenshot-notify-ja.png) |
| トレイ格納通知（English） | ![ZeLux 通知 English](docs/screenshot-notify-en.png) |

</details>

---

## 主な機能

- **PC に合わせた画面 OFF モードの自動判別 ＆ 手動切替**
  - **作業を止めない（S0 機での推奨）**: 通信・スリープ抑止を有効にしたうえで全モニターを黒画面で覆い、カーソルを隠して画面輝度を最小（0%）まで落とします。クリックまたはキー入力ですぐに元の明るさへ復帰します。
  - **画面を完全に消す（S3 対応機での推奨）**: ディスプレイの物理電源 OFF を送信して液晶バックライトを完全に消灯します。
- **内蔵液晶（WMI）＋ 外付けモニター（DDC/CI）輝度制御**
  - 黒画面中に内蔵ディスプレイだけでなく DDC/CI 対応の外部モニターも暗くし、復帰時に元の輝度へ自動復元します。
  - 異常終了した場合でも、次回起動時に退避ファイル（`%LOCALAPPDATA%\ZeLux\restore_brightness.txt`）から元の明るさを復旧するフェイルセーフを備えています。
- **ワンクリック音量ミュート同期（WASAPI）**
  - Windows 標準のシステム音量ミュート状態をリアルタイムに同期し、スピーカーボタンから即座にミュート／解除できます。
- **タスクトレイ常駐 ＆ 便利機能**
  - 閉じる（×）ボタン／最小化でタスクトレイに格納。
  - 設定の自動保存（`%LOCALAPPDATA%\ZeLux\settings.ini`）。
  - グローバルホットキー（`Ctrl + Alt + O` で画面 OFF / 復帰、`Ctrl + Alt + M` でミュート切替）。
  - `--minimized` 起動およびトレイメニューからの Windows 自動起動登録。
  - 日英バイリンガル UI（OS 言語自動判別 ＋ ウィンドウ右上の `EN`/`JP` ボタンでワンクリック切替）。
  - 高 DPI 環境への自動スケーリング対応。

---

## 安心・透明性（ソースコードから手元でビルド可能）

- **外部ライブラリ・通信機能ゼロ**: 外部 DLL や NuGet パッケージは一切使用せず、ネットワーク通信処理も含みません。
- **単一ファイル構成**: アプリの実装は [Program.cs](Program.cs) 1 ファイルのみで構成されているため、中身を丸ごと確認できます。
- **SmartScreen 警告について**: 配布バイナリに商用 EV コード署名証明書が付与されていない環境では、初回起動時に「Windows によって PC が保護されました」と表示されることがあります。気になる場合は、下のビルド手順からご自身の PC 上で直接ソースをコンパイルしてご利用ください。

---

## ビルド方法（Windows 標準機能のみ）

Visual Studio や .NET SDK のインストールは不要です。Windows 標準の PowerShell から 1 コマンドで単一実行ファイル `ZeLux.exe` をビルドできます。

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

ビルドが成功すると、同じフォルダ内にアイコン生成済みの `ZeLux.exe` が出力されます。

---

## 使い方・ショートカットキー

1. `ZeLux.exe` を起動します（トレイ常駐のみにしたい場合は `ZeLux.exe --minimized` で起動）。
2. 左の **電源ボタン** で画面 OFF（または黒画面カバー）、右の **スピーカーボタン** で音量のミュート／解除を行います。
3. 下部の切替ボタンから、いつでも「作業を止めない」「画面を完全に消す」を切り替えられます。
4. トレイアイコンの左クリックでウィンドウ表示／非表示を切り替え、右クリックメニューからモード切替・ショートカットキー有効化・Windows 起動時の自動起動設定・終了を行えます。

| ショートカットキー | 動作 |
| :--- | :--- |
| `Ctrl + Alt + O` | 画面 OFF 実行（暗転カバー中は解除） |
| `Ctrl + Alt + M` | システム音量のミュート／解除 |

---

## 自己検証 CLI コマンド

動作確認や CI テスト向けに、状態を変更しない検証用コマンドライン引数を備えています。

```powershell
.\ZeLux.exe --check-power-mode      # 電源方式（S0/S3）自動判定と初期輝度確認
.\ZeLux.exe --check-sleep-inhibit   # スリープ／画面消灯抑止 API の要求・解除確認
.\ZeLux.exe --check-audio           # システム音量ミュート状態の取得確認
.\ZeLux.exe --check-brightness      # 内蔵 WMI および外部 DDC/CI モニター検出確認
.\ZeLux.exe --check-settings        # 設定ファイル保存・読み込み往復確認
.\ZeLux.exe --check-hotkeys         # グローバルホットキー登録・解除確認
.\ZeLux.exe --check-layout          # DPI スケール後の全ラベル文字切れ有無確認
```

---

## アンインストール方法

本アプリはインストール不要の単体実行ファイルです。以下の手順で完全に削除できます。

1. タスクトレイアイコンを右クリックし、**「Windows起動時に自動起動」** にチェックが入っていれば外してから **「終了」** をクリックします。
2. `ZeLux.exe` 本体を削除します。
3. 設定ファイルを削除する場合は、`%LOCALAPPDATA%\ZeLux` フォルダを削除してください。

---

## ライセンス

[MIT License](LICENSE)
