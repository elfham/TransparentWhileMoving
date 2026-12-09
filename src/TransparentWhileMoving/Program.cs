namespace TransparentWhileMoving;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\TransparentWhileMoving.SingleInstance", out var createdNew);
        if (!createdNew) return; // 既に起動している

        try
        {
            StartupRegistration.CreateDefault().RefreshPathIfEnabled();
        }
        catch (Exception)
        {
            // レジストリに書けなくても起動は続ける
        }

        ApplicationConfiguration.Initialize();
        // UI スレッドの例外を標準のエラーダイアログではなく自前で受け取る (コントロール作成前に設定が必要)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        var context = new TrayApplicationContext();
        var recovery = new CrashRecovery(context.RestoreWindows, ShowCrash, Application.Exit);
        Application.ThreadException += recovery.OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += recovery.OnUnhandledException;

        Application.Run(context);
    }

    private static void ShowCrash(Exception ex) =>
        MessageBox.Show(
            $"予期しないエラーが発生したため、TransparentWhileMoving を終了します。\n透過中のウィンドウは元に戻しました。\n\n{ex.Message}",
            "TransparentWhileMoving", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
