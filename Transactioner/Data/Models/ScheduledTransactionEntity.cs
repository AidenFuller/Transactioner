using LinqToDB.Mapping;

namespace Transactioner.Data.Models;

[Table("ScheduledTransactions")]
public sealed class ScheduledTransactionEntity
{
    [PrimaryKey, Identity]
    public long Id { get; set; }

    [Column, NotNull]
    public string StreamKey { get; set; } = string.Empty;

    [Column, NotNull]
    public string Title { get; set; } = string.Empty;

    [Column]
    public string? Notes { get; set; }

    [Column, NotNull]
    public DateTime StartDate { get; set; }

    [Column]
    public DateTime? EndDate { get; set; }

    [Column, NotNull]
    public decimal WeeklyAmount { get; set; }

    [Column, NotNull]
    public DateTime CreatedUtc { get; set; }
}
