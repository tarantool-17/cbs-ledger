using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace Ledger.Api.Tests;

/// <summary>Collects log output, formatted by the same JSON formatter the API uses.</summary>
public sealed class LogLines : ILoggerProvider
{
    private static readonly ConsoleFormatter Json = new ServiceCollection()
        .AddLogging(b => b.AddJsonConsole()).BuildServiceProvider()
        .GetServices<ConsoleFormatter>().Single(f => f.Name == ConsoleFormatterNames.Json);

    private readonly ConcurrentQueue<string> _output = new();

    /// <summary>Every physical line written, which must each be valid JSON.</summary>
    public JsonElement[] All => [.. string.Concat(_output).Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => JsonDocument.Parse(line).RootElement)];

    /// <summary>The operation log lines, as "level operation outcome reference amount http status code".</summary>
    public string[] Operations => [.. All
        .Where(l => l.GetProperty("Category").GetString() == typeof(OperationLog).FullName)
        .Select(l =>
        {
            var s = l.GetProperty("State");
            return string.Join(' ', new[] { "Operation", "Outcome", "Reference", "AmountMinor", "HttpStatus", "TransactionStatus", "Code" }
                .Select(name => s.GetProperty(name) is { ValueKind: not JsonValueKind.Null } v ? v.ToString() : "-")
                .Prepend(l.GetProperty("LogLevel").GetString()));
        })];

    public ILogger CreateLogger(string category) => new Logger(category, _output);

    public void Dispose() { }

    private sealed class Logger(string category, ConcurrentQueue<string> output) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => level != LogLevel.None;

        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var writer = new StringWriter();
            Json.Write(new LogEntry<TState>(level, category, id, state, exception, formatter), null, writer);
            output.Enqueue(writer.ToString());
        }
    }
}
