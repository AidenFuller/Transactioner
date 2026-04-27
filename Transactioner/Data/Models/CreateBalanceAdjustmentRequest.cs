using System.ComponentModel.DataAnnotations;

namespace Transactioner.Data.Models;

public sealed class CreateBalanceAdjustmentRequest
{
    [Required]
    public DateTime EffectiveDate { get; set; } = DateTime.Today;

    [Required]
    public decimal TargetBalance { get; set; }

    [Required]
    public string Title { get; set; } = "Balance correction";

    public string? Notes { get; set; }
}
