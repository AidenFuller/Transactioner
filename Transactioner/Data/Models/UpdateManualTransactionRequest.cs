using System.ComponentModel.DataAnnotations;

namespace Transactioner.Data.Models;

public sealed class UpdateManualTransactionRequest
{
    public long ManualTransactionId { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    public string? Notes { get; set; }

    [Required]
    public DateTime TransactionDate { get; set; } = DateTime.Today;

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Amount { get; set; }

    public bool DecreasesBalance { get; set; }
}
