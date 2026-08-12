using CompanyManagement.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CompanyManagement.UnitTests;

/// <summary>
/// SQLite in-memory baza. Bağlantı açıq qaldığı müddətdə baza yaşayır, dispose
/// olunanda tamamilə silinir - testlər bir-birinə təsir etmir.
/// InMemory provider-dən fərqli olaraq unikal indeksləri və tranzaksiyanı dəstəkləyir.
/// </summary>
public sealed class TestDb : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Context { get; }

    private TestDb(SqliteConnection connection, AppDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public static TestDb Create()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .EnableSensitiveDataLogging()
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();

        return new TestDb(connection, context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
