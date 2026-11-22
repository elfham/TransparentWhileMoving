# 既知の問題

初回実装 (2026-11-22) のコードレビューで見つかり、対応を後回しにした項目です。

## 1. 高 DPI で設定画面のスライダーが小さく見える・ぼやける

- 場所: `src/TransparentMoving/SettingsForm.cs`
- 症状: 表示スケール 150〜200% で、スライダーが文字に比べて小さく見えます。DPI の異なる 2 枚目のモニターでは、画面全体がぼやけます。
- 原因:
  - `AutoScaleMode.Dpi` を設定していますが、`AutoScaleDimensions` を設定していないため拡大されません。
  - TrackBar の幅が `Width = 320` で固定です。
  - アプリの DPI 対応が SystemAware のままです。
- 対応案:
  - コントロールを作る前に `AutoScaleDimensions = new SizeF(96F, 96F)` を設定するか、幅を `LogicalToDeviceUnits(320)` にします。
  - csproj に `<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>` を追加します。

## 2. 予期しないエラーで落ちると、透過中のウィンドウが戻らない

- 場所: `src/TransparentMoving/Program.cs`
- 症状: UI スレッドで想定外の例外が起きると、WinForms 標準のエラーダイアログが出ます。そこで「終了」を選ぶと `ExitThreadCore` を通らないため、`TransparencyManager.RestoreAll()` が呼ばれず、ドラッグ中のウィンドウが半透明のまま残ります。
- 対応案: `Application.ThreadException` と `AppDomain.CurrentDomain.UnhandledException` にハンドラーを登録し、その中で `RestoreAll()` を呼びます。

## 3. 対象のアプリが応答しないと、このアプリも固まる

- 場所: `src/TransparentMoving/TransparencyManager.cs`(`SetWindowLongPtr` の呼び出し)
- 症状: 別プロセスのウィンドウに対する `SetWindowLongPtr(GWL_EXSTYLE)` は、相手に WM_STYLECHANGING / WM_STYLECHANGED を送り、処理が終わるまで待ちます。移動が終わった直後に相手が応答しなくなると、トレイアプリ全体が止まります。ほかのウィンドウの復元もできなくなります。
- 対応案: 通常の利用では許容範囲と判断しました。対応するなら、スタイル変更をタイムアウト付きの方式に置き換えるか、別スレッドで行う方法を検討します。

## 4. ごく短いクリックで、ウィンドウが半透明のまま残る可能性(未検証)

- 場所: `src/TransparentMoving/TransparencyManager.cs` の `Begin`
- 想定している状況: `SetWindowLongPtr` が相手の応答を待っている間に、移動終了の通知(END)が届くと、その場で `End` が実行される可能性があります。その場合、`End` が元の状態に戻した後で `Begin` の残りが半透明を設定し、しかも記録が消えているため、そのウィンドウは半透明のまま残ります。タイトルバーをごく短くクリックしたときに起こりえます。
- 対応案: `Begin` の最後で `SetLayeredWindowAttributes` を呼んだ後に `_saved.ContainsKey(hwnd)` を確認し、記録が消えていれば元に戻します。
- 補足: 次に別のウィンドウを動かすと、記録のないウィンドウは戻らないため、自然には解消しません。

## 5. 設定ファイルが空・`null` の場合のテストがない

- 場所: `tests/TransparentMoving.Tests/SettingsStoreTests.cs`
- 状況: 空のファイルや、中身が `null` だけのファイルでも既定値で起動することは、コードを読んで確認済みです。回帰を防ぐテストだけがありません。
- 対応案: `Load_EmptyFile_ReturnsDefaults` と `Load_NullJson_ReturnsDefaults` を追加します。
