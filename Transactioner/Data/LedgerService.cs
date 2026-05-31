using Transactioner.Data.Models;

namespace Transactioner.Data;

public sealed class LedgerService
{
    private readonly LedgerRepository _repository;

    public LedgerService(LedgerRepository repository)
    {
        _repository = repository;
    }

    public async Task<LedgerSnapshot> GetSnapshotAsync(DateTime asOfDate, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var horizon = asOfDate.Date;
        var manualTransactions = await _repository.GetManualTransactionsAsync(ledger, cancellationToken);
        var scheduledTransactions = await _repository.GetScheduledTransactionsAsync(ledger, cancellationToken);

        var scheduleWindows = BuildScheduleWindows(scheduledTransactions);
        var entries = BuildLedgerEntries(manualTransactions, scheduleWindows, horizon);
        var balance = entries.Count == 0 ? 0m : entries[^1].RunningBalance;
        var activeSchedules = BuildActiveSchedules(scheduleWindows, horizon);

        return new LedgerSnapshot
        {
            AsOfDate = horizon,
            Balance = balance,
            Entries = entries,
            ActiveSchedules = activeSchedules,
            ManualTransactionCount = entries.Count(x => x.Source != "Scheduled"),
            ScheduledOccurrenceCount = entries.Count(x => x.Source == "Scheduled")
        };
    }

    public async Task AddManualTransactionAsync(CreateManualTransactionRequest request, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var signedAmount = request.DecreasesBalance ? -request.Amount : request.Amount;

        await _repository.AddManualTransactionAsync(new ManualTransactionEntity
        {
            Title = request.Title.Trim(),
            Notes = request.Notes?.Trim(),
            TransactionDate = request.TransactionDate.Date,
            Amount = signedAmount,
            Kind = (int)ManualTransactionKind.Standard,
            CreatedUtc = DateTime.UtcNow
        }, ledger, cancellationToken);
    }

    public async Task<bool> UpdateManualTransactionAsync(UpdateManualTransactionRequest request, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var manualTransactions = await _repository.GetManualTransactionsAsync(ledger, cancellationToken);
        var existing = manualTransactions.FirstOrDefault(x => x.Id == request.ManualTransactionId);
        if (existing is null)
        {
            return false;
        }

        var signedAmount = request.DecreasesBalance ? -request.Amount : request.Amount;

        return await _repository.UpdateManualTransactionAsync(new ManualTransactionEntity
        {
            Id = existing.Id,
            Title = request.Title.Trim(),
            Notes = request.Notes?.Trim(),
            TransactionDate = request.TransactionDate.Date,
            Amount = signedAmount,
            Kind = existing.Kind,
            CreatedUtc = existing.CreatedUtc
        }, ledger, cancellationToken);
    }

    public async Task<bool> DeleteManualTransactionAsync(long manualTransactionId, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        return await _repository.DeleteManualTransactionAsync(manualTransactionId, ledger, cancellationToken);
    }

    public async Task AddScheduledTransactionAsync(CreateScheduledTransactionRequest request, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var signedAmount = request.DecreasesBalance ? -request.WeeklyAmount : request.WeeklyAmount;

        await _repository.AddScheduledTransactionAsync(new ScheduledTransactionEntity
        {
            StreamKey = string.Empty,
            Title = request.Title.Trim(),
            Notes = request.Notes?.Trim(),
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate?.Date,
            WeeklyAmount = signedAmount,
            CreatedUtc = DateTime.UtcNow
        }, ledger, cancellationToken);
    }

    public async Task<bool> UpdateScheduledTransactionWindowAsync(UpdateScheduledTransactionWindowRequest request, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var scheduledTransactions = await _repository.GetScheduledTransactionsAsync(ledger, cancellationToken);
        var existing = scheduledTransactions.FirstOrDefault(x => x.Id == request.ScheduledTransactionId);
        if (existing is null)
        {
            return false;
        }

        var normalizedStartDate = request.StartDate.Date;
        var normalizedEndDate = request.EndDate?.Date;
        if (normalizedEndDate is not null && normalizedEndDate < normalizedStartDate)
        {
            return false;
        }

        return await _repository.UpdateScheduledTransactionWindowAsync(request.ScheduledTransactionId, normalizedStartDate, normalizedEndDate, ledger, cancellationToken);
    }

    public async Task AddBalanceAdjustmentAsync(CreateBalanceAdjustmentRequest request, LedgerKind ledger = LedgerKind.Rent, CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(request.EffectiveDate.Date, ledger, cancellationToken);
        var delta = request.TargetBalance - snapshot.Balance;

        await _repository.AddManualTransactionAsync(new ManualTransactionEntity
        {
            Title = request.Title.Trim(),
            Notes = request.Notes?.Trim(),
            TransactionDate = request.EffectiveDate.Date,
            Amount = delta,
            Kind = (int)ManualTransactionKind.BalanceAdjustment,
            CreatedUtc = DateTime.UtcNow
        }, ledger, cancellationToken);
    }

