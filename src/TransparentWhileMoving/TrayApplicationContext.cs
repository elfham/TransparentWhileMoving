namespace TransparentWhileMoving;

/// <summary>トレイ常駐の本体。フックの通知を受けて透過を切り替え、メニューから設定を変える。</summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly StartupRegistration _startup = StartupRegistration.CreateDefault();
    private readonly TransparencyManager _transparency = new();
    private readonly MoveSizeHook _hook = new();
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _enabledItem;
    private readonly ToolStripMenuItem _startupItem;
    private AppSettings _settings;
    private SettingsForm? _settingsForm;

    public TrayApplicationContext()
    {
        _settings = _store.Load();

        _enabledItem = new ToolStripMenuItem("有効", null, (_, _) => ToggleEnabled()) { Checked = _settings.Enabled };
        _startupItem = new ToolStripMenuItem("Windows 起動時に開始", null, (_, _) => ToggleStartup());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_enabledItem);
        menu.Items.Add("設定...", null, (_, _) => ShowSettings());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("終了", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _startupItem.Checked = _startup.IsEnabled;

        _icon = new NotifyIcon
        {
            Icon = AppIcon.Load(SystemInformation.SmallIconSize),
            Text = "TransparentWhileMoving",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => ShowSettings();

        _hook.Started += OnMoveSizeStarted;
        _hook.Ended += hwnd => _transparency.End(hwnd);
    }

    private void OnMoveSizeStarted(IntPtr hwnd)
    {
        if (!_settings.Enabled) return;
        IReadOnlyCollection<IntPtr> others = _settings.OthersEnabled
            ? OtherWindows.Find(hwnd, (uint)Environment.ProcessId)
            : [];
        _transparency.Begin(hwnd, _settings.OpacityPercent, others, _settings.OthersOpacityPercent);
    }

    private void ToggleEnabled()
    {
        UpdateSettings(_settings with { Enabled = !_settings.Enabled });
        _enabledItem.Checked = _settings.Enabled;
    }

    private void ToggleStartup()
    {
        try
        {
            if (_startup.IsEnabled) _startup.Disable();
            else _startup.Enable();
        }
        catch (Exception ex)
        {
            ShowError("スタートアップの設定を変更できませんでした。", ex);
        }
    }

    private void ShowSettings()
    {
        if (_settingsForm is not null)
        {
            _settingsForm.Activate();
            return;
        }

        using (_settingsForm = new SettingsForm(_settings))
        {
            if (_settingsForm.ShowDialog() == DialogResult.OK)
            {
                var result = _settingsForm.Result;
                UpdateSettings(_settings with
                {
                    OpacityPercent = result.OpacityPercent,
                    OthersEnabled = result.OthersEnabled,
                    OthersOpacityPercent = result.OthersOpacityPercent,
                });
            }
        }
        _settingsForm = null;
    }

    private void UpdateSettings(AppSettings updated)
    {
        _settings = updated.Normalize();
        try
        {
            _store.Save(_settings);
        }
        catch (Exception ex)
        {
            ShowError("設定を保存できませんでした。", ex);
        }
    }

    private static void ShowError(string message, Exception ex) =>
        MessageBox.Show($"{message}\n\n{ex.Message}", "TransparentWhileMoving", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>透過中のウィンドウをすべて元に戻す (異常終了時の後始末用)。</summary>
    public void RestoreWindows() => _transparency.RestoreAll();

    protected override void ExitThreadCore()
    {
        _transparency.RestoreAll();
        _hook.Dispose();
        _icon.Visible = false;
        _icon.Icon?.Dispose(); // NotifyIcon は自分の Icon を破棄しない
        _icon.Dispose();
        base.ExitThreadCore();
    }
}
