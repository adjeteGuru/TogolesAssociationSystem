using Microsoft.Extensions.Logging;
using System.Text;
using Xunit.Abstractions;
namespace TogoleseSolidarity.SystemsTests.Helpers;

internal sealed class XUnitLogger<T> : XUnitLogger, ILogger<T>
{
    public XUnitLogger(ITestOutputHelper testOutputHelper, LoggerExternalScopeProvider scopeProvider)
        : base(testOutputHelper, scopeProvider, typeof(T).FullName ?? "Unknown")
    {
    }
}

internal class XUnitLogger : ILogger
{
    private readonly ITestOutputHelper _testOutputHelper;
    private readonly LoggerExternalScopeProvider _scopeProvider;
    private readonly string _categoryName;

    public XUnitLogger(ITestOutputHelper output, LoggerExternalScopeProvider scopeProvider, string categoryName)
    {
        _testOutputHelper = output;
        _scopeProvider = scopeProvider;
        _categoryName = categoryName;
    }

    public IDisposable BeginScope<TState>(TState state) => _scopeProvider.Push(state);

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        if (formatter == null) return;

        var sb = new StringBuilder();
        sb.Append(GetLogLevelString(logLevel))
            .Append(" [").Append(_categoryName).Append("] ")
            .Append(formatter(state, exception));

        if (exception != null)
        {
            sb.AppendLine().Append(exception);
        }

        _scopeProvider.ForEachScope((scope, state) =>
        {
            state.AppendLine()
            .Append("=> ").Append(scope);
        }, sb);

        _testOutputHelper.WriteLine(sb.ToString());
    }

    private string GetLogLevelString(LogLevel logLevel)
    {
        return logLevel switch
        {
            LogLevel.Trace => "TRACE",
            LogLevel.Debug => "DEBUG",
            LogLevel.Information => "INFO ",
            LogLevel.Warning => "WARN ",
            LogLevel.Error => "ERROR",
            LogLevel.Critical => "CRIT ",
            _ => "NONE "
        };
    }
}