    private static List<LedgerEntry> BuildLedgerEntries(
        IReadOnlyList<ManualTransactionEntity> manualTransactions,
        IReadOnlyList<ScheduleWindow> scheduleWindows,
        DateTime horizon)
    {
        var pendingEntries = new List<PendingLedgerEntry>();

        foreach (var transaction in manualTransactions.Where(x => x.TransactionDate.Date <= horizon))
        {
            pendingEntries.Add(new PendingLedgerEntry
            {
                EntityId = transaction.Id,
                Date = transaction.TransactionDate.Date,
                Priority = transaction.Kind == (int)ManualTransactionKind.BalanceAdjustment ? 30 : 20,
                CreatedUtc = transaction.CreatedUtc,
                Title = transaction.Title,
                Notes = transaction.Notes,
                Amount = transaction.Amount,
                Source = transaction.Kind == (int)ManualTransactionKind.BalanceAdjustment ? "Balance Set" : "Manual",
                CanDelete = true,
                CanEdit = true
            });
        }

        foreach (var window in scheduleWindows)
        {
            if (window.StartDate > horizon)
            {
                continue;
            }

            var endDate = window.EffectiveEndDate > horizon ? horizon : window.EffectiveEndDate;
            for (var occurrence = window.StartDate; occurrence <= endDate; occurrence = occurrence.AddDays(7))
            {
                pendingEntries.Add(new PendingLedgerEntry
                {
                    EntityId = window.Id,
                    Date = occurrence,
                    Priority = 10,
                    CreatedUtc = window.CreatedUtc,
                    Title = window.Title,
                    Notes = window.Notes,
                    Amount = window.WeeklyAmount,
                    Source = "Scheduled",
                    CanDelete = false,
                    CanEdit = false
                });
            }
        }

        var orderedEntries = pendingEntries
            .OrderBy(x => x.Date)
            .ThenBy(x => x.Priority)
            .ThenBy(x => x.CreatedUtc)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var runningBalance = 0m;
        var materializedEntries = new List<LedgerEntry>(orderedEntries.Count);

        foreach (var entry in orderedEntries)
        {
            runningBalance += entry.Amount;
            materializedEntries.Add(new LedgerEntry
            {
                EntityId = entry.EntityId,
                Date = entry.Date,
                Source = entry.Source,
                Title = entry.Title,
                Notes = entry.Notes,
                Amount = entry.Amount,
                RunningBalance = runningBalance,
                CanDelete = entry.CanDelete,
                CanEdit = entry.CanEdit
            });
        }

        return materializedEntries;
    }

    private static List<ScheduledTransactionSummary> BuildActiveSchedules(
        IReadOnlyList<ScheduleWindow> scheduleWindows,
        DateTime horizon)
    {
        return scheduleWindows
            .Where(x => x.StartDate <= horizon && x.EffectiveEndDate >= horizon)
            .OrderBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.StartDate)
            .Select(x => new ScheduledTransactionSummary
            {
                Id = x.Id,
                Title = x.Title,
                Notes = x.Notes,
                StartDate = x.StartDate,
                ExplicitEndDate = x.ExplicitEndDate,
                EffectiveEndDate = x.EffectiveEndDate,
                NextOccurrenceDate = GetNextOccurrence(x.StartDate, horizon),
                WeeklyAmount = x.WeeklyAmount
            })
            .ToList();
    }

    private static IReadOnlyList<ScheduleWindow> BuildScheduleWindows(IReadOnlyList<ScheduledTransactionEntity> scheduledTransactions)
    {
        return scheduledTransactions
            .OrderBy(x => x.StartDate)
            .ThenBy(x => x.CreatedUtc)
            .Select(x =>
            {
                var effectiveEndDate = x.EndDate?.Date ?? DateTime.MaxValue.Date;
                return new ScheduleWindow
                {
                    Id = x.Id,
                    Title = x.Title,
                    Notes = x.Notes,
                    StartDate = x.StartDate.Date,
                    ExplicitEndDate = x.EndDate?.Date,
                    EffectiveEndDate = effectiveEndDate,
                    WeeklyAmount = x.WeeklyAmount,
                    CreatedUtc = x.CreatedUtc
                };
            })
            .Where(x => x.EffectiveEndDate >= x.StartDate)
            .ToList();
    }

    private static DateTime GetNextOccurrence(DateTime startDate, DateTime horizon)
    {
        var occurrence = startDate.Date;

        while (occurrence < horizon.Date)
        {
            occurrence = occurrence.AddDays(7);
        }

        return occurrence;
    }

    private sealed class PendingLedgerEntry
    {
        public long? EntityId { get; init; }
        public required DateTime Date { get; init; }
        public required int Priority { get; init; }
        public required DateTime CreatedUtc { get; init; }
        public required string Source { get; init; }
        public required string Title { get; init; }
        public string? Notes { get; init; }
        public required decimal Amount { get; init; }
        public required bool CanDelete { get; init; }
        public required bool CanEdit { get; init; }
    }

    private sealed class ScheduleWindow
    {
        public required long Id { get; init; }
        public required string Title { get; init; }
        public string? Notes { get; init; }
        public required DateTime StartDate { get; init; }
        public DateTime? ExplicitEndDate { get; init; }
        public required DateTime EffectiveEndDate { get; init; }
        public required decimal WeeklyAmount { get; init; }
        public required DateTime CreatedUtc { get; init; }
    }
}
