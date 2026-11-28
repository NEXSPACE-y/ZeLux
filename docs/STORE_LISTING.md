# Microsoft Store Listing Copy for ZeLux

Microsoft Partner Center 入力用のテンプレートです。そのままコピー＆ペーストしてご利用ください。

---

## 基本設定（Properties）

- **Category（カテゴリ）**: `Utilities & tools`（ユーティリティとツール）
- **Pricing（価格）**: 無料（Free）
- **Privacy Policy URL（プライバシーポリシー URL）**:
  - `https://github.com/NEXSPACE-y/ZeLux/blob/main/PRIVACY.md`
  - （※ パートナーセンター提出前に `main` へマージして公開後に有効確認してください）
- **Website / Support URL**:
  - `https://github.com/NEXSPACE-y/ZeLux`
  - Support: `https://github.com/NEXSPACE-y/ZeLux/issues`

---

## 日本語ストア掲載情報（ja-jp）

### アプリ名
```text
ZeLux
```

### 短い説明（Short description）
```text
裏の作業や通信を止めずに画面OFF＆ワンクリック消音できる超軽量ユーティリティ
```

### 説明（Description）
```text
ZeLux は、近年の Windows ノート PC（Modern Standby 対応機）で画面を消すとシステム全体がスリープに入り、裏で進めていたダウンロード・ビルド・リモート作業まで止まってしまう問題を解決する超軽量デスクトップツールです。

【主な機能】
・PC に合わせた 2 つの画面 OFF モードを自動判別＆ワンクリック切替
  - 「作業を止めない」：スリープと自動消灯を抑止しながら全モニターを黒画面で覆い、内蔵液晶（WMI）や外付けモニター（DDC/CI）の輝度を最小まで下げます。クリックまたはキー入力ですぐに元の明るさへ復帰します。
  - 「画面を完全に消す」：ディスプレイの物理電源 OFF を送信して液晶バックライトを完全に消灯します。
・ワンクリック音量ミュート同期：Windows のシステム音量ミュート状態をリアルタイムに表示し、スピーカーボタンから即座にミュート／解除できます。
・タスクトレイ常駐：閉じる／最小化でトレイに格納し、必要なときだけ素早く呼び出せます。
・グローバルホットキー：Ctrl+Alt+O（画面 OFF / 復帰）、Ctrl+Alt+M（音量ミュート切替）に対応。
・日英バイリンガル UI：OS 言語に応じた自動選択と、ウィンドウ右上の EN / JP ボタンによる即時切替に対応。
・安全設計：通信機能なし・外部ライブラリなし・異常終了時の次回起動時輝度復元機能付き。
```

### 機能（Product features・箇条書き）
```text
作業や通信を止めない暗転＋輝度0%モードと物理ディスプレイOFFの両対応
内蔵液晶（WMI）および外付けモニター（DDC/CI）の輝度自動低下・復元
ワンクリックでのシステム音量ミュート切替と状態同期
タスクトレイ常駐と最小化起動（--minimized）
グローバルホットキー（Ctrl+Alt+O / Ctrl+Alt+M）対応
日本語 / English のワンクリック UI 切り替え
```

### 検索キーワード（Search terms）
```text
画面OFF, 消音, ミュート, スリープ防止, モダンスタンバイ, 省電力, ユーティリティ
```

### 掲載用画像（Store Listing Screenshots / Icon）
- 掲載用アプリアイコン: `msix/store-assets/AppIcon-300x300.png`（300x300）
- 掲載用スクリーンショット: `docs/screenshot-main-ja.png` など（※ パートナーセンター要件上 1366x768 以上の画像が必要な場合は、デスクトップ背景上でアプリを開いたスクリーンショットを追加で撮影して登録してください）

---

## English Store Listing (en-us)

### App Name
```text
ZeLux
```

### Short Description
```text
Turn off your screen without interrupting background tasks, plus one-click audio mute.
```

### Description
```text
ZeLux is an ultra-lightweight Windows utility designed for modern laptops (Modern Standby PCs) where turning off the monitor often forces the entire system into sleep—stopping downloads, builds, and remote sessions.

Key Features:
- Two Screen-Off Modes with Automatic PC Detection:
  - Keep Awake: Prevents sleep and display power-off, covers all monitors in pure black, hides the cursor, and lowers brightness on both built-in panels (WMI) and external monitors (DDC/CI). Click or press any key to restore immediately.
  - Power Off: Sends hardware display power-off to completely turn off the monitor backlight.
- One-Click System Audio Mute: Syncs with Windows system volume mute status in real time and toggles mute with a single click.
- System Tray Residency: Minimizes cleanly to the system tray on close or minimize.
- Global Hotkeys: Ctrl+Alt+O to toggle screen-off, Ctrl+Alt+M to toggle audio mute.
- Bilingual UI (EN / JP): Instant one-click language switching in the top-right corner.
- Safe & Private: Zero network communication, zero telemetry, automatic brightness recovery on unexpected exit.
```

### Product Features
```text
Dual screen-off modes: Keep Awake (blackout + 0% brightness) and hardware Power Off
Brightness dimming and auto-restore for built-in (WMI) and external (DDC/CI) monitors
Real-time system audio mute toggle and status sync
System tray residency with optional Windows startup task
Global hotkeys (Ctrl+Alt+O and Ctrl+Alt+M)
Instant English / Japanese UI toggle
```

### Search Terms
```text
screen off, black screen, keep awake, mute audio, modern standby, monitor power, utility
```

---

## 審査担当者向け補足メモ（Notes for certification）

```text
ZeLux is a lightweight desktop utility written in C# (.NET Framework 4.x) packaged as a Desktop Bridge (MSIX) application.

Why runFullTrust is required:
- Controls display power state (WM_SYSCOMMAND / SC_MONITORPOWER) and inhibits system sleep during Keep Awake blackout (SetThreadExecutionState / PowerCreateRequest).
- Adjusts monitor brightness via WMI (root\wmi) and DDC/CI (dxva2.dll) and restores original brightness on wake.
- Integrates with Windows Core Audio API (IAudioEndpointVolume) to display and toggle system audio mute.
- Registers global hotkeys (Ctrl+Alt+O / Ctrl+Alt+M).

How to test:
1. Launch ZeLux. Click the left power button to test screen blackout (click or press any key to wake and restore brightness).
2. Click the right speaker button to toggle Windows system mute.
3. Click the top-right "EN" / "JP" button to switch language.
4. Click close (X) to minimize to the system tray; right-click the tray icon to switch modes, toggle hotkeys, open Windows startup settings, or exit.
```
