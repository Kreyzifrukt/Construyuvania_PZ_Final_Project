namespace HelpDeskLite.Models;

// Підсумкова статистика за поточним списком заявок.
public sealed class TicketStatistics
{
    public int TotalTickets { get; init; }

    public int OpenTickets { get; init; }

    public int ResolvedTickets { get; init; }

    public int OverdueTickets { get; init; }

    public int LowPriorityTickets { get; init; }

    public int MediumPriorityTickets { get; init; }

    public int HighPriorityTickets { get; init; }
}
