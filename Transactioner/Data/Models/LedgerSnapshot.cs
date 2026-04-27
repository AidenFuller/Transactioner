namespace Transactioner.Data.Models;

public sealed class LedgerSnapshot
{
    public required DateTime AsOfDate { get; init; }
    public required decimal Balance { get; init; }
    public required IReadOnlyList<LedgerEntry> Entries { get; init; }
    public required IReadOnlyList<ScheduledTransactionSummary> ActiveSchedules { get; init; }
    public required int ManualTransactionCount { get; init; }
    public required int ScheduledOccurrenceCount { get; init; }
}
