using System.ComponentModel.DataAnnotations;

namespace Transactioner.Data.Models;

public sealed class CreateScheduledTransactionRequest
{
    [Required]
    public string Title { get; set; } = string.Empty;

    public string? Notes { get; set; }

    [Required]
    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime? EndDate { get; set; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal WeeklyAmount { get; set; }

    public bool DecreasesBalance { get; set; }
}
