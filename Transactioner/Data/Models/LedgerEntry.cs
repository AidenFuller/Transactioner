namespace Transactioner.Data.Models;

public sealed class LedgerEntry
{
    public long? EntityId { get; init; }
    public required DateTime Date { get; init; }
    public required string Source { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; init; }
    public required decimal Amount { get; init; }
    public required decimal RunningBalance { get; init; }
    public bool CanDelete { get; init; }
    public bool CanEdit { get; init; }
}
