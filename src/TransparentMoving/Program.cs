namespace TransparentMoving;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\TransparentMoving.SingleInstance", out var createdNew);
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
        Application.Run(new TrayApplicationContext());
    }
}
