namespace TransparentWhileMoving.Tests;

public sealed class CrashRecoveryTests
{
    private readonly List<string> _calls = [];
    private Exception? _reported;

    private CrashRecovery Create(Action? restore = null) => new(
        restore ?? (() => _calls.Add("restore")),
        ex => { _calls.Add("report"); _reported = ex; },
        () => _calls.Add("exit"));

    [Fact]
    public void ThreadException_RestoresWindowsThenReportsThenExits()
    {
        var error = new InvalidOperationException("boom");
        Create().OnThreadException(null, new ThreadExceptionEventArgs(error));
        Assert.Equal(["restore", "report", "exit"], _calls);
        Assert.Same(error, _reported);
    }

    [Fact]
    public void ThreadException_RestoreFails_StillReportsAndExits()
    {
        var recovery = Create(() => throw new InvalidOperationException("restore failed"));
        recovery.OnThreadException(null, new ThreadExceptionEventArgs(new Exception("boom")));
        Assert.Equal(["report", "exit"], _calls);
    }

    [Fact]
    public void UnhandledException_RestoresWindows()
    {
        Create().OnUnhandledException(null, new UnhandledExceptionEventArgs(new Exception("boom"), isTerminating: true));
        Assert.Equal(["restore"], _calls);
    }

    [Fact]
    public void UnhandledException_RestoreFails_DoesNotThrow()
    {
        var recovery = Create(() => throw new InvalidOperationException("restore failed"));
        var ex = Record.Exception(() =>
            recovery.OnUnhandledException(null, new UnhandledExceptionEventArgs(new Exception("boom"), isTerminating: true)));
        Assert.Null(ex);
    }
}
