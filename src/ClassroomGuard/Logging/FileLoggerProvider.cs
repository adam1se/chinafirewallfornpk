using Microsoft.Extensions.Logging;

namespace ClassroomGuard.Logging;

public sealed class FileLoggerProvider(string logsDir) : ILoggerProvider
{
    private static readonly object Gate = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(logsDir);

    public void Dispose() { }

    private sealed class FileLogger(string logsDir) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var message = formatter(state, exception);
            if (exception is not null) message += Environment.NewLine + exception;
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logLevel}] {message}{Environment.NewLine}";
            var file = Path.Combine(logsDir, $"guard-{DateTime.Now:yyyyMMdd}.log");

            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(logsDir);
                    File.AppendAllText(file, line);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
