# 開発の指針

## 構成

```
src/TransparentWhileMoving/         アプリ本体
tests/TransparentWhileMoving.Tests/ テスト (xUnit)
tools/generate-icon.ps1             アプリアイコン (app.ico) の生成スクリプト
docs/                               設計・開発のドキュメント
```

## ビルドとテスト

```powershell
dotnet build
dotnet test
```

配布用の exe は `dotnet publish src/TransparentWhileMoving -p:PublishProfile=win-x64-single` で `publish/win-x64/` に出力される。

## 守ること

- **ウィンドウを半透明のまま残さない**。どの経路 (通常の終了、終了通知の欠落、例外、アプリの終了) でも元に戻ることを最優先にする
- **他のアプリを待たない**。フックの通知は UI スレッドで受けるため、相手のウィンドウの応答を待つ API (`SendMessage` など) を使うと、相手が固まったときにこちらも固まる
- フックのコールバック (`MoveSizeHook.OnWinEvent`) から例外を外に出さない。ネイティブから呼ばれるため、プロセスが即終了する
- 管理者権限を必要にしない (昇格を要求するマニフェストを付けない)
- UI の文言は日本語

## テスト

- 自動テスト: 設定の保存・読込、スタートアップ登録 (テスト用のレジストリキーを使う)、透過と復元 (テスト内で作ったウィンドウを使う) など
- 手動テスト: 実際のウィンドウを移動・リサイズして、透過と復元を確かめる。変更した内容に応じて、次の場合も確かめる
  - 元から半透明のウィンドウ (終了後に元の不透明度に戻るか)
  - ごく短いクリック、ドラッグ中のウィンドウの終了
  - DPI の異なる複数のモニター

## アイコン

`app.ico` は `tools/generate-icon.ps1` で生成している。デザインを変えるときはスクリプトを編集して再生成し、両方をコミットする。

```powershell
pwsh tools/generate-icon.ps1 -PreviewPath preview.png
```

## コミット

メッセージは [Conventional Commits](https://www.conventionalcommits.org/) の形式 (`feat:`, `fix:`, `test:`, `build:`, `docs:` など) で書く。
