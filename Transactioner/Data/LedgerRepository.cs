using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.Data.Sqlite;
using Transactioner.Data.Models;

namespace Transactioner.Data;

public sealed class LedgerRepository
{
    private readonly DataOptions _dataOptions;

    public LedgerRepository(IHostEnvironment environment)
    {
        var configuredDataDirectory = Environment.GetEnvironmentVariable("TRANSACTIONER_DATA_DIR");
        var dataDirectory = string.IsNullOrWhiteSpace(configuredDataDirectory)
            ? Path.Combine(environment.ContentRootPath, "App_Data")
            : Path.GetFullPath(configuredDataDirectory);

        Directory.CreateDirectory(dataDirectory);

        var databasePath = Path.Combine(dataDirectory, "transactioner.sqlite");
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        };

        var connectionString = builder.ToString();
        _dataOptions = new DataOptions().UseSQLite(connectionString);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();

        const string manualTransactionsSql = """
            CREATE TABLE IF NOT EXISTS ManualTransactions
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Notes TEXT NULL,
                TransactionDate TEXT NOT NULL,
                Amount NUMERIC NOT NULL,
                Kind INTEGER NOT NULL,
                CreatedUtc TEXT NOT NULL
            );
            """;

        const string scheduledTransactionsSql = """
            CREATE TABLE IF NOT EXISTS ScheduledTransactions
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StreamKey TEXT NOT NULL,
                Title TEXT NOT NULL,
                Notes TEXT NULL,
                StartDate TEXT NOT NULL,
                EndDate TEXT NULL,
                WeeklyAmount NUMERIC NOT NULL,
                CreatedUtc TEXT NOT NULL
            );
            """;

        db.Execute(manualTransactionsSql);
        db.Execute(scheduledTransactionsSql);
        await Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ManualTransactionEntity>> GetManualTransactionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        return await db.GetTable<ManualTransactionEntity>()
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduledTransactionEntity>> GetScheduledTransactionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        return await db.GetTable<ScheduledTransactionEntity>()
            .OrderBy(x => x.StreamKey)
            .ThenBy(x => x.StartDate)
            .ThenBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddManualTransactionAsync(ManualTransactionEntity transaction, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        db.Insert(transaction);
        await Task.CompletedTask;
    }

    public async Task AddScheduledTransactionAsync(ScheduledTransactionEntity transaction, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        db.Insert(transaction);
        await Task.CompletedTask;
    }

    public async Task<bool> DeleteManualTransactionAsync(long transactionId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        var deleted = await db.GetTable<ManualTransactionEntity>()
            .Where(x => x.Id == transactionId)
            .DeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task<bool> UpdateManualTransactionAsync(ManualTransactionEntity transaction, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        var updated = await db.GetTable<ManualTransactionEntity>()
            .Where(x => x.Id == transaction.Id)
            .Set(x => x.Title, transaction.Title)
            .Set(x => x.Notes, transaction.Notes)
            .Set(x => x.TransactionDate, transaction.TransactionDate)
            .Set(x => x.Amount, transaction.Amount)
            .UpdateAsync(cancellationToken);
        return updated > 0;
    }

    public async Task<bool> UpdateScheduledTransactionWindowAsync(long scheduledTransactionId, DateTime startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection();
        var updated = await db.GetTable<ScheduledTransactionEntity>()
            .Where(x => x.Id == scheduledTransactionId)
            .Set(x => x.StartDate, startDate)
            .Set(x => x.EndDate, endDate)
            .UpdateAsync(cancellationToken);
        return updated > 0;
    }

    private DataConnection CreateConnection()
    {
        return new DataConnection(_dataOptions);
    }
}
