# TransparentWhileMoving

ウィンドウをマウスで移動・リサイズしている間だけ半透明にする、Windows のタスクトレイ常駐アプリです。後ろのウィンドウを見ながら位置やサイズを合わせられます。

- 移動・リサイズが終わると元の見た目に戻ります
- 不透明度は 20〜90% の範囲で設定できます (既定 50%)
- オプションで、移動・リサイズ中に**他のウィンドウも**半透明にできます
- 管理者権限は不要です

## 動作環境

- Windows 10 / 11 (x64)

## インストール

1. [Releases](../../releases) から `TransparentWhileMoving-v<バージョン>-win-x64.zip` をダウンロードし、好きなフォルダーに展開します。.NET ランタイムは exe に同梱されているので、別途インストールする必要はありません。
2. `TransparentWhileMoving.exe` を実行すると、タスクトレイにアイコンが表示されます。

更新するときは、終了してから exe を新しいものに置き換えます。設定はそのまま引き継がれます。

> [!NOTE]
> exe はコード署名していないため、初回起動時に Windows SmartScreen の警告が出ることがあります。「詳細情報」→「実行」で起動できます。

## 使い方

ウィンドウのタイトルバーをドラッグして移動する、または枠をドラッグしてリサイズすると、その間だけウィンドウが半透明になります。

タスクトレイのアイコンを右クリックすると、次のメニューが表示されます。

| メニュー | 内容 |
|---|---|
| 有効 | 透過のオン/オフを切り替えます |
| 設定... | 設定画面を開きます (アイコンのダブルクリックでも開きます) |
| Windows 起動時に開始 | サインイン時に自動で起動するかどうかを切り替えます |
| 終了 | アプリを終了します。透過中のウィンドウは元に戻ります |

### 設定画面

- **不透明度**: 移動・リサイズ中のウィンドウの不透明度です。スライダーを動かすと、設定画面自体がその不透明度になり、見え方を確かめられます。
- **移動・リサイズ中は他のウィンドウも透過する**: オンにすると、画面上の他のウィンドウも、指定した不透明度で半透明になります。デスクトップとタスクバーは対象外です。

### 透過されないウィンドウ

- 管理者として実行しているウィンドウ (このアプリを通常の権限で動かしている場合)
- 自分で透過を描画しているウィンドウ (一部のアプリ)

## アンインストール

1. トレイメニューで「Windows 起動時に開始」をオフにしてから「終了」します。
2. `TransparentWhileMoving.exe` を削除します。
3. 設定ファイルのフォルダー `%APPDATA%\TransparentWhileMoving` を削除します。

「Windows 起動時に開始」をオフにせずに exe を削除した場合は、レジストリの `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` にある値 `TransparentWhileMoving` を削除してください (「設定」→「アプリ」→「スタートアップ」からも無効にできます)。

## ビルド

必要なもの: [.NET 11 SDK](https://dotnet.microsoft.com/download)

```powershell
# ビルドとテスト
dotnet build
dotnet test

# 配布用の単一 exe (.NET ランタイム同梱) を作る
dotnet publish src/TransparentWhileMoving -p:PublishProfile=win-x64-single
# → publish/win-x64/TransparentWhileMoving.exe
```

## ドキュメント

- [設計](docs/design.md) — 仕組み、仕様、これまでの経緯
- [開発の指針](docs/development.md) — コードを変更するときの約束ごと
- [既知の問題](docs/known-issues.md)

## ライセンス

[MIT License](LICENSE)

配布している exe には .NET ランタイム (MIT License) が含まれています。そのライセンスと第三者の著作権表示は、zip 内の `dotnet-LICENSE.txt` と `dotnet-THIRD-PARTY-NOTICES.txt` にあります。
