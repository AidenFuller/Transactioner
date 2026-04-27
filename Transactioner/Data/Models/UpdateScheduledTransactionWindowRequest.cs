namespace Transactioner.Data.Models;

public sealed class UpdateScheduledTransactionWindowRequest
{
    public long ScheduledTransactionId { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime? EndDate { get; set; }
}
