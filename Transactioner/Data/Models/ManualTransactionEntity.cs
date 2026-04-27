using LinqToDB.Mapping;

namespace Transactioner.Data.Models;

[Table("ManualTransactions")]
public sealed class ManualTransactionEntity
{
    [PrimaryKey, Identity]
    public long Id { get; set; }

    [Column, NotNull]
    public string Title { get; set; } = string.Empty;

    [Column]
    public string? Notes { get; set; }

    [Column, NotNull]
    public DateTime TransactionDate { get; set; }

    [Column, NotNull]
    public decimal Amount { get; set; }

    [Column, NotNull]
    public int Kind { get; set; }

    [Column, NotNull]
    public DateTime CreatedUtc { get; set; }
}
