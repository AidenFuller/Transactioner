using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.Data.Sqlite;
using Transactioner.Data.Models;

namespace Transactioner.Data;

public sealed class LedgerRepository
{
    private readonly IReadOnlyDictionary<LedgerKind, DataOptions> _dataOptionsByLedger;

    public LedgerRepository(IHostEnvironment environment)
    {
        var configuredDataDirectory = Environment.GetEnvironmentVariable("TRANSACTIONER_DATA_DIR");
        var dataDirectory = string.IsNullOrWhiteSpace(configuredDataDirectory)
            ? Path.Combine(environment.ContentRootPath, "App_Data")
            : Path.GetFullPath(configuredDataDirectory);

        Directory.CreateDirectory(dataDirectory);

        _dataOptionsByLedger = new Dictionary<LedgerKind, DataOptions>
        {
            [LedgerKind.Rent] = CreateDataOptions(Path.Combine(dataDirectory, "transactioner.sqlite")),
            [LedgerKind.Charging] = CreateDataOptions(Path.Combine(dataDirectory, "charging.sqlite"))
        };
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        foreach (var ledger in _dataOptionsByLedger.Keys)
        {
            await InitializeAsync(ledger, cancellationToken);
        }
    }

    private async Task InitializeAsync(LedgerKind ledger, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);

        await db.CreateTableAsync<ManualTransactionEntity>(tableOptions: TableOptions.CreateIfNotExists, token: cancellationToken);
        await db.CreateTableAsync<ScheduledTransactionEntity>(tableOptions: TableOptions.CreateIfNotExists, token: cancellationToken);

        await Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ManualTransactionEntity>> GetManualTransactionsAsync(LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        return await db.GetTable<ManualTransactionEntity>()
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduledTransactionEntity>> GetScheduledTransactionsAsync(LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        return await db.GetTable<ScheduledTransactionEntity>()
            .OrderBy(x => x.StreamKey)
            .ThenBy(x => x.StartDate)
            .ThenBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddManualTransactionAsync(ManualTransactionEntity transaction, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        await db.InsertAsync(transaction, token: cancellationToken);
        await Task.CompletedTask;
    }

    public async Task AddScheduledTransactionAsync(ScheduledTransactionEntity transaction, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        await db.InsertAsync(transaction, token: cancellationToken);
        await Task.CompletedTask;
    }

    public async Task<bool> DeleteManualTransactionAsync(long transactionId, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        var deleted = await db.GetTable<ManualTransactionEntity>()
            .Where(x => x.Id == transactionId)
            .DeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task<bool> UpdateManualTransactionAsync(ManualTransactionEntity transaction, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        var updated = await db.GetTable<ManualTransactionEntity>()
            .Where(x => x.Id == transaction.Id)
            .Set(x => x.Title, transaction.Title)
            .Set(x => x.Notes, transaction.Notes)
            .Set(x => x.TransactionDate, transaction.TransactionDate)
            .Set(x => x.Amount, transaction.Amount)
            .UpdateAsync(cancellationToken);
        return updated > 0;
    }

    public async Task<bool> UpdateScheduledTransactionWindowAsync(long scheduledTransactionId, DateTime startDate, DateTime? endDate, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        await using var db = CreateConnection(ledger);
        var updated = await db.GetTable<ScheduledTransactionEntity>()
            .Where(x => x.Id == scheduledTransactionId)
            .Set(x => x.StartDate, startDate)
            .Set(x => x.EndDate, endDate)
            .UpdateAsync(cancellationToken);
        return updated > 0;
    }

    private static DataOptions CreateDataOptions(string databasePath)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        };

        return new DataOptions().UseSQLite(builder.ToString());
    }

    private DataConnection CreateConnection(LedgerKind ledger)
    {
        return new DataConnection(_dataOptionsByLedger[ledger]);
    }
}
