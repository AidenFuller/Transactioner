namespace Transactioner.Data.Models;

public sealed class ScheduledTransactionSummary
{
    public required long Id { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; init; }
    public required DateTime StartDate { get; init; }
    public DateTime? ExplicitEndDate { get; init; }
    public required DateTime EffectiveEndDate { get; init; }
    public required DateTime NextOccurrenceDate { get; init; }
    public required decimal WeeklyAmount { get; init; }
}
