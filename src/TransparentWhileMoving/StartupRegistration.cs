using Microsoft.Win32;

namespace TransparentWhileMoving;

/// <summary>HKCU の Run キーへの登録で「Windows 起動時に開始」を切り替える。</summary>
public sealed class StartupRegistration(string runKeyPath, string valueName, string exePath)
{
    public const string DefaultRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string DefaultValueName = "TransparentWhileMoving";

    public static StartupRegistration CreateDefault() =>
        new(DefaultRunKey, DefaultValueName, Environment.ProcessPath ?? Application.ExecutablePath);

    private string QuotedExePath => $"\"{exePath}\"";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(runKeyPath);
            return key?.GetValue(valueName) is not null;
        }
    }

    public void Enable()
    {
        using var key = Registry.CurrentUser.CreateSubKey(runKeyPath);
        key.SetValue(valueName, QuotedExePath);
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    /// <summary>登録済みなら、値を現在の exe パスに更新する (exe を移動した場合の対策)。</summary>
    public void RefreshPathIfEnabled()
    {
        if (IsEnabled) Enable();
    }
}
