using HomeSensors.Model.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HomeSensors.Test;

/// <summary>
/// Runs the real model on an in-memory SQLite database so constraints and query translation behave like a relational database.
/// The database lasts until this is disposed.
/// </summary>
internal sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public static DateTimeOffset Now { get; } = new(2002, 2, 2, 22, 22, 22, TimeSpan.Zero);

    public static TimeProvider TimeProvider { get; } = new FixedTimeProvider(Now);

    public HomeSensorsContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<HomeSensorsContext>()
            .UseSqlite(_connection)
            .Options;

        return new HomeSensorsContext(options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
