namespace HelpDeskLite.Models;

// Запис про дію, виконану із заявкою.
public sealed class TicketHistoryEntry
{
    public DateTime ChangedAt { get; set; } = DateTime.Now;

    public string ChangedBy { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public TicketStatus? PreviousStatus { get; set; }

    public TicketStatus? NewStatus { get; set; }

    public TicketHistoryEntry Copy()
    {
        return new TicketHistoryEntry
        {
            ChangedAt = ChangedAt,
            ChangedBy = ChangedBy,
            Action = Action,
            Details = Details,
            PreviousStatus = PreviousStatus,
            NewStatus = NewStatus
        };
    }
}
