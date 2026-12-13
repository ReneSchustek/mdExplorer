using MdExplorer.Core.Abstractions;
using MdExplorer.Data.Options;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MdExplorer.Data.Tests;

/// <summary>
/// Der erste Start mit leerer Datenbank spielt die ganze Migrationskette ein. SQLite baut dabei
/// Tabellen neu auf; EF Core warnt dann für jeden Umbau, dass <c>PRAGMA foreign_keys</c> in einer
/// Transaktion wirkungslos ist. Auf leeren Tabellen ist das ohne Folgen, und eine Warnung, die
/// jeder frische Start auslöst, übertönt im Protokoll echte.
/// </summary>
public sealed class FreshDatabaseMigrationLogTests : IDisposable
{
    private readonly string _directory;
    private readonly CollectingLoggerProvider _logs = new();
    private readonly ServiceProvider _services;

    public FreshDatabaseMigrationLogTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "MdExplorer.Tests.Db", nameof(FreshDatabaseMigrationLogTests));
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        _ = Directory.CreateDirectory(_directory);
        string databasePath = Path.Combine(_directory, "index.db");

        ServiceCollection services = new();
        _ = services.AddLogging(builder => builder.AddProvider(_logs));
        _ = services.AddOptions<DatabaseOptions>().Configure(o => o.DatabasePath = databasePath);
        _ = services.AddData();
        _services = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _logs.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task MigrateAsync_OnANewDatabase_LogsNoWarning()
    {
        await _services.GetRequiredService<IDatabaseMigrator>().MigrateAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Empty(_logs.Warnings);
    }

    /// <summary>Sammelt Warnungen und Fehler aller Protokollkategorien.</summary>
    private sealed class CollectingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _warnings = [];

        public IReadOnlyList<string> Warnings
        {
            get
            {
                lock (_warnings)
                {
                    return [.. _warnings];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => new Collector(this);

        public void Dispose()
        {
        }

        /// <summary>Der Protokollierer, den <see cref="CollectingLoggerProvider"/> je Kategorie ausgibt.</summary>
        private sealed class Collector(CollectingLoggerProvider owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel < LogLevel.Warning)
                {
                    return;
                }

                lock (owner._warnings)
                {
                    owner._warnings.Add(formatter(state, exception));
                }
            }
        }
    }
}
