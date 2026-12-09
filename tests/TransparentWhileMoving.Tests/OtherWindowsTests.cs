using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving.Tests;

public sealed class OtherWindowsTests : IDisposable
{
    private const uint NoProcess = 0; // 除外するプロセスなし (テストのウィンドウは全部このプロセスにある)
    private readonly List<Form> _forms = [];

    public void Dispose()
    {
        foreach (var f in _forms) f.Dispose();
    }

    private Form NewForm(bool show = true, FormWindowState state = FormWindowState.Normal)
    {
        var form = new Form
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-2000, -2000),
            WindowState = state,
        };
        _forms.Add(form);
        if (show) form.Show();
        return form;
    }

    [Fact]
    public void Find_IncludesVisibleWindow()
    {
        var target = NewForm();
        var other = NewForm();
        Assert.Contains(other.Handle, OtherWindows.Find(target.Handle, NoProcess));
    }

    [Fact]
    public void Find_ExcludesTarget()
    {
        var target = NewForm();
        Assert.DoesNotContain(target.Handle, OtherWindows.Find(target.Handle, NoProcess));
    }

    [Fact]
    public void Find_ExcludesHiddenWindow()
    {
        var target = NewForm();
        var hidden = NewForm(show: false);
        Assert.DoesNotContain(hidden.Handle, OtherWindows.Find(target.Handle, NoProcess));
    }

    [Fact]
    public void Find_ExcludesMinimizedWindow()
    {
        var target = NewForm();
        var minimized = NewForm(state: FormWindowState.Minimized);
        Assert.DoesNotContain(minimized.Handle, OtherWindows.Find(target.Handle, NoProcess));
    }

    [Fact]
    public void Find_ExcludesToolWindow()
    {
        var target = NewForm();
        var tool = NewForm();
        tool.FormBorderStyle = FormBorderStyle.SizableToolWindow;
        Assert.True((GetWindowLongPtr(tool.Handle, GWL_EXSTYLE).ToInt64() & 0x80) != 0);
        Assert.DoesNotContain(tool.Handle, OtherWindows.Find(target.Handle, NoProcess));
    }

    [Fact]
    public void Find_ExcludesWindowsOfExcludedProcess()
    {
        var target = NewForm();
        var other = NewForm();
        Assert.DoesNotContain(other.Handle, OtherWindows.Find(target.Handle, (uint)Environment.ProcessId));
    }

    [Fact]
    public void Find_ExcludesTaskbar()
    {
        var taskbar = FindWindow("Shell_TrayWnd", null);
        Assert.NotEqual(IntPtr.Zero, taskbar);
        var target = NewForm();
        Assert.DoesNotContain(taskbar, OtherWindows.Find(target.Handle, NoProcess));
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? className, string? windowName);
}
